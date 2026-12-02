using System;
using System.Collections.Generic;
using System.Globalization;

namespace OptimiseurPC;

public static class J
{
	public static object Get(object o, string k)
	{
		if (!(o is Dictionary<string, object> dictionary))
		{
			return null;
		}
		if (!dictionary.TryGetValue(k, out var value))
		{
			return null;
		}
		return value;
	}

	public static string Str(object o, string k)
	{
		object obj = Get(o, k);
		if (obj != null)
		{
			return Convert.ToString(obj, CultureInfo.InvariantCulture);
		}
		return "";
	}

	public static double? Num(object o, string k)
	{
		object obj = Get(o, k);
		if (obj is double)
		{
			return (double)obj;
		}
		return null;
	}

	public static bool Bool(object o, string k)
	{
		object obj = Get(o, k);
		if (obj is bool)
		{
			return (bool)obj;
		}
		return false;
	}

	public static List<object> ListOf(object v)
	{
		if (v == null)
		{
			return new List<object>();
		}
		return (v as List<object>) ?? new List<object> { v };
	}

	public static List<object> List(object o, string k)
	{
		object obj = Get(o, k);
		if (obj == null)
		{
			return new List<object>();
		}
		return (obj as List<object>) ?? new List<object> { obj };
	}
}
