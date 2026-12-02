using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class InfoGrid : Control, IRow
{
	private readonly List<Tuple<string, List<string[]>>> groups = new List<Tuple<string, List<string[]>>>();

	private readonly List<Rectangle> rects = new List<Rectangle>();

	private int laidW = -1;

	private int laidH;

	private int Pad => P(16f);

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	public InfoGrid(List<string[]> inv)
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		foreach (string[] r in inv)
		{
			Tuple<string, List<string[]>> tuple = groups.FirstOrDefault((Tuple<string, List<string[]>> x) => x.Item1 == r[0]);
			if (tuple == null)
			{
				tuple = Tuple.Create(r[0], new List<string[]>());
				groups.Add(tuple);
			}
			tuple.Item2.Add(r);
		}
	}

	private static string IconOf(string g)
	{
		return g switch
		{
			"Windows" => "window", 
			"Processeur" => "chip", 
			"Carte mère" => "layers", 
			"Mémoire" => "ram", 
			"Carte graphique" => "gpu", 
			"Écrans" => "laptop", 
			"Stockage" => "disk", 
			"Réseau" => "bolt", 
			"Son" => "record", 
			_ => "info", 
		};
	}

	private int CardH(int cw, List<string[]> rows)
	{
		int num = cw - Pad * 2;
		int kw = (int)((float)num * 0.4f);
		int num2 = Pad + P(26f) + P(6f);
		foreach (string[] row in rows)
		{
			num2 += RowH(row, num, kw);
		}
		return num2 + Pad - P(4f);
	}

	private static int RowH(string[] r, int inner, int kw)
	{
		int val = Draw.Measure(r[1], Theme.Small, kw - P(10f)).Height;
		int val2 = Draw.Measure(r[2], Theme.SmallBold, inner - kw).Height;
		return Math.Max(val, val2) + P(7f);
	}

	private new void Layout(int width)
	{
		if (width == laidW)
		{
			return;
		}
		laidW = width;
		rects.Clear();
		int num = ((width > P(940f)) ? 3 : ((width <= P(600f)) ? 1 : 2));
		int num2 = P(10f);
		int num3 = (width - num2 * (num - 1)) / num;
		int[] array = new int[num];
		foreach (Tuple<string, List<string[]>> group in groups)
		{
			int num4 = Array.IndexOf(array, array.Min());
			int num5 = CardH(num3, group.Item2);
			rects.Add(new Rectangle(num4 * (num3 + num2), array[num4], num3 - 1, num5));
			array[num4] += num5 + num2;
		}
		laidH = ((array.Length != 0) ? array.Max() : 0);
	}

	public int MeasureHeight(int width)
	{
		laidW = -1;
		Layout(width);
		return laidH + P(6f);
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		laidW = -1;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		Layout(Width);
		for (int i = 0; i < groups.Count && i < rects.Count; i++)
		{
			Rectangle rectangle = rects[i];
			Draw.Fill(graphics, rectangle, P(18f), Theme.Surface);
			Draw.Stroke(graphics, rectangle, P(18f), Theme.LineSoft);
			int num = rectangle.X + Pad;
			int num2 = rectangle.Y + Pad;
			int num3 = rectangle.Width - Pad * 2;
			int num4 = (int)((float)num3 * 0.4f);
			RectangleF rectangleF = new RectangleF(num, num2, P(26f), P(26f));
			Draw.Fill(graphics, rectangleF, P(8f), Theme.A(Theme.Accent, 30));
			Icons.Draw(graphics, IconOf(groups[i].Item1), RectangleF.Inflate(rectangleF, -P(5f), -P(5f)), Theme.Accent);
			Size size = Draw.Measure(groups[i].Item1, Theme.Title);
			Draw.Text(graphics, groups[i].Item1, Theme.Title, Theme.Text, num + P(36f), num2 + (P(26f) - size.Height) / 2);
			num2 += P(26f) + P(10f);
			foreach (string[] item in groups[i].Item2)
			{
				int num5 = RowH(item, num3, num4);
				Draw.Text(graphics, item[1], Theme.Small, Theme.Muted, new Rectangle(num, num2, num4 - P(10f), num5), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
				Draw.Text(graphics, item[2], Theme.SmallBold, Theme.Text, new Rectangle(num + num4, num2, num3 - num4, num5), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
				num2 += num5;
			}
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
