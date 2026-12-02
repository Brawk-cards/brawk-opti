using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OptimiseurPC;

/// <summary>Ce que l'utilisateur a choisi pour le Mode Gaming (gaming.ini).</summary>
internal sealed class GamingSettings
{
	public bool PowerPlan = true;

	public bool CloseApps = true;

	public bool PauseServices = true;

	public bool WinTweaks = true;

	public bool CleanRam = true;

	public bool Priority = true;

	public bool AlwaysOn;

	public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BrawkOpti");

	private static string FilePath => Path.Combine(Dir, "gaming.ini");

	public static GamingSettings Load()
	{
		GamingSettings s = new GamingSettings();
		try
		{
			if (!File.Exists(FilePath))
			{
				return s;
			}
			foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
			{
				int i = line.IndexOf('=');
				if (i <= 0)
				{
					continue;
				}
				string k = line.Substring(0, i).Trim();
				bool v = line.Substring(i + 1).Trim() == "1";
				switch (k)
				{
				case "power": s.PowerPlan = v; break;
				case "apps": s.CloseApps = v; break;
				case "services": s.PauseServices = v; break;
				case "windows": s.WinTweaks = v; break;
				case "ram": s.CleanRam = v; break;
				case "priority": s.Priority = v; break;
				case "always": s.AlwaysOn = v; break;
				}
			}
		}
		catch
		{
		}
		return s;
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(Dir);
			File.WriteAllText(FilePath, "power=" + B(PowerPlan) + "\r\napps=" + B(CloseApps) + "\r\nservices=" + B(PauseServices) + "\r\nwindows=" + B(WinTweaks) + "\r\nram=" + B(CleanRam) + "\r\npriority=" + B(Priority) + "\r\nalways=" + B(AlwaysOn) + "\r\n", Encoding.UTF8);
		}
		catch
		{
		}
	}

	private static string B(bool b)
	{
		return b ? "1" : "0";
	}
}

/// <summary>
/// Mode Gaming : avant de toucher à quoi que ce soit, l'état du PC est noté dans gaming-state.txt
/// (plan d'alimentation, valeurs du registre, services, programmes fermés). La désactivation relit
/// ce fichier et remet tout exactement comme avant. Le fichier survit à un plantage ou un redémarrage.
/// </summary>
internal sealed class GamingMode
{
	public sealed class Report
	{
		public int AppsClosed;

		public int ServicesPaused;

		public double RamFreedMB;

		public string PlanName = "";

		public readonly List<string> Closed = new List<string>();

		public readonly List<string> Errors = new List<string>();
	}

	private sealed class AppDef
	{
		public readonly string Proc;

		public readonly string Label;

		public readonly bool Relaunch;

		public readonly bool Adobe;

		public AppDef(string proc, string label, bool relaunch, bool adobe = false)
		{
			Proc = proc;
			Label = label;
			Relaunch = relaunch;
			Adobe = adobe;
		}
	}

	private sealed class Snapshot
	{
		public string Started = "";

		public string Power = "";

		public string PowerCreated = "";

		public readonly List<string[]> Regs = new List<string[]>();

		public readonly List<string[]> Svcs = new List<string[]>();

		public readonly List<string[]> Apps = new List<string[]>();

		public static Snapshot Load(string path)
		{
			Snapshot s = new Snapshot();
			foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
			{
				string[] p = line.Split('\t');
				if (p.Length < 2)
				{
					continue;
				}
				switch (p[0])
				{
				case "started": s.Started = p[1]; break;
				case "power": s.Power = p[1]; break;
				case "powercreated": s.PowerCreated = p[1]; break;
				case "reg":
					if (p.Length >= 6)
					{
						s.Regs.Add(p.Skip(1).Take(5).ToArray());
					}
					break;
				case "svc": s.Svcs.Add(new string[2] { p[1], (p.Length > 2) ? p[2] : p[1] }); break;
				case "app": s.Apps.Add(new string[2] { p[1], (p.Length > 2) ? p[2] : "" }); break;
				}
			}
			return s;
		}

