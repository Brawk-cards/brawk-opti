using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class NewsRow : Control, IRow
{
	private readonly Release rel;

	private readonly bool latest;

	private int Rail => P(34f);

	private int Pad => P(20f);

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	public NewsRow(Release r, bool latest)
	{
		rel = r;
		this.latest = latest;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	private static string Fr(string iso)
	{
		if (!DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
		{
			return "";
		}
		return result.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"));
	}

	private int TextW(int width)
	{
		return Math.Max(P(120f), width - Rail - Pad * 2 - P(90f));
	}

	public int MeasureHeight(int width)
	{
		int num = TextW(width);
		int num2 = Pad + P(26f) + P(8f) + Draw.Measure(rel.Title, Theme.H2).Height + P(10f);
		foreach (string[] item in rel.Items)
		{
			num2 += Draw.Measure(item[1], Theme.Small, num).Height + P(8f);
		}
		return num2 + Pad + P(12f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		using (Pen pen = new Pen(Theme.LineSoft, P(2f)))
		{
			graphics.DrawLine(pen, P(10f), latest ? P(28f) : 0, P(10f), Height);
		}
		RectangleF rectangleF = new RectangleF(P(3f), P(24f), P(14f), P(14f));
		if (latest)
		{
			using (SolidBrush brush = new SolidBrush(Theme.A(Theme.Accent, 50)))
			{
				graphics.FillEllipse(brush, RectangleF.Inflate(rectangleF, P(4f), P(4f)));
			}
			using LinearGradientBrush brush2 = Draw.Grad(rectangleF, Theme.Accent, Theme.Accent2, 45f);
			graphics.FillEllipse(brush2, rectangleF);
		}
		else
		{
			using (SolidBrush brush3 = new SolidBrush(Theme.Surface2))
			{
				graphics.FillEllipse(brush3, rectangleF);
			}
			using Pen pen2 = new Pen(Theme.Line, P(2f));
			graphics.DrawEllipse(pen2, rectangleF);
		}
		Rectangle rectangle = new Rectangle(Rail, 0, Width - Rail - 1, Height - P(12f) - 1);
		Draw.Fill(graphics, rectangle, P(20f), latest ? Theme.Mix(Theme.Surface, Theme.Accent, 0.05f) : Theme.Surface);
		Draw.Stroke(graphics, rectangle, P(20f), latest ? Theme.A(Theme.Accent, 110) : Theme.LineSoft);
		int num = rectangle.X + Pad;
		int num2 = rectangle.Y + Pad;
		string t = "Version " + rel.V;
		Size size = Draw.PillSize(t);
		Rectangle rectangle2 = new Rectangle(num, num2 + (P(26f) - size.Height) / 2, size.Width + P(6f), size.Height);
		if (latest)
		{
			using LinearGradientBrush b = Draw.Grad(rectangle2, Theme.Accent, Theme.Accent2);
			Draw.Fill(graphics, rectangle2, (float)rectangle2.Height / 2f, b);
		}
		else
		{
			Draw.Fill(graphics, rectangle2, (float)rectangle2.Height / 2f, Theme.Surface2);
			Draw.Stroke(graphics, rectangle2, (float)rectangle2.Height / 2f, Theme.Line);
		}
		Size size2 = Draw.Measure(t, Theme.SmallBold);
		Draw.Text(graphics, t, Theme.SmallBold, latest ? Color.White : Theme.Text, rectangle2.X + (rectangle2.Width - size2.Width) / 2, rectangle2.Y + (rectangle2.Height - size2.Height) / 2);
		int num3 = rectangle2.Right + P(10f);
		string text = Fr(rel.D);
		if (text.Length > 0)
		{
			Size size3 = Draw.Measure(text, Theme.Small);
			Draw.Text(graphics, text, Theme.Small, Theme.Dim, num3, num2 + (P(26f) - size3.Height) / 2);
			num3 += size3.Width + P(10f);
		}
		if (latest)
		{
			Draw.Pill(graphics, "Version actuelle", num3, num2 + (P(26f) - Draw.PillSize("Version actuelle").Height) / 2, Theme.Safe);
		}
		num2 += P(26f) + P(8f);
		Size size4 = Draw.Measure(rel.Title, Theme.H2);
		Draw.Text(graphics, rel.Title, Theme.H2, Theme.Text, num, num2);
		num2 += size4.Height + P(10f);
		int num4 = TextW(Width);
		foreach (string[] item in rel.Items)
		{
			Size size5 = Draw.Measure(item[1], Theme.Small, num4);
			Draw.Measure(item[0].ToUpperInvariant(), Theme.Tiny);
			Draw.Text(graphics, item[0].ToUpperInvariant(), Theme.Tiny, Theme.Accent, num, num2 + P(2f));
			Draw.Text(graphics, item[1], Theme.Small, Theme.Muted, new Rectangle(num + P(78f), num2, num4, size5.Height + 2), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
			num2 += size5.Height + P(8f);
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
