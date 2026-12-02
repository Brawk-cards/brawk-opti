using System;
using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class SettingRow : CardRow
{
	private readonly string title;

	private readonly string desc;

	private readonly string icon;

	private readonly Control right;

	protected override bool IsOn => false;

	private int PadX => Theme.Px(18f);

	private int PadY => Theme.Px(16f);

	private int IconW
	{
		get
		{
			if (!string.IsNullOrEmpty(icon))
			{
				return Theme.Px(52f);
			}
			return 0;
		}
	}

	public SettingRow(string title, string desc, string icon, Control right)
	{
		this.title = title;
		this.desc = desc;
		this.icon = icon;
		this.right = right;
		Cursor = Cursors.Default;
		TabStop = false;
		Controls.Add(right);
	}

	private int TextW(int w)
	{
		return Math.Max(80, w - PadX * 2 - right.Width - Theme.Px(16f) - IconW);
	}

	public override int MeasureHeight(int width)
	{
		int num = TextW(width);
		int num2 = Draw.Measure("Ag", Theme.Title).Height;
		if (!string.IsNullOrEmpty(desc))
		{
			num2 += Draw.Measure(desc, Theme.Small, num).Height + Theme.Px(5f);
		}
		return PadY * 2 + Math.Max(num2, Math.Max(right.Height, Theme.Px(36f))) + Gap;
	}

	protected override void OnLayout(LayoutEventArgs e)
	{
		base.OnLayout(e);
		int num = Height - Gap - PadY * 2;
		right.Location = new Point(Width - 1 - PadX - right.Width, PadY + (num - right.Height) / 2);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		hover = false;
		PaintCard(graphics, on: false);
		int num = TextW(Width);
		int num2 = PadX;
		if (IconW > 0)
		{
			RectangleF r = new RectangleF(num2, PadY, Theme.Px(36f), Theme.Px(36f));
			Draw.Fill(graphics, r, Theme.Px(10f), Theme.Surface3);
			Icons.Draw(graphics, icon, new RectangleF(r.X + (float)Theme.Px(8f), r.Y + (float)Theme.Px(8f), Theme.Px(20f), Theme.Px(20f)), Theme.Muted);
			num2 += IconW;
		}
		int num3 = Height - Gap - PadY * 2;
		int num4 = Draw.Measure("Ag", Theme.Title).Height;
		int num5 = ((!string.IsNullOrEmpty(desc)) ? (Draw.Measure(desc, Theme.Small, num).Height + Theme.Px(5f)) : 0);
		int num6 = PadY + Math.Max(0, (num3 - num4 - num5) / 2);
		Draw.Text(graphics, title, Theme.Title, Theme.Text, new Rectangle(num2, num6, num, num4), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		if (num5 > 0)
		{
			Draw.Text(graphics, desc, Theme.Small, Theme.Muted, new Rectangle(num2, num6 + num4 + Theme.Px(5f), num, num5), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
	}
}