		public void Save(string path)
		{
			StringBuilder sb = new StringBuilder();
			sb.Append("# Brawk Opti : etat du PC avant le Mode Gaming. Ne pas modifier.\r\n");
			sb.Append("started\t" + Started + "\r\n");
			if (Power.Length > 0)
			{
				sb.Append("power\t" + Power + "\r\n");
			}
			if (PowerCreated.Length > 0)
			{
				sb.Append("powercreated\t" + PowerCreated + "\r\n");
			}
			foreach (string[] r in Regs)
			{
				sb.Append("reg\t" + string.Join("\t", r) + "\r\n");
			}
			foreach (string[] v in Svcs)
			{
				sb.Append("svc\t" + v[0] + "\t" + v[1] + "\r\n");
			}
			foreach (string[] a in Apps)
			{
				sb.Append("app\t" + a[0] + "\t" + a[1] + "\r\n");
			}
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			string tmp = path + ".tmp";
			File.WriteAllText(tmp, sb.ToString(), Encoding.UTF8);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			File.Move(tmp, path);
		}
	}

	public static readonly string[] OnSteps = new string[6] { "Sauvegarde de ton PC tel qu'il est", "Plan d'alimentation au maximum", "Fermeture des programmes inutiles", "Pause des services en arrière-plan", "Réglages Windows pour le jeu", "Nettoyage de la RAM" };

	public static readonly string[] OffSteps = new string[5] { "Relance de tes programmes", "Redémarrage des services", "Réglages Windows d'origine", "Plan d'alimentation d'origine", "Vérification" };

	/// <summary>Programmes d'arrière-plan sans intérêt pendant une partie. Jamais : jeu, Discord, Steam et launchers, OBS, musique, pilotes, antivirus, anti-triche.</summary>
	private static readonly AppDef[] Apps = new AppDef[]
	{
		new AppDef("OneDrive", "OneDrive", relaunch: true),
		new AppDef("Dropbox", "Dropbox", relaunch: true),
		new AppDef("GoogleDriveFS", "Google Drive", relaunch: true),
		new AppDef("Teams", "Microsoft Teams", relaunch: true),
		new AppDef("ms-teams", "Microsoft Teams", relaunch: true),
		new AppDef("Skype", "Skype", relaunch: true),
		new AppDef("PhoneExperienceHost", "Lien avec Windows", relaunch: false),
		new AppDef("YourPhone", "Lien avec Windows", relaunch: false),
		new AppDef("Widgets", "Widgets Windows", relaunch: false),
		new AppDef("Copilot", "Copilot", relaunch: false),
		new AppDef("HxOutlook", "Courrier Windows", relaunch: false),
		new AppDef("HxTsr", "Courrier Windows", relaunch: false),
		new AppDef("Microsoft.Photos", "Photos", relaunch: false),
		new AppDef("Creative Cloud", "Adobe Creative Cloud", relaunch: true, adobe: true),
		new AppDef("CCXProcess", "Adobe Creative Cloud", relaunch: false, adobe: true),
		new AppDef("CCLibrary", "Adobe Creative Cloud", relaunch: false, adobe: true),
		new AppDef("AdobeIPCBroker", "Adobe Creative Cloud", relaunch: false, adobe: true),
		new AppDef("AdobeARM", "Mise à jour Adobe", relaunch: false),
		new AppDef("jusched", "Mise à jour Java", relaunch: false),
		new AppDef("iTunesHelper", "iTunes Helper", relaunch: false),
		new AppDef("MicrosoftEdgeUpdate", "Mise à jour Edge", relaunch: false),
		new AppDef("GoogleUpdate", "Mise à jour Google", relaunch: false)
	};

	/// <summary>Logiciels Adobe ouverts : dans ce cas on ne touche pas aux processus Creative Cloud dont ils dépendent.</summary>
	private static readonly string[] AdobeApps = new string[7] { "Photoshop", "Adobe Premiere Pro", "AfterFX", "Illustrator", "Adobe Media Encoder", "InDesign", "Lightroom" };

	/// <summary>Services mis en pause (arrêtés, jamais désactivés). Windows Update, Defender, le son et le réseau ne sont jamais touchés.</summary>
	public static readonly string[][] Services = new string[9][]
	{
		new string[2] { "DiagTrack", "Télémétrie Windows" },
		new string[2] { "WSearch", "Indexation de la recherche" },
		new string[2] { "Spooler", "File d'impression" },
		new string[2] { "MapsBroker", "Cartes hors connexion" },
		new string[2] { "WerSvc", "Rapports d'erreurs" },
		new string[2] { "PcaSvc", "Assistant compatibilité" },
		new string[2] { "Fax", "Fax" },
		new string[2] { "RetailDemo", "Mode démo" },
		new string[2] { "dmwappushservice", "Messages push" }
	};

