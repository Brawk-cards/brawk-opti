namespace OptimiseurPC;

public class Item
{
	public string Id;

	public string Sec;

	public string Group;

	public string Cond;

	public string Label;

	public string Desc;

	public string Risk;

	public string RiskLabel;

	public string Meta;

	public string Code;

	public string DoneLabel;

	public string Key;

	public string ExtraTag;

	public bool Reco;

	public bool Max;

	public bool Locked;

	public bool Done;

	public bool Compact;

	public bool Checked;

	public bool Remember;

	public bool Kept;

	public bool MetaPath;

	public string[] Pk;

	public Item Clone()
	{
		return (Item)MemberwiseClone();
	}
}
