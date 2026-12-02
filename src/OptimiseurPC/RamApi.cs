using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace OptimiseurPC;

public static class RamApi
{
	[StructLayout(LayoutKind.Sequential)]
	private class MEMORYSTATUSEX
	{
		public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	private struct TOKEN_PRIVILEGES
	{
		public int Count;

		public long Luid;

		public int Attr;
	}

	public class Result
	{
		public double FreedMB;

		public int Trimmed;

		public string Error;

		public RamInfo After;
	}

	private const int SystemMemoryListInformation = 80;

	private const int MemoryFlushModifiedList = 3;

	private const int MemoryPurgeStandbyList = 4;

	private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"System", "Idle", "Registry", "Memory Compression", "smss", "csrss", "wininit", "winlogon", "services", "lsass",
		"dwm", "audiodg", "fontdrvhost", "MsMpEng", "NisSrv", "obs64", "obs32", "TikTok LIVE Studio", "TikTokLIVEStudio", "BrawkOpti"
	};

	public static bool Fake
	{
		get
		{
			if (Environment.GetEnvironmentVariable("BRAWK_OPTI_FAKE_SCAN") != null)
			{
				return !Installer.IsWindows;
			}
			return false;
		}
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GlobalMemoryStatusEx([In][Out] MEMORYSTATUSEX m);

	[DllImport("ntdll.dll")]
	private static extern int NtQuerySystemInformation(int cls, IntPtr buf, int len, out int ret);

	[DllImport("ntdll.dll")]
	private static extern int NtSetSystemInformation(int cls, ref int cmd, int len);

	[DllImport("psapi.dll")]
	private static extern bool EmptyWorkingSet(IntPtr h);

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetCurrentProcess();

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(IntPtr h);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool OpenProcessToken(IntPtr h, uint access, out IntPtr tok);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool LookupPrivilegeValue(string sys, string name, out long luid);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool AdjustTokenPrivileges(IntPtr tok, bool disableAll, ref TOKEN_PRIVILEGES n, int len, IntPtr prev, IntPtr retLen);

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

	public static RamInfo Query()
	{
		RamInfo ramInfo = new RamInfo();
		if (Fake)
		{
			ramInfo.TotalMB = 32604.0;
			ramInfo.AvailMB = 20900.0;
			ramInfo.FreeMB = 6150.0;
			ramInfo.StandbyMB = 14750.0;
			ramInfo.ModifiedMB = 320.0;
			ramInfo.ListOk = true;
			return ramInfo;
		}
		try
		{
			MEMORYSTATUSEX mEMORYSTATUSEX = new MEMORYSTATUSEX();
			if (GlobalMemoryStatusEx(mEMORYSTATUSEX))
			{
				ramInfo.TotalMB = (double)mEMORYSTATUSEX.ullTotalPhys / 1048576.0;
				ramInfo.AvailMB = (double)mEMORYSTATUSEX.ullAvailPhys / 1048576.0;
			}
		}
		catch
		{
		}
		ramInfo.FreeMB = ramInfo.AvailMB;
		try
		{
			int num = 22 * IntPtr.Size;
			IntPtr buf = Marshal.AllocHGlobal(num);
			try
			{
				if (NtQuerySystemInformation(80, buf, num, out var _) == 0)
				{
					Func<int, double> func = (int i) => (IntPtr.Size == 8) ? Marshal.ReadInt64(buf, i * 8) : ((uint)Marshal.ReadInt32(buf, i * 4));
					double num2 = 1.0 / 256.0;
					double num3 = 0.0;
					for (int num4 = 5; num4 <= 12; num4++)
					{
						num3 += func(num4);
					}
					ramInfo.FreeMB = (func(0) + func(1)) * num2;
					ramInfo.StandbyMB = num3 * num2;
					ramInfo.ModifiedMB = func(2) * num2;
					ramInfo.ListOk = true;
				}
			}
			finally
			{
				Marshal.FreeHGlobal(buf);
			}
		}
		catch
		{
		}
		return ramInfo;
	}

	private static bool EnablePrivilege(string name)
	{
		try
		{
			if (!OpenProcessToken(GetCurrentProcess(), 40u, out var tok))
			{
				return false;
			}
			try
			{
				TOKEN_PRIVILEGES n = new TOKEN_PRIVILEGES
				{
					Count = 1,
					Attr = 2
				};
				if (!LookupPrivilegeValue(null, name, out n.Luid))
				{
					return false;
				}
				return AdjustTokenPrivileges(tok, disableAll: false, ref n, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0;
			}
			finally
			{
				CloseHandle(tok);
			}
		}
		catch
		{
			return false;
		}
	}

	private static int TrimWorkingSets()
	{
		EnablePrivilege("SeDebugPrivilege");
		int pid = 0;
		try
		{
			GetWindowThreadProcessId(GetForegroundWindow(), out pid);
		}
		catch
		{
		}
		int id = Process.GetCurrentProcess().Id;
		int num = 0;
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				if (process.Id == id || process.Id == pid || process.Id <= 4 || Protected.Contains(process.ProcessName) || process.ProcessName.StartsWith("TikTok", StringComparison.OrdinalIgnoreCase) || process.WorkingSet64 < 52428800)
				{
					continue;
				}
				IntPtr intPtr = OpenProcess(4352u, inherit: false, process.Id);
				if (intPtr == IntPtr.Zero)
				{
					continue;
				}
				try
				{
					if (EmptyWorkingSet(intPtr))
					{
						num++;
					}
				}
				finally
				{
					CloseHandle(intPtr);
				}
			}
			catch
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		return num;
	}

	public static Result Clean(bool trimWs)
	{
		Result result = new Result();
		if (Fake)
		{
			result.FreedMB = 9850.0;
			result.After = Query();
			return result;
		}
		RamInfo ramInfo = Query();
		try
		{
			if (trimWs)
			{
				result.Trimmed = TrimWorkingSets();
			}
			EnablePrivilege("SeProfileSingleProcessPrivilege");
			int cmd = 3;
			NtSetSystemInformation(80, ref cmd, 4);
			int cmd2 = 4;
			int num = NtSetSystemInformation(80, ref cmd2, 4);
			if (num != 0)
			{
				result.Error = "Windows a refusé le nettoyage (code 0x" + num.ToString("X8") + "). Lance l'appli en administrateur.";
			}
		}
		catch (Exception ex)
		{
			result.Error = ex.Message;
		}
		result.After = Query();
		result.FreedMB = Math.Max(0.0, result.After.FreeMB - ramInfo.FreeMB);
		return result;
	}

	public static int DefaultThreshold(double totalMB)
	{
		double num = totalMB / 1024.0;
		if (!(num <= 8.5))
		{
			if (!(num <= 16.5))
			{
				if (!(num <= 32.5))
				{
					return 15;
				}
				return 20;
			}
			return 25;
		}
		return 30;
	}

	public static string Gb(double mb)
	{
		if (!(mb >= 1024.0))
		{
			return Math.Round(mb).ToString(CultureInfo.InvariantCulture) + " Mo";
		}
		return (mb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " Go";
	}
}
