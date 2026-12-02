using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace OptimiseurPC;

internal static class Installer
{
	private const string Name = "Brawk Opti";

	private const string RegKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\BrawkOpti";

	public static string InstallDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Brawk Opti");

	public static string InstalledExe => Path.Combine(InstallDir, "BrawkOpti.exe");

	private static string StartMenuLnk => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Brawk Opti.lnk");

	private static string DesktopLnk => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Brawk Opti.lnk");

	private static string CurrentExe => Assembly.GetExecutingAssembly().Location;

	private static Version CurrentVersion => Assembly.GetExecutingAssembly().GetName().Version;

	public static bool IsWindows => Environment.OSVersion.Platform == PlatformID.Win32NT;

	public static bool RunningInstalled => string.Equals(Path.GetFullPath(CurrentExe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);

	private static Version InstalledVersion()
	{
		try
		{
			if (!File.Exists(InstalledExe))
			{
				return null;
			}
			return new Version(FileVersionInfo.GetVersionInfo(InstalledExe).FileVersion);
		}
		catch
		{
			return null;
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool DeleteFile(string path);

	public static bool OfferAtStartup()
	{
		if (!IsWindows || RunningInstalled)
		{
			return false;
		}
		Version version = InstalledVersion();
		if (version != null && version >= CurrentVersion)
		{
			return Launch(InstalledExe);
		}
		string text = ((version == null) ? "L'appli sera ajoutée au menu Démarrer et sur ton Bureau : plus besoin de retrouver le fichier téléchargé. Tu pourras la désinstaller dans Paramètres > Applications.\n\n« Plus tard » = l'utiliser juste cette fois sans l'installer." : ("Une version plus ancienne de Brawk Opti est installée (" + version.ToString(3) + "). Mettre à jour vers la version " + CurrentVersion.ToString(3) + " ?"));
		if (Dialog.Show(null, (version == null) ? "Installer Brawk Opti ?" : "Mise à jour disponible", text, "question", (version == null) ? "Installer" : "Mettre à jour", "Plus tard") != 0)
		{
			return false;
		}
		string text2 = Install();
		if (text2 != null)
		{
			Dialog.Show(null, "Installation impossible", "L'installation a échoué : " + text2 + "\n\nL'appli s'ouvre quand même, sans être installée.", "warn", "OK");
			return false;
		}
		return Launch(InstalledExe);
	}

	private static bool Launch(string exe)
	{
		try
		{
			Process.Start(new ProcessStartInfo(exe)
			{
				UseShellExecute = true,
				WorkingDirectory = Path.GetDirectoryName(exe)
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static string Install()
	{
		try
		{
			Directory.CreateDirectory(InstallDir);
			Process[] processesByName = Process.GetProcessesByName("BrawkOpti");
			foreach (Process process in processesByName)
			{
				try
				{
					if (process.Id != Process.GetCurrentProcess().Id && string.Equals(process.MainModule.FileName, InstalledExe, StringComparison.OrdinalIgnoreCase))
					{
						process.Kill();
						process.WaitForExit(3000);
					}
				}
				catch
				{
				}
			}
			File.Copy(CurrentExe, InstalledExe, overwrite: true);
			DeleteFile(InstalledExe + ":Zone.Identifier");
			CreateShortcut(StartMenuLnk, InstalledExe);
			CreateShortcut(DesktopLnk, InstalledExe);
			using (RegistryKey registryKey = Registry.LocalMachine.CreateSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\BrawkOpti"))
			{
				registryKey.SetValue("DisplayName", "Brawk Opti");
				registryKey.SetValue("DisplayVersion", CurrentVersion.ToString(3));
				registryKey.SetValue("Publisher", "Brawkns");
				registryKey.SetValue("DisplayIcon", InstalledExe);
				registryKey.SetValue("InstallLocation", InstallDir);
				registryKey.SetValue("UninstallString", "\"" + InstalledExe + "\" /uninstall");
				registryKey.SetValue("URLInfoAbout", "https://optimiseur.brawk-cards.com/");
				registryKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
				registryKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
				registryKey.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024) + 1, RegistryValueKind.DWord);
			}
			return null;
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	public static void Uninstall()
	{
		if (Dialog.Show(null, "Désinstaller Brawk Opti ?", "Les réglages déjà appliqués à ton PC restent en place (pour les annuler : point de restauration « Avant Brawk Opti »).", "question", "Désinstaller", "Annuler") != 0)
		{
			return;
		}
		try
		{
			if (File.Exists(StartMenuLnk))
			{
				File.Delete(StartMenuLnk);
			}
		}
		catch
		{
		}
		try
		{
			if (File.Exists(DesktopLnk))
			{
				File.Delete(DesktopLnk);
			}
		}
		catch
		{
		}
		try
		{
			Registry.LocalMachine.DeleteSubKeyTree("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\BrawkOpti", throwOnMissingSubKey: false);
		}
		catch
		{
		}
		try
		{
			AutoStart.Disable();
		}
		catch
		{
		}
		try
		{
			int id = Process.GetCurrentProcess().Id;
			Process[] processesByName = Process.GetProcessesByName("BrawkOpti");
			foreach (Process process in processesByName)
			{
				if (process.Id != id)
				{
					try
					{
						process.Kill();
						process.WaitForExit(3000);
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BrawkOpti");
			if (Directory.Exists(path))
			{
				Directory.Delete(path, recursive: true);
			}
		}
		catch
		{
		}
		try
		{
			Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + InstallDir + "\"")
			{
				CreateNoWindow = true,
				UseShellExecute = false,
				WorkingDirectory = Path.GetTempPath()
			});
		}
		catch
		{
		}
		Dialog.Show(null, "C'est fait", "Brawk Opti a été désinstallé.", "safe", "OK");
	}

	private static void CreateShortcut(string lnk, string target)
	{
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		if (typeFromProgID == null)
		{
			return;
		}
		object obj = Activator.CreateInstance(typeFromProgID);
		try
		{
			object obj2 = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, obj, new object[1] { lnk });
			Type type = obj2.GetType();
			type.InvokeMember("TargetPath", BindingFlags.SetProperty, null, obj2, new object[1] { target });
			type.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, obj2, new object[1] { Path.GetDirectoryName(target) });
			type.InvokeMember("IconLocation", BindingFlags.SetProperty, null, obj2, new object[1] { target + ",0" });
			type.InvokeMember("Description", BindingFlags.SetProperty, null, obj2, new object[1] { "Analyse et optimise ton PC pour jouer et streamer" });
			type.InvokeMember("Save", BindingFlags.InvokeMethod, null, obj2, null);
			Marshal.FinalReleaseComObject(obj2);
		}
		finally
		{
			Marshal.FinalReleaseComObject(obj);
		}
	}
}
