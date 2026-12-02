using System;

namespace OptimiseurPC;

public class RamInfo
{
	public double TotalMB;

	public double AvailMB;

	public double FreeMB;

	public double StandbyMB;

	public double ModifiedMB;

	public bool ListOk;

	public double InUseMB => Math.Max(0.0, TotalMB - FreeMB - StandbyMB - ModifiedMB);

	public double FreePct
	{
		get
		{
			if (!(TotalMB > 0.0))
			{
				return 100.0;
			}
			return FreeMB * 100.0 / TotalMB;
		}
	}
}
