using System;
using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal static class Theme
{
	public static readonly Color Bg = C(11, 9, 16);

	public static readonly Color Side = C(16, 13, 22);

	public static readonly Color Surface = C(22, 18, 29);

	public static readonly Color Surface2 = C(29, 24, 38);

	public static readonly Color Surface3 = C(40, 33, 51);

	public static readonly Color Line = C(46, 39, 58);

	public static readonly Color LineSoft = C(34, 28, 43);

	public static readonly Color Text = C(244, 239, 251);

	public static readonly Color Muted = C(169, 161, 187);

	public static readonly Color Dim = C(116, 108, 134);

	public static readonly Color Accent = C(255, 61, 139);

	public static readonly Color Accent2 = C(155, 92, 255);

	public static readonly Color Safe = C(61, 220, 151);

	public static readonly Color Warn = C(245, 185, 74);

	public static readonly Color Adv = C(255, 107, 90);

	public static readonly Color Info = C(90, 169, 255);

	private static readonly string Sans = Pick("Segoe UI", "Arial");

	private static readonly string Semi = Pick("Segoe UI Semibold", "Segoe UI", "Arial");

	public static readonly Font Body = F(Sans, 10f);

	public static readonly Font BodyBold = F(Semi, 10f);

	public static readonly Font Title = F(Semi, 10.5f);

	public static readonly Font Small = F(Sans, 9f);

	public static readonly Font SmallBold = F(Semi, 9f);

	public static readonly Font Tiny = F(Semi, 7.5f);

	public static readonly Font Mono = F("Consolas", 8.5f);

	public static readonly Font H1 = F(Semi, 19f);

	public static readonly Font H2 = F(Semi, 13.5f);

	public static readonly Font H3 = F(Semi, 16f);

	public static readonly Font Nav = F(Sans, 10f);

	public static readonly Font NavSel = F(Semi, 10f);

	public static readonly Font Brand = F(Semi, 14f);

	public static readonly Font Score = F(Semi, 28f);

	private static float scale;

	public const TextFormatFlags NP = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

	public const TextFormatFlags Wrap = TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;

	public const TextFormatFlags Line1 = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

	public static float Scale
	{
		get
		{
			if (scale <= 0f)
			{
				try
				{
					using Graphics graphics = Graphics.FromHwnd(IntPtr.Zero);
					scale = Math.Max(1f, graphics.DpiX / 96f);
				}
				catch
				{
					scale = 1f;
				}
			}
			return scale;
		}
	}

	private static Color C(int r, int g, int b)
	{
		return Color.FromArgb(r, g, b);
	}

	private static string Pick(params string[] names)
	{
		foreach (string text in names)
		{
			try
			{
				using Font font = new Font(text, 10f);
				if (string.Equals(font.Name, text, StringComparison.OrdinalIgnoreCase))
				{
					return text;
				}
			}
			catch
			{
			}
		}
		return names[0];
	}

	private static Font F(string fam, float size, FontStyle st = FontStyle.Regular)
	{
		return new Font(fam, size, st);
	}

	public static int Px(float v)
	{
		return (int)Math.Round(v * Scale);
	}

	public static Color RiskColor(string r)
	{
		if (!(r == "adv"))
		{
			if (!(r == "warn"))
			{
				return Safe;
			}
			return Warn;
		}
		return Adv;
	}

	public static string RiskText(string r)
	{
		if (!(r == "adv"))
		{
			if (!(r == "warn"))
			{
				return "Sûr";
			}
			return "À savoir";
		}
		return "Avancé";
	}

	public static Color A(Color c, int a)
	{
		return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c);
	}

	public static Color Mix(Color a, Color b, float t)
	{
		t = Math.Max(0f, Math.Min(1f, t));
		return Color.FromArgb((int)((float)(int)a.A + (float)(b.A - a.A) * t), (int)((float)(int)a.R + (float)(b.R - a.R) * t), (int)((float)(int)a.G + (float)(b.G - a.G) * t), (int)((float)(int)a.B + (float)(b.B - a.B) * t));
	}
}
