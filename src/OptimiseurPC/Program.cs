using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace OptimiseurPC;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		if (args.Length != 0 && args[0].Equals("/uninstall", StringComparison.OrdinalIgnoreCase))
		{
			Installer.Uninstall();
			return;
		}
		if (args.Length != 0 && args[0].Equals("/selfupdate", StringComparison.OrdinalIgnoreCase))
		{
			Updater.FinishSelfUpdate((args.Length > 1) ? args[1] : "");
			return;
		}
		if (args.Length != 0 && args[0].Equals("/gaming-selftest", StringComparison.OrdinalIgnoreCase))
		{
			Environment.Exit(GamingMode.SelfTest((args.Length > 1) ? args[1] : "gaming-selftest.txt"));
			return;
		}
		if (args.Length > 2 && args[0].Equals("/shot", StringComparison.OrdinalIgnoreCase))
		{
			MainForm.ShotPage = args[1];
			MainForm.ShotFile = args[2];
			Application.Run(new MainForm(hidden: false));
			return;
		}
		for (int i = 0; i + 1 < args.Length; i++)
		{
			if (args[i].Equals("/page", StringComparison.OrdinalIgnoreCase))
			{
				MainForm.StartPage = args[i + 1];
			}
		}
		bool flag = args.Any((string a) => a.Equals("/tray", StringComparison.OrdinalIgnoreCase));
		bool createdNew = true;
		Mutex obj = null;
		try
		{
			obj = new Mutex(initiallyOwned: true, "Local\\BrawkOpti.Instance", out createdNew);
		}
		catch
		{
		}
		if (!createdNew)
		{
			if (!flag)
			{
				MainForm.SignalShow();
			}
		}
		else if (flag || Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_SCAN") != null || !Installer.OfferAtStartup())
		{
			Application.ThreadException += (object s, ThreadExceptionEventArgs e) =>
			{
				Dialog.Show(null, "Oups, une erreur", e.Exception.Message, "error", "OK");
			};
			Application.Run(new MainForm(flag));
			GC.KeepAlive(obj);
		}
	}
}