	private const string Prof = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile";

	/// <summary>Réglages du registre : ruche, clé, valeur, type, valeur pendant le Mode Gaming.</summary>
	private static readonly string[][] Tweaks = new string[10][]
	{
		new string[5] { "HKCU", "Software\\Microsoft\\GameBar", "AutoGameModeEnabled", "dword", "1" },
		new string[5] { "HKCU", "Software\\Microsoft\\GameBar", "AllowAutoGameMode", "dword", "1" },
		new string[5] { "HKLM", Prof, "SystemResponsiveness", "dword", "10" },
		new string[5] { "HKLM", Prof, "NetworkThrottlingIndex", "dword", "4294967295" },
		new string[5] { "HKLM", Prof + "\\Tasks\\Games", "GPU Priority", "dword", "8" },
		new string[5] { "HKLM", Prof + "\\Tasks\\Games", "Priority", "dword", "6" },
		new string[5] { "HKLM", Prof + "\\Tasks\\Games", "Scheduling Category", "string", "High" },
		new string[5] { "HKLM", Prof + "\\Tasks\\Games", "SFIO Priority", "string", "High" },
		new string[5] { "HKCU", "System\\GameConfigStore", "GameDVR_Enabled", "dword", "0" },
		new string[5] { "HKCU", "Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", "dword", "0" }
	};

