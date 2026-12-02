using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class MainForm : ChromeForm
{
	private readonly Engine engine;

	private TitleBar titleBar;

	private readonly SideNav side = new SideNav
	{
		Dock = DockStyle.Left
	};

	private readonly ActionBar actionBar = new ActionBar
	{
		Dock = DockStyle.Bottom
	};

	private readonly XPanel content = new XPanel
	{
		Dock = DockStyle.Fill,
		BackColor = Theme.Bg
	};

	private readonly Dictionary<string, Control> pages = new Dictionary<string, Control>();

	private readonly Dictionary<string, RowsPanel> lists = new Dictionary<string, RowsPanel>();

	private readonly Dictionary<string, PageHeader> headers = new Dictionary<string, PageHeader>();

	private readonly RichTextBox log = new RichTextBox
	{
		Dock = DockStyle.Fill,
		ReadOnly = true,
		BackColor = Theme.Surface,
		ForeColor = Theme.Muted,
		BorderStyle = BorderStyle.None,
		Font = new Font("Consolas", 9.5f),
		DetectUrls = false
	};

	private readonly Dashboard dash = new Dashboard();

	private readonly StatGrid secuGrid = new StatGrid();

	private readonly SearchBox filter = new SearchBox("Rechercher un programme");

	private readonly List<Control> busyCtrls = new List<Control>();

	private string current = "scan";

	private bool busy;

	private readonly ScanHero hero = new ScanHero();

	private UpdResult upd;

	private bool updScanning;

	private bool updInstalling;

	private bool autoUpd;

	private readonly SegTabs streamTabs = new SegTabs();

	private string streamSec = "obs";

	private bool streamPicked;

	private readonly Timer updTimer = new Timer
	{
		Interval = 8000
	};

	private bool checkingUpd;

	private bool promptingUpd;

	private string declinedUpd;

	private Updater.Info pendingUpd;

	private static readonly string[][] PAGES = new string[17][]
	{
		new string[5] { "game", "Mode Gaming", "game", "Optimisation", "Un clic avant de jouer : ton PC passe en performances maximales, puis revient exactement comme avant" },
		new string[5] { "scan", "Analyse", "search", "Accueil", "Inventaire du PC, mises à jour Windows, pilotes et logiciels" },
		new string[5] { "pc", "Mon PC", "pc", "Accueil", "" },
		new string[5] { "top", "Optimisation importante", "bolt", "Accueil", "Ce qui compte le plus pour ton PC, choisi d'après ta configuration" },
		new string[5] { "sel", "Ma sélection", "check", "Accueil", "Tout ce qui est coché, au même endroit. Décoche ici ce que tu ne veux pas." },
		new string[5] { "secu", "Sécurité et virus", "shield", "Protection", "Antivirus, menaces et programmes risqués" },
		new string[5] { "tune", "Réglages", "sliders", "Performances", "Puissance, jeu, réseau et Windows plus léger" },
		new string[5] { "bios", "BIOS", "chip", "Performances", "Les réglages à faire au démarrage du PC" },
		new string[5] { "maj", "Mises à jour", "refresh", "Performances", "Pilote de la carte graphique et programmes" },
		new string[5] { "stream", "Stream", "live", "Stream", "Choisis ton logiciel : OBS, TikTok LIVE Studio ou les deux en même temps" },
		new string[5] { "apps", "Programmes", "grid", "Nettoyage", "Désinstalle ce qui ne sert à rien" },
		new string[5] { "startup", "Démarrage", "power", "Nettoyage", "Ce qui se lance tout seul avec Windows" },
		new string[5] { "store", "Applis Windows", "bag", "Nettoyage", "Les applis préinstallées inutiles" },
		new string[5] { "clean", "Nettoyage", "sparkle", "Nettoyage", "Libère de la place, comme CCleaner" },
		new string[5] { "ram", "Nettoyeur de RAM", "ram", "Outils", "Garde de la RAM libre pendant que tu joues" },
		new string[5] { "news", "Nouveautés", "info", "Outils", "" },
		new string[5] { "log", "Journal", "terminal", "Outils", "Ce que fait l'appli, en direct" }
	};

	private static readonly Dictionary<string, string[]> PAGE_SECS = new Dictionary<string, string[]>
	{
		{
			"secu",
			new string[1] { "secu" }
		},
		{
			"tune",
			new string[5] { "base", "power", "game", "net", "light" }
		},
		{
			"bios",
			new string[1] { "bios" }
		},
		{
			"maj",
			new string[1] { "maj" }
		},
		{
			"stream",
			new string[3] { "obs", "tiktok", "dual" }
		},
		{
			"apps",
			new string[1] { "apps" }
		},
		{
			"startup",
			new string[1] { "startup" }
		},
		{
			"store",
			new string[1] { "store" }
		},
		{
			"clean",
			new string[1] { "clean" }
		}
	};

	private static readonly string[] SecuredSecs = new string[10] { "power", "game", "net", "light", "bios", "secu", "obs", "tiktok", "dual", "maj" };

	private bool startHidden;

	private readonly bool launchedHidden;

	private bool quitting;

	private GamingSettings gset;

	private GamingMode gaming;

	private readonly GameHero gameHero = new GameHero();

	private bool gamingBusy;

	private ToolStripMenuItem trayGame;

	private SwitchRow alwaysRow;

	private bool gameBalloonShown;

	/// <summary>/page cle : page ouverte au lancement.</summary>
	public static string StartPage;

	/// <summary>/shot cle fichier.png : capture d'une page puis fermeture (contrôle visuel sur GitHub).</summary>
	public static string ShotPage;

	public static string ShotFile;

	private RamSettings ram;

	private readonly RamCard ramCard = new RamCard();

	private readonly Timer ramTimer = new Timer();

	private readonly Timer statTimer = new Timer
	{
		Interval = 2000
	};

	private NotifyIcon tray;

	private ToolStripMenuItem trayAuto;

	private bool cleaning;

	private SwitchRow autoRow;

	private static readonly int ShowMsg = SafeRegister();

	private int lastRgnW;

	private int lastRgnH;

	private bool lastRgnMax;

	private SwitchRow autoRowUpd;

	private static readonly string[] StepKeys = new string[3] { "inv", "wu", "apps" };

	private static string AutoUpdFile => Path.Combine(DataDir, "maj-auto.txt");

	private static string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BrawkOpti");

	private static string KeepFile => Path.Combine(DataDir, "garder.txt");

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			if (Installer.IsWindows)
			{
				createParams.Style |= 917504;
				createParams.Style &= -12582913;
				createParams.ClassStyle |= 131072;
			}
			return createParams;
		}
	}

	private static string PsPath => Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

	private static string PageOf(string sec)
	{
		foreach (KeyValuePair<string, string[]> pAGE_SEC in PAGE_SECS)
		{
			if (pAGE_SEC.Value.Contains(sec))
			{
				return pAGE_SEC.Key;
			}
		}
		return "pc";
	}

	private static int Px(float v)
	{
		return Theme.Px(v);
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int RegisterWindowMessage(string s);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

	private static int SafeRegister()
	{
		try
		{
			return Installer.IsWindows ? RegisterWindowMessage("BRAWK_OPTI_SHOW") : 0;
		}
		catch
		{
			return 0;
		}
	}

	public static void SignalShow()
	{
		try
		{
			if (ShowMsg != 0)
			{
				PostMessage((IntPtr)65535, ShowMsg, IntPtr.Zero, IntPtr.Zero);
			}
		}
		catch
		{
		}
	}

	public MainForm(bool hidden)
	{
		startHidden = hidden;
		string json;
		using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.json"))
		{
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			json = streamReader.ReadToEnd();
		}
		engine = new Engine(Catalog.Load(json));
		try
		{
			if (File.Exists(KeepFile))
			{
				string[] array = File.ReadAllLines(KeepFile, Encoding.UTF8);
				foreach (string text in array)
				{
					if (text.Trim().Length > 0)
					{
						engine.Keep.Add(text.Trim());
					}
				}
			}
		}
		catch
		{
		}
		engine.BuildItems();
		engine.ApplyPreset("reco");
		Text = "Brawk Opti";
		FormBorderStyle = FormBorderStyle.None;
		AutoScaleMode = AutoScaleMode.None;
		BackColor = Theme.Line;
		ForeColor = Theme.Text;
		Font = Theme.Body;
		Padding = new Padding(1);
		MinimumSize = new Size(Px(1000f), Px(680f));
		Size = new Size(Px(1280f), Px(840f));
		StartPosition = FormStartPosition.CenterScreen;
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		Chrome.Main = this;
		launchedHidden = hidden;
		ram = RamSettings.Load(RamApi.Query().TotalMB);
		gset = GamingSettings.Load();
		gaming = new GamingMode(gset);
		BuildChrome();
		BuildPages();
		BuildTray();
		RebuildLists();
		string first = ShotPage ?? StartPage;
		if (first != null && first.StartsWith("game"))
		{
			first = "game";
		}
		ShowPage((first != null && pages.ContainsKey(first)) ? first : "scan");
		SyncGamingUi();
		if (ShotFile == null)
		{
			Timer gameBoot = new Timer
			{
				Interval = ((launchedHidden && gset.AlwaysOn) ? 25000 : 1500)
			};
			gameBoot.Tick += async (object s, EventArgs e) =>
			{
				gameBoot.Stop();
				gameBoot.Dispose();
				await GamingAtStartup();
			};
			gameBoot.Start();
		}
		Application.AddMessageFilter(new WheelFilter());
		try
		{
			autoUpd = File.Exists(AutoUpdFile) && File.ReadAllText(AutoUpdFile).Trim() == "1";
		}
		catch
		{
		}
		Shown += (object s, EventArgs e) =>
		{
			if (ShotFile != null)
			{
				TakeShot();
				return;
			}
			RebuildScan();
			ShowWhatsNew();
		};
		updTimer.Tick += async (object s, EventArgs e) =>
		{
			updTimer.Interval = 21600000;
			await CheckUpdates(manual: false);
		};
		updTimer.Start();
		ramTimer.Tick += (object s, EventArgs e) =>
		{
			RamTick();
		};
		statTimer.Tick += (object s, EventArgs e) =>
		{
			if (Visible)
			{
				RefreshRam();
			}
		};
		ApplyRamTimer();
		statTimer.Start();
		RefreshRam();
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(IntPtr hwnd, int idx);

	[DllImport("gdi32.dll")]
	private static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);

	[DllImport("user32.dll")]
	private static extern int SetWindowRgn(IntPtr hwnd, IntPtr rgn, bool redraw);

	private void UpdateCorners()
	{
		if (!Installer.IsWindows || !IsHandleCreated)
		{
			return;
		}
		bool flag = WindowState == FormWindowState.Maximized;
		if (Width == lastRgnW && Height == lastRgnH && flag == lastRgnMax)
		{
			return;
		}
		lastRgnW = Width;
		lastRgnH = Height;
		lastRgnMax = flag;
		try
		{
			if (flag)
			{
				SetWindowRgn(Handle, IntPtr.Zero, redraw: true);
				return;
			}
			int num = Px(24f) * 2;
			SetWindowRgn(Handle, CreateRoundRectRgn(0, 0, Width + 1, Height + 1, num, num), redraw: true);
		}
		catch
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(IntPtr hwnd, int idx, int val);

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		try
		{
			if (Installer.IsWindows)
			{
				int value = 1;
				DwmSetWindowAttribute(Handle, 20, ref value, 4);
				int value2 = 1;
				DwmSetWindowAttribute(Handle, 33, ref value2, 4);
				UpdateCorners();
				int value3 = Theme.Line.R | (Theme.Line.G << 8) | (Theme.Line.B << 16);
				DwmSetWindowAttribute(Handle, 34, ref value3, 4);
			}
		}
		catch
		{
		}
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		Padding = ((WindowState == FormWindowState.Maximized) ? Padding.Empty : new Padding(1));
		UpdateCorners();
		if (titleBar != null)
		{
			titleBar.Invalidate();
		}
	}

	protected override void SetVisibleCore(bool value)
	{
		if (startHidden)
		{
			startHidden = false;
			if (!IsHandleCreated)
			{
				CreateHandle();
			}
			value = false;
		}
		base.SetVisibleCore(value);
	}

	protected override void WndProc(ref Message m)
	{
		if (ShowMsg != 0 && m.Msg == ShowMsg)
		{
			ShowFromTray();
			return;
		}
		if (Installer.IsWindows)
		{
			if (m.Msg == 131)
			{
				m.Result = IntPtr.Zero;
				return;
			}
			if (m.Msg == 134)
			{
				m.LParam = (IntPtr)(-1);
				base.WndProc(ref m);
				return;
			}
			if (m.Msg == 174 || m.Msg == 175)
			{
				m.Result = IntPtr.Zero;
				return;
			}
			if ((m.Msg == 12 || m.Msg == 128) && IsHandleCreated)
			{
				int windowLong = GetWindowLong(Handle, -16);
				if ((windowLong & 0x10000000) != 0)
				{
					SetWindowLong(Handle, -16, windowLong & -268435457);
					base.WndProc(ref m);
					SetWindowLong(Handle, -16, windowLong);
					return;
				}
			}
		}
		if (m.Msg == 132 && Installer.IsWindows && WindowState == FormWindowState.Normal)
		{
			base.WndProc(ref m);
			short num = (short)((long)m.LParam & 0xFFFF);
			int num2 = (short)(((long)m.LParam >> 16) & 0xFFFF);
			Rectangle bounds = Bounds;
			int num3 = Px(6f);
			bool flag = num < bounds.Left + num3;
			bool flag2 = num >= bounds.Right - num3;
			bool flag3 = num2 < bounds.Top + num3;
			bool flag4 = num2 >= bounds.Bottom - num3;
			int num4;
			if (flag3 & flag)
			{
				num4 = 13;
			}
			else if (flag3 & flag2)
			{
				num4 = 14;
			}
			else if (flag4 & flag)
			{
				num4 = 16;
			}
			else if (flag4 & flag2)
			{
				num4 = 17;
			}
			else if (flag)
			{
				num4 = 10;
			}
			else if (flag2)
			{
				num4 = 11;
			}
			else
			{
				num4 = (flag3 ? 12 : (flag4 ? 15 : 0));
			}
			if (num4 != 0)
			{
				m.Result = (IntPtr)num4;
			}
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	private void ShowFromTray()
	{
		Show();
		if (WindowState == FormWindowState.Minimized)
		{
			WindowState = FormWindowState.Normal;
		}
		Activate();
		if (pendingUpd != null)
		{
			Updater.Info i = pendingUpd;
			pendingUpd = null;
			BeginInvoke((Action)(() =>
			{
				PromptUpdate(i);
			}));
		}
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if (!quitting && e.CloseReason == CloseReason.UserClosing && (gaming.Active || gamingBusy || gset.AlwaysOn) && tray != null)
		{
			e.Cancel = true;
			Hide();
			if (!gameBalloonShown)
			{
				gameBalloonShown = true;
				try
				{
					tray.ShowBalloonTip(5000, "Le Mode Gaming reste actif", "Brawk Opti est dans les icônes cachées près de l'horloge. Clic droit sur son icône pour désactiver le Mode Gaming ou quitter.", ToolTipIcon.Info);
				}
				catch
				{
				}
			}
		}
		else if (!quitting && e.CloseReason == CloseReason.UserClosing && ram.Auto && tray != null)
		{
			e.Cancel = true;
			Hide();
			if (!ram.BalloonShown)
			{
				ram.BalloonShown = true;
				ram.Save();
				try
				{
					tray.ShowBalloonTip(5000, "Brawk Opti tourne toujours", "Le nettoyeur de RAM continue près de l'horloge. Clic droit sur l'icône pour quitter.", ToolTipIcon.Info);
				}
				catch
				{
				}
			}
		}
		else
		{
			base.OnFormClosing(e);
		}
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		if (tray != null)
		{
			tray.Visible = false;
			tray.Dispose();
		}
		base.OnFormClosed(e);
	}

	private static Image LoadLogo()
	{
		try
		{
			Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
			if (manifestResourceStream == null)
			{
				return null;
			}
			using (manifestResourceStream)
			{
				using Image original = Image.FromStream(manifestResourceStream);
				return new Bitmap(original);
			}
		}
		catch
		{
			return null;
		}
	}

	private void BuildChrome()
	{
		titleBar = new TitleBar(this, LoadLogo())
		{
			Dock = DockStyle.Top
		};
		string[][] pAGES = PAGES;
		foreach (string[] array in pAGES)
		{
			side.Entries.Add(new SideNav.Entry
			{
				Key = array[0],
				Label = array[1],
				Icon = array[2],
				Group = array[3]
			});
		}
		side.PageClicked += ShowPage;
		actionBar.PresetClicked += (string kind) =>
		{
			engine.ApplyPreset(kind);
			actionBar.Active = kind;
			RefreshChecks();
		};
		actionBar.ApplyClicked += async () =>
		{
			await Apply();
		};
		XPanel xPanel = new XPanel
		{
			Dock = DockStyle.Fill,
			BackColor = Theme.Bg
		};
		xPanel.Controls.Add(content);
		xPanel.Controls.Add(actionBar);
		Controls.Add(xPanel);
		Controls.Add(side);
		Controls.Add(titleBar);
	}

	private PillButton Btn(string text, bool primary, string icon, Func<Task> click)
	{
		PillButton pillButton = new PillButton(text, primary, icon);
		pillButton.Click += async (object s, EventArgs e) =>
		{
			if (!busy)
			{
				await click();
			}
		};
		busyCtrls.Add(pillButton);
		return pillButton;
	}

	private Control Shell(string key, Control body)
	{
		string[] array = PAGES.First((string[] x) => x[0] == key);
		XPanel xPanel = new XPanel
		{
			Dock = DockStyle.Fill,
			BackColor = Theme.Bg,
			Visible = false
		};
		PageHeader value = new PageHeader(array[1], array[4], array[2]);
		headers[key] = value;
		xPanel.Controls.Add(body);
		xPanel.Controls.Add(value);
		return xPanel;
	}

	private void BuildPages()
	{
		string[][] pAGES = PAGES;
		for (int i = 0; i < pAGES.Length; i++)
		{
			string text = pAGES[i][0];
			if (!(text == "log") && !(text == "ram") && !(text == "game"))
			{
				RowsPanel rowsPanel = new RowsPanel
				{
					Dock = DockStyle.Fill
				};
				lists[text] = rowsPanel;
				pages[text] = Shell(text, rowsPanel);
			}
		}
		headers["pc"].AddRight(Btn("Analyser", primary: false, "refresh", async () =>
		{
			ShowPage("scan");
			await RunFullScan();
		}));
		if (Installer.IsWindows && !Installer.RunningInstalled)
		{
			PillButton inst = new PillButton("Installer sur ce PC", primary: false, "download");
			inst.Click += (object s, EventArgs e) =>
			{
				string text2 = Installer.Install();
				if (text2 == null)
				{
					inst.Visible = false;
					headers["pc"].PerformLayout();
					Dialog.Show(this, "C'est installé", "Tu retrouves Brawk Opti dans le menu Démarrer et sur ton Bureau. Tu peux supprimer le fichier téléchargé.", "safe", "Super");
				}
				else
				{
					Dialog.Show(this, "Installation impossible", "L'installation a échoué : " + text2, "warn", "OK");
				}
			};
			headers["pc"].AddRight(inst);
		}
		dash.AlertClicked += (Alert a) =>
		{
			if (Engine.StreamSecs.Contains(a.Target))
			{
				SetStream(a.Target, byUser: true);
			}
			ShowPage(PageOf(a.Target));
			if (a.Target == "diag")
			{
				ScrollToDiag();
			}
		};
		dash.DiagClicked += ScrollToDiag;
		headers["secu"].AddRight(Btn("Analyse complète", primary: false, null, () => RunOnly("Analyse antivirus complète", "def-update", "def-full")));
		headers["secu"].AddRight(Btn("Analyse rapide", primary: true, "shield", () => RunOnly("Analyse antivirus rapide", "def-update", "def-quick")));
		filter.Box.TextChanged += (object s, EventArgs e) =>
		{
			ApplyFilter();
		};
		PillButton pillButton = new PillButton("Cocher les suggestions", primary: false, "check");
		pillButton.Click += (object s, EventArgs e) =>
		{
			foreach (Item item in engine.Items.Where((Item item2) => item2.Sec == "apps" && item2.Group != "other"))
			{
				item.Checked = item.Reco;
			}
			actionBar.Active = null;
			RefreshChecks();
		};
		PillButton pillButton2 = new PillButton("Tout décocher ici", primary: false);
		pillButton2.Click += (object s, EventArgs e) =>
		{
			foreach (Item item2 in engine.Items.Where((Item item) => item.Sec == "apps"))
			{
				item2.Checked = false;
			}
			actionBar.Active = null;
			RefreshChecks();
		};
		headers["apps"].AddBelow(filter);
		headers["apps"].AddBelow(pillButton);
		headers["apps"].AddBelow(pillButton2);
		PillButton pillButton3 = new PillButton("Tout cocher ici", primary: false, "check");
		pillButton3.Click += (object s, EventArgs e) =>
		{
			foreach (Tuple<Item, string> row in engine.ComputeTop().Rows)
			{
				row.Item1.Checked = true;
			}
			actionBar.Active = null;
			RefreshChecks();
		};
		headers["top"].AddBelow(pillButton3);
		hero.ScanClicked += async () =>
		{
			await RunFullScan();
		};
		hero.InstallClicked += async () =>
		{
			await InstallUpdates(auto: false);
		};
		hero.HeightChanged += () =>
		{
			lists["scan"].Relayout();
		};
		RebuildScan();
		streamTabs.Tabs.Add(new string[4] { "obs", "OBS", "OBS Studio", "record" });
		streamTabs.Tabs.Add(new string[4] { "tiktok", "TikTok", "TikTok LIVE Studio", "live" });
		streamTabs.Tabs.Add(new string[4] { "dual", "Double stream", "Les deux en même temps", "layers" });
		streamTabs.Selected = streamSec;
		streamTabs.Changed += (string k) =>
		{
			SetStream(k, byUser: true);
		};
		headers["stream"].AddBelow(streamTabs);
		headers["news"].Sub = "Tu as la version " + Updater.Current.ToString(3) + ". L'appli te propose les nouvelles versions toute seule.";
		headers["news"].AddRight(Btn("Rechercher une mise à jour", primary: false, "refresh", () => CheckUpdates(manual: true)));
		foreach (Release item3 in engine.Cat.Changelog)
		{
			lists["news"].Add(new NewsRow(item3, item3 == engine.Cat.Changelog[0]));
		}
		pages["ram"] = BuildRamPage();
		pages["game"] = BuildGamePage();
		XPanel xPanel = new XPanel
		{
			Dock = DockStyle.Fill,
			BackColor = Theme.Bg,
			Padding = new Padding(Px(28f), Px(4f), Px(28f), Px(24f))
		};
		Panel panel = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = Theme.Surface,
			Padding = new Padding(Px(16f))
		};
		panel.Controls.Add(log);
		xPanel.Controls.Add(panel);
		pages["log"] = Shell("log", xPanel);
		foreach (Control value in pages.Values)
		{
			content.Controls.Add(value);
		}
	}

	private void ScrollToDiag()
	{
		ShowPage("pc");
		Control control = lists["pc"].Rows.FirstOrDefault((Control c) => c.Tag as string == "diag");
		if (control != null)
		{
			lists["pc"].ScrollTo(control);
		}
	}

	private void ShowPage(string key)
	{
		current = key;
		if (key == "ram")
		{
			RefreshRam();
		}
		if (key == "sel")
		{
			RebuildSel();
		}
		if (key == "top")
		{
			RebuildTop();
		}
		foreach (KeyValuePair<string, Control> page in pages)
		{
			page.Value.Visible = page.Key == key;
		}
		side.Selected = key;
		side.Invalidate();
		actionBar.Visible = key != "ram" && key != "scan" && key != "news" && key != "game";
		if (lists.TryGetValue(key, out var value))
		{
			value.Relayout();
		}
	}

	private void AddSection(RowsPanel l, string secId, bool single)
	{
		Section section = engine.Cat.Sections.FirstOrDefault((Section s) => s.Id == secId);
		if (section == null)
		{
			return;
		}
		List<Item> list = engine.Items.Where((Item i) => i.Sec == secId).ToList();
		string text = section.Desc;
		if (secId == "apps" && engine.Analysis != null && engine.HiddenCount > 0)
		{
			text = text + " " + engine.HiddenCount + " pilotes et composants système sont masqués pour éviter de casser Windows.";
		}
		l.Add(new SectionHeader(section.Title, text, single)
		{
			Count = ((list.Count == 0) ? null : (Enumerable.Count(list, (Item i) => i.Checked) + " / " + list.Count)),
			Tag = secId
		});
		if (secId == "secu")
		{
			if (engine.Analysis != null)
			{
				secuGrid.Items = engine.SecuStatus();
				l.Add(secuGrid);
			}
			else
			{
				l.Add(new NoteRow("Lance l'analyse (onglet Analyse) : l'état de l'antivirus, les menaces, les programmes risqués avec leur emplacement et les fichiers suspects s'afficheront ici.", "info", Theme.Info));
			}
		}
		if (Engine.StreamSecs.Contains(secId) && engine.Analysis != null)
		{
			Engine.StreamInfo streamInfo = engine.Stream();
			List<object> source;
			if (secId == "obs")
			{
				source = streamInfo.Obs;
			}
			else
			{
				source = ((secId == "tiktok") ? streamInfo.Tt : streamInfo.Obs.Concat(streamInfo.Tt).ToList());
			}
			List<string> list2 = source.Select((object x) => J.Str(x, "p")).ToList();
			bool flag = list2.Count > 0;
			string text2;
			if (flag)
			{
				text2 = "Trouvé : " + string.Join(" · ", list2) + ((secId != "dual" && streamInfo.ObsFound && streamInfo.TtFound) ? ". Tu as les deux : les options sont cochées dans Double stream." : "");
			}
			else
			{
				text2 = ((secId == "dual") ? "Il faut OBS et TikTok LIVE Studio installés tous les deux." : "Pas trouvé sur ce PC. Tu peux quand même cocher : l'appli le cherchera au moment d'appliquer.");
			}
			l.Add(new NoteRow(text2, flag ? "check" : "info", flag ? Theme.Safe : Theme.Warn));
		}
		if (section.Dynamic && engine.Analysis == null)
		{
			l.Add(new NoteRow(updScanning ? "L'analyse de ton PC est en cours…" : "Pas encore d'analyse : va dans l'onglet Analyse et clique sur ANALYSER.", "info", Theme.Info));
		}
		else if (list.Count == 0)
		{
			RowsPanel rowsPanel = l;
			string text3;
			if (secId == "store")
			{
				text3 = "Aucune des applis préinstallées connues n'est présente : rien à retirer.";
			}
			else if (secId == "startup")
			{
				text3 = "Rien ne se lance au démarrage via le registre ou le dossier Démarrage.";
			}
			else
			{
				text3 = ((secId == "bios") ? "Rien à régler dans le BIOS pour ton PC." : "Rien à afficher.");
			}
			rowsPanel.Add(new NoteRow(text3, "check", Theme.Safe));
		}
		else if (section.Groups != null)
		{
			foreach (string[] g in section.Groups)
			{
				List<Item> list3 = list.Where((Item i) => i.Group == g[0]).ToList();
				if (list3.Count == 0)
				{
					if (secId == "secu" && engine.Analysis != null && g[0] != "def" && g[0] != "excl")
					{
						l.Add(new GroupHeader(g[1] + " · rien trouvé"));
					}
					continue;
				}
				l.Add(new GroupHeader(g[1] + " · " + list3.Count)
				{
					Tag = "group-" + g[0]
				});
				foreach (Item item in list3)
				{
					l.Add(MakeRow(item));
				}
			}
		}
		else
		{
			foreach (Item item2 in list)
			{
				l.Add(MakeRow(item2));
			}
		}
		if (section.Tips != null && section.Tips.Count > 0)
		{
			l.Add(new GroupHeader("Conseils à régler dans le logiciel"));
			l.Add(new NoteRow(string.Join("\n\n", section.Tips.Select((string t) => "•  " + t)), "info", Theme.Info));
		}
	}

	private ItemRow MakeRow(Item it)
	{
		ItemRow itemRow = new ItemRow(it);
		itemRow.Toggled += () =>
		{
			if (it.Remember)
			{
				engine.SetKeep(it);
				SaveKeep();
			}
			actionBar.Active = null;
			RefreshChecks();
		};
		return itemRow;
	}

	private void SaveKeep()
	{
		try
		{
			Directory.CreateDirectory(DataDir);
			File.WriteAllLines(KeepFile, engine.Keep.ToArray(), Encoding.UTF8);
		}
		catch
		{
		}
	}

	private void RebuildLists()
	{
		foreach (KeyValuePair<string, string[]> pAGE_SEC in PAGE_SECS)
		{
			RowsPanel rowsPanel = lists[pAGE_SEC.Key];
			rowsPanel.Clear();
			if (pAGE_SEC.Key == "stream")
			{
				AddSection(rowsPanel, streamSec, single: true);
				continue;
			}
			string[] value = pAGE_SEC.Value;
			foreach (string secId in value)
			{
				AddSection(rowsPanel, secId, pAGE_SEC.Value.Length == 1);
			}
		}
		RebuildPc();
		RebuildSel();
		RebuildTop();
		ApplyFilter();
		foreach (RowsPanel value2 in lists.Values)
		{
			value2.Relayout();
		}
		RefreshSummary();
	}

	private int Score()
	{
		List<Item> list = engine.Items.Where((Item i) => !i.Locked && SecuredSecs.Contains(i.Sec) && (i.Reco || i.Done)).ToList();
		if (list.Count == 0)
		{
			return 100;
		}
		int num = Enumerable.Count(list, (Item i) => i.Done);
		int num2 = Enumerable.Count(engine.Items, (Item i) => i.Sec == "secu" && (i.Group == "threat" || i.Group == "prog"));
		int val = (int)Math.Round(30.0 + 70.0 * (double)num / (double)list.Count) - num2 * 8;
		return Math.Max(5, Math.Min(100, val));
	}

	private void RebuildPc()
	{
		RowsPanel rowsPanel = lists["pc"];
		rowsPanel.Clear();
		dash.SetScanning(busy && engine.Analysis == null);
		if (engine.Analysis == null)
		{
			dash.Tiles = new List<Tuple<string, string, string>>();
			dash.Alerts = new List<Alert>();
			dash.Score = -1;
			if (dash.Scanning)
			{
				dash.Headline = "Analyse de ton PC…";
				dash.Sub = "Je relève ta config, l'antivirus, tes programmes, OBS, TikTok Studio et tes réglages. Ça prend 20 à 60 secondes.";
			}
			else
			{
				dash.Headline = "Pas encore d'analyse";
				dash.Sub = "Va dans l'onglet Analyse et clique sur ANALYSER : je regarde tout ton PC et je te prépare une liste de recommandations.";
			}
		}
		else
		{
			dash.Tiles = engine.PcTiles();
			dash.Alerts = engine.Alerts();
			dash.Score = Score();
			int count = engine.DiagItems().Count;
			int num = Enumerable.Count(engine.DiagItems(), (Item i) => i.Sec == "secu");
			ref string headline = ref dash.Headline;
			string text;
			if (dash.Score >= 85)
			{
				text = "Ton PC est déjà bien réglé";
			}
			else
			{
				text = ((dash.Score >= 50) ? "Ton PC peut aller plus vite" : "Ton PC a besoin d'un coup de boost");
			}
			headline = text;
			dash.Sub = ((count == 0) ? "Rien à recommander pour l'instant. Tu peux quand même passer dans les onglets pour aller plus loin." : (count + ((count > 1) ? " recommandations prêtes" : " recommandation prête") + ((num > 0) ? (", dont " + num + " pour la sécurité") : "") + ". Tout est déjà coché : vérifie la liste, puis clique sur « Appliquer » en bas à droite."));
		}
		rowsPanel.Add(dash);
		AddDiag(rowsPanel);
		rowsPanel.Add(new GroupHeader("Revenir en arrière"));
		rowsPanel.Add(new NoteRow("Avant chaque passage, l'appli crée un point de restauration « Avant Brawk Opti ». Pour tout annuler : tape « rstrui » dans le menu Démarrer et choisis ce point. Les programmes désinstallés sont à réinstaller à la main.", "info", Theme.Info));
		rowsPanel.Add(new NoteRow("Volontairement pas touchés : les réglages de Windows Update et la sécurité basée sur la virtualisation. Les mises à jour et les pilotes ne s'installent que si tu le demandes (onglet Analyse). Defender est mis à jour et lancé, jamais désactivé.", null, Theme.Muted, plain: true));
	}

	private int SelCount()
	{
		int num = Enumerable.Count(engine.Items, (Item i) => i.Checked && !i.Locked);
		if (upd != null)
		{
			num += upd.All.Count((UpdInfo u) => u.Row.Checked && !u.Row.Done);
		}
		return num;
	}

	private static string SelTitle(int n)
	{
		if (n != 0)
		{
			return n + ((n > 1) ? " choses cochées" : " chose cochée");
		}
		return "Rien n'est coché";
	}

	private void RebuildSel()
	{
		if (!lists.TryGetValue("sel", out var value))
		{
			return;
		}
		value.Clear();
		int num = SelCount();
		value.Add(new SectionHeader(SelTitle(num), "Les réglages ont un interrupteur Activé / Désactivé, ce qui s'installe a une case à cocher. Les réglages se lancent avec « Appliquer » en bas à droite, les mises à jour avec « Tout mettre à jour » dans l'onglet Analyse.", intro: false)
		{
			Count = num.ToString(),
			Tag = "sel"
		});
		if (num == 0)
		{
			value.Add(new NoteRow("Va dans l'onglet Analyse et clique sur ANALYSER : l'appli coche tout ce qui est important pour ton PC.", "info", Theme.Info));
		}
		if (upd != null)
		{
			List<UpdInfo> list = upd.All.Where((UpdInfo u) => u.Row.Checked && !u.Row.Done).ToList();
			if (list.Count > 0)
			{
				value.Add(new GroupHeader("Mises à jour à installer · " + list.Count));
				foreach (UpdInfo item in list)
				{
					ItemRow itemRow = new ItemRow(item.Row);
					itemRow.Toggled += () =>
					{
						hero.Found = upd.All.Count((UpdInfo x) => x.Row.Checked && !x.Row.Done);
						hero.Invalidate();
						RefreshChecks();
					};
					value.Add(itemRow);
				}
			}
		}
		string[][] pAGES = PAGES;
		foreach (string[] array in pAGES)
		{
			if (!PAGE_SECS.TryGetValue(array[0], out var value2))
			{
				continue;
			}
			string[] array2 = value2;
			foreach (string sid in array2)
			{
				List<Item> list2 = engine.Items.Where((Item i) => i.Sec == sid && i.Checked && !i.Locked).ToList();
				if (list2.Count == 0)
				{
					continue;
				}
				Section section = engine.Cat.Sections.FirstOrDefault((Section x) => x.Id == sid);
				string text = ((section == null) ? "" : Regex.Replace(section.Title, " \\(.*\\)$", ""));
				string text2 = ((value2.Length == 1 && array[0] != "stream") ? array[1] : (array[1] + " · " + text));
				value.Add(new GroupHeader(text2 + " · " + list2.Count));
				foreach (Item item2 in list2)
				{
					value.Add(MakeRow(item2));
				}
			}
		}
		value.Relayout();
	}

	private void RebuildTop()
	{
		if (!lists.TryGetValue("top", out var value))
		{
			return;
		}
		value.Clear();
		TopResult topResult = engine.ComputeTop();
		List<string> list = engine.CfgParts();
		string desc = ((engine.Analysis != null) ? ("Les actions qui changent le plus de choses sur ton PC, de la plus importante à la moins importante." + ((list.Count > 0) ? ("\nTon PC : " + string.Join(" · ", list)) : "")) : "Lance l'analyse (onglet Analyse) : la liste s'adapte à ton processeur, ta carte graphique, ta RAM, tes disques et ton écran. En attendant, voici ce qui aide sur tous les PC.");
		value.Add(new SectionHeader("", desc, intro: true));
		if (topResult.Rows.Count > 0)
		{
			value.Add(new GroupHeader("À cocher · " + topResult.Rows.Count));
			foreach (Tuple<Item, string> row in topResult.Rows)
			{
				ItemRow itemRow = MakeRow(row.Item1);
				itemRow.Why = row.Item2;
				value.Add(itemRow);
			}
		}
		else if (engine.Analysis != null)
		{
			value.Add(new NoteRow("Rien d'important à faire : ton PC est déjà bien optimisé.", "check", Theme.Safe));
		}
		if (topResult.Manual.Count > 0)
		{
			value.Add(new GroupHeader("À faire toi-même · " + topResult.Manual.Count));
			foreach (string[] item in topResult.Manual)
			{
				value.Add(new NoteRow(item[0] + "\n" + item[1], "alert", Theme.Warn));
			}
		}
		List<string> list2 = engine.GpuVendors();
		foreach (string item2 in list2)
		{
			if (!engine.Cat.Gpu.TryGetValue(item2, out var value2))
			{
				continue;
			}
			value.Add(new GroupHeader("Réglages de ta carte graphique · " + value2.Name));
			value.Add(new NoteRow(value2.Where, "gpu", Theme.Info));
			List<string[]> list3 = value2.Tips.ToList();
			if (item2 == list2[list2.Count - 1])
			{
				list3.AddRange(engine.Cat.GpuCommon);
			}
			foreach (string[] item3 in list3)
			{
				value.Add(new NoteRow(item3[0] + "\n" + Engine.Fill(item3[1], topResult.Vars), "sliders", Theme.Accent2));
			}
		}
		value.Relayout();
	}

	private void AddDiag(RowsPanel l)
	{
		Section section = engine.Cat.Sections.FirstOrDefault((Section section2) => section2.Summary);
		if (section == null)
		{
			return;
		}
		List<Item> list = engine.DiagItems();
		l.Add(new SectionHeader(section.Title, section.Desc, intro: false)
		{
			Count = Enumerable.Count(list, (Item i) => i.Checked) + " / " + list.Count,
			Tag = "diag"
		});
		if (engine.Analysis == null)
		{
			l.Add(new NoteRow(busy ? "La liste complète arrive après l'analyse. En attendant, voici les réglages conseillés à tout le monde." : "Sans analyse, seuls les réglages conseillés à tout le monde sont listés.", "info", Theme.Info));
		}
		if (list.Count == 0)
		{
			l.Add(new NoteRow("Rien à recommander : ton PC est déjà bien réglé.", "check", Theme.Safe));
			return;
		}
		foreach (Section s in engine.Cat.Sections)
		{
			if (s.Summary)
			{
				continue;
			}
			List<Item> list2 = list.Where((Item i) => i.Sec == s.Id).ToList();
			if (list2.Count == 0)
			{
				continue;
			}
			l.Add(new GroupHeader(Regex.Replace(s.Title, " \\(.*\\)$", "") + " · " + list2.Count));
			foreach (Item item in list2)
			{
				l.Add(MakeRow(item));
			}
		}
	}

	private void ApplyFilter()
	{
		RowsPanel rowsPanel = lists["apps"];
		string text = filter.Box.Text.Trim().ToLowerInvariant();
		foreach (Control row in rowsPanel.Rows)
		{
			if (row is ItemRow itemRow && itemRow.It.Group == "other")
			{
				itemRow.Visible = text.Length == 0 || (itemRow.It.Label + " " + itemRow.It.Meta).ToLowerInvariant().Contains(text);
			}
		}
		rowsPanel.Relayout();
	}

	private void RefreshChecks()
	{
		foreach (RowsPanel value in lists.Values)
		{
			foreach (Control row in value.Rows)
			{
				if (row is ItemRow itemRow)
				{
					itemRow.Sync();
				}
			}
		}
		RefreshSummary();
	}

	private void RefreshSummary()
	{
		List<Item> source = engine.Chosen().ToList();
		actionBar.Count = Enumerable.Count(source, (Item i) => i.Id != "restore");
		actionBar.Warn = Enumerable.Count(source, (Item i) => i.Risk == "warn");
		actionBar.Adv = Enumerable.Count(source, (Item i) => i.Risk == "adv");
		actionBar.Invalidate();
		side.Badges.Clear();
		foreach (KeyValuePair<string, string[]> kv in PAGE_SECS)
		{
			List<Item> list = engine.Items.Where((Item i) => kv.Value.Contains(i.Sec) && !i.Locked).ToList();
			if (list.Count > 0)
			{
				side.Badges[kv.Key] = Enumerable.Count(list, (Item i) => i.Checked) + "/" + list.Count;
			}
		}
		List<Item> list2 = engine.DiagItems();
		if (list2.Count > 0)
		{
			side.Badges["pc"] = Enumerable.Count(list2, (Item i) => i.Checked).ToString();
		}
		if (upd != null)
		{
			int num = upd.All.Count((UpdInfo u) => !u.Row.Done);
			if (num > 0)
			{
				side.Badges["scan"] = num.ToString();
			}
		}
		int num2 = SelCount();
		if (num2 > 0)
		{
			side.Badges["sel"] = num2.ToString();
		}
		streamTabs.Counts.Clear();
		string[] streamSecs = Engine.StreamSecs;
		foreach (string sid in streamSecs)
		{
			List<Item> list3 = engine.Items.Where((Item i) => i.Sec == sid && !i.Locked).ToList();
			if (list3.Count > 0)
			{
				streamTabs.Counts[sid] = Enumerable.Count(list3, (Item i) => i.Checked) + "/" + list3.Count;
			}
		}
		streamTabs.Invalidate();
		side.Invalidate();
		foreach (RowsPanel value in lists.Values)
		{
			foreach (Control row in value.Rows)
			{
				SectionHeader sectionHeader = row as SectionHeader;
				string sec = ((sectionHeader == null) ? null : (sectionHeader.Tag as string));
				if (sec == null)
				{
					continue;
				}
				if (sec == "sel")
				{
					int n = SelCount();
					sectionHeader.Count = n.ToString();
					sectionHeader.TitleText = SelTitle(n);
					continue;
				}
				List<Item> list4 = ((sec == "diag") ? engine.DiagItems() : engine.Items.Where((Item i) => i.Sec == sec).ToList());
				if (list4.Count != 0)
				{
					sectionHeader.Count = Enumerable.Count(list4, (Item i) => i.Checked) + " / " + list4.Count;
					sectionHeader.Invalidate();
				}
			}
		}
	}

	private void SetBusy(bool b)
	{
		busy = b;
		Cursor = (b ? Cursors.AppStarting : Cursors.Default);
		foreach (Control busyCtrl in busyCtrls)
		{
			busyCtrl.Enabled = !b;
		}
		actionBar.Busy = b;
		RefreshSummary();
	}

	private void BuildTray()
	{
		try
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.Items.Add("Ouvrir Brawk Opti", null, (object s, EventArgs e) =>
			{
				ShowFromTray();
			});
			trayGame = new ToolStripMenuItem("Mode Gaming")
			{
				Checked = gaming.Active,
				Font = new Font(contextMenuStrip.Font, FontStyle.Bold)
			};
			trayGame.Click += async (object s, EventArgs e) =>
			{
				await ToggleGaming();
			};
			contextMenuStrip.Items.Add(trayGame);
			contextMenuStrip.Items.Add("Nettoyer la RAM maintenant", null, (object s, EventArgs e) =>
			{
				CleanRam(manual: true);
			});
			trayAuto = new ToolStripMenuItem("Nettoyage automatique")
			{
				Checked = ram.Auto
			};
			trayAuto.Click += (object s, EventArgs e) =>
			{
				SetAuto(!ram.Auto);
			};
			contextMenuStrip.Items.Add(trayAuto);
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			contextMenuStrip.Items.Add("Quitter", null, async (object s, EventArgs e) =>
			{
				await QuitApp();
			});
			tray = new NotifyIcon
			{
				Icon = (Icon ?? SystemIcons.Application),
				Text = "Brawk Opti",
				ContextMenuStrip = contextMenuStrip,
				Visible = true
			};
			tray.MouseClick += (object s, MouseEventArgs e) =>
			{
				if (e.Button == MouseButtons.Left)
				{
					ShowFromTray();
				}
			};
			tray.BalloonTipClicked += (object s, EventArgs e) =>
			{
				ShowFromTray();
			};
		}
		catch
		{
			tray = null;
		}
	}

	private void ApplyRamTimer()
	{
		ramTimer.Stop();
		ramTimer.Interval = Math.Max(5, ram.Interval) * 1000;
		if (ram.Auto || (gaming != null && gaming.Active && gset.CleanRam))
		{
			ramTimer.Start();
		}
		side.RamAuto = ram.Auto;
		side.Invalidate();
	}

	private void SetAuto(bool on)
	{
		ram.Auto = on;
		ram.Save();
		if (autoRow != null)
		{
			autoRow.Sync();
		}
		if (trayAuto != null)
		{
			trayAuto.Checked = on;
		}
		ApplyRamTimer();
		RefreshRam();
		if (on)
		{
			RamInfo ramInfo = RamApi.Query();
			if (ramInfo.ListOk && ramInfo.StandbyMB + ramInfo.ModifiedMB >= (double)ram.MinStandbyMB)
			{
				CleanRam(manual: false);
			}
		}
	}

	private void RefreshRam()
	{
		RamInfo ramInfo = RamApi.Query();
		side.Ram = ramInfo;
		side.Invalidate();
		if (current == "ram")
		{
			ramCard.Info = ramInfo;
			ramCard.Invalidate();
		}
		if (tray != null)
		{
			string text = ((gaming != null && gaming.Active) ? "Brawk Opti · Mode Gaming · RAM libre " : "Brawk Opti · RAM libre ") + Math.Round(ramInfo.FreePct) + " %" + (ram.Auto ? " · auto" : "");
			try
			{
				tray.Text = ((text.Length > 63) ? text.Substring(0, 63) : text);
			}
			catch
			{
			}
		}
	}

	private void RamTick()
	{
		if (!cleaning)
		{
			RamInfo i = RamApi.Query();
			if (ram.ShouldClean(i))
			{
				CleanRam(manual: false);
			}
		}
	}

	private async void CleanRam(bool manual)
	{
		if (cleaning)
		{
			return;
		}
		cleaning = true;
		if (manual)
		{
			ramCard.Busy = true;
			ramCard.Status = "Nettoyage en cours…";
			ramCard.Invalidate();
		}
		bool trim = ram.TrimWs;
		RamApi.Result result = await Task.Run(() => RamApi.Clean(trim));
		cleaning = false;
		if (IsDisposed)
		{
			return;
		}
		string text = DateTime.Now.ToString("HH:mm:ss");
		ramCard.Busy = false;
		ramCard.Status = ((result.Error != null) ? ("Dernier nettoyage à " + text + " : " + result.Error) : ("Dernier nettoyage " + (manual ? "" : "automatique ") + "à " + text + " : " + RamApi.Gb(result.FreedMB) + " libérés" + ((result.Trimmed > 0) ? (", " + result.Trimmed + " programmes vidés") : "") + "."));
		ramCard.Info = result.After ?? RamApi.Query();
		ramCard.Invalidate();
		RefreshRam();
		if (!manual || Visible || tray == null)
		{
			return;
		}
		try
		{
			tray.ShowBalloonTip(3000, "Brawk Opti", result.Error ?? (RamApi.Gb(result.FreedMB) + " de RAM libérés."), ToolTipIcon.Info);
		}
		catch
		{
		}
	}

	// ================================================================== Mode Gaming

	private Control BuildGamePage()
	{
		RowsPanel l = new RowsPanel
		{
			Dock = DockStyle.Fill
		};
		gameHero.ToggleClicked += async () =>
		{
			await ToggleGaming();
		};
		l.Add(gameHero);
		l.Add(new GroupHeader("Ce que fait le Mode Gaming"));
		l.Add(new SwitchRow("Plan d'alimentation au maximum", "Passe Windows en « Performances ultimes » : le processeur ne ralentit plus pour économiser. Ton plan habituel revient quand tu désactives.", "bolt", () => gset.PowerPlan, (bool v) =>
		{
			gset.PowerPlan = v;
			gset.Save();
		}));
		l.Add(new SwitchRow("Fermer les programmes inutiles", "OneDrive, Dropbox, Google Drive, Teams, Skype, Widgets, Lien avec Windows, Copilot, Courrier, Adobe Creative Cloud et les outils de mise à jour. Ton jeu, Discord, Steam et les launchers, OBS, ta musique et ton navigateur ne sont jamais touchés. Ils sont relancés quand tu désactives.", "grid", () => gset.CloseApps, (bool v) =>
		{
			gset.CloseApps = v;
			gset.Save();
		}));
		l.Add(new SwitchRow("Mettre en pause les services en arrière-plan", "Télémétrie, indexation de la recherche, file d'impression, rapports d'erreurs, assistant de compatibilité… Ils sont arrêtés, jamais désactivés, et redémarrent quand tu désactives. Windows Update, l'antivirus, le son et le réseau ne sont jamais touchés.", "layers", () => gset.PauseServices, (bool v) =>
		{
			gset.PauseServices = v;
			gset.Save();
		}));
		l.Add(new SwitchRow("Réglages Windows pour le jeu", "Mode Jeu activé, priorité du processeur et de la carte graphique aux jeux, réseau sans bridage et enregistrement en arrière-plan de la Xbox Game Bar coupé. Les valeurs d'avant sont notées et remises à l'identique.", "sliders", () => gset.WinTweaks, (bool v) =>
		{
			gset.WinTweaks = v;
			gset.Save();
		}));
		l.Add(new SwitchRow("Nettoyer la RAM", "Vide le cache de la RAM au lancement, puis automatiquement tant que le Mode Gaming est actif (avec les réglages du Nettoyeur de RAM).", "ram", () => gset.CleanRam, (bool v) =>
		{
			gset.CleanRam = v;
			gset.Save();
			ApplyRamTimer();
		}));
		l.Add(new SwitchRow("Priorité au jeu", "Le jeu en plein écran passe devant les programmes en arrière-plan. Sa priorité d'origine revient quand tu désactives.", "gauge", () => gset.Priority, (bool v) =>
		{
			gset.Priority = v;
			gset.Save();
		}));
		l.Add(new GroupHeader("Options"));
		bool installed = Installer.IsWindows && Installer.RunningInstalled;
		alwaysRow = new SwitchRow("Toujours actif", installed ? "Le Mode Gaming reste activé tout le temps, même après un redémarrage : l'appli démarre avec Windows, réduite près de l'horloge. Coupe cette option puis clique sur le rond pour revenir à la normale." : "Le Mode Gaming reste activé tout le temps. Pour qu'il se relance après un redémarrage, installe d'abord l'appli avec « Installer sur ce PC » dans Mon PC.", "power", () => gset.AlwaysOn, async (bool v) =>
		{
			await SetAlwaysOn(v);
		});
		l.Add(alwaysRow);
		l.Add(new NoteRow("Quand tu désactives le Mode Gaming, ton PC revient exactement comme avant : même plan d'alimentation, mêmes réglages, services redémarrés et programmes relancés. Tout est noté avant le moindre changement, même en cas de plantage ou de redémarrage. Si tu fermes la fenêtre, l'appli reste dans les icônes cachées près de l'horloge : clic droit sur son icône pour activer ou désactiver le Mode Gaming.", "info", Theme.Info));
		lists["game"] = l;
		return Shell("game", l);
	}

	private void SyncGamingUi()
	{
		bool on = gaming != null && gaming.Active;
		if (!gameHero.Busy)
		{
			bool shownOn = gameHero.State == GameHero.St.On;
			if (shownOn != on)
			{
				gameHero.SetIdle(on);
			}
			gameHero.Since = on ? FrDate(gaming.Since) : "";
		}
		side.Badges["game"] = on ? "ON" : "";
		side.Invalidate();
		if (trayGame != null)
		{
			trayGame.Checked = on;
			trayGame.Text = on ? "Mode Gaming : actif (cliquer pour désactiver)" : "Activer le Mode Gaming";
		}
		alwaysRow?.Sync();
		gameHero.Invalidate();
	}

	private static string FrDate(string iso)
	{
		if (DateTime.TryParseExact(iso, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d))
		{
			return d.ToString("d MMMM 'à' HH:mm", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
		}
		return "";
	}

	private void GameProgress(int i, string res)
	{
		if (IsDisposed || !IsHandleCreated)
		{
			return;
		}
		try
		{
			BeginInvoke((Action)(() =>
			{
				gameHero.SetStep(i, res);
			}));
		}
		catch
		{
		}
	}

	/// <summary>Active ou désactive le Mode Gaming avec l'animation de chargement.</summary>
	private async Task ToggleGaming(bool reapply = false)
	{
		if (gamingBusy)
		{
			return;
		}
		bool on = reapply || !gaming.Active;
		gamingBusy = true;
		gameHero.Begin(on);
		SyncGamingUi();
		Log(on ? (reapply ? "Mode Gaming : réactivation (Toujours actif)" : "Mode Gaming : activation") : "Mode Gaming : retour à la normale");
		GamingMode.Report r = await Task.Run(() => on ? gaming.Activate(GameProgress, reapply) : gaming.Deactivate(GameProgress));
		gamingBusy = false;
		if (IsDisposed)
		{
			return;
		}
		gameHero.Finish(gaming.Active);
		if (on && r.Closed.Count > 0)
		{
			Log("  Programmes fermés : " + string.Join(", ", r.Closed));
		}
		if (on && r.RamFreedMB > 0.0)
		{
			Log("  RAM libérée : " + RamApi.Gb(r.RamFreedMB));
		}
		foreach (string e in r.Errors)
		{
			Log("  " + e);
		}
		SyncGamingUi();
		ApplyRamTimer();
		RefreshRam();
		if (!Visible && tray != null)
		{
			try
			{
				string msg = on ? ("Ton PC est prêt pour jouer." + ((r.AppsClosed > 0) ? (" " + r.AppsClosed + " programme(s) fermé(s).") : "") + ((r.RamFreedMB > 0.0) ? (" " + RamApi.Gb(r.RamFreedMB) + " de RAM libérés.") : "")) : "Ton PC est revenu exactement comme avant.";
				tray.ShowBalloonTip(4000, on ? "Mode Gaming activé" : "Mode Gaming désactivé", msg, ToolTipIcon.Info);
			}
			catch
			{
			}
		}
	}

	private async Task SetAlwaysOn(bool v)
	{
		gset.AlwaysOn = v;
		gset.Save();
		if (v)
		{
			if (Installer.IsWindows && Installer.RunningInstalled)
			{
				bool enabled = false;
				try
				{
					enabled = AutoStart.Enabled;
				}
				catch
				{
				}
				if (!enabled)
				{
					string err = AutoStart.Enable();
					if (err != null)
					{
						Dialog.Show(this, "Impossible", "Le lancement au démarrage n'a pas pu être ajouté : " + err + " Le Mode Gaming reste actif jusqu'au prochain redémarrage.", "warn", "OK");
					}
				}
			}
			if (!gaming.Active)
			{
				await ToggleGaming();
			}
		}
		SyncGamingUi();
	}

	/// <summary>Au lancement : relance le Mode Gaming s'il est « Toujours actif », sinon remet le PC comme avant s'il était resté actif (plantage, redémarrage).</summary>
	private async Task GamingAtStartup()
	{
		if (gamingBusy)
		{
			return;
		}
		if (gset.AlwaysOn)
		{
			await ToggleGaming(reapply: true);
		}
		else if (gaming.Active)
		{
			Log("Mode Gaming resté actif (redémarrage ou fermeture) : je remets ton PC comme avant.");
			await ToggleGaming();
		}
	}

	private async Task QuitApp()
	{
		if (gamingBusy)
		{
			return;
		}
		if (gaming.Active && !gset.AlwaysOn)
		{
			await ToggleGaming();
		}
		else
		{
			gaming.Suspend();
		}
		quitting = true;
		Close();
	}

	/// <summary>Capture de contrôle pour GitHub Actions : /shot page fichier.png (game-run = animation en cours, game-on = mode actif).</summary>
	private void TakeShot()
	{
		if (ShotPage == "game-run")
		{
			gameHero.Begin(on: true);
			gameHero.SetStep(0, "Sauvegardé");
			gameHero.SetStep(1, "Performances max");
			gameHero.SetStep(2, null);
		}
		else if (ShotPage == "game-on")
		{
			gameHero.Begin(on: true);
			string[] demo = new string[6] { "Sauvegardé", "Performances max", "4 fermés", "6 en pause", "Mode Jeu activé", "3,2 Go libérés" };
			for (int i = 0; i < demo.Length; i++)
			{
				gameHero.SetStep(i, demo[i]);
			}
			gameHero.Finish(active: true);
			gameHero.Since = FrDate(DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
			side.Badges["game"] = "ON";
		}
		Timer t = new Timer
		{
			Interval = 1800
		};
		t.Tick += (object s, EventArgs e) =>
		{
			t.Stop();
			try
			{
				using Bitmap bmp = new Bitmap(Width, Height);
				DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
				Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ShotFile)));
				bmp.Save(ShotFile, System.Drawing.Imaging.ImageFormat.Png);
			}
			catch (Exception ex)
			{
				try
				{
					File.WriteAllText(ShotFile + ".err.txt", ex.ToString());
				}
				catch
				{
				}
			}
			quitting = true;
			Close();
		};
		t.Start();
	}

	private Control BuildRamPage()
	{
		RowsPanel rowsPanel = new RowsPanel
		{
			Dock = DockStyle.Fill
		};
		ramCard.CleanClicked += () =>
		{
			CleanRam(manual: true);
		};
		rowsPanel.Add(ramCard);
		rowsPanel.Add(new NoteRow("Windows garde en RAM un cache de tout ce que tu as ouvert. Quand ta RAM vraiment libre devient trop basse, le jeu doit attendre que Windows fasse de la place : ça donne des saccades. Le nettoyeur vide ce cache (la « Mise en cache » du Gestionnaire des tâches) automatiquement dès qu'il dépasse la limite que tu choisis. Tes programmes et ton jeu ne sont pas touchés.", "info", Theme.Info));
		rowsPanel.Add(new GroupHeader("Automatique"));
		autoRow = new SwitchRow("Nettoyer automatiquement", "L'appli continue près de l'horloge quand tu fermes la fenêtre.", "bolt", () => ram.Auto, SetAuto);
		rowsPanel.Add(autoRow);
		Stepper interval = new Stepper(5, 3600, 5, ram.Interval, "s");
		interval.ValueChanged += () =>
		{
			ram.Interval = interval.Value;
			ram.Save();
			ApplyRamTimer();
		};
		rowsPanel.Add(new SettingRow("Vérifier toutes les", "En secondes, c'est toi qui choisis (60 conseillé, 5 minimum). Clique sur le nombre pour le taper.", "refresh", interval));
		double totalMB = RamApi.Query().TotalMB;
		Stepper threshold = new Stepper(5, 60, 1, ram.Threshold, "%");
		threshold.ValueChanged += () =>
		{
			ram.Threshold = threshold.Value;
			ram.Save();
		};
		Stepper cacheMax = new Stepper(1, 32, 1, Math.Max(1, (int)Math.Round((double)ram.CacheMaxMB / 1024.0)), "Go");
		cacheMax.ValueChanged += () =>
		{
			ram.CacheMaxMB = cacheMax.Value * 1024;
			ram.Save();
		};
		rowsPanel.Add(new SettingRow("Vider le cache dès qu'il dépasse", "La « Mise en cache » du Gestionnaire des tâches. 1 Go conseillé.", "layers", cacheMax));
		rowsPanel.Add(new SettingRow("Ou quand la RAM libre passe sous", "Conseillé pour tes " + RamApi.Gb(totalMB) + " : " + RamApi.DefaultThreshold(totalMB) + " %.", "gauge", threshold));
		rowsPanel.Add(new GroupHeader("Options"));
		rowsPanel.Add(new SwitchRow("Vider aussi les programmes en arrière-plan", "Plus fort. Ton jeu, OBS et TikTok Studio ne sont jamais touchés.", "layers", () => ram.TrimWs, (bool v) =>
		{
			ram.TrimWs = v;
			ram.Save();
		}));
		bool flag = Installer.IsWindows && Installer.RunningInstalled;
		bool startOn = false;
		try
		{
			startOn = flag && AutoStart.Enabled;
		}
		catch
		{
		}
		SwitchRow switchRow = null;
		switchRow = new SwitchRow("Lancer au démarrage de Windows", flag ? "Démarre réduit près de l'horloge, sans fenêtre de confirmation." : "Installe d'abord l'appli avec « Installer sur ce PC » dans Mon PC.", "power", () => startOn, (bool v) =>
		{
			if (v)
			{
				string text = AutoStart.Enable();
				if (text != null)
				{
					Dialog.Show(this, "Impossible", "Le lancement au démarrage n'a pas pu être ajouté : " + text, "warn", "OK");
				}
				else
				{
					startOn = true;
					if (!ram.Auto)
					{
						SetAuto(on: true);
					}
				}
			}
			else
			{
				AutoStart.Disable();
				startOn = false;
			}
		})
		{
			Allowed = flag
		};
		rowsPanel.Add(switchRow);
		rowsPanel.Add(new NoteRow("Bon à savoir : une RAM « pleine » de cache n'est pas un problème en soi. Le nettoyeur sert surtout avec 8 ou 16 Go, ou quand tu joues et streames en même temps. Pour quitter complètement l'appli : clic droit sur son icône près de l'horloge > Quitter.", null, Theme.Muted, plain: true));
		lists["ram"] = rowsPanel;
		return Shell("ram", rowsPanel);
	}

	private Task<string> RunPs(string script, Action<string> onLine)
	{
		Directory.CreateDirectory(DataDir);
		string path = Path.Combine(DataDir, "brawk-opti-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".ps1");
		File.WriteAllText(path, script, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
		StringBuilder all = new StringBuilder();
		TaskCompletionSource<string> tcs = new TaskCompletionSource<string>();
		ProcessStartInfo startInfo = new ProcessStartInfo(PsPath, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + path + "\"")
		{
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};
		Process p = new Process
		{
			StartInfo = startInfo,
			EnableRaisingEvents = true
		};
		DataReceivedEventHandler value = (object s, DataReceivedEventArgs e) =>
		{
			if (e.Data != null)
			{
				lock (all)
				{
					all.AppendLine(e.Data);
				}
				if (onLine != null)
				{
					onLine(e.Data);
				}
			}
		};
		p.OutputDataReceived += value;
		p.ErrorDataReceived += value;
		p.Exited += (object s, EventArgs e) =>
		{
			try
			{
				p.WaitForExit();
			}
			catch
			{
			}
			try
			{
				File.Delete(path);
			}
			catch
			{
			}
			lock (all)
			{
				tcs.TrySetResult(all.ToString());
			}
		};
		try
		{
			p.Start();
			p.BeginOutputReadLine();
			p.BeginErrorReadLine();
		}
		catch (Exception ex)
		{
			try
			{
				File.Delete(path);
			}
			catch
			{
			}
			tcs.TrySetResult("@@ERREUR@@ " + ex.Message);
		}
		return tcs.Task;
	}

	private void Log(string line)
	{
		if (!line.StartsWith("@@") && !IsDisposed)
		{
			BeginInvoke((Action)(() =>
			{
				Color selectionColor = (line.StartsWith(">> ") ? Theme.Accent : ((line.Contains("Échec") || line.Contains("Exception")) ? Theme.Adv : (line.Contains("Menace") ? Theme.Warn : (line.StartsWith("   ") ? Theme.Muted : Theme.Text))));
				log.SelectionStart = log.TextLength;
				log.SelectionColor = selectionColor;
				log.AppendText(line + Environment.NewLine);
				log.ScrollToCaret();
			}));
		}
	}

	private async Task Rescan()
	{
		if (!busy)
		{
			SetBusy(b: true);
			headers["pc"].Sub = "Analyse en cours…";
			engine.Analysis = null;
			RebuildPc();
			lists["pc"].Relayout();
			string fake = Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_SCAN");
			string output;
			if (!string.IsNullOrEmpty(fake) && File.Exists(fake))
			{
				await Task.Delay(1200);
				output = "@@JSON@@" + File.ReadAllText(fake, Encoding.UTF8);
			}
			else
			{
				output = await RunPs(engine.Cat.Scan, null);
			}
			try
			{
				engine.Analysis = Engine.DecodeScanOutput(output);
				headers["pc"].Sub = "Analyse terminée à " + DateTime.Now.ToString("HH:mm");
			}
			catch (Exception ex)
			{
				engine.Analysis = null;
				headers["pc"].Sub = "L'analyse a échoué : " + ex.Message;
			}
			engine.BuildItems();
			engine.ApplyPreset((engine.Analysis != null) ? "best" : "reco");
			actionBar.Active = ((engine.Analysis != null) ? "best" : "reco");
			if (!streamPicked && engine.Analysis != null)
			{
				Engine.StreamInfo streamInfo = engine.Stream();
				MainForm mainForm = this;
				string sec;
				if (streamInfo.ObsFound && streamInfo.TtFound)
				{
					sec = "dual";
				}
				else
				{
					sec = (streamInfo.TtFound ? "tiktok" : "obs");
				}
				mainForm.SetStream(sec, byUser: false);
			}
			busy = false;
			dash.SetScanning(on: false);
			RebuildLists();
			SetBusy(b: false);
		}
	}

	private void SetStream(string sec, bool byUser)
	{
		if (byUser)
		{
			streamPicked = true;
		}
		if (!(sec == streamSec) || !(streamTabs.Selected == sec))
		{
			streamSec = sec;
			streamTabs.Selected = sec;
			RowsPanel rowsPanel = lists["stream"];
			rowsPanel.Clear();
			AddSection(rowsPanel, streamSec, single: true);
			rowsPanel.Relayout();
			RefreshSummary();
		}
	}

	private void RebuildScan()
	{
		RowsPanel rowsPanel = lists["scan"];
		rowsPanel.Clear();
		if (upd != null)
		{
			_ = upd.Count;
		}
		hero.Found = ((upd != null) ? upd.All.Count((UpdInfo u) => u.Row.Checked && !u.Row.Done) : 0);
		hero.CanInstall = !busy && !updInstalling;
		if (hero.State == ScanHero.St.Scanning)
		{
			hero.Head = "Analyse complète du PC";
			hero.Sub = "Je fais l'inventaire de ton PC et je cherche les mises à jour. La recherche sur Windows Update peut prendre une à deux minutes.";
		}
		else if (hero.State == ScanHero.St.Done && upd != null)
		{
			int num = upd.All.Count((UpdInfo u) => !u.Row.Done);
			hero.Head = ((num == 0) ? "Ton PC est à jour" : (num + ((num > 1) ? " mises à jour disponibles" : " mise à jour disponible")));
			hero.Sub = ((num == 0) ? "Windows, les pilotes et tes logiciels sont tous à jour." : "Tout est coché : décoche ce que tu ne veux pas, puis clique sur « Tout mettre à jour ». Un point de restauration est créé avant.");
		}
		rowsPanel.Add(hero);
		if (upd == null)
		{
			rowsPanel.Relayout();
			return;
		}
		autoRowUpd = new SwitchRow("Tout installer automatiquement après l'analyse", "Dès qu'une analyse trouve des mises à jour, elles s'installent toutes seules, sans te demander.", "bolt", () => autoUpd, (bool v) =>
		{
			autoUpd = v;
			try
			{
				Directory.CreateDirectory(DataDir);
				File.WriteAllText(AutoUpdFile, v ? "1" : "0");
			}
			catch
			{
			}
		});
		rowsPanel.Add(autoRowUpd);
		bool flag = upd.Err.Any((string e) => e.StartsWith("wu"));
		AddUpdGroup(rowsPanel, "Mises à jour de Windows", upd.Win, flag ? "Windows Update n'a pas répondu. Réessaie dans quelques minutes, ou ouvre Paramètres > Windows Update." : "Windows est à jour.", flag);
		AddUpdGroup(rowsPanel, "Pilotes", upd.Drv, flag ? "Impossible de vérifier les pilotes sans Windows Update." : "Aucun nouveau pilote proposé par Windows Update.", flag);
		if (upd.Bad.Count > 0)
		{
			rowsPanel.Add(new NoteRow(((upd.Bad.Count > 1) ? (upd.Bad.Count + " périphériques ont un problème de pilote : ") : "Un périphérique a un problème de pilote : ") + string.Join(", ", upd.Bad.Take(6)) + ((upd.Bad.Count > 6) ? "…" : "") + ". S'il n'y a pas de pilote ci-dessus, va sur le site du fabricant.", "alert", Theme.Warn));
		}
		Item item = engine.Items.FirstOrDefault((Item i) => i.Id == "drv-gpu");
		if (item != null)
		{
			rowsPanel.Add(new NoteRow("Carte graphique : " + item.Meta + ". " + (item.Done ? "Ton pilote est récent." : ("Les pilotes NVIDIA, AMD et Intel les plus récents ne passent pas par Windows Update : coche « " + item.Label + " » dans l'onglet Mises à jour pour ouvrir la page officielle.")), item.Done ? "check" : "gpu", item.Done ? Theme.Safe : Theme.Info));
		}
		AddUpdGroup(rowsPanel, "Logiciels", upd.Apps, upd.Winget ? "Tes logiciels sont à jour." : "winget n'est pas installé : installe « Programme d'installation d'application » depuis le Microsoft Store pour mettre tes logiciels à jour d'un coup.", !upd.Winget);
		if (upd.Inv.Count > 0)
		{
			rowsPanel.Add(new GroupHeader("Ton PC en détail"));
			rowsPanel.Add(new InfoGrid(upd.Inv));
		}
		rowsPanel.Relayout();
		RefreshSummary();
	}

	private void AddUpdGroup(RowsPanel l, string title, List<UpdInfo> list, string empty, bool warn)
	{
		l.Add(new GroupHeader(title + ((list.Count > 0) ? (" · " + list.Count) : "")));
		if (list.Count == 0)
		{
			l.Add(new NoteRow(empty, warn ? "alert" : "check", warn ? Theme.Warn : Theme.Safe));
			return;
		}
		foreach (UpdInfo item in list)
		{
			ItemRow itemRow = new ItemRow(item.Row);
			itemRow.Toggled += () =>
			{
				hero.Found = upd.All.Count((UpdInfo x) => x.Row.Checked && !x.Row.Done);
				hero.Invalidate();
				RefreshSummary();
			};
			l.Add(itemRow);
		}
	}

	private async Task RunFullScan()
	{
		if (updScanning || updInstalling)
		{
			return;
		}
		updScanning = true;
		hero.Step = 0;
		for (int i = 0; i < 3; i++)
		{
			hero.StepRes[i] = null;
		}
		hero.State = ScanHero.St.Scanning;
		upd = null;
		RebuildScan();
		Task cfg = (busy ? Task.FromResult(0) : Rescan());
		string fake = Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_UPD");
		string output;
		if (!string.IsNullOrEmpty(fake) && File.Exists(fake))
		{
			await Task.Delay(900);
			hero.Step = 1;
			hero.Invalidate();
			await Task.Delay(1400);
			hero.StepRes[1] = "4 mises à jour, 2 pilotes";
			hero.Step = 2;
			hero.Invalidate();
			await Task.Delay(900);
			output = "@@JSON@@" + File.ReadAllText(fake, Encoding.UTF8);
		}
		else
		{
			output = await RunPs(UpdScan.Script, (string line) =>
			{
				if (!IsDisposed)
				{
					if (line.StartsWith("@@STEP@@"))
					{
						int k = Array.IndexOf(StepKeys, line.Substring(8).Trim());
						if (k >= 0)
						{
							BeginInvoke((Action)(() =>
							{
								hero.Step = k;
								hero.Invalidate();
							}));
						}
					}
					else if (line.StartsWith("@@COUNT@@wu|"))
					{
						string[] p = line.Substring(12).Split('|');
						if (p.Length == 2)
						{
							BeginInvoke((Action)(() =>
							{
								hero.StepRes[1] = p[0] + " mise(s) à jour, " + p[1] + " pilote(s)";
								hero.Invalidate();
							}));
						}
					}
				}
			});
		}
		UpdResult res = null;
		string err = null;
		try
		{
			res = UpdScan.Parse(output);
		}
		catch (Exception ex)
		{
			err = ex.Message;
		}
		await cfg;
		updScanning = false;
		upd = res;
		if (res == null)
		{
			hero.State = ScanHero.St.Idle;
			RebuildScan();
			hero.Head = "L'analyse a échoué";
			hero.Sub = "Erreur : " + err + ". Clique sur « Analyser tout » pour réessayer.";
			hero.Invalidate();
			return;
		}
		hero.Step = 3;
		hero.StepRes[0] = res.Inv.Count + " infos relevées";
		hero.StepRes[1] = (res.Err.Any((string e) => e.StartsWith("wu")) ? "pas de réponse" : (res.Win.Count + " mise(s) à jour, " + res.Drv.Count + " pilote(s)"));
		hero.StepRes[2] = (res.Winget ? (res.Apps.Count + " logiciel(s)") : "winget absent");
		hero.State = ScanHero.St.Done;
		RebuildScan();
		if (autoUpd && res.Count > 0)
		{
			await InstallUpdates(auto: true);
		}
	}

	private async Task InstallUpdates(bool auto)
	{
		if (upd == null || updInstalling || updScanning)
		{
			return;
		}
		List<UpdInfo> list = upd.All.Where((UpdInfo updInfo) => updInfo.Row.Checked && !updInfo.Row.Done).ToList();
		if (list.Count == 0)
		{
			return;
		}
		if (busy)
		{
			Dialog.Show(this, "Patiente un peu", "Une autre action est en cours. Relance les mises à jour quand elle sera finie.", "info", "OK");
			return;
		}
		if (!auto)
		{
			StringBuilder stringBuilder = new StringBuilder("Un point de restauration est créé d'abord. Garde le PC allumé pendant l'installation.");
			int num = Enumerable.Count(list, (UpdInfo updInfo) => updInfo.Kind != "app");
			int num2 = Enumerable.Count(list, (UpdInfo updInfo) => updInfo.Kind == "app");
			if (num > 0)
			{
				stringBuilder.Append("\n\nWindows Update peut prendre plusieurs minutes et demandera sûrement de redémarrer à la fin.");
			}
			if (num2 > 0)
			{
				stringBuilder.Append("\n\nLes logiciels mis à jour se ferment pendant leur mise à jour : enregistre ton travail.");
			}
			if (Dialog.Show(this, "Installer " + list.Count + ((list.Count > 1) ? " mises à jour ?" : " mise à jour ?"), stringBuilder.ToString(), "question", "Tout installer", "Annuler") != 0)
			{
				return;
			}
		}
		updInstalling = true;
		SetBusy(b: true);
		hero.InstTotal = list.Count;
		hero.InstDone = 0;
		hero.State = ScanHero.St.Installing;
		hero.Head = "Installation des mises à jour…";
		hero.Sub = "Création du point de restauration…";
		hero.CanInstall = false;
		hero.Invalidate();
		log.Clear();
		int ok = 0;
		int ko = 0;
		Action<string, bool> mark = (string id, bool good) =>
		{
			UpdInfo updInfo = list.FirstOrDefault((UpdInfo x) => x.Id == id);
			if (updInfo != null && !updInfo.Row.Done && !(updInfo.Row.RiskLabel == "Échec"))
			{
				if (good)
				{
					updInfo.Row.Done = true;
					updInfo.Row.DoneLabel = "Installé";
					updInfo.Row.Checked = false;
					ok++;
				}
				else
				{
					updInfo.Row.RiskLabel = "Échec";
					updInfo.Row.Risk = "adv";
					ko++;
				}
				hero.InstDone = ok + ko;
				hero.Invalidate();
				RefreshChecks();
			}
		};
		Action<string> onLine = (string line) =>
		{
			Log(line);
			if (!IsDisposed)
			{
				if (line.StartsWith("@@UPD@@"))
				{
					string[] p = line.Substring(7).Split('|');
					if (p.Length == 2)
					{
						BeginInvoke((Action)(() =>
						{
							mark(p[0], p[1].Trim() == "ok");
						}));
					}
				}
				else if (line.StartsWith("   [") || line.StartsWith("   Mise à jour : ") || line.StartsWith(">> "))
				{
					string t = (line.StartsWith(">> ") ? line.Substring(3) : line.Trim());
					BeginInvoke((Action)(() =>
					{
						hero.Sub = t;
						hero.Invalidate();
					}));
				}
			}
		};
		string text;
		if (Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_UPD") != null)
		{
			foreach (UpdInfo u in list)
			{
				await Task.Delay(500);
				hero.Sub = "Installation : " + u.Title;
				mark(u.Id, arg2: true);
			}
			text = "@@DONE@@";
		}
		else
		{
			text = await RunPs(UpdScan.InstallScript(engine, list, withRestore: true), onLine);
			if (text.Contains("@@NORESTORE@@") && (auto || Dialog.Show(this, "Pas de point de restauration", "Windows n'a pas pu le créer (la protection du système est peut-être désactivée, ou un point a déjà été créé il y a peu). Continuer sans ?", "warn", "Continuer", "Arrêter") == 0))
			{
				text = await RunPs(UpdScan.InstallScript(engine, list, withRestore: false), onLine);
			}
		}
		updInstalling = false;
		SetBusy(b: false);
		hero.State = ScanHero.St.Done;
		RebuildScan();
		if (ko > 0)
		{
			hero.Head = ok + " installée(s), " + ko + " en échec";
			hero.Sub = "Le détail est dans le Journal. Tu peux relancer celles en échec plus tard, ou passer par Paramètres > Windows Update.";
			hero.Invalidate();
		}
		if (!text.Contains("@@DONE@@") && !text.Contains("@@NORESTORE@@"))
		{
			Dialog.Show(this, "Arrêté avant la fin", "L'installation s'est arrêtée avant la fin. Regarde le Journal pour voir où.", "warn", "OK");
		}
		else if (text.Contains("@@REBOOT@@"))
		{
			if (Dialog.Show(this, "Redémarrage nécessaire", ok + " mise(s) à jour installée(s). Windows doit redémarrer pour finir. Redémarrer maintenant ?", "safe", "Redémarrer maintenant", "Plus tard") == 0)
			{
				try
				{
					Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5")
					{
						CreateNoWindow = true,
						UseShellExecute = false
					});
				}
				catch
				{
				}
			}
		}
		else if (!auto)
		{
			Dialog.Show(this, "Mises à jour terminées", ok + " mise(s) à jour installée(s)" + ((ko > 0) ? (", " + ko + " en échec (détail dans le Journal).") : "."), (ko > 0) ? "warn" : "safe", "OK");
		}
	}

	private async Task CheckUpdates(bool manual)
	{
		if (checkingUpd)
		{
			return;
		}
		checkingUpd = true;
		string fakeVer = Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_NEWVER");
		Updater.Info info;
		if (!string.IsNullOrEmpty(fakeVer))
		{
			await Task.Delay(300);
			info = new Updater.Info
			{
				V = new Version(fakeVer),
				Title = "Nouvelle version",
				Notes = ((engine.Cat.Changelog.Count > 0) ? engine.Cat.Changelog[0].Items.Select((string[] i) => i[1]).Take(3).ToList() : new List<string>())
			};
		}
		else
		{
			info = await Updater.Check();
		}
		checkingUpd = false;
		if (info == null)
		{
			if (manual)
			{
				Dialog.Show(this, "Tu es à jour", "Tu as la dernière version de Brawk Opti (" + Updater.Current.ToString(3) + ").", "safe", "OK");
			}
		}
		else
		{
			if (!manual && declinedUpd == info.V.ToString(3))
			{
				return;
			}
			if (!Visible && tray != null)
			{
				pendingUpd = info;
				try
				{
					tray.ShowBalloonTip(8000, "Nouvelle mise à jour de Brawk Opti", "La version " + info.V.ToString(3) + " est disponible. Clique ici pour l'installer.", ToolTipIcon.Info);
					return;
				}
				catch
				{
					return;
				}
			}
			PromptUpdate(info);
		}
	}

	private void PromptUpdate(Updater.Info info)
	{
		if (promptingUpd)
		{
			return;
		}
		promptingUpd = true;
		StringBuilder stringBuilder = new StringBuilder("Brawk Opti " + info.V.ToString(3) + " est disponible (tu as la " + Updater.Current.ToString(3) + ").");
		if (!string.IsNullOrEmpty(info.Title))
		{
			stringBuilder.Append(" " + info.Title + ".");
		}
		foreach (string item in info.Notes.Take(3))
		{
			stringBuilder.Append("\n\n•  " + ((item.Length > 170) ? (item.Substring(0, 167) + "…") : item));
		}
		stringBuilder.Append("\n\nVeux-tu l'installer maintenant ? L'appli se fermera et se rouvrira toute seule.");
		int num = Dialog.Show(this, "Nouvelle mise à jour", stringBuilder.ToString(), "question", "Oui, installer", "Non");
		promptingUpd = false;
		if (num != 0)
		{
			declinedUpd = info.V.ToString(3);
		}
		else
		{
			DoSelfUpdate(info);
		}
	}

	private async Task DoSelfUpdate(Updater.Info info)
	{
		if (busy)
		{
			Dialog.Show(this, "Patiente un peu", "Une action est en cours. Termine-la, puis clique sur « Rechercher une mise à jour » dans Nouveautés.", "info", "OK");
		}
		else
		{
			if (Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_NEWVER") != null)
			{
				return;
			}
			SetBusy(b: true);
			actionBar.Visible = true;
			string label = "Téléchargement de Brawk Opti " + info.V.ToString(3) + "… ";
			actionBar.BusyText = label + "0 %";
			actionBar.Invalidate();
			try
			{
				string path = await Updater.Download(info, (int pct) =>
				{
					if (!IsDisposed)
					{
						BeginInvoke((Action)(() =>
						{
							actionBar.BusyText = label + pct + " %";
							actionBar.Invalidate();
						}));
					}
				});
				actionBar.BusyText = "Installation de la mise à jour…";
				actionBar.Invalidate();
				if (!Updater.Launch(path))
				{
					throw new Exception("impossible de lancer la nouvelle version.");
				}
				quitting = true;
				if (tray != null)
				{
					tray.Visible = false;
				}
				Close();
				Application.Exit();
			}
			catch (Exception ex)
			{
				SetBusy(b: false);
				actionBar.BusyText = "Application en cours…";
				ShowPage(current);
				Dialog.Show(this, "Mise à jour impossible", "Le téléchargement a échoué : " + ex.Message + "\n\nTu peux aussi la télécharger sur optimiseur.brawk-cards.com.", "warn", "OK");
			}
		}
	}

	private void ShowWhatsNew()
	{
		string cur = Updater.Current.ToString(3);
		string text = null;
		string path = Path.Combine(DataDir, "version.txt");
		try
		{
			if (File.Exists(path))
			{
				text = File.ReadAllText(path).Trim();
			}
			Directory.CreateDirectory(DataDir);
			File.WriteAllText(path, cur);
		}
		catch
		{
		}
		if (text == null || text == cur || !Version.TryParse(text, out var result) || result >= Updater.Current)
		{
			return;
		}
		Release release = engine.Cat.Changelog.FirstOrDefault((Release r) => r.V == cur);
		if (release == null)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder("Tu as maintenant la version " + cur + " : " + release.Title.ToLowerInvariant() + ".");
		foreach (string[] item in release.Items.Where((string[] i) => i[0] != "Site").Take(3))
		{
			stringBuilder.Append("\n\n•  " + item[1]);
		}
		if (Dialog.Show(this, "Brawk Opti est à jour", stringBuilder.ToString(), "safe", "Voir les nouveautés", "OK") == 0)
		{
			ShowPage("news");
		}
	}

	private async Task RunOnly(string title, params string[] ids)
	{
		if (!busy)
		{
			bool flag = ids.Contains("def-full");
			string text = (flag ? "Elle dure de 30 minutes à 2 heures et le PC peut ramer pendant ce temps. Ce qui est trouvé est supprimé ou mis en quarantaine." : "Elle prend 2 à 10 minutes. Ce qui est trouvé est supprimé ou mis en quarantaine.");
			if (Dialog.Show(this, flag ? "Lancer l'analyse complète ?" : "Lancer l'analyse rapide ?", text, "question", "Lancer", "Annuler") == 0)
			{
				SetBusy(b: true);
				actionBar.BusyText = "Analyse antivirus…";
				log.Clear();
				ShowPage("log");
				string text2 = await RunPs(engine.BuildScriptFor(ids), Log);
				SetBusy(b: false);
				actionBar.BusyText = "Application en cours…";
				bool flag2 = text2.Contains("@@DONE@@");
				Dialog.Show(this, flag2 ? (title + " terminée") : (title + " interrompue"), flag2 ? "Le détail est dans le Journal." : "Regarde le Journal pour voir où ça s'est arrêté.", flag2 ? "safe" : "warn", "OK");
				await Rescan();
			}
		}
	}

	private async Task Apply()
	{
		List<Item> list = (from i in engine.Chosen()
			where i.Id != "restore"
			select i).ToList();
		if (busy || list.Count == 0)
		{
			return;
		}
		int num = Enumerable.Count(list, (Item i) => i.Sec == "apps" || (i.Sec == "secu" && i.Group == "prog"));
		int num2 = Enumerable.Count(list, (Item i) => i.Sec == "secu" && i.Group == "file");
		StringBuilder stringBuilder = new StringBuilder("Un point de restauration est créé d'abord : tu pourras tout annuler.");
		if (num > 0)
		{
			stringBuilder.Append("\n\n" + num + " programme(s) seront désinstallés. Certains désinstalleurs ouvrent leur propre fenêtre : clique sur Suivant ou Désinstaller.");
		}
		if (num2 > 0)
		{
			stringBuilder.Append("\n\n" + num2 + " fichier(s) ou dossier(s) suspects seront supprimés définitivement.");
		}
		if (list.Any((Item i) => i.Id == "def-full"))
		{
			stringBuilder.Append("\n\nL'analyse antivirus complète peut durer jusqu'à 2 heures.");
		}
		else if (list.Any((Item i) => i.Id == "def-quick"))
		{
			stringBuilder.Append("\n\nL'analyse antivirus rapide prend 2 à 10 minutes.");
		}
		if (list.Any((Item i) => Engine.StreamSecs.Contains(i.Sec)))
		{
			stringBuilder.Append("\n\nFerme OBS et TikTok LIVE Studio avant de continuer.");
		}
		if (list.Any((Item i) => i.Sec == "bios" && i.Id != "bios-reboot"))
		{
			stringBuilder.Append("\n\nLes réglages BIOS cochés ne peuvent pas se faire depuis Windows : ils sont ajoutés à « BIOS-a-faire.txt » sur ton Bureau, avec les menus à ouvrir.");
		}
		if (list.Any((Item i) => i.Id == "winget-all"))
		{
			stringBuilder.Append("\n\nLa mise à jour de tous tes programmes peut prendre plusieurs minutes.");
		}
		if (Dialog.Show(this, "Appliquer " + list.Count + " actions ?", stringBuilder.ToString(), "question", "Appliquer", "Annuler") != 0)
		{
			return;
		}
		SetBusy(b: true);
		log.Clear();
		ShowPage("log");
		string text = await RunPs(engine.BuildScript(), Log);
		if (text.Contains("@@NORESTORE@@"))
		{
			if (Dialog.Show(this, "Pas de point de restauration", "Windows n'a pas pu le créer (la protection du système est peut-être désactivée, ou un point a déjà été créé il y a peu). Continuer sans ?", "warn", "Continuer", "Arrêter") != 0)
			{
				SetBusy(b: false);
				return;
			}
			text = await RunPs(engine.BuildScript(withRestore: false), Log);
		}
		SetBusy(b: false);
		if (text.Contains("@@DONE@@") && text.Contains("@@BIOS@@"))
		{
			if (Dialog.Show(this, "Terminé !", "Ta liste « BIOS-a-faire.txt » est sur ton Bureau (et ouverte dans le Bloc-notes : prends-la en photo avec ton téléphone). Redémarrer maintenant directement dans le BIOS ?", "bios", "Redémarrer dans le BIOS", "Plus tard") == 0)
			{
				try
				{
					Process.Start(new ProcessStartInfo("shutdown.exe", "/r /fw /t 5")
					{
						CreateNoWindow = true,
						UseShellExecute = false
					});
					return;
				}
				catch
				{
					return;
				}
			}
			await Rescan();
		}
		else if (text.Contains("@@DONE@@"))
		{
			if (Dialog.Show(this, "Terminé !", "Le journal complet est aussi sur ton Bureau (brawk-opti.log). Certains réglages ne s'appliquent qu'après un redémarrage.", "safe", "Redémarrer maintenant", "Plus tard") == 0)
			{
				try
				{
					Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5")
					{
						CreateNoWindow = true,
						UseShellExecute = false
					});
					return;
				}
				catch
				{
					return;
				}
			}
			await Rescan();
		}
		else
		{
			Dialog.Show(this, "Arrêté avant la fin", "Le script s'est arrêté avant la fin. Regarde le Journal pour voir où.", "warn", "OK");
		}
	}
}
