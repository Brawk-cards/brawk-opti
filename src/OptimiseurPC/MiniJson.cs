using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OptimiseurPC;

public static class MiniJson
{
	public static object Parse(string s)
	{
		int i = 0;
		return ReadValue(s, ref i);
	}

	private static void Ws(string s, ref int i)
	{
		while (i < s.Length && char.IsWhiteSpace(s[i]))
		{
			i++;
		}
	}

	private static object ReadValue(string s, ref int i)
	{
		Ws(s, ref i);
		if (i >= s.Length)
		{
			throw new FormatException("JSON vide");
		}
		switch (s[i])
		{
		case '{':
			return ReadObject(s, ref i);
		case '[':
			return ReadArray(s, ref i);
		case '"':
			return ReadString(s, ref i);
		default:
			if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0)
			{
				i += 4;
				return true;
			}
			if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0)
			{
				i += 5;
				return false;
			}
			if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0)
			{
				i += 4;
				return null;
			}
			return ReadNumber(s, ref i);
		}
	}

	private static Dictionary<string, object> ReadObject(string s, ref int i)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.Ordinal);
		i++;
		Ws(s, ref i);
		if (i < s.Length && s[i] == '}')
		{
			i++;
			return dictionary;
		}
		while (true)
		{
			Ws(s, ref i);
			string key = ReadString(s, ref i);
			Ws(s, ref i);
			if (s[i] != ':')
			{
				throw new FormatException("':' attendu");
			}
			i++;
			dictionary[key] = ReadValue(s, ref i);
			Ws(s, ref i);
			if (s[i] != ',')
			{
				break;
			}
			i++;
		}
		if (s[i] == '}')
		{
			i++;
			return dictionary;
		}
		throw new FormatException("',' ou '}' attendu");
	}

	private static List<object> ReadArray(string s, ref int i)
	{
		List<object> list = new List<object>();
		i++;
		Ws(s, ref i);
		if (i < s.Length && s[i] == ']')
		{
			i++;
			return list;
		}
		while (true)
		{
			list.Add(ReadValue(s, ref i));
			Ws(s, ref i);
			if (s[i] != ',')
			{
				break;
			}
			i++;
		}
		if (s[i] == ']')
		{
			i++;
			return list;
		}
		throw new FormatException("',' ou ']' attendu");
	}

	private static string ReadString(string s, ref int i)
	{
		if (s[i] != '"')
		{
			throw new FormatException("chaîne attendue");
		}
		i++;
		StringBuilder stringBuilder = new StringBuilder();
		while (true)
		{
			char c = s[i++];
			switch (c)
			{
			case '"':
				return stringBuilder.ToString();
			default:
				stringBuilder.Append(c);
				break;
			case '\\':
				switch (s[i++])
				{
				case '"':
					stringBuilder.Append('"');
					break;
				case '\\':
					stringBuilder.Append('\\');
					break;
				case '/':
					stringBuilder.Append('/');
					break;
				case 'b':
					stringBuilder.Append('\b');
					break;
				case 'f':
					stringBuilder.Append('\f');
					break;
				case 'n':
					stringBuilder.Append('\n');
					break;
				case 'r':
					stringBuilder.Append('\r');
					break;
				case 't':
					stringBuilder.Append('\t');
					break;
				case 'u':
					stringBuilder.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
					i += 4;
					break;
				default:
					throw new FormatException("échappement inconnu");
				}
				break;
			}
		}
	}

	private static object ReadNumber(string s, ref int i)
	{
		int num = i;
		while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
		{
			i++;
		}
		if (i == num)
		{
			throw new FormatException("valeur inattendue");
		}
		return double.Parse(s.Substring(num, i - num), NumberStyles.Float, CultureInfo.InvariantCulture);
	}
}
