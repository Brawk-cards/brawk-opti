using System.Collections.Generic;
using System.Linq;

namespace OptimiseurPC;

internal class UpdResult
{
	public List<string[]> Inv = new List<string[]>();

	public List<UpdInfo> Win = new List<UpdInfo>();

	public List<UpdInfo> Drv = new List<UpdInfo>();

	public List<UpdInfo> Apps = new List<UpdInfo>();

	public List<string> Bad = new List<string>();

	public List<string> Err = new List<string>();

	public bool Winget;

	public IEnumerable<UpdInfo> All => Win.Concat(Drv).Concat(Apps);

	public int Count => Win.Count + Drv.Count + Apps.Count;
}
