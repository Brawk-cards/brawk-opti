using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace OptimiseurPC;

public static class AutoStart
{
	private const string TaskName = "Brawk Opti";

	public static bool Enabled
	{
		get
		{
			if (Installer.IsWindows)
			{
				return Schtasks("/Query /TN \"Brawk Opti\"") == 0;
			}
			return false;
		}
	}

	private static int Schtasks(string args)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("schtasks.exe", args)
			{
				CreateNoWindow = true,
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			process.StandardOutput.ReadToEnd();
			process.StandardError.ReadToEnd();
			process.WaitForExit(15000);
			return process.ExitCode;
		}
		catch
		{
			return -1;
		}
	}

	private static string X(string s)
	{
		return SecurityElement.Escape(s);
	}

	public static string Enable()
	{
		if (!Installer.IsWindows)
		{
			return "Windows seulement.";
		}
		string s = "";
		try
		{
			s = WindowsIdentity.GetCurrent().Name;
		}
		catch
		{
		}
		string contents = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Description>Brawk Opti : nettoyeur de RAM, démarre réduit près de l'horloge.</Description></RegistrationInfo><Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + X(s) + "</UserId><Delay>PT20S</Delay></LogonTrigger></Triggers><Principals><Principal id=\"Author\"><UserId>" + X(s) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals><Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>7</Priority><Enabled>true</Enabled></Settings><Actions Context=\"Author\"><Exec><Command>" + X(Installer.InstalledExe) + "</Command><Arguments>/tray</Arguments></Exec></Actions></Task>";
		string text = Path.Combine(Path.GetTempPath(), "brawk-opti-tache.xml");
		try
		{
			File.WriteAllText(text, contents, Encoding.Unicode);
			int num = Schtasks("/Create /TN \"Brawk Opti\" /XML \"" + text + "\" /F");
			return (num == 0) ? null : ("schtasks a renvoyé le code " + num + ".");
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch
			{
			}
		}
	}

	public static void Disable()
	{
		if (Installer.IsWindows)
		{
			Schtasks("/Delete /TN \"Brawk Opti\" /F");
		}
	}
}