	/// <summary>Programmes jamais mis en priorité ni touchés par le watcher.</summary>
	private static readonly HashSet<string> NoBoost = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"explorer", "BrawkOpti", "ApplicationFrameHost", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "SearchApp", "LockApp", "dwm", "Taskmgr",
		"Discord", "obs64", "obs32", "TikTok LIVE Studio", "TikTokLIVEStudio", "steam", "steamwebhelper", "EpicGamesLauncher", "Battle.net", "EADesktop",
		"chrome", "msedge", "firefox", "opera", "brave", "Spotify"
	};

	public const string UltimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";

	public const string HighGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

	private static readonly Regex GuidRx = new Regex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

	private static readonly Regex OurPlanRx = new Regex("e9a42b02|ultime|ultimate|optimiseur|brawk", RegexOptions.IgnoreCase);

	private readonly GamingSettings settings;

	private readonly Dictionary<int, ProcessPriorityClass> boosted = new Dictionary<int, ProcessPriorityClass>();

	private System.Threading.Timer watcher;

	private readonly object gate = new object();

	public static string StatePath => Path.Combine(GamingSettings.Dir, "gaming-state.txt");

	public bool Active => File.Exists(StatePath);

	public string Since
	{
		get
		{
			try
			{
				return Snapshot.Load(StatePath).Started;
			}
			catch
			{
				return "";
			}
		}
	}

	public GamingMode(GamingSettings s)
	{
		settings = s;
	}

	// ------------------------------------------------------------------ activation

	/// <summary>
	/// Active le Mode Gaming. progress(i, null) quand l'étape i commence, progress(i, texte) quand elle est finie.
	/// reapply = true : le mode était déjà actif (Toujours actif après un redémarrage) ; les valeurs d'origine déjà notées sont gardées.
	/// </summary>
	public Report Activate(Action<int, string> progress, bool reapply)
	{
		Report rep = new Report();
		lock (gate)
		{
			Snapshot snap = null;
			if (File.Exists(StatePath))
			{
				try
				{
					snap = Snapshot.Load(StatePath);
				}
				catch
				{
					snap = null;
				}
			}
			bool fresh = snap == null;
			if (snap == null)
			{
				snap = new Snapshot();
			}
			if (fresh || !reapply)
			{
				snap.Started = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
			}
			// 0. sauvegarde
			Run(0, progress, () =>
			{
				SaveSafe(snap, rep);
				return fresh ? "Sauvegardé" : "Déjà sauvegardé";
			});
			// 1. plan d'alimentation
			Run(1, progress, () =>
			{
				if (!settings.PowerPlan)
				{
					return "Désactivé";
				}
				string cur = ActiveScheme();
				if (snap.Power.Length == 0 && cur != null)
				{
					snap.Power = cur;
					SaveSafe(snap, rep);
				}
				bool created;
				string target = EnsureFastScheme(snap.PowerCreated, out created);
				if (target == null)
				{
					rep.Errors.Add("Plan d'alimentation : aucun plan Performances disponible sur ce PC.");
					return "Indisponible";
				}
				if (created)
				{
					snap.PowerCreated = target;
					SaveSafe(snap, rep);
				}
				if (!string.Equals(cur, target, StringComparison.OrdinalIgnoreCase) && PowerCfg("/setactive " + target, out var _) != 0)
				{
					rep.Errors.Add("Plan d'alimentation : Windows a refusé le changement.");
					return "Refusé";
				}
				rep.PlanName = SchemeName(target) ?? "Performances";
				return "Performances max";
			});
			// 2. programmes
			Run(2, progress, () =>
			{
				if (!settings.CloseApps)
				{
					return "Désactivé";
				}
				CloseApps(snap, rep);
				SaveSafe(snap, rep);
				if (rep.AppsClosed == 0)
				{
					return "Rien à fermer";
				}
				return rep.AppsClosed + ((rep.AppsClosed > 1) ? " fermés" : " fermé");
			});
			// 3. services
			Run(3, progress, () =>
			{
				if (!settings.PauseServices)
				{
					return "Désactivé";
				}
				StopServices(snap, rep);
				SaveSafe(snap, rep);
				if (rep.ServicesPaused == 0)
				{
					return "Déjà au calme";
				}
				return rep.ServicesPaused + " en pause";
			});
			// 4. registre
			Run(4, progress, () =>
			{
				if (!settings.WinTweaks)
				{
					return "Désactivé";
				}
				int n = 0;
				foreach (string[] t in Tweaks)
				{
					if (!snap.Regs.Any((string[] r) => Same(r, t)))
					{
						string[] orig = ReadReg(t[0], t[1], t[2]);
						snap.Regs.Add(new string[5] { t[0], t[1], t[2], orig[0], orig[1] });
					}
				}
				SaveSafe(snap, rep);
				foreach (string[] t2 in Tweaks)
				{
					string err = WriteReg(t2[0], t2[1], t2[2], t2[3], t2[4]);
					if (err == null)
					{
						n++;
					}
					else
					{
						rep.Errors.Add("Registre " + t2[2] + " : " + err);
					}
				}
				return (n == Tweaks.Length) ? "Mode Jeu activé" : (n + "/" + Tweaks.Length + " appliqués");
			});
			// 5. RAM
			Run(5, progress, () =>
			{
				if (!settings.CleanRam)
				{
					return "Désactivé";
				}
				RamApi.Result r = RamApi.Clean(trimWs: true);
				if (r.Error != null)
				{
					rep.Errors.Add("RAM : " + r.Error);
					return "Refusé";
				}
				rep.RamFreedMB = r.FreedMB;
				return RamApi.Gb(r.FreedMB) + " libérés";
			});
			SaveSafe(snap, rep);
		}
		StartWatcher();
		return rep;
	}

	// ------------------------------------------------------------------ désactivation

	/// <summary>Remet le PC exactement comme avant l'activation, puis supprime gaming-state.txt.</summary>
	public Report Deactivate(Action<int, string> progress)
	{
		Report rep = new Report();
		StopWatcher();
		lock (gate)
		{
			Snapshot snap;
			try
			{
				snap = File.Exists(StatePath) ? Snapshot.Load(StatePath) : new Snapshot();
			}
			catch (Exception ex)
			{
				rep.Errors.Add("Sauvegarde illisible : " + ex.Message);
				snap = new Snapshot();
			}
			// 0. programmes
			Run(0, progress, () =>
			{
				int n = 0;
				foreach (string[] a in snap.Apps)
				{
					if (Relaunch(a[0], rep))
					{
						n++;
					}
				}
				if (snap.Apps.Count == 0)
				{
					return "Rien à relancer";
				}
				return n + ((n > 1) ? " relancés" : " relancé");
			});
			// 1. services
			Run(1, progress, () =>
			{
				int n = 0;
				foreach (string[] v in snap.Svcs)
				{
					if (StartService(v[0], rep))
					{
						n++;
					}
				}
				if (snap.Svcs.Count == 0)
				{
					return "Rien à relancer";
				}
				return n + ((n > 1) ? " redémarrés" : " redémarré");
			});
			// 2. registre
			Run(2, progress, () =>
			{
				int n = 0;
				foreach (string[] r in snap.Regs)
				{
					string err = (r[3] == "none") ? DeleteReg(r[0], r[1], r[2]) : WriteReg(r[0], r[1], r[2], r[3], r[4]);
					if (err == null)
					{
						n++;
					}
					else
					{
						rep.Errors.Add("Registre " + r[2] + " : " + err);
					}
				}
				if (snap.Regs.Count == 0)
				{
					return "Rien à remettre";
				}
				return (n == snap.Regs.Count) ? "Remis comme avant" : (n + "/" + snap.Regs.Count + " remis");
			});
			// 3. alimentation
			Run(3, progress, () =>
			{
				if (snap.Power.Length == 0)
				{
					return "Rien à remettre";
				}
				if (PowerCfg("/setactive " + snap.Power, out var _) != 0)
				{
					rep.Errors.Add("Plan d'alimentation d'origine introuvable : choisis-le dans Panneau de configuration > Options d'alimentation.");
					return "À vérifier";
				}
				if (snap.PowerCreated.Length > 0 && !string.Equals(snap.PowerCreated, snap.Power, StringComparison.OrdinalIgnoreCase))
				{
					PowerCfg("/delete " + snap.PowerCreated, out var _);
				}
				rep.PlanName = SchemeName(snap.Power) ?? "";
				return (rep.PlanName.Length > 0) ? rep.PlanName : "Remis comme avant";
			});
			// 4. vérification et nettoyage
			Run(4, progress, () =>
			{
				RestorePriorities();
				try
				{
					File.Delete(StatePath);
				}
				catch (Exception ex2)
				{
					rep.Errors.Add("gaming-state.txt : " + ex2.Message);
				}
				return (rep.Errors.Count == 0) ? "Comme avant" : (rep.Errors.Count + " à vérifier");
			});
		}
		return rep;
	}

	/// <summary>Quand l'appli se ferme sans désactiver (Toujours actif) : on arrête juste le watcher.</summary>
	public void Suspend()
	{
		StopWatcher();
	}

	private static void Run(int i, Action<int, string> progress, Func<string> body)
	{
		Stopwatch sw = Stopwatch.StartNew();
		if (progress != null)
		{
			progress(i, null);
		}
		string res;
		try
		{
			res = body();
		}
		catch (Exception ex)
		{
			res = "Erreur : " + ex.Message;
		}
		// laisse le temps de voir chaque étape dans l'animation
		int rest = 450 - (int)sw.ElapsedMilliseconds;
		if (progress != null && rest > 0)
		{
			Thread.Sleep(rest);
		}
		if (progress != null)
		{
			progress(i, res);
		}
	}

	private static void SaveSafe(Snapshot s, Report rep)
	{
		try
		{
			s.Save(StatePath);
		}
		catch (Exception ex)
		{
			rep.Errors.Add("Sauvegarde : " + ex.Message);
		}
	}

	// ------------------------------------------------------------------ programmes

	private static void CloseApps(Snapshot snap, Report rep)
	{
		int self = Process.GetCurrentProcess().Id;
		int fg = ForegroundPid();
		bool adobeOpen = AdobeApps.Any((string n) => Process.GetProcessesByName(n).Length != 0);
		foreach (AppDef def in Apps)
		{
			if (def.Adobe && adobeOpen)
			{
				continue;
			}
			Process[] procs;
			try
			{
				procs = Process.GetProcessesByName(def.Proc);
			}
			catch
			{
				continue;
			}
			bool any = false;
			foreach (Process p in procs)
			{
				try
				{
					if (p.Id == self || p.Id == fg || p.SessionId == 0)
					{
						continue;
					}
					string path = ImagePath(p.Id);
					if (!p.HasExited)
					{
						if (p.MainWindowHandle != IntPtr.Zero)
						{
							p.CloseMainWindow();
							p.WaitForExit(2000);
						}
						if (!p.HasExited)
						{
							p.Kill();
							p.WaitForExit(3000);
						}
					}
					any = true;
					if (def.Relaunch && !string.IsNullOrEmpty(path) && !snap.Apps.Any((string[] a) => string.Equals(a[0], path, StringComparison.OrdinalIgnoreCase)))
					{
						snap.Apps.Add(new string[2] { path, def.Label });
					}
				}
				catch (Exception ex)
				{
					rep.Errors.Add(def.Label + " : " + ex.Message);
				}
				finally
				{
					p.Dispose();
				}
			}
			if (any && !rep.Closed.Contains(def.Label))
			{
				rep.Closed.Add(def.Label);
				rep.AppsClosed++;
			}
		}
	}

	/// <summary>Relance un programme avec les droits normaux (via l'Explorateur), pas en administrateur.</summary>
	private static bool Relaunch(string path, Report rep)
	{
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			string name = Path.GetFileNameWithoutExtension(path);
			Process[] running = Process.GetProcessesByName(name);
			bool already = running.Length != 0;
			foreach (Process r in running)
			{
				r.Dispose();
			}
			if (already)
			{
				return true;
			}
			Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + path + "\"")
			{
				UseShellExecute = false
			})?.Dispose();
			return true;
		}
		catch (Exception ex)
		{
			rep.Errors.Add("Relance de " + Path.GetFileName(path) + " : " + ex.Message);
			return false;
		}
	}

	// ------------------------------------------------------------------ services

	private static void StopServices(Snapshot snap, Report rep)
	{
		foreach (string[] def in Services)
		{
			try
			{
				using ServiceController sc = new ServiceController(def[0]);
				ServiceControllerStatus st;
				try
				{
					st = sc.Status;
				}
				catch
				{
					continue; // service absent sur ce PC
				}
				if (st != ServiceControllerStatus.Running || !sc.CanStop)
				{
					continue;
				}
				if (sc.DependentServices.Any((ServiceController d) => d.Status != ServiceControllerStatus.Stopped))
				{
					continue;
				}
				if (!snap.Svcs.Any((string[] v) => string.Equals(v[0], def[0], StringComparison.OrdinalIgnoreCase)))
				{
					snap.Svcs.Add(new string[2] { def[0], def[1] });
					SaveSafe(snap, rep);
				}
				sc.Stop();
				sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15.0));
				rep.ServicesPaused++;
			}
			catch (Exception ex)
			{
				rep.Errors.Add(def[1] + " : " + ex.Message);
			}
		}
	}

	private static bool StartService(string name, Report rep)
	{
		try
		{
			using ServiceController sc = new ServiceController(name);
			ServiceControllerStatus st = sc.Status;
			if (st == ServiceControllerStatus.Running || st == ServiceControllerStatus.StartPending)
			{
				return true;
			}
			if (st == ServiceControllerStatus.StopPending)
			{
				sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15.0));
			}
			sc.Start();
			sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20.0));
			return true;
		}
		catch (Exception ex)
		{
			rep.Errors.Add("Service " + name + " : " + ex.Message);
			return false;
		}
	}

	// ------------------------------------------------------------------ registre

	private static bool Same(string[] a, string[] b)
	{
		return a[0] == b[0] && string.Equals(a[1], b[1], StringComparison.OrdinalIgnoreCase) && string.Equals(a[2], b[2], StringComparison.OrdinalIgnoreCase);
	}

	private static RegistryKey Root(string hive)
	{
		return RegistryKey.OpenBaseKey((hive == "HKLM") ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default);
	}

	/// <summary>Renvoie { type, valeur } ; type "none" si la valeur n'existe pas.</summary>
	private static string[] ReadReg(string hive, string path, string name)
	{
		try
		{
			using RegistryKey root = Root(hive);
			using RegistryKey k = root.OpenSubKey(path);
			if (k == null || !k.GetValueNames().Contains<string>(name, StringComparer.OrdinalIgnoreCase))
			{
				return new string[2] { "none", "" };
			}
			RegistryValueKind kind = k.GetValueKind(name);
			object v = k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
			switch (kind)
			{
			case RegistryValueKind.DWord:
				return new string[2] { "dword", unchecked((uint)Convert.ToInt32(v, CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture) };
			case RegistryValueKind.QWord:
				return new string[2] { "qword", unchecked((ulong)Convert.ToInt64(v, CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture) };
			case RegistryValueKind.ExpandString:
				return new string[2] { "expand", Convert.ToString(v, CultureInfo.InvariantCulture) ?? "" };
			default:
				return new string[2] { "string", Convert.ToString(v, CultureInfo.InvariantCulture) ?? "" };
			}
		}
		catch
		{
			return new string[2] { "none", "" };
		}
	}

	private static string WriteReg(string hive, string path, string name, string kind, string val)
	{
		try
		{
			using RegistryKey root = Root(hive);
			using RegistryKey k = root.CreateSubKey(path, writable: true);
			switch (kind)
			{
			case "dword":
				k.SetValue(name, unchecked((int)uint.Parse(val, CultureInfo.InvariantCulture)), RegistryValueKind.DWord);
				break;
			case "qword":
				k.SetValue(name, unchecked((long)ulong.Parse(val, CultureInfo.InvariantCulture)), RegistryValueKind.QWord);
				break;
			case "expand":
				k.SetValue(name, val, RegistryValueKind.ExpandString);
				break;
			default:
				k.SetValue(name, val, RegistryValueKind.String);
				break;
			}
			return null;
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	private static string DeleteReg(string hive, string path, string name)
	{
		try
		{
			using RegistryKey root = Root(hive);
			using RegistryKey k = root.OpenSubKey(path, writable: true);
			k?.DeleteValue(name, throwOnMissingValue: false);
			return null;
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	// ------------------------------------------------------------------ alimentation

	private static int PowerCfg(string args, out string output)
	{
		output = "";
		try
		{
			using Process p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "powercfg.exe"), args)
			{
				CreateNoWindow = true,
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				StandardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage)
			});
			output = p.StandardOutput.ReadToEnd();
			p.StandardError.ReadToEnd();
			p.WaitForExit(15000);
			return p.ExitCode;
		}
		catch
		{
			return -1;
		}
	}

	public static string ActiveScheme()
	{
		PowerCfg("/getactivescheme", out var o);
		Match m = GuidRx.Match(o);
		return m.Success ? m.Value.ToLowerInvariant() : null;
	}

	private static string SchemeName(string guid)
	{
		PowerCfg("/list", out var o);
		foreach (string line in o.Split('\n'))
		{
			if (line.IndexOf(guid, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				int a = line.IndexOf('(');
				int b = line.LastIndexOf(')');
				if (a >= 0 && b > a)
				{
					return line.Substring(a + 1, b - a - 1).Trim();
				}
			}
		}
		return null;
	}

	/// <summary>Trouve (ou crée) un plan « Performances ultimes ». created = true si on vient de le créer.</summary>
	private static string EnsureFastScheme(string known, out bool created)
	{
		created = false;
		PowerCfg("/list", out var list);
		string[] lines = list.Split('\n');
		if (!string.IsNullOrEmpty(known) && list.IndexOf(known, StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return known;
		}
		foreach (string line in lines)
		{
			Match m = GuidRx.Match(line);
			if (m.Success && OurPlanRx.IsMatch(line))
			{
				return m.Value.ToLowerInvariant();
			}
		}
		if (PowerCfg("-duplicatescheme " + UltimateGuid, out var dup) == 0)
		{
			Match m2 = GuidRx.Matches(dup).Cast<Match>().LastOrDefault();
			if (m2 != null && m2.Success && !m2.Value.Equals(UltimateGuid, StringComparison.OrdinalIgnoreCase))
			{
				created = true;
				string g = m2.Value.ToLowerInvariant();
				PowerCfg("/changename " + g + " \"Brawk Opti - Mode Gaming\"", out var _);
				return g;
			}
		}
		foreach (string line2 in lines)
		{
			if (line2.IndexOf(HighGuid, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return HighGuid;
			}
		}
		return null;
	}

	// ------------------------------------------------------------------ priorité au jeu

	private void StartWatcher()
	{
		StopWatcher();
		if (!settings.Priority)
		{
			return;
		}
		watcher = new System.Threading.Timer((object _) =>
		{
			BoostForeground();
		}, null, 2000, 3000);
	}

	private void StopWatcher()
	{
		try
		{
			watcher?.Dispose();
		}
		catch
		{
		}
		watcher = null;
		RestorePriorities();
	}

	private void BoostForeground()
	{
		try
		{
			IntPtr h = GetForegroundWindow();
			if (h == IntPtr.Zero || !IsFullscreen(h))
			{
				return;
			}
			GetWindowThreadProcessId(h, out var pid);
			if (pid <= 4)
			{
				return;
			}
			lock (boosted)
			{
				if (boosted.ContainsKey(pid))
				{
					return;
				}
			}
			using Process p = Process.GetProcessById(pid);
			if (NoBoost.Contains(p.ProcessName))
			{
				return;
			}
			ProcessPriorityClass before = p.PriorityClass;
			if (before != ProcessPriorityClass.Normal)
			{
				return;
			}
			p.PriorityClass = ProcessPriorityClass.AboveNormal;
			lock (boosted)
			{
				boosted[pid] = before;
			}
		}
		catch
		{
		}
	}

	private void RestorePriorities()
	{
		KeyValuePair<int, ProcessPriorityClass>[] list;
		lock (boosted)
		{
			list = boosted.ToArray();
			boosted.Clear();
		}
		foreach (KeyValuePair<int, ProcessPriorityClass> b in list)
		{
			try
			{
				using Process p = Process.GetProcessById(b.Key);
				p.PriorityClass = b.Value;
			}
			catch
			{
			}
		}
	}

	private static bool IsFullscreen(IntPtr h)
	{
		if (!GetWindowRect(h, out var r))
		{
			return false;
		}
		System.Drawing.Rectangle b = Screen.FromHandle(h).Bounds;
		return r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom;
	}

	// ------------------------------------------------------------------ Win32

	[StructLayout(LayoutKind.Sequential)]
	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr h, out RECT r);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);

	private static int ForegroundPid()
	{
		try
		{
			GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
			return pid;
		}
		catch
		{
			return 0;
		}
	}

	private static string ImagePath(int pid)
	{
		IntPtr h = OpenProcess(4096u, inherit: false, pid);
		if (h == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			StringBuilder sb = new StringBuilder(1024);
			int size = sb.Capacity;
			return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
		}
		finally
		{
			CloseHandle(h);
		}
	}

	// ------------------------------------------------------------------ autotest (GitHub Actions)

	private static string Fingerprint()
	{
		StringBuilder sb = new StringBuilder();
		sb.AppendLine("plan=" + ActiveScheme());
		foreach (string[] t in Tweaks)
		{
			string[] v = ReadReg(t[0], t[1], t[2]);
			sb.AppendLine("reg " + t[2] + "=" + v[0] + ":" + v[1]);
		}
		foreach (string[] s in Services)
		{
			string st;
			try
			{
				using ServiceController sc = new ServiceController(s[0]);
				st = sc.Status.ToString();
			}
			catch
			{
				st = "absent";
			}
			sb.AppendLine("svc " + s[0] + "=" + st);
		}
		return sb.ToString();
	}

	/// <summary>BrawkOpti.exe /gaming-selftest rapport.txt : active puis désactive, et vérifie que tout est revenu comme avant.</summary>
	public static int SelfTest(string reportPath)
	{
		StringBuilder sb = new StringBuilder();
		int code = 1;
		try
		{
			GamingSettings s = new GamingSettings();
			GamingMode g = new GamingMode(s);
			string before = Fingerprint();
			sb.AppendLine("=== AVANT ===").Append(before);
			Report on = g.Activate((int i, string r) =>
			{
				if (r != null)
				{
					sb.AppendLine("ON  " + OnSteps[i] + " -> " + r);
				}
			}, reapply: false);
			sb.AppendLine("actif=" + g.Active + " fermes=" + string.Join(",", on.Closed) + " ram=" + Math.Round(on.RamFreedMB) + "Mo plan=" + on.PlanName);
			foreach (string e in on.Errors)
			{
				sb.AppendLine("  erreur: " + e);
			}
			string during = Fingerprint();
			sb.AppendLine("=== PENDANT ===").Append(during);
			Thread.Sleep(1500);
			Report off = g.Deactivate((int i, string r) =>
			{
				if (r != null)
				{
					sb.AppendLine("OFF " + OffSteps[i] + " -> " + r);
				}
			});
			foreach (string e2 in off.Errors)
			{
				sb.AppendLine("  erreur: " + e2);
			}
			string after = Fingerprint();
			sb.AppendLine("=== APRES ===").Append(after);
			bool changed = before != during;
			bool restored = before == after && !g.Active;
			sb.AppendLine("change_pendant=" + changed + " restaure=" + restored);
			code = (changed && restored) ? 0 : 1;
		}
		catch (Exception ex)
		{
			sb.AppendLine("EXCEPTION " + ex);
		}
		sb.AppendLine("RESULTAT=" + ((code == 0) ? "OK" : "ECHEC"));
		try
		{
			File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
		}
		catch
		{
		}
		return code;
	}
}
