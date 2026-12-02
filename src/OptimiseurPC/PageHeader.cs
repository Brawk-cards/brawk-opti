using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class PageHeader : XPanel
{
	private string title;

	private string sub;

	private readonly string icon;

	public readonly List<Control> RightItems = new List<Control>();

	public readonly List<Control> Below = new List<Control>();

	public string Sub
	{
		get
		{
			return sub;
		}
		set
		{
			sub = value;
			Invalidate();
		}
	}

	private int Pad => Theme.Px(28f);

	public PageHeader(string title, string sub, string icon)
	{
		this.title = title;
		this.sub = sub;
		this.icon = icon;
		SetStyle(ControlStyles.UserPaint, value: true);
		BackColor = Theme.Bg;
		Dock = DockStyle.Top;
		Height = Theme.Px(104f);
	}

	public void AddRight(Control c)
	{
		c.BackColor = Theme.Bg;
		RightItems.Add(c);
		Controls.Add(c);
		PerformLayout();
	}

	public void AddBelow(Control c)
	{
		c.BackColor = Theme.Bg;
		Below.Add(c);
		Controls.Add(c);
		Height = Math.Max(Math.Max(Height, Theme.Px(156f)), Theme.Px(104f) + c.Height + Theme.Px(14f));
		PerformLayout();
	}

	protected override void OnLayout(LayoutEventArgs e)
	{
		base.OnLayout(e);
		int num = Width - Pad;
		int num2 = Theme.Px(30f);
		foreach (Control item in RightItems.Where((Control c) => c.Visible))
		{
			num -= item.Width;
			item.Location = new Point(num, num2);
			num -= Theme.Px(10f);
		}
		int num3 = Pad;
		int num4 = Theme.Px(104f);
		foreach (Control item2 in Below.Where((Control c) => c.Visible))
		{
			item2.Location = new Point(num3, num4);
			num3 += item2.Width + Theme.Px(10f);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		int pad = Pad;
		RectangleF r = new RectangleF(pad, Theme.Px(28f), Theme.Px(46f), Theme.Px(46f));
		using (LinearGradientBrush b = Draw.Grad(r, Theme.Accent, Theme.Accent2, 45f))
		{
			Draw.Fill(graphics, r, Theme.Px(14f), b);
		}
		Icons.Draw(graphics, icon, new RectangleF(r.X + (float)Theme.Px(12f), r.Y + (float)Theme.Px(12f), Theme.Px(22f), Theme.Px(22f)), Color.White);
		pad += Theme.Px(62f);
		int num = (from c in RightItems
			where c.Visible
			select c.Left).DefaultIfEmpty(Width - Pad).Min() - Theme.Px(16f);
		Size size = Draw.Measure(title, Theme.H1);
		Draw.Text(graphics, title, Theme.H1, Theme.Text, new Rectangle(pad, Theme.Px(24f), Math.Max(10, num - pad), size.Height + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		if (!string.IsNullOrEmpty(sub))
		{
			Draw.Text(graphics, sub, Theme.Small, Theme.Muted, new Rectangle(pad, Theme.Px(24f) + size.Height + Theme.Px(2f), Math.Max(10, num - pad), Theme.Px(20f)), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
	}
}
