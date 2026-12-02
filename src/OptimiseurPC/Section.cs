using System.Collections.Generic;

namespace OptimiseurPC;

public class Section
{
	public string Id;

	public string Title;

	public string Desc;

	public bool Dynamic;

	public bool Summary;

	public bool AppOnly;

	public List<string[]> Groups;

	public List<string> Tips;
}
