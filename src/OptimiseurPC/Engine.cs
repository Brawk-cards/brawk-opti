using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace OptimiseurPC;

public class Engine
{
	private class Menus
	{
		public string Xmp;

		public string Rebar;

		public string Sb;

		public string Flash;
	}

	public class StreamInfo
	{
		public List<object> Obs;

		public List<object> Tt;

		public List<object> Cfg;

		public bool ObsFound => Obs.Count > 0;

		public bool TtFound => Tt.Count > 0;
	}

	public Catalog Cat;

	public object Analysis;

	public List<Item> Items = new List<Item>();

	public int HiddenCount;

	public HashSet<string> Keep = new HashSet<string>(StringComparer.Ordinal);

	public static readonly string[] StreamSecs = new string[3] { "obs", "tiktok", "dual" };

	public static readonly string[] TuneSecs = new string[4] { "power", "game", "net", "light" };

	private static readonly Regex PlanRx = new Regex("e9a42b02|ultime|ultimate|optimiseur|brawk", RegexOptions.IgnoreCase);

	private const RegexOptions RI = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

	private static readonly Dictionary<string, string> DrvUrl = new Dictionary<string, string>
	{
		{ "nvidia", "https://www.nvidia.com/fr-fr/software/nvidia-app/" },
		{ "amd", "https://www.amd.com/fr/support/download/drivers.html" },
		{ "intel", "https://www.intel.fr/content/www/fr/fr/download-center/home.html" }
	};

