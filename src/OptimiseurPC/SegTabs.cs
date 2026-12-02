using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class SegTabs : Control
{
	public readonly List<string[]> Tabs = new List<string[]>();

	public readonly Dictionary<string, string> Counts = new Dictionary<string, string>();

	private string selected;

	private int hot = -1;

	public string Selected
	{
		get
		{
			return selected;
		}
		set
		{
			selected = value;
			Invalidate();
		}
	}

	public event Action<string> Changed;

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	public SegTabs()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		TabStop = true;
		Size = new Size(P(780f), P(62f));
		Cursor = Cursors.Hand;
	}

	private Rectangle Seg(int i)
	{
		int num = Math.Max(1, Tabs.Count);
		int num2 = P(8f);
		int num3 = (Width - 1 - num2 * (num - 1)) / num;
		return new Rectangle(i * (num3 + num2), 0, num3, Height - 1);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		for (int i = 0; i < Tabs.Count; i++)
		{
			string[] array = Tabs[i];
			Rectangle rectangle = Seg(i);
			bool flag = array[0] == selected;
			float num = P(18f);
			Graphics g = graphics;
			RectangleF r = rectangle;
			float rad = num;
			Color c;
			if (flag)
			{
				c = Theme.Mix(Theme.Surface, Theme.Accent, 0.08f);
			}
			else
			{
				c = ((hot == i) ? Theme.Surface2 : Theme.Surface);
			}
			Draw.Fill(g, r, rad, c);
			if (flag)
			{
				using GraphicsPath clip = Draw.Round(rectangle, num);
				GraphicsState gstate = graphics.Save();
				graphics.SetClip(clip);
				using (LinearGradientBrush brush = Draw.Grad(rectangle, Theme.A(Theme.Accent, 48), Theme.A(Theme.Accent2, 18)))
				{
					graphics.FillRectangle(brush, rectangle);
				}
				graphics.Restore(gstate);
			}
			Graphics g2 = graphics;
			RectangleF r2 = rectangle;
			float rad2 = num;
			Color c2;
			if (flag)
			{
				c2 = Theme.A(Theme.Accent, 150);
			}
			else
			{
				c2 = ((hot == i) ? Theme.Line : Theme.LineSoft);
			}
			Draw.Stroke(g2, r2, rad2, c2);
			if (Focused & flag)
			{
				Draw.Stroke(graphics, RectangleF.Inflate(rectangle, -P(3f), -P(3f)), num - (float)P(3f), Theme.A(Color.White, 60));
			}
			RectangleF rectangleF = new RectangleF(rectangle.X + P(12f), (float)rectangle.Y + (float)(rectangle.Height - P(38f)) / 2f, P(38f), P(38f));
			if (flag)
			{
				using LinearGradientBrush b = Draw.Grad(rectangleF, Theme.Accent, Theme.Accent2, 45f);
				Draw.Fill(graphics, rectangleF, P(11f), b);
			}
			else
			{
				Draw.Fill(graphics, rectangleF, P(11f), Theme.Surface2);
				Draw.Stroke(graphics, rectangleF, P(11f), Theme.LineSoft);
			}
			Icons.Draw(graphics, array[3], RectangleF.Inflate(rectangleF, -P(10f), -P(10f)), flag ? Color.White : Theme.Muted);
			int num2 = (int)rectangleF.Right + P(12f);
			Counts.TryGetValue(array[0], out var value);
			int num3 = ((!string.IsNullOrEmpty(value)) ? (Draw.Measure(value, Theme.SmallBold).Width + P(12f)) : 0);
			int num4 = Math.Max(P(20f), rectangle.Right - num2 - num3 - P(10f));
			Size size = Draw.Measure(array[1], Theme.Title);
			Size size2 = Draw.Measure(array[2], Theme.Small);
			int num5 = rectangle.Y + (rectangle.Height - size.Height - size2.Height) / 2;
			Draw.Text(graphics, array[1], Theme.Title, flag ? Color.White : Theme.Text, new Rectangle(num2, num5, num4, size.Height + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
			Draw.Text(graphics, array[2], Theme.Small, flag ? Theme.Muted : Theme.Dim, new Rectangle(num2, num5 + size.Height, num4, size2.Height + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
			if (num3 > 0)
			{
				Size size3 = Draw.Measure(value, Theme.SmallBold);
				Draw.Text(graphics, value, Theme.SmallBold, flag ? Theme.Accent : Theme.Dim, rectangle.Right - P(14f) - size3.Width, rectangle.Y + (rectangle.Height - size3.Height) / 2);
			}
		}
	}

	private int Hit(Point p)
	{
		for (int i = 0; i < Tabs.Count; i++)
		{
			if (Seg(i).Contains(p))
			{
				return i;
			}
		}
		return -1;
	}

	private void Pick(int i)
	{
		if (i >= 0 && i < Tabs.Count)
		{
			Selected = Tabs[i][0];
			if (Changed != null)
			{
				Changed(selected);
			}
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int num = Hit(e.Location);
		if (num != hot)
		{
			hot = num;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hot = -1;
		Invalidate();
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		Focus();
		Pick(Hit(e.Location));
	}

	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		Invalidate();
	}

	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		Invalidate();
	}

	protected override bool IsInputKey(Keys k)
	{
		if (k != Keys.Left && k != Keys.Right)
		{
			return base.IsInputKey(k);
		}
		return true;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		int num = Tabs.FindIndex((string[] t) => t[0] == selected);
		if (e.KeyCode == Keys.Right)
		{
			Pick((num + 1) % Tabs.Count);
		}
		else if (e.KeyCode == Keys.Left)
		{
			Pick((num + Tabs.Count - 1) % Tabs.Count);
		}
	}
}
