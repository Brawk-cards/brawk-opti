using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class StatGrid : Control, IRow, IKeep
{
	public List<Alert> Items = new List<Alert>();

	public StatGrid()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	private int Cols(int w)
	{
		return Math.Max(1, Math.Min(4, w / P(200f)));
	}

	private int CellH(int w)
	{
		int num = Cols(w);
		int num2 = (w - P(10f) * (num - 1)) / num;
		int num3 = 0;
		foreach (Alert item in Items)
		{
			num3 = Math.Max(num3, Draw.Measure(item.Num, Theme.H3).Height + P(4f) + Draw.Measure(item.Text, Theme.Small, num2 - P(32f)).Height);
		}
		return num3 + P(30f);
	}

	public int MeasureHeight(int width)
	{
		if (Items.Count == 0)
		{
			return 0;
		}
		int num = Cols(width);
		return (Items.Count + num - 1) / num * (CellH(width) + P(10f)) + P(8f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		int num = Cols(Width);
		int num2 = (Width - P(10f) * (num - 1)) / num;
		int num3 = CellH(Width);
		for (int i = 0; i < Items.Count; i++)
		{
			Alert alert = Items[i];
			Rectangle rectangle = new Rectangle(i % num * (num2 + P(10f)), i / num * (num3 + P(10f)), num2 - 1, num3 - 1);
			Color color;
			if (alert.Kind == "adv")
			{
				color = Theme.Adv;
			}
			else
			{
				color = ((alert.Kind == "warn") ? Theme.Warn : Theme.Safe);
			}
			Draw.Fill(graphics, rectangle, P(18f), Theme.Surface);
			Draw.Stroke(graphics, rectangle, P(18f), Theme.LineSoft);
			using (SolidBrush brush = new SolidBrush(color))
			{
				graphics.FillRectangle(brush, rectangle.X + P(16f), rectangle.Y + P(16f), P(3f), Draw.Measure(alert.Num, Theme.H3).Height - P(4f));
			}
			Draw.Text(graphics, alert.Num, Theme.H3, color, rectangle.X + P(26f), rectangle.Y + P(12f));
			int num4 = rectangle.Y + P(14f) + Draw.Measure(alert.Num, Theme.H3).Height;
			Draw.Text(graphics, alert.Text, Theme.Small, Theme.Muted, new Rectangle(rectangle.X + P(16f), num4, rectangle.Width - P(32f), rectangle.Bottom - num4), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
