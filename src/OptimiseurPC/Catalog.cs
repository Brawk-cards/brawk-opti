using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace OptimiseurPC;

public class Catalog
{
	public List<Section> Sections = new List<Section>();

	public List<Item> BaseItems = new List<Item>();

	public List<Item> Store = new List<Item>();

	public List<Tuple<Regex, string, string>> ProgDb = new List<Tuple<Regex, string, string>>();

	public Regex HideRx;

	public Regex StartupOff;

	public Regex StartupKeep;

	public Regex RiskRx;

	public string Header;

	public string Footer;

	public string Scan;

	public string Version;

	public List<Release> Changelog = new List<Release>();

	public List<TopRule> TopRules = new List<TopRule>();

	public Dictionary<string, string[]> TopManual = new Dictionary<string, string[]>();

	public Dictionary<string, GpuGuide> Gpu = new Dictionary<string, GpuGuide>();

	public List<string[]> GpuCommon = new List<string[]>();

	private const RegexOptions RO = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

	public static Catalog Load(string json)
	{
		object o = MiniJson.Parse(json);
		Catalog catalog = new Catalog();
		foreach (object item in J.List(o, "sections"))
		{
			Section section = new Section
			{
				Id = J.Str(item, "id"),
				Title = J.Str(item, "title"),
				Desc = J.Str(item, "desc"),
				Dynamic = J.Bool(item, "dynamic"),
				Summary = J.Bool(item, "summary"),
				AppOnly = J.Bool(item, "appOnly")
			};
			if (J.Get(item, "groups") != null)
			{
				section.Groups = (from g in J.List(item, "groups")
					select (from x in J.ListOf(g)
						select Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray()).ToList();
			}
			if (J.Get(item, "tips") != null)
			{
				section.Tips = (from x in J.List(item, "tips")
					select Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
			}
			catalog.Sections.Add(section);
		}
		foreach (object item2 in J.List(o, "items"))
		{
			catalog.BaseItems.Add(ReadItem(item2));
		}
		foreach (object item3 in J.List(o, "store"))
		{
			catalog.Store.Add(ReadItem(item3));
		}
		foreach (object item4 in J.List(o, "progDb"))
		{
			catalog.ProgDb.Add(Tuple.Create(new Regex(J.Str(item4, "re"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), J.Str(item4, "cat"), J.Str(item4, "why")));
		}
		catalog.HideRx = new Regex(J.Str(o, "hideRx"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		catalog.StartupOff = new Regex(J.Str(o, "startupOff"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		catalog.StartupKeep = new Regex(J.Str(o, "startupKeep"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		catalog.RiskRx = new Regex(J.Str(o, "riskRe"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		catalog.Header = J.Str(o, "header");
		catalog.Footer = J.Str(o, "footer");
		catalog.Scan = J.Str(o, "scan");
		catalog.Version = J.Str(o, "appVersion");
		foreach (object item5 in J.List(o, "changelog"))
		{
			Release release = new Release
			{
				V = J.Str(item5, "v"),
				D = J.Str(item5, "d"),
				Title = J.Str(item5, "title")
			};
			foreach (object item6 in J.List(item5, "items"))
			{
				release.Items.Add((from x in J.ListOf(item6)
					select Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray());
			}
			catalog.Changelog.Add(release);
		}
		Func<object, string[]> func = (object x) => (from y in J.ListOf(x)
			select Convert.ToString(y, CultureInfo.InvariantCulture)).ToArray();
		foreach (object item7 in J.List(o, "topRules"))
		{
			catalog.TopRules.Add(new TopRule
			{
				Id = ((J.Get(item7, "id") == null) ? null : J.Str(item7, "id")),
				Sel = ((J.Get(item7, "sel") == null) ? null : J.Str(item7, "sel")),
				When = ((J.Get(item7, "when") == null) ? null : J.Str(item7, "when")),
				Why = J.Str(item7, "why"),
				N = (int)(J.Num(item7, "n") ?? 99.0),
				G = (J.Num(item7, "g") == 1.0)
			});
		}
		if (J.Get(o, "topManual") is Dictionary<string, object> dictionary)
		{
			foreach (KeyValuePair<string, object> item8 in dictionary)
			{
				catalog.TopManual[item8.Key] = func(item8.Value);
			}
		}
		if (J.Get(o, "gpuGuide") is Dictionary<string, object> dictionary2)
		{
			foreach (KeyValuePair<string, object> item9 in dictionary2)
			{
				if (item9.Key == "common")
				{
					foreach (object item10 in J.ListOf(item9.Value))
					{
						catalog.GpuCommon.Add(func(item10));
					}
					continue;
				}
				GpuGuide gpuGuide = new GpuGuide
				{
					Name = J.Str(item9.Value, "name"),
					Where = J.Str(item9.Value, "where")
				};
				foreach (object item11 in J.List(item9.Value, "tips"))
				{
					gpuGuide.Tips.Add(func(item11));
				}
				catalog.Gpu[item9.Key] = gpuGuide;
			}
		}
		return catalog;
	}

	private static Item ReadItem(object o)
	{
		List<object> list = J.Get(o, "pk") as List<object>;
		return new Item
		{
			Id = J.Str(o, "id"),
			Sec = J.Str(o, "sec"),
			Label = J.Str(o, "label"),
			Desc = J.Str(o, "desc"),
			Group = ((J.Get(o, "group") == null) ? null : J.Str(o, "group")),
			Cond = ((J.Get(o, "cond") == null) ? null : J.Str(o, "cond")),
			Risk = J.Str(o, "risk"),
			Reco = J.Bool(o, "reco"),
			Max = J.Bool(o, "max"),
			Locked = J.Bool(o, "locked"),
			Code = J.Str(o, "code"),
			Pk = ((list == null) ? null : list.Select((object x) => Convert.ToString(x, CultureInfo.InvariantCulture)).ToArray())
		};
	}
}
