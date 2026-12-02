using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace OptimiseurPC;

internal static class UpdScan
{
	public static string Script
	{
		get
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("upd-scan.ps1");
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			return streamReader.ReadToEnd();
		}
	}

	private static string Mo(double mb)
	{
		if (!(mb <= 0.0))
		{
			if (!(mb >= 1000.0))
			{
				return Math.Max(1.0, Math.Round(mb)).ToString(CultureInfo.InvariantCulture) + " Mo";
			}
			return (mb / 1024.0).ToString("0.0", CultureInfo.GetCultureInfo("fr-FR")) + " Go";
		}
		return null;
	}

	private static string FrDate(string iso)
	{
		if (!DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
		{
			return iso;
		}
		return result.ToString("dd/MM/yyyy");
	}

	public static UpdResult Parse(string output)
	{
		int num = output.IndexOf("@@JSON@@", StringComparison.Ordinal);
		if (num < 0)
		{
			throw new FormatException("l'analyse n'a rien renvoyé");
		}
		object o = MiniJson.Parse(output.Substring(num + 8).Trim());
		UpdResult updResult = new UpdResult
		{
			Winget = J.Bool(o, "wg")
		};
		foreach (object item in J.List(o, "inv"))
		{
			string[] array = (from obj in J.ListOf(item)
				select Convert.ToString(obj, CultureInfo.InvariantCulture)).ToArray();
			if (array.Length == 3)
			{
				updResult.Inv.Add(array);
			}
		}
		foreach (object item2 in J.List(o, "win"))
		{
			string text = J.Str(item2, "kb");
			string text2 = J.Str(item2, "sev");
			string text3 = J.Str(item2, "cat");
			List<string> list = new List<string>();
			if (text.Length > 0)
			{
				list.Add("KB" + text.Replace(",", ", KB"));
			}
			if (text3.Length > 0)
			{
				list.Add(text3);
			}
			if (J.Bool(item2, "rb"))
			{
				list.Add("redémarrage nécessaire");
			}
			updResult.Win.Add(new UpdInfo
			{
				Kind = "win",
				Id = J.Str(item2, "id"),
				Title = J.Str(item2, "t"),
				Sub = string.Join(" · ", list),
				Size = Mo(J.Num(item2, "mb").GetValueOrDefault()),
				Security = (text2.Length > 0 || text3.IndexOf("Security", StringComparison.OrdinalIgnoreCase) >= 0 || text3.IndexOf("Sécurité", StringComparison.OrdinalIgnoreCase) >= 0),
				Reboot = J.Bool(item2, "rb")
			});
		}
		foreach (object item3 in J.List(o, "drv"))
		{
			string text4 = J.Str(item3, "mo");
			string text5 = J.Str(item3, "m");
			string text6 = J.Str(item3, "c");
			string text7 = J.Str(item3, "d");
			List<string> list2 = new List<string>();
			if (text5.Length > 0)
			{
				list2.Add(text5);
			}
			if (text6.Length > 0)
			{
				list2.Add(text6);
			}
			if (text7.Length > 0)
			{
				list2.Add("version du " + FrDate(text7));
			}
			updResult.Drv.Add(new UpdInfo
			{
				Kind = "drv",
				Id = J.Str(item3, "id"),
				Title = ((text4.Length > 0) ? text4 : J.Str(item3, "t")),
				Sub = string.Join(" · ", list2),
				Size = Mo(J.Num(item3, "mb").GetValueOrDefault())
			});
		}
		foreach (object item4 in J.List(o, "apps"))
		{
			updResult.Apps.Add(new UpdInfo
			{
				Kind = "app",
				Id = J.Str(item4, "id"),
				Title = J.Str(item4, "t").TrimEnd('…'),
				Cur = J.Str(item4, "cur"),
				New = J.Str(item4, "new"),
				Sub = J.Str(item4, "cur") + "  →  " + J.Str(item4, "new") + "   ·   " + J.Str(item4, "id")
			});
		}
		foreach (object item5 in J.List(o, "bad"))
		{
			updResult.Bad.Add(J.Str(item5, "n"));
		}
		foreach (object item6 in J.List(o, "err"))
		{
			updResult.Err.Add(Convert.ToString(item6, CultureInfo.InvariantCulture));
		}
		foreach (UpdInfo item7 in updResult.All)
		{
			item7.Row = MakeItem(item7);
		}
		return updResult;
	}

	private static Item MakeItem(UpdInfo u)
	{
		return new Item
		{
			Id = "upd:" + u.Id,
			Sec = "upd",
			Label = u.Title,
			Meta = u.Sub,
			Compact = true,
			Checked = true,
			Risk = ((u.Kind == "win" && u.Security) ? "warn" : "safe"),
			RiskLabel = ((u.Kind == "drv") ? "Pilote" : ((u.Kind == "app") ? "Logiciel" : (u.Security ? "Sécurité" : "Windows"))),
			ExtraTag = u.Size
		};
	}

	public static string InstallScript(Engine e, IList<UpdInfo> list, bool withRestore)
	{
		List<string> list2 = new List<string>
		{
			"# Brawk Opti (application) : mises à jour, " + list.Count + " éléments",
			e.Cat.Header,
			"$BrawkApp = $true"
		};
		if (withRestore)
		{
			Item item = e.Cat.BaseItems.FirstOrDefault((Item b) => b.Id == "restore");
			if (item != null)
			{
				list2.Add(item.Code);
			}
		}
		Func<string, string> q = Engine.Psq;
		List<UpdInfo> list3 = list.Where((UpdInfo u) => u.Kind == "win").ToList();
		List<UpdInfo> list4 = list.Where((UpdInfo u) => u.Kind == "drv").ToList();
		List<UpdInfo> list5 = list.Where((UpdInfo u) => u.Kind == "app").ToList();
		if (list3.Count > 0)
		{
			list2.Add("Etape 'Mises à jour de Windows (" + list3.Count + ")'\nMajWindows 'Software' @(" + string.Join(", ", list3.Select((UpdInfo u) => q(u.Id))) + ")");
		}
		if (list4.Count > 0)
		{
			list2.Add("Etape 'Pilotes (" + list4.Count + ")'\nMajWindows 'Driver' @(" + string.Join(", ", list4.Select((UpdInfo u) => q(u.Id))) + ")");
		}
		if (list5.Count > 0)
		{
			list2.Add("Etape 'Logiciels (" + list5.Count + ")'\n" + string.Join("\n", list5.Select((UpdInfo u) => "MajLogiciel " + q(u.Id) + " " + q(u.Title))));
		}
		list2.Add("if ($script:Redemarrer) { Write-Host '@@REBOOT@@' }");
		list2.Add(e.Cat.Footer);
		return string.Join("\n\n", list2);
	}
}
