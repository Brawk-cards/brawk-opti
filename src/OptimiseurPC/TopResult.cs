using System;
using System.Collections.Generic;

namespace OptimiseurPC;

public class TopResult
{
	public List<Tuple<Item, string>> Rows = new List<Tuple<Item, string>>();

	public List<string[]> Manual = new List<string[]>();

	public Dictionary<string, string> Vars;
}
