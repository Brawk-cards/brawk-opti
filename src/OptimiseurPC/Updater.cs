using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OptimiseurPC;

internal static class Updater
{
	public class Info
	{
		public Version V;

		public string Title;

		public string Exe;

		public string Sha;

		public long Size;

		public List<string> Notes = new List<string>();
	}

	public const string Url = "https://optimiseur.brawk-cards.com/version.json";

	public static Version Current
	{
		get
		{
			Version version = Assembly.GetExecutingAssembly().GetName().Version;
			return new Version(version.Major, version.Minor, Math.Max(0, version.Build));
		}
	}

	private static WebClient Client()
	{
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch
		{
		}
		return new WebClient
		{
			Encoding = Encoding.UTF8,
			Headers = 
			{
				[HttpRequestHeader.UserAgent] = "BrawkOpti/" + Current.ToString(3),
				[HttpRequestHeader.CacheControl] = "no-cache"
			}
		};
	}

	public static Task<Info> Check()
	{
		return Task.Run(() =>
		{
			try
			{
				string s;
				using (WebClient webClient = Client())
				{
					s = webClient.DownloadString("https://optimiseur.brawk-cards.com/version.json?t=" + DateTime.UtcNow.Ticks);
				}
				object o = MiniJson.Parse(s);
				Info info = new Info
				{
					V = new Version(J.Str(o, "v")),
					Title = J.Str(o, "title"),
					Exe = J.Str(o, "exe"),
					Sha = J.Str(o, "sha256").ToLowerInvariant(),
					Size = (long)J.Num(o, "size").GetValueOrDefault()
				};
				if (J.Get(o, "notes") != null)
				{
					info.Notes = (from x in J.List(o, "notes")
						select Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
				}
				if (info.Exe.Length == 0 || !info.Exe.StartsWith("https://optimiseur.brawk-cards.com/", StringComparison.OrdinalIgnoreCase))
				{
					return (Info)null;
				}
				return (info.V > Current) ? info : null;
			}
			catch
			{
				return (Info)null;
			}
		});
	}

	public static Task<string> Download(Info info, Action<int> progress)
	{
		TaskCompletionSource<string> tcs = new TaskCompletionSource<string>();
		string text = Path.Combine(Path.GetTempPath(), "BrawkOpti-maj");
		string path = Path.Combine(text, "BrawkOpti-" + info.V.ToString(3) + ".exe");
		try
		{
			Directory.CreateDirectory(text);
			WebClient wc = Client();
			wc.DownloadProgressChanged += (object s, DownloadProgressChangedEventArgs e) =>
			{
				if (progress != null)
				{
					progress((int)((e.TotalBytesToReceive > 0) ? e.ProgressPercentage : Math.Min(99L, e.BytesReceived * 100 / Math.Max(1L, info.Size))));
				}
			};
			wc.DownloadFileCompleted += (object s, AsyncCompletedEventArgs e) =>
			{
				wc.Dispose();
				if (e.Error != null)
				{
					tcs.TrySetException(e.Error);
					return;
				}
				try
				{
					string text2;
					using (FileStream inputStream = File.OpenRead(path))
					{
						using SHA256 sHA = SHA256.Create();
						text2 = string.Concat(from b in sHA.ComputeHash(inputStream)
							select b.ToString("x2"));
					}
					if (info.Sha.Length > 0 && text2 != info.Sha)
					{
						File.Delete(path);
						tcs.TrySetException(new Exception("le fichier téléchargé est abîmé (empreinte différente). Réessaie dans quelques minutes."));
					}
					else
					{
						tcs.TrySetResult(path);
					}
				}
				catch (Exception exception2)
				{
					tcs.TrySetException(exception2);
				}
			};
			wc.DownloadFileAsync(new Uri(info.Exe + "?v=" + info.V.ToString(3)), path);
		}
		catch (Exception exception)
		{
			tcs.TrySetException(exception);
		}
		return tcs.Task;
	}

	public static bool Launch(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo(path, "/selfupdate " + Process.GetCurrentProcess().Id)
			{
				UseShellExecute = true,
				WorkingDirectory = Path.GetDirectoryName(path)
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static void FinishSelfUpdate(string pidArg)
	{
		if (int.TryParse(pidArg, out var result))
		{
			try
			{
				Process processById = Process.GetProcessById(result);
				if (!processById.WaitForExit(20000))
				{
					try
					{
						processById.Kill();
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
		}
		Thread.Sleep(400);
		string text = Installer.Install();
		if (text != null)
		{
			Dialog.Show(null, "Mise à jour impossible", "La nouvelle version n'a pas pu s'installer : " + text + "\n\nTélécharge-la sur optimiseur.brawk-cards.com.", "warn", "OK");
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(Installer.InstalledExe)
			{
				UseShellExecute = true,
				WorkingDirectory = Installer.InstallDir
			});
		}
		catch
		{
		}
	}
}
