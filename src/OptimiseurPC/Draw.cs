using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

internal static class Draw
{
	public static GraphicsPath Round(RectangleF r, float rad)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		if (r.Width <= 0f || r.Height <= 0f)
		{
			graphicsPath.AddRectangle(new RectangleF(r.X, r.Y, Math.Max(1f, r.Width), Math.Max(1f, r.Height)));
			return graphicsPath;
		}
		float num = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
		if (num < 1f)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void Fill(Graphics g, RectangleF r, float rad, Color c)
	{
		using GraphicsPath path = Round(r, rad);
		using SolidBrush brush = new SolidBrush(c);
		g.FillPath(brush, path);
	}

	public static void Fill(Graphics g, RectangleF r, float rad, Brush b)
	{
		using GraphicsPath path = Round(r, rad);
		g.FillPath(b, path);
	}

	public static void Stroke(Graphics g, RectangleF r, float rad, Color c, float w = 1f)
	{
		using GraphicsPath path = Round(r, rad);
		using Pen pen = new Pen(c, w);
		g.DrawPath(pen, path);
	}

	public static LinearGradientBrush Grad(RectangleF r, Color a, Color b, float angle = 0f)
	{
		if (r.Width < 1f)
		{
			r.Width = 1f;
		}
		if (r.Height < 1f)
		{
			r.Height = 1f;
		}
		return new LinearGradientBrush(r, a, b, angle);
	}

	public static Size Measure(string t, Font f)
	{
		if (!string.IsNullOrEmpty(t))
		{
			return TextRenderer.MeasureText(t, f, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
		}
		return Size.Empty;
	}

	public static Size Measure(string t, Font f, int width)
	{
		if (!string.IsNullOrEmpty(t))
		{
			return TextRenderer.MeasureText(t, f, new Size(Math.Max(10, width), int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
		return Size.Empty;
	}

	public static void Text(Graphics g, string t, Font f, Color c, int x, int y)
	{
		TextRenderer.DrawText(g, t, f, new Point(x, y), c, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
	}

	public static void Text(Graphics g, string t, Font f, Color c, Rectangle r, TextFormatFlags fl)
	{
		TextRenderer.DrawText(g, t, f, r, c, fl);
	}

	public static Size PillSize(string text)
	{
		Size size = Measure(text.ToUpperInvariant(), Theme.Tiny);
		return new Size(size.Width + Theme.Px(14f), size.Height + Theme.Px(6f));
	}

	public static int Pill(Graphics g, string text, int x, int y, Color c)
	{
		string text2 = text.ToUpperInvariant();
		Size size = PillSize(text);
		Rectangle rectangle = new Rectangle(x, y, size.Width, size.Height);
		Fill(g, rectangle, (float)size.Height / 2f, Theme.A(c, 34));
		TextRenderer.DrawText(g, text2, Theme.Tiny, rectangle, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		return size.Width;
	}

	public static void Hq(Graphics g)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.PixelOffsetMode = PixelOffsetMode.HighQuality;
	}

	public static void Ring(Graphics g, RectangleF r, float thick, float frac, float start = -90f, bool track = true)
	{
		RectangleF rect = new RectangleF(r.X + thick / 2f, r.Y + thick / 2f, r.Width - thick, r.Height - thick);
		if (track)
		{
			using Pen pen = new Pen(Theme.Surface3, thick);
			g.DrawEllipse(pen, rect);
		}
		if (frac <= 0.002f)
		{
			return;
		}
		using LinearGradientBrush brush = Grad(r, Theme.Accent, Theme.Accent2, 45f);
		using Pen pen2 = new Pen(brush, thick)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		};
		g.DrawArc(pen2, rect, start, Math.Min(360f, frac * 360f));
	}
}