	private static readonly Regex SbGamesRx = new Regex("valorant|riot vanguard|battlefield ?6|call of duty|faceit", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	public Engine(Catalog c)
	{
		Cat = c;
	}

	public static string Psq(string s)
	{
		return "'" + (s ?? "").Replace("'", "''") + "'";
	}

	public static string FmtSize(double mo)
	{
		if (mo >= 1024.0)
		{
			return (mo / 1024.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " Go";
		}
		return Math.Max(1.0, Math.Round(mo, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture) + " Mo";
	}

	private static string N(double v)
	{
		return Math.Round(v).ToString(CultureInfo.InvariantCulture);
	}

	private static string Plural(double n, string one, string many)
	{
		if (!(n > 1.0))
		{
			return one;
		}
		return many;
	}

	private static string NamesOf(List<string> l, int max)
	{
		string text = string.Join(", ", l.Take(max));
		if (l.Count <= max)
		{
			return text;
		}
		return text + "…";
	}

	public static string LeafOf(string p)
	{
		string text = (p ?? "").TrimEnd('\\', '/');
		int num = Math.Max(text.LastIndexOf('\\'), text.LastIndexOf('/'));
		if (num < 0)
		{
			return text;
		}
		return text.Substring(num + 1);
	}

	public static int DaysSince(string d)
	{
		if (!DateTime.TryParseExact(d ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
		{
			return -1;
		}
		return (int)Math.Floor((DateTime.Today - result.Date).TotalDays);
	}

	private static int MonthsOf(int days)
	{
		return (int)Math.Floor((double)days / 30.4);
	}

	private static string FmtDate(string d)
	{
		Match match = Regex.Match(d ?? "", "^(\\d{4})-(\\d{2})-(\\d{2})$");
		string text;
		if (!match.Success)
		{
			text = d;
			if (text == null)
			{
				return "";
			}
		}
		else
		{
			text = match.Groups[3].Value + "/" + match.Groups[2].Value + "/" + match.Groups[1].Value;
		}
		return text;
	}

	private static object PickGpu(List<object> l)
	{
		Func<string, object> func = (string rx) => l.FirstOrDefault((object g) => Regex.IsMatch(J.Str(g, "n"), rx, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
		return func("NVIDIA") ?? func("Radeon (RX|Pro|\\d)") ?? func("Intel.*Arc");
	}

	private static Menus BiosMenus(string brand)
	{
		string text = (brand ?? "").ToLowerInvariant();
		if (text.Contains("asus"))
		{
			return new Menus
			{
				Xmp = "Ai Tweaker (mode avancé F7) > Ai Overclock Tuner > XMP I ou EXPO I",
				Rebar = "Advanced > PCI Subsystem Settings > Above 4G Decoding, puis Re-Size BAR Support",
				Sb = "Boot > Secure Boot > OS Type : Windows UEFI mode",
				Flash = "EZ Flash (Tool > ASUS EZ Flash)"
			};
		}
		if (text.Contains("micro-star") || text.Contains("msi"))
		{
			return new Menus
			{
				Xmp = "OC > Extreme Memory Profile (XMP/EXPO) > Profile 1",
				Rebar = "Settings > Advanced > PCI Subsystem Settings > Above 4G memory, puis Re-Size BAR Support",
				Sb = "Settings > Security > Secure Boot > Enabled",
				Flash = "M-Flash"
			};
		}
		if (text.Contains("gigabyte"))
		{
			return new Menus
			{
				Xmp = "Tweaker > Extreme Memory Profile (X.M.P.) > Profile 1",
				Rebar = "Settings > IO Ports > Above 4G Decoding, puis Re-Size BAR Support",
				Sb = "Boot > Secure Boot > Enabled",
				Flash = "Q-Flash"
			};
		}
		if (text.Contains("asrock"))
		{
			return new Menus
			{
				Xmp = "OC Tweaker > DRAM Configuration > Load XMP/EXPO Setting",
				Rebar = "Advanced > Chipset Configuration > Above 4G Decoding, puis Re-Size BAR Support",
				Sb = "Security > Secure Boot > Enabled",
				Flash = "Instant Flash"
			};
		}
		return new Menus
		{
			Xmp = "menu Overclocking ou Tweaker > profil mémoire XMP ou EXPO",
			Rebar = "Advanced ou PCI > Above 4G Decoding, puis Re-Size BAR Support",
			Sb = "Boot ou Security > Secure Boot > Enabled",
			Flash = "l'outil de mise à jour intégré au BIOS"
		};
	}

	public List<Item> DiagItems()
	{
		return Items.Where((Item i) => i.Reco && !i.Done && !i.Locked).ToList();
	}

	public bool HasPlan()
	{
		if (Analysis != null)
		{
			return PlanRx.IsMatch(J.Str(Analysis, "plan"));
		}
		return false;
	}

	private static bool Is(double? v, double x)
	{
		if (v.HasValue)
		{
			return v.Value == x;
		}
		return false;
	}

	public StreamInfo Stream()
	{
		object o = ((Analysis == null) ? null : J.Get(Analysis, "stream"));
		return new StreamInfo
		{
			Obs = J.List(o, "obs"),
			Tt = J.List(o, "tt"),
			Cfg = J.List(o, "obsCfg")
		};
	}

	public static string EncState(List<object> cfg)
	{
		if (cfg.Count == 0)
		{
			return "none";
		}
		List<object> list = cfg.Where((object c) => J.Str(c, "m") != "Advanced").ToList();
		if (list.Count == 0)
		{
			return "adv";
		}
		if (!list.All((object c) => J.Str(c, "e").Length > 0 && !Regex.IsMatch(J.Str(c, "e"), "^x264", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)))
		{
			return "x264";
		}
		return "hw";
	}

	private static bool IsPrio(object x)
	{
		double? v = J.Num(x, "prio");
		if (!Is(v, 6.0))
		{
			return Is(v, 3.0);
		}
		return true;
	}

	private static bool All(List<object> l, Func<object, bool> f)
	{
		if (l.Count > 0)
		{
			return l.All(f);
		}
		return false;
	}

	public bool DetectDone(string id)
	{
		object analysis = Analysis;
		if (analysis == null)
		{
			return false;
		}
		object o = J.Get(analysis, "reg");
		object o2 = J.Get(analysis, "svc");
		StreamInfo streamInfo = Stream();
		switch (id)
		{
		case "ultimate":
			return HasPlan();
		case "visual":
			return Is(J.Num(o, "transp"), 0.0);
		case "bgapps":
			return Is(J.Num(o, "bgapps"), 2.0);
		case "sysmain":
			return J.Str(o2, "SysMain") == "Disabled";
		case "search":
			return J.Str(o2, "WSearch") == "Disabled";
		case "pagefile":
			if (J.Get(o, "pfAuto") is bool)
			{
				return (bool)J.Get(o, "pfAuto");
			}
			return false;
		case "gamemode":
			if (J.Get(o, "gameMode") != null)
			{
				return Is(J.Num(o, "gameMode"), 1.0);
			}
			return true;
		case "hags":
			return Is(J.Num(o, "hags"), 2.0);
		case "gamedvr":
			if (Is(J.Num(o, "dvr"), 0.0))
			{
				return Is(J.Num(o, "capture"), 0.0);
			}
			return false;
		case "mmcss":
		{
			double? num = J.Num(o, "resp");
			if (num.HasValue)
			{
				return num.Value <= 10.0;
			}
			return false;
		}
		case "mouse":
		{
			object obj = J.Get(o, "mouse");
			if (obj != null)
			{
				return Convert.ToString(obj, CultureInfo.InvariantCulture) == "0";
			}
			return false;
		}
		case "ducking":
			return Is(J.Num(o, "duck"), 3.0);
		case "swapeffect":
			return J.Str(o, "swap").Contains("SwapEffectUpgradeEnable=1");
		case "netthrottle":
			if (!Is(J.Num(o, "netThr"), -1.0))
			{
				return Is(J.Num(o, "netThr"), 4294967295.0);
			}
			return true;
		case "dop2p":
			return Is(J.Num(o, "dop2p"), 0.0);
		case "telemetry":
			if (Is(J.Num(o, "telem"), 0.0))
			{
				return J.Str(o2, "DiagTrack") == "Disabled";
			}
			return false;
		case "ads":
			return Is(J.Num(o, "ads"), 0.0);
		case "copilot":
			if (Is(J.Num(o, "copilot"), 1.0))
			{
				return Is(J.Num(o, "widgets"), 0.0);
			}
			return false;
		case "ds-admin":
		case "obs-admin":
			return All(streamInfo.Obs, (object x) => J.Bool(x, "adm"));
		case "obs-prio":
			return All(streamInfo.Obs, IsPrio);
		case "obs-gpu":
			return All(streamInfo.Obs, (object x) => J.Bool(x, "gpu"));
		case "ds-encoder":
		case "obs-encoder":
			return EncState(streamInfo.Cfg) == "hw";
		case "ds-net":
		case "obs-net":
			return All(streamInfo.Cfg, (object c) => J.Str(c, "db").ToLowerInvariant() == "true");
		case "tt-prio":
			return All(streamInfo.Tt, IsPrio);
		case "tt-gpu":
			return All(streamInfo.Tt, (object x) => J.Bool(x, "gpu"));
		case "tt-admin":
			return All(streamInfo.Tt, (object x) => J.Bool(x, "adm"));
		case "ds-prio":
			if (All(streamInfo.Obs, IsPrio))
			{
				return All(streamInfo.Tt, IsPrio);
			}
			return false;
		case "ds-gpu":
			if (All(streamInfo.Obs, (object x) => J.Bool(x, "gpu")))
			{
				return All(streamInfo.Tt, (object x) => J.Bool(x, "gpu"));
			}
			return false;
		default:
			return false;
		}
	}

	private Item KeepFlags(Item it)
	{
		if (Keep.Contains(it.Key))
		{
			it.Reco = false;
			it.ExtraTag = "Gardé";
			it.Kept = true;
		}
		return it;
	}

	public void SetKeep(Item it)
	{
		if (it.Remember && it.Key != null)
		{
			if (it.Checked)
			{
				Keep.Remove(it.Key);
			}
			else
			{
				Keep.Add(it.Key);
			}
		}
	}

	public void BuildItems()
	{
		object analysis = Analysis;
		StreamInfo streamInfo = Stream();
		object obj = ((analysis == null) ? null : J.Get(analysis, "def"));
		List<object> list = J.List(analysis, "av2");
		bool flag = analysis != null && J.Bool(analysis, "portable");
		List<Item> list2 = new List<Item>();
		foreach (Item baseItem in Cat.BaseItems)
		{
			if ((baseItem.Cond == "rtoff" && (analysis == null || obj == null || !(J.Get(obj, "rt") is bool) || (bool)J.Get(obj, "rt") || list.Count != 0)) || (baseItem.Cond == "win11" && analysis != null && int.TryParse(J.Str(analysis, "build"), out var result) && result > 0 && result < 22000) || (baseItem.Cond == "trimoff" && (analysis == null || !Regex.IsMatch(J.Str(analysis, "trim"), "DisableDeleteNotify\\s*=\\s*1"))) || (baseItem.Cond == "winold" && (analysis == null || !J.Bool(analysis, "winOld"))) || (baseItem.Cond == "winget" && analysis != null && J.Get(analysis, "winget") is bool && !(bool)J.Get(analysis, "winget")) || (baseItem.Cond == "uefi" && analysis != null && (J.Get(analysis, "fw") == null || !J.Bool(J.Get(analysis, "fw"), "uefi"))))
			{
				continue;
			}
			Item item = baseItem.Clone();
			item.Done = DetectDone(item.Id);
			if ((analysis != null && item.Id == "ultimate") & flag)
			{
				item.Risk = "warn";
				item.Reco = false;
				item.Desc += " Ton PC est un portable : sur batterie, l'autonomie baisse nettement.";
			}
			if ((analysis != null && item.Id == "usb") & flag)
			{
				item.Desc += " Sur un portable, ça consomme un peu plus de batterie.";
			}
			double? num = ((analysis == null) ? ((double?)null) : J.Num(analysis, "tempMo"));
			if (analysis != null && item.Id == "temp" && num.HasValue && num.Value > 0.0)
			{
				item.Desc = "Vide les dossiers Temp de Windows et de ton compte. Environ " + FmtSize(num.Value) + " dans ton dossier Temp.";
			}
			if (analysis != null && item.Id == "sysmain" && J.List(analysis, "disques").Any((object d) => Regex.IsMatch(J.Str(d, "t"), "hdd", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)))
			{
				item.Desc += " Tu as un disque dur classique : garde plutôt SysMain.";
				item.Max = false;
			}
			if (analysis != null && item.Id == "clean-browsers" && J.Num(analysis, "cacheNav").GetValueOrDefault() > 0.0)
			{
				item.Desc = item.Desc + " Environ " + FmtSize(J.Num(analysis, "cacheNav").Value) + " sur ton PC.";
			}
			if (analysis != null && item.Id == "clean-apps" && J.Num(analysis, "cacheApps").GetValueOrDefault() > 0.0)
			{
				item.Desc = item.Desc + " Environ " + FmtSize(J.Num(analysis, "cacheApps").Value) + " sur ton PC.";
			}
			if (analysis != null && item.Id == "clean-wincache" && J.Num(analysis, "dumpsMo").GetValueOrDefault() > 0.0)
			{
				item.Desc = item.Desc + " Rien que les vidages et rapports d'erreur : " + FmtSize(J.Num(analysis, "dumpsMo").Value) + ".";
			}
			if (item.Id == "pagefile")
			{
				item.Reco = analysis != null && Is(J.Num(J.Get(analysis, "reg"), "pfN"), 0.0);
				item.Max = item.Reco;
				if (item.Reco)
				{
					item.Desc += " Sur ton PC, il est désactivé.";
				}
			}
			if (StreamSecs.Contains(item.Sec))
			{
				bool flag2;
				if (item.Sec == "obs")
				{
					flag2 = streamInfo.ObsFound;
				}
				else
				{
					flag2 = ((item.Sec == "tiktok") ? streamInfo.TtFound : (streamInfo.ObsFound && streamInfo.TtFound));
				}
				bool flag3 = ((item.Sec == "obs") ? streamInfo.TtFound : (item.Sec == "tiktok" && streamInfo.ObsFound));
				bool max = item.Max;
				bool reco = item.Reco;
				if (analysis == null)
				{
					item.Reco = false;
					item.Max = false;
				}
				else if (!flag2)
				{
					item.Reco = false;
					item.Max = false;
					item.ExtraTag = ((item.Sec == "dual") ? "Il faut OBS et TikTok Studio" : "Pas trouvé sur ce PC");
				}
				else if (flag3)
				{
					item.Reco = false;
					item.Max = item.Id == "tt-cache";
				}
				else
				{
					item.Max = max | reco;
				}
				if (((analysis != null) & flag) && item.Id.EndsWith("-gpu"))
				{
					item.Risk = "warn";
					item.Reco = false;
					item.Desc += " Sur un portable, garde-le seulement si tu utilises la Capture de jeu : la Capture d'écran a parfois besoin de la carte intégrée.";
				}
				if (analysis != null && item.Id.EndsWith("-encoder"))
				{
					string text = EncState(streamInfo.Cfg);
					if (text == "adv")
					{
						item.Reco = false;
						item.Desc += " Tes profils OBS sont en mode Avancé : choisis l'encodeur de ta carte graphique toi-même dans Paramètres > Sortie.";
					}
					else if (text == "x264")
					{
						item.Desc += " Ton OBS encode actuellement avec x264 (le processeur).";
					}
				}
			}
			list2.Add(item);
		}
		if (analysis != null)
		{
			List<object> list3 = J.List(analysis, "progs");
			List<object> list4 = list3.Where((object p) => J.Str(p, "n").Length > 0 && !Cat.HideRx.IsMatch(J.Str(p, "n"))).ToList();
			HiddenCount = list3.Count - list4.Count;
			List<string> list5 = new List<string>();
			for (int num2 = 0; num2 < list4.Count; num2++)
			{
				object o = list4[num2];
				string n = J.Str(o, "n");
				string text2 = J.Str(o, "l");
				string text3 = J.Str(o, "p");
				Tuple<Regex, string, string> tuple = Cat.ProgDb.FirstOrDefault((Tuple<Regex, string, string> e) => e.Item1.IsMatch(n));
				string text4 = tuple?.Item2;
				if (text4 == "risk")
				{
					if (text2.Length > 0)
					{
						list5.Add(text2.ToLowerInvariant());
					}
					string text5 = ((text2.Length > 0) ? ("\n" + (Cat.RiskRx.IsMatch(LeafOf(text2)) ? ("SupprimerChemin " + Psq(text2)) : ("Info " + Psq("Dossier restant à vérifier à la main : " + text2)))) : "");
					list2.Add(KeepFlags(new Item
					{
						Id = "risk-" + num2,
						Sec = "secu",
						Group = "prog",
						Label = n,
						Risk = "adv",
						RiskLabel = "Risqué",
						Desc = tuple.Item3,
						Meta = "Emplacement : " + ((text2.Length > 0) ? text2 : "inconnu (son désinstalleur s'en occupe)") + ((text3.Length > 0) ? (" · " + text3) : ""),
						MetaPath = true,
						Reco = true,
						Remember = true,
						Key = "prog:" + n.ToLowerInvariant(),
						Code = "Etape " + Psq("Désinstaller (risqué) : " + n) + "\nDesinstaller " + Psq(n) + text5
					}));
				}
				else
				{
					double valueOrDefault = J.Num(o, "s").GetValueOrDefault();
					List<string> list6 = new List<string>();
					if (text3.Length > 0)
					{
						list6.Add(text3);
					}
					if (valueOrDefault > 0.0)
					{
						list6.Add(FmtSize(valueOrDefault));
					}
					if (tuple != null && text2.Length > 0)
					{
						list6.Add(text2);
					}
					list2.Add(new Item
					{
						Id = "prog-" + num2,
						Sec = "apps",
						Group = ((text4 == null) ? "other" : ((text4 == "opt") ? "opt" : "bad")),
						Label = n,
						Risk = ((text4 == "bad") ? "safe" : "warn"),
						Desc = ((tuple == null) ? "" : tuple.Item3),
						Meta = string.Join(" · ", list6),
						MetaPath = (tuple != null && text2.Length > 0),
						Reco = (text4 == "bad"),
						Compact = (text4 == null),
						Code = "Etape " + Psq("Désinstaller " + n) + "\nDesinstaller " + Psq(n)
					});
				}
			}
			AddDynamic(list2, analysis, flag);
			List<object> list7 = J.List(analysis, "menaces");
			for (int num3 = 0; num3 < list7.Count; num3++)
			{
				object o2 = list7[num3];
				List<string> list8 = (from x in J.List(o2, "r")
					select Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
				string text6 = J.Str(o2, "n");
				list2.Add(KeepFlags(new Item
				{
					Id = "men-" + num3,
					Sec = "secu",
					Group = "threat",
					Label = text6,
					Risk = "adv",
					RiskLabel = "Menace",
					Meta = ((list8.Count > 0) ? string.Join(" · ", list8) : "Emplacement non indiqué par Defender"),
					MetaPath = true,
					Desc = (Is(J.Num(o2, "st"), 5.0) ? "Tu as autorisé cette menace dans Defender. Elle sera retirée des autorisations, analysée puis supprimée." : "Détectée par Defender mais pas encore supprimée."),
					Reco = true,
					Remember = true,
					Key = "men:" + text6.ToLowerInvariant(),
					Code = "Etape " + Psq("Supprimer la menace : " + text6) + "\nSupprimerMenace " + Psq(J.Str(o2, "id")) + " @(" + string.Join(", ", list8.Select(Psq)) + ")"
				}));
			}
			List<object> list9 = J.List(analysis, "risques");
			for (int num4 = 0; num4 < list9.Count; num4++)
			{
				object o3 = list9[num4];
				string text7 = J.Str(o3, "c");
				if (text7.Length != 0)
				{
					string lc = text7.ToLowerInvariant();
					if (!list5.Any((string l) => lc == l || lc.StartsWith(l + "\\", StringComparison.Ordinal)))
					{
						double valueOrDefault2 = J.Num(o3, "s").GetValueOrDefault();
						list2.Add(new Item
						{
							Id = "fs-" + num4,
							Sec = "secu",
							Group = "file",
							Label = LeafOf(text7),
							Risk = "adv",
							RiskLabel = "Suspect",
							Meta = text7 + ((valueOrDefault2 > 0.0) ? (" · " + FmtSize(valueOrDefault2)) : "") + (J.Bool(o3, "d") ? " · dossier" : ""),
							MetaPath = true,
							Desc = "Repéré par son nom (crack, activateur, triche…). Vérifie que c'est bien ce que tu crois : la suppression est définitive.",
							Reco = false,
							Code = "Etape " + Psq("Supprimer : " + text7) + "\nSupprimerChemin " + Psq(text7)
						});
					}
				}
			}
			if (J.Get(analysis, "excl") != null)
			{
				List<object> list10 = J.List(analysis, "excl");
				for (int num5 = 0; num5 < list10.Count; num5++)
				{
					string text8 = J.Str(list10[num5], "v");
					string text9 = J.Str(list10[num5], "k");
					if (text8.Length != 0)
					{
						bool flag4 = Cat.RiskRx.IsMatch(text8);
						string text10;
						if (text9 == "x")
						{
							text10 = "ExclusionProcess";
						}
						else
						{
							text10 = ((text9 == "e") ? "ExclusionExtension" : "ExclusionPath");
						}
						Item item2 = new Item();
						item2.Id = "ex-" + num5;
						item2.Sec = "secu";
						item2.Group = "excl";
						item2.Label = text8;
						item2.Risk = (flag4 ? "adv" : "warn");
						item2.RiskLabel = (flag4 ? "Suspect" : null);
						ref string meta = ref item2.Meta;
						string text11;
						if (text9 == "x")
						{
							text11 = "Processus exclu";
						}
						else
						{
							text11 = ((text9 == "e") ? "Extension exclue" : "Dossier ou fichier exclu");
						}
						meta = text11;
						item2.Desc = (flag4 ? "Exclusion au nom d'un crack ou d'un outil de triche : c'est comme ça qu'un programme se cache de l'antivirus." : "Defender ne surveille pas ça. Les cracks en ajoutent pour se cacher : si ce n'est pas toi qui l'as ajoutée, retire-la.");
						item2.Reco = flag4;
						item2.Remember = flag4;
						item2.Key = "ex:" + text8.ToLowerInvariant();
						item2.Code = "Etape " + Psq("Retirer l'exclusion : " + text8) + "\nRemove-MpPreference -" + text10 + " " + Psq(text8) + " -ErrorAction SilentlyContinue\nOk 'Exclusion retirée.'";
						Item item3 = item2;
						list2.Add(flag4 ? KeepFlags(item3) : item3);
					}
				}
			}
			List<object> list11 = J.List(analysis, "demarrage");
			for (int num6 = 0; num6 < list11.Count; num6++)
			{
				object o4 = list11[num6];
				string text12 = J.Str(o4, "n");
				string text13 = J.Str(o4, "h");
				if (text12.Length != 0)
				{
					bool flag5 = Cat.StartupKeep.IsMatch(text12);
					bool flag6 = !flag5 && Cat.StartupOff.IsMatch(text12);
					object obj2 = J.Get(o4, "on");
					list2.Add(new Item
					{
						Id = "dem-" + num6,
						Sec = "startup",
						Label = text12,
						Risk = (flag5 ? "warn" : "safe"),
						Desc = (flag5 ? "Pilote, sécurité ou périphérique : à garder sauf si tu sais ce que c'est." : (flag6 ? "Pas besoin qu'il se lance tout seul : tu l'ouvriras quand tu en as besoin." : "")),
						Meta = ((text13.IndexOf("Dossier", StringComparison.Ordinal) >= 0) ? "Dossier Démarrage" : "Registre"),
						Done = (obj2 is bool && !(bool)obj2),
						DoneLabel = "Déjà désactivé",
						Reco = flag6,
						Compact = true,
						Code = "Etape " + Psq("Démarrage : " + text12) + "\nDesactiverDemarrage " + Psq(text13) + " " + Psq(text12)
					});
				}
			}
			HashSet<string> appx = new HashSet<string>(from x in J.List(analysis, "appx")
				select Convert.ToString(x, CultureInfo.InvariantCulture).ToLowerInvariant());
			foreach (Item item4 in Cat.Store)
			{
				if (item4.Pk != null && item4.Pk.Any((string p) => appx.Contains(p.ToLowerInvariant())))
				{
					list2.Add(item4.Clone());
				}
			}
		}
		else
		{
			HiddenCount = 0;
			foreach (Item item5 in Cat.Store)
			{
				list2.Add(item5.Clone());
			}
		}
		Items = list2;
	}

	private void AddDynamic(List<Item> items, object a, bool portable)
	{
		object obj = PickGpu(J.List(a, "gpuDrv"));
		if (obj != null && J.Str(obj, "d").Length > 0)
		{
			int num = DaysSince(J.Str(obj, "d"));
			if (num >= 0)
			{
				string text = J.Str(obj, "n");
				string key;
				if (Regex.IsMatch(text, "NVIDIA", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
				{
					key = "nvidia";
				}
				else
				{
					key = (Regex.IsMatch(text, "Radeon", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "amd" : "intel");
				}
				int num2 = MonthsOf(num);
				items.Add(new Item
				{
					Id = "drv-gpu",
					Sec = "maj",
					Label = "Mettre à jour le pilote de la carte graphique",
					Risk = "safe",
					Meta = text + " · version " + J.Str(obj, "v") + " du " + FmtDate(J.Str(obj, "d")),
					Desc = ((num > 180) ? ("Ton pilote a " + num2 + " mois. Les nouveaux pilotes corrigent des saccades et optimisent les jeux récents. Le script ouvre la page officielle de téléchargement.") : ("Ton pilote est récent (" + num2 + " mois). Le script ouvre quand même la page officielle si tu veux vérifier.")),
					Reco = (num > 180),
					Done = (num <= 90),
					DoneLabel = "Récent",
					Code = "Etape " + Psq("Pilote de la carte graphique") + "\nStart-Process " + Psq(DrvUrl[key]) + "\nOk 'Page ouverte : télécharge et installe le dernier pilote.'"
				});
			}
		}
		object obj2 = J.Get(a, "fw");
		if (obj2 == null)
		{
			return;
		}
		Menus menus = BiosMenus(J.Str(obj2, "carteM"));
		string text2 = (J.Str(obj2, "carteM") + " " + J.Str(obj2, "carteP")).Trim();
		Func<string, string, string> func = (string title, string sub) => "Etape " + Psq("BIOS : " + title) + "\nAFaireBios " + Psq(title) + " " + Psq(sub);
		bool flag = J.Bool(obj2, "uefi");
		double valueOrDefault = J.Num(a, "ramMhz").GetValueOrDefault();
		if (!portable && valueOrDefault > 0.0)
		{
			double valueOrDefault2 = J.Num(a, "ramRated").GetValueOrDefault();
			double? v = J.Num(a, "ramType");
			string text3 = "";
			if (valueOrDefault2 > valueOrDefault + 100.0)
			{
				text3 = N(valueOrDefault2) + " MT/s";
			}
			else if (Is(v, 26.0) && valueOrDefault <= 2400.0)
			{
				text3 = "3200 MT/s ou plus selon ta RAM";
			}
			else if (Is(v, 34.0) && valueOrDefault <= 4800.0)
			{
				text3 = "5600 à 6400 MT/s selon ta RAM";
			}
			if (text3.Length > 0)
			{
				items.Add(new Item
				{
					Id = "bios-xmp",
					Sec = "bios",
					Label = "Activer le profil XMP / EXPO de la RAM",
					Risk = "safe",
					Reco = true,
					Meta = "RAM à " + N(valueOrDefault) + " MT/s, prévue pour " + text3,
					Desc = "Ta RAM tourne à sa vitesse de base. Le profil XMP (Intel) ou EXPO (AMD) la passe à la vitesse pour laquelle tu l'as payée : souvent 5 à 15 % de FPS en plus. Menu : " + menus.Xmp + ".",
					Code = func("Activer le profil XMP / EXPO de la RAM", "Menu : " + menus.Xmp + ". Si le PC ne démarre plus, il revient tout seul aux anciens réglages après quelques essais.")
				});
			}
		}
		object obj3 = PickGpu(J.List(a, "gpuDrv"));
		string text4 = ((obj3 != null && J.Str(obj3, "n").Length > 0) ? J.Str(obj3, "n") : string.Join(" ", from x in J.List(a, "gpu")
			select Convert.ToString(x, CultureInfo.InvariantCulture)));
		if (!portable && Regex.IsMatch(text4, "RTX\\s*(30|40|50)\\d\\d|RX\\s*(6|7|9)\\d{3}|Intel.*Arc", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
		{
			double? num3 = J.Num(obj2, "bar");
			bool hasValue = num3.HasValue;
			bool flag2 = hasValue && num3.Value >= 1024.0;
			items.Add(new Item
			{
				Id = "bios-rebar",
				Sec = "bios",
				Label = "Activer Resizable BAR (et Above 4G Decoding)",
				Risk = "safe",
				Meta = text4 + ((!hasValue) ? " · état inconnu" : (flag2 ? " · Resizable BAR actif" : " · Resizable BAR coupé")),
				Desc = (flag ? "" : "Impossible tant que Windows démarre en mode Legacy. ") + "La carte graphique accède à toute sa mémoire d'un coup : jusqu'à 10 % de FPS en plus dans certains jeux. Menu : " + menus.Rebar + "." + (hasValue ? "" : " Vérifie l'état dans le Panneau NVIDIA (Informations système) ou dans AMD Software (Smart Access Memory)."),
				Reco = ((hasValue && !flag2) & flag),
				Done = flag2,
				DoneLabel = "Déjà actif",
				Code = func("Activer Resizable BAR", "Menu : " + menus.Rebar + ". Il faut que Windows démarre en mode UEFI (CSM désactivé).")
			});
		}
		int num4 = DaysSince(J.Str(obj2, "biosD"));
		if (num4 >= 0)
		{
			int num5 = MonthsOf(num4);
			string text5 = J.Str(obj2, "carteM");
			string text6 = J.Str(obj2, "biosV");
			items.Add(new Item
			{
				Id = "bios-update",
				Sec = "bios",
				Label = "Mettre à jour le BIOS",
				Risk = "warn",
				Meta = ((text2.Length > 0) ? (text2 + " · ") : "") + "BIOS " + text6 + " du " + FmtDate(J.Str(obj2, "biosD")),
				Desc = "Ton BIOS a " + num5 + " mois. Les mises à jour corrigent la stabilité de la RAM, la compatibilité des processeurs et la sécurité. " + (portable ? "Télécharge-la sur le site du fabricant de ton portable." : ("Télécharge-la sur le site de " + ((text5.Length > 0) ? text5 : "la marque de ta carte mère") + " (page de ta carte mère, Support > BIOS), puis lance " + menus.Flash + " avec une clé USB.")) + " Ne coupe jamais le courant pendant la mise à jour.",
				Reco = (num4 > 548),
				Done = (num4 <= 548),
				DoneLabel = "Récent",
				Code = func("Mettre à jour le BIOS", ((text2.Length > 0) ? ("Carte : " + text2 + ". ") : "") + "Version actuelle " + text6 + ". Télécharge la dernière version sur le site du fabricant, copie-la sur une clé USB, puis utilise " + menus.Flash + ". Ne coupe jamais le courant pendant la mise à jour.")
			});
		}
		if (flag && Is(J.Num(obj2, "sb"), 0.0))
		{
			bool flag3 = J.List(a, "progs").Any((object p) => SbGamesRx.IsMatch(J.Str(p, "n")));
			items.Add(new Item
			{
				Id = "bios-sb",
				Sec = "bios",
				Label = "Activer Secure Boot",
				Risk = "safe",
				Reco = flag3,
				Desc = "Secure Boot est coupé. Valorant, Battlefield 6 et Call of Duty l'exigent sur Windows 11" + (flag3 ? ", et tu as l'un d'eux." : ".") + " Menu : " + menus.Sb + ".",
				Code = func("Activer Secure Boot", "Menu : " + menus.Sb + ".")
			});
		}
		if (J.Get(obj2, "uefi") is bool && !flag)
		{
			items.Add(new Item
			{
				Id = "bios-uefi",
				Sec = "bios",
				Label = "Passer en mode UEFI",
				Risk = "adv",
				Desc = "Ton Windows démarre en mode BIOS ancien (Legacy/CSM) : Secure Boot et Resizable BAR sont impossibles. Le passage en UEFI demande de convertir le disque (outil mbr2gpt de Windows) : fais-le seulement avec une sauvegarde.",
				Code = func("Passer en mode UEFI", "Convertir d'abord le disque avec mbr2gpt (sauvegarde obligatoire), puis désactiver CSM et choisir UEFI dans Boot.")
			});
		}
	}

	public void ApplyPreset(string kind)
	{
		foreach (Item item in Items)
		{
			if (item.Locked)
			{
				item.Checked = true;
				continue;
			}
			if (item.Done)
			{
				item.Checked = false;
				continue;
			}
			switch (kind)
			{
			case "reco":
				item.Checked = item.Reco;
				break;
			case "best":
				item.Checked = item.Reco || (item.Max && !item.Kept && item.Risk != "adv" && item.Sec != "maj");
				break;
			case "max":
				item.Checked = item.Reco || (item.Max && !item.Kept);
				break;
			default:
				item.Checked = false;
				break;
			}
		}
	}

	public IEnumerable<Item> Chosen(bool withRestore = true)
	{
		return Items.Where((Item i) => i.Checked && (withRestore || i.Id != "restore"));
	}

	private string Stamp()
	{
		return DateTime.Now.ToString("d MMMM yyyy HH:mm", new CultureInfo("fr-BE"));
	}

	public string BuildScript(bool withRestore = true)
	{
		List<Item> list = Chosen(withRestore).ToList();
		List<string> list2 = new List<string>
		{
			"# Brawk Opti (application), script généré le " + Stamp(),
			"# " + list.Count + " actions choisies",
			Cat.Header
		};
		list2.AddRange(list.Select((Item i) => i.Code));
		list2.Add(Cat.Footer);
		return string.Join("\n\n", list2);
	}

	public string BuildScriptFor(params string[] ids)
	{
		List<string> list = new List<string>
		{
			"# Brawk Opti (application), script généré le " + Stamp(),
			Cat.Header
		};
		foreach (string id in ids)
		{
			Item item = Cat.BaseItems.FirstOrDefault((Item b) => b.Id == id);
			if (item != null)
			{
				list.Add(item.Code);
			}
		}
		list.Add(Cat.Footer);
		return string.Join("\n\n", list);
	}

	public static object DecodeScanOutput(string output)
	{
		int num = output.IndexOf("@@JSON@@", StringComparison.Ordinal);
		if (num < 0)
		{
			throw new FormatException("L'analyse n'a rien renvoyé.");
		}
		object obj = MiniJson.Parse(output.Substring(num + 8).Trim());
		if (!Is(J.Num(obj, "v"), 1.0) && !Is(J.Num(obj, "v"), 2.0))
		{
			throw new FormatException("Version d'analyse inconnue.");
		}
		return obj;
	}

	public List<Tuple<string, string, string>> PcTiles()
	{
		object analysis = Analysis;
		List<Tuple<string, string, string>> list = new List<Tuple<string, string, string>>();
		if (analysis == null)
		{
			return list;
		}
		List<string> list2 = (from g in J.List(analysis, "gpu")
			select Convert.ToString(g, CultureInfo.InvariantCulture) into g
			where !Regex.IsMatch(g, "basic display|virtual|parsec|meta |remote", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
			select g).ToList();
		List<string> list3 = J.List(analysis, "disques").Select((object d) =>
		{
			string input = J.Str(d, "b");
			string text = J.Str(d, "t");
			double valueOrDefault = J.Num(d, "g").GetValueOrDefault();
			string text2 = (Regex.IsMatch(input, "nvme", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "SSD NVMe" : (Regex.IsMatch(text, "ssd", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "SSD" : (Regex.IsMatch(text, "hdd", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "Disque dur" : text)));
			string text3 = ((valueOrDefault >= 1000.0) ? ((valueOrDefault / 1000.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " To") : (N(valueOrDefault) + " Go"));
			return ((J.Str(d, "n").Length > 0) ? J.Str(d, "n") : "Disque") + " · " + text2 + " · " + text3;
		}).ToList();
		double? num = J.Num(analysis, "coeurs");
		double? num2 = J.Num(analysis, "threads");
		double? num3 = J.Num(analysis, "ram");
		double? num4 = J.Num(analysis, "ramMhz");
		double? num5 = J.Num(analysis, "ramN");
		double? num6 = J.Num(analysis, "cLibre");
		double? num7 = J.Num(analysis, "cTotal");
		string item = (num4.HasValue ? (N(num4.Value) + " MT/s") : "") + ((num5.HasValue && num5 > 0.0) ? ((num4.HasValue ? ", " : "") + N(num5.Value) + " " + Plural(num5.Value, "barrette", "barrettes")) : "");
		list.Add(Tuple.Create("Processeur", J.Str(analysis, "cpu"), (num.HasValue ? (N(num.Value) + " cœurs, ") : "") + (num2.HasValue ? (N(num2.Value) + " threads") : "")));
		list.Add(Tuple.Create("Carte graphique", (list2.Count > 0) ? string.Join(" + ", list2) : "Inconnue", ""));
		list.Add(Tuple.Create("Mémoire", (num3.HasValue ? N(num3.Value) : "?") + " Go", item));
		list.Add(Tuple.Create("Windows", Regex.Replace(J.Str(analysis, "os"), "^Microsoft ", ""), (J.Str(analysis, "build").Length > 0) ? ("Build " + J.Str(analysis, "build")) : ""));
		list.Add(Tuple.Create("Stockage", (list3.Count > 0) ? string.Join(" / ", list3) : "Inconnu", (num7.HasValue && num7 > 0.0) ? ("C: " + N(num6.GetValueOrDefault()) + " Go libres sur " + N(num7.Value)) : ""));
		list.Add(Tuple.Create("Type", J.Bool(analysis, "portable") ? "PC portable" : "PC fixe", HasPlan() ? "Plan Performances ultimes actif" : ""));
		return list;
	}

	private static Alert Al(string kind, string num, string text, string target)
	{
		return new Alert
		{
			Kind = kind,
			Num = num,
			Text = text,
			Target = target
		};
	}

	public List<Alert> SecuStatus()
	{
		object analysis = Analysis;
		List<Alert> list = new List<Alert>();
		if (analysis == null)
		{
			return list;
		}
		object obj = J.Get(analysis, "def");
		List<string> list2 = (from x in J.List(analysis, "av2")
			select Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
		if (list2.Count > 0)
		{
			list.Add(Al("safe", "AV", "Antivirus actif : " + string.Join(", ", list2), null));
		}
		if (obj == null)
		{
			list.Add(Al("warn", "?", "État de Defender illisible", null));
		}
		else
		{
			if (list2.Count == 0)
			{
				list.Add(J.Bool(obj, "rt") ? Al("safe", "ON", "protection en temps réel", null) : Al("adv", "OFF", "protection en temps réel coupée", null));
			}
			double valueOrDefault = J.Num(obj, "sig").GetValueOrDefault();
			double num = J.Num(obj, "f") ?? 4294967295.0;
			list.Add(Al((valueOrDefault <= 2.0) ? "safe" : "warn", N(valueOrDefault) + " j", "âge des définitions de virus", null));
			list.Add((num >= 4000000000.0) ? Al("warn", "Jamais", "d'analyse complète", null) : Al((num <= 30.0) ? "safe" : "warn", N(num) + " j", "depuis la dernière analyse complète", null));
		}
		int count = J.List(analysis, "menaces").Count;
		if (J.Bool(analysis, "menErr"))
		{
			list.Add(Al("warn", "?", "menaces illisibles (l'analyse rapide les traite quand même)", null));
		}
		else
		{
			list.Add((count > 0) ? Al("adv", count.ToString(), Plural(count, "menace active", "menaces actives"), null) : Al("safe", "0", "menace active", null));
		}
		if (J.Get(analysis, "excl") == null)
		{
			list.Add(Al("warn", "?", "exclusions de l'antivirus illisibles", null));
		}
		return list;
	}

	private static string NumS(double? v)
	{
		if (!v.HasValue)
		{
			return null;
		}
		return Math.Round(v.Value).ToString(CultureInfo.InvariantCulture);
	}

	public Dictionary<string, string> TopVars()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			{ "fpsCap", "3 FPS de moins que la fréquence de ton écran (141 pour un écran 144 Hz)" },
			{ "gpu", "carte graphique" },
			{ "plan", "actuel" }
		};
		object analysis = Analysis;
		if (analysis == null)
		{
			return dictionary;
		}
		object obj = PickGpu(J.List(analysis, "gpuDrv"));
		List<string> source = (from x in J.List(analysis, "gpu")
			select Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
		string value = ((obj != null && J.Str(obj, "n").Length > 0) ? J.Str(obj, "n") : (source.FirstOrDefault((string x) => Regex.IsMatch(x, "NVIDIA|Radeon|Arc", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) ?? source.FirstOrDefault()));
		if (!string.IsNullOrEmpty(value))
		{
			dictionary["gpu"] = value;
		}
		Match match = Regex.Match(J.Str(analysis, "plan"), "\\(([^)]+)\\)");
		if (match.Success)
		{
			dictionary["plan"] = match.Groups[1].Value;
		}
		string[] array = new string[5] { "ram", "ramMhz", "threads", "cLibre", "cTotal" };
		foreach (string text in array)
		{
			string text2 = NumS(J.Num(analysis, text));
			if (text2 != null)
			{
				dictionary[text] = text2;
			}
		}
		if (obj != null)
		{
			int num2 = DaysSince(J.Str(obj, "d"));
			if (num2 >= 0)
			{
				dictionary["drvMo"] = MonthsOf(num2).ToString(CultureInfo.InvariantCulture);
			}
		}
		double num3 = 0.0;
		foreach (object item in J.List(analysis, "ecrans"))
		{
			double valueOrDefault = J.Num(item, "max").GetValueOrDefault();
			if (valueOrDefault <= 0.0)
			{
				valueOrDefault = J.Num(item, "hz").GetValueOrDefault();
			}
			num3 = Math.Max(num3, valueOrDefault);
		}
		if (num3 >= 60.0)
		{
			dictionary["fpsCap"] = N(num3 - 3.0) + " FPS (3 de moins que les " + N(num3) + " Hz de ton écran)";
		}
		return dictionary;
	}

	public static string Fill(string t, Dictionary<string, string> v)
	{
		return Regex.Replace(t ?? "", "\\{(\\w+)\\}", (Match m) => (!v.TryGetValue(m.Groups[1].Value, out var value) || string.IsNullOrEmpty(value)) ? m.Value : value);
	}

	private bool TopWhen(string w, object a, Item it)
	{
		if (string.IsNullOrEmpty(w))
		{
			return true;
		}
		double valueOrDefault = J.Num(a, "ram").GetValueOrDefault();
		double valueOrDefault2 = J.Num(a, "threads").GetValueOrDefault();
		double valueOrDefault3 = J.Num(a, "cLibre").GetValueOrDefault();
		double valueOrDefault4 = J.Num(a, "cTotal").GetValueOrDefault();
		switch (w)
		{
		case "reco":
			return it.Reco;
		case "desktop":
			return !J.Bool(a, "portable");
		case "x264":
			return EncState(Stream().Cfg) == "x264";
		case "ram8":
			if (!(valueOrDefault > 0.0) || !(valueOrDefault <= 8.0))
			{
				if (valueOrDefault2 > 0.0)
				{
					return valueOrDefault2 <= 4.0;
				}
				return false;
			}
			return true;
		case "ram16":
			if (valueOrDefault > 0.0)
			{
				return valueOrDefault <= 16.0;
			}
			return false;
		case "lowdisk":
			if (valueOrDefault4 > 0.0)
			{
				if (!(valueOrDefault3 / valueOrDefault4 < 0.15))
				{
					return valueOrDefault3 < 40.0;
				}
				return true;
			}
			return false;
		case "hdd":
			return J.List(a, "disques").Any((object d) => Regex.IsMatch(J.Str(d, "t"), "hdd", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
		default:
			return false;
		}
	}

	private static bool TopSel(string sel, Item i)
	{
		switch (sel)
		{
		case "threat":
			if (i.Sec == "secu")
			{
				return i.Group == "threat";
			}
			return false;
		case "riskprog":
			if (i.Sec == "secu")
			{
				return i.Group == "prog";
			}
			return false;
		case "badapp":
			if (i.Sec == "apps" && i.Group == "bad")
			{
				return i.Reco;
			}
			return false;
		case "startup":
			if (i.Sec == "startup")
			{
				return i.Reco;
			}
			return false;
		default:
			return false;
		}
	}

	public TopResult ComputeTop()
	{
		object analysis = Analysis;
		TopResult topResult = new TopResult
		{
			Vars = TopVars()
		};
		HashSet<string> seen = new HashSet<string>();
		foreach (TopRule r in Cat.TopRules)
		{
			if (analysis == null && !r.G)
			{
				continue;
			}
			string item = ((analysis != null) ? Fill(r.Why, topResult.Vars) : null);
			if (r.Sel != null)
			{
				foreach (Item item3 in Items.Where((Item i) => TopSel(r.Sel, i) && !i.Locked && !i.Done && !seen.Contains(i.Id)).Take(r.N).ToList())
				{
					seen.Add(item3.Id);
					topResult.Rows.Add(Tuple.Create(item3, item));
				}
			}
			else
			{
				Item item2 = Items.FirstOrDefault((Item i) => i.Id == r.Id);
				if (item2 != null && !item2.Locked && !item2.Done && !seen.Contains(item2.Id) && (item2.Reco || item2.Max) && (analysis == null || TopWhen(r.When, analysis, item2)))
				{
					seen.Add(item2.Id);
					topResult.Rows.Add(Tuple.Create(item2, item));
				}
			}
		}
		if (analysis != null)
		{
			HashSet<string> hashSet = new HashSet<string>();
			if (Cat.TopManual.TryGetValue("hz", out var value))
			{
				foreach (object item4 in J.List(analysis, "ecrans"))
				{
					double valueOrDefault = J.Num(item4, "hz").GetValueOrDefault();
					double valueOrDefault2 = J.Num(item4, "max").GetValueOrDefault();
					if (valueOrDefault2 >= 100.0 && valueOrDefault > 0.0 && valueOrDefault < valueOrDefault2 - 10.0 && hashSet.Add(N(valueOrDefault) + "/" + N(valueOrDefault2)))
					{
						Dictionary<string, string> vv = new Dictionary<string, string>
						{
							{
								"hz",
								N(valueOrDefault)
							},
							{
								"max",
								N(valueOrDefault2)
							}
						};
						topResult.Manual.Add(value.Select((string t) => Fill(t, vv)).ToArray());
					}
				}
			}
			if (!J.Bool(analysis, "portable") && Is(J.Num(analysis, "ramN"), 1.0) && Cat.TopManual.TryGetValue("ram1", out var value2))
			{
				topResult.Manual.Add(value2);
			}
		}
		return topResult;
	}

	public List<string> GpuVendors()
	{
		object analysis = Analysis;
		if (analysis == null)
		{
			return new List<string> { "nvidia", "amd", "intel" };
		}
		object obj = PickGpu(J.List(analysis, "gpuDrv"));
		string input = ((obj != null && J.Str(obj, "n").Length > 0) ? J.Str(obj, "n") : string.Join(" ", from x in J.List(analysis, "gpu")
			select Convert.ToString(x, CultureInfo.InvariantCulture)));
		return new List<string> { Regex.IsMatch(input, "NVIDIA", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "nvidia" : (Regex.IsMatch(input, "Radeon|AMD", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? "amd" : "intel") };
	}

	public List<string> CfgParts()
	{
		object analysis = Analysis;
		List<string> list = new List<string>();
		if (analysis == null)
		{
			return list;
		}
		Dictionary<string, string> dictionary = TopVars();
		Func<string, string> func = (string x) => Regex.Replace(x, "\\(R\\)|\\(TM\\)", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Trim();
		string text = J.Str(analysis, "cpu");
		if (text.Length > 0)
		{
			list.Add(func(Regex.Replace(text, "\\s+(\\d+-Core )?Processor$", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)));
		}
		if (dictionary["gpu"] != "carte graphique")
		{
			list.Add(func(dictionary["gpu"]));
		}
		double? num = J.Num(analysis, "ram");
		double? v = J.Num(analysis, "ramType");
		if (num.HasValue)
		{
			List<string> list2 = list;
			string text2 = N(num.Value);
			string text3;
			if (Is(v, 24.0))
			{
				text3 = " DDR3";
			}
			else if (Is(v, 26.0))
			{
				text3 = " DDR4";
			}
			else
			{
				text3 = (Is(v, 34.0) ? " DDR5" : "");
			}
			list2.Add(text2 + " Go" + text3);
		}
		object obj = J.List(analysis, "disques").FirstOrDefault();
		if (obj != null)
		{
			List<string> list3 = list;
			string item;
			if (Regex.IsMatch(J.Str(obj, "b"), "nvme", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
			{
				item = "SSD NVMe";
			}
			else
			{
				item = ((J.Str(obj, "t").Length > 0) ? J.Str(obj, "t") : "Disque");
			}
			list3.Add(item);
		}
		double num2 = 0.0;
		foreach (object item2 in J.List(analysis, "ecrans"))
		{
			num2 = Math.Max(num2, J.Num(item2, "hz").GetValueOrDefault());
		}
		if (num2 > 0.0)
		{
			list.Add("Écran " + N(num2) + " Hz");
		}
		list.Add(J.Bool(analysis, "portable") ? "PC portable" : "PC fixe");
		return list;
	}

	public List<Alert> Alerts()
	{
		object analysis = Analysis;
		List<Alert> list = new List<Alert>();
		if (analysis == null)
		{
			return list;
		}
		List<string> list2 = (from i in Items
			where i.Sec == "secu" && i.Group == "threat"
			select i.Label).ToList();
		List<string> list3 = (from i in Items
			where i.Sec == "secu" && i.Group == "prog"
			select i.Label).ToList();
		int num = Enumerable.Count(Items, (Item i) => i.Sec == "secu" && i.Group == "file");
		int num2 = Enumerable.Count(Items, (Item i) => i.Sec == "apps" && i.Group == "bad");
		int num3 = Enumerable.Count(Items, (Item i) => i.Sec == "startup" && i.Reco && !i.Done);
		int num4 = Enumerable.Count(Items, (Item i) => TuneSecs.Contains(i.Sec) && i.Reco && !i.Done);
		object obj = J.Get(analysis, "def");
		bool flag = J.Bool(analysis, "portable");
		int count = DiagItems().Count;
		list.Add(Al("safe", count.ToString(), Plural(count, "recommandation dans le diagnostic", "recommandations dans le diagnostic"), "diag"));
		if (list2.Count > 0)
		{
			list.Add(Al("adv", list2.Count.ToString(), Plural(list2.Count, "menace détectée par Defender : ", "menaces détectées par Defender : ") + NamesOf(list2, 3), "secu"));
		}
		if (list3.Count > 0)
		{
			list.Add(Al("adv", list3.Count.ToString(), Plural(list3.Count, "programme risqué : ", "programmes risqués : ") + NamesOf(list3, 3), "secu"));
		}
		if (num > 0)
		{
			list.Add(Al("warn", num.ToString(), Plural(num, "fichier ou dossier suspect à vérifier", "fichiers ou dossiers suspects à vérifier"), "secu"));
		}
		if (obj != null && J.Get(obj, "rt") is bool && !(bool)J.Get(obj, "rt") && J.List(analysis, "av2").Count == 0)
		{
			list.Add(Al("adv", "OFF", "protection antivirus en temps réel coupée", "secu"));
		}
		if (num2 > 0)
		{
			list.Add(Al("warn", num2.ToString(), Plural(num2, "programme inutile à supprimer", "programmes inutiles à supprimer"), "apps"));
		}
		if (num3 > 0)
		{
			list.Add(Al("warn", num3.ToString(), Plural(num3, "lancement au démarrage à couper", "lancements au démarrage à couper"), "startup"));
		}
		list.Add((num4 > 0) ? Al("warn", num4.ToString(), Plural(num4, "réglage recommandé pas encore fait", "réglages recommandés pas encore faits"), "power") : Al("safe", "OK", "les réglages recommandés sont déjà en place", "power"));
		if (Is(J.Num(J.Get(analysis, "reg"), "pfN"), 0.0))
		{
			list.Add(Al("adv", "0", "fichier d'échange : il est désactivé, risque de plantage", "power"));
		}
		StreamInfo streamInfo = Stream();
		if (EncState(streamInfo.Cfg) == "x264")
		{
			list.Add(Al("warn", "x264", "OBS encode avec le processeur : passe sur la carte graphique", streamInfo.TtFound ? "dual" : "obs"));
		}
		if (Items.Any((Item i) => i.Id == "bios-xmp"))
		{
			list.Add(Al("warn", N(J.Num(analysis, "ramMhz").GetValueOrDefault()) + " MT/s", "RAM à sa vitesse de base : active le profil XMP ou EXPO dans le BIOS (gros gain de FPS)", "bios"));
		}
		if (Items.Any((Item i) => i.Id == "drv-gpu" && i.Reco))
		{
			list.Add(Al("warn", "Pilote", "de carte graphique ancien : mets-le à jour", "maj"));
		}
		if (Items.Any((Item i) => i.Id == "bios-update" && i.Reco))
		{
			list.Add(Al("warn", "BIOS", "ancien : une mise à jour est conseillée", "bios"));
		}
		if (!flag && Is(J.Num(analysis, "ramN"), 1.0))
		{
			list.Add(Al("warn", "1", "seule barrette de RAM : avec deux (double canal), les FPS montent nettement", null));
		}
		HashSet<string> hashSet = new HashSet<string>();
		foreach (object item in J.List(analysis, "ecrans"))
		{
			double valueOrDefault = J.Num(item, "hz").GetValueOrDefault();
			double valueOrDefault2 = J.Num(item, "max").GetValueOrDefault();
			if (valueOrDefault2 >= 100.0 && valueOrDefault > 0.0 && valueOrDefault < valueOrDefault2 - 10.0 && hashSet.Add(N(valueOrDefault) + "/" + N(valueOrDefault2)))
			{
				list.Add(Al("warn", N(valueOrDefault) + " Hz", "écran réglé sous son maximum (" + N(valueOrDefault2) + " Hz possible) : Paramètres > Affichage > Affichage avancé", null));
			}
		}
		double valueOrDefault3 = J.Num(analysis, "tempMo").GetValueOrDefault();
		if (valueOrDefault3 > 200.0)
		{
			list.Add(Al("safe", FmtSize(valueOrDefault3), "de fichiers temporaires", "clean"));
		}
		double? num5 = J.Num(analysis, "cLibre");
		double? num6 = J.Num(analysis, "cTotal");
		if (num6.HasValue && num6 > 0.0 && num5.HasValue && num5 / num6 < 0.1)
		{
			list.Add(Al("adv", N(num5.Value) + " Go", "libres sur C:, c'est trop peu (vise au moins 15 %)", "clean"));
		}
		return list;
	}
}
