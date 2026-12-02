using System;
using System.IO;

namespace OptimiseurPC;

public class RamSettings
{
	public bool Auto;

	public bool TrimWs;

	public bool BalloonShown;

	public int Interval = 60;

	public int Threshold;

	public int MinStandbyMB = 512;

	public int CacheMaxMB = 1024;

	private static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BrawkOpti", "ram.ini");

	public static RamSettings Load(double totalMB)
	{
		RamSettings ramSettings = new RamSettings
		{
			Threshold = RamApi.DefaultThreshold(totalMB)
		};
		try
		{
			if (!File.Exists(FilePath))
			{
				return ramSettings;
			}
			string[] array = File.ReadAllLines(FilePath);
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string text2 = text.Substring(0, num).Trim();
				string text3 = text.Substring(num + 1).Trim();
				int result;
				switch (text2)
				{
				case "auto":
					ramSettings.Auto = text3 == "1";
					continue;
				case "trim":
					ramSettings.TrimWs = text3 == "1";
					continue;
				case "balloon":
					ramSettings.BalloonShown = text3 == "1";
					continue;
				case "interval":
					if (int.TryParse(text3, out result))
					{
						ramSettings.Interval = Math.Max(5, Math.Min(3600, result));
						continue;
					}
					break;
				}
				if (text2 == "threshold" && int.TryParse(text3, out result))
				{
					ramSettings.Threshold = Math.Max(5, Math.Min(60, result));
				}
				else if (text2 == "cachemax" && int.TryParse(text3, out result))
				{
					ramSettings.CacheMaxMB = Math.Max(256, Math.Min(65536, result));
				}
			}
		}
		catch
		{
		}
		return ramSettings;
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllLines(FilePath, new string[6]
			{
				"auto=" + (int)(Auto ? 1 : 0),
				"interval=" + Interval,
				"threshold=" + Threshold,
				"trim=" + (int)(TrimWs ? 1 : 0),
				"balloon=" + (int)(BalloonShown ? 1 : 0),
				"cachemax=" + CacheMaxMB
			});
		}
		catch
		{
		}
	}

	public bool ShouldClean(RamInfo i)
	{
		if (i.ListOk && i.StandbyMB + i.ModifiedMB >= (double)MinStandbyMB)
		{
			if (!(i.StandbyMB + i.ModifiedMB >= (double)CacheMaxMB))
			{
				return i.FreePct < (double)Threshold;
			}
			return true;
		}
		return false;
	}
}
