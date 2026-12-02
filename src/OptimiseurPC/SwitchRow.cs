using System;
using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class SwitchRow : CardRow
{
	public string TitleText;

	public string Desc;

	public string Icon;

	private readonly Func<bool> get;

	private readonly Action<bool> set;

	public bool Allowed = true;

	protected override bool IsOn => get();

	private int PadX => Theme.Px(18f);

	private int PadY => Theme.Px(16f);

	private int IconW
	{
		get
		{
			if (!string.IsNullOrEmpty(Icon))
			{
				return Theme.Px(52f);
			}
			return 0;
		}
	}

	public SwitchRow(string title, string desc, string icon, Func<bool> get, Action<bool> set)
	{
		TitleText = title;
		Desc = desc;
		Icon = icon;
		this.get = get;
		this.set = set;
		t = (get() ? 1f : 0f);
		AccessibleRole = AccessibleRole.CheckButton;
		AccessibleName = title;
	}

	public void Sync()
	{
		Animate();
	}

	private int TextW(int w)
	{
		return Math.Max(80, w - PadX * 2 - Switch.Size.Width - Theme.Px(16f) - IconW);
	}

	public override int MeasureHeight(int width)
	{
		int num = TextW(width);
		int num2 = Draw.Measure("Ag", Theme.Title).Height;
		if (!string.IsNullOrEmpty(Desc))
		{
			num2 += Draw.Measure(Desc, Theme.Small, num).Height + Theme.Px(5f);
		}
		return PadY * 2 + Math.Max(num2, Theme.Px(36f)) + Gap;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		bool flag = get();
		PaintCard(graphics, flag && Allowed, Allowed);
		int num = TextW(Width);
		int num2 = PadX;
		if (IconW > 0)
		{
			RectangleF r = new RectangleF(num2, PadY, Theme.Px(36f), Theme.Px(36f));
			Draw.Fill(graphics, r, Theme.Px(10f), Theme.Surface3);
			Icons.Draw(graphics, Icon, new RectangleF(r.X + (float)Theme.Px(8f), r.Y + (float)Theme.Px(8f), Theme.Px(20f), Theme.Px(20f)), (flag && Allowed) ? Theme.Accent : Theme.Muted);
			num2 += IconW;
		}
		Size size = Switch.Size;
		int num3 = Height - Gap - PadY * 2;
		Switch.Draw(graphics, new Rectangle(Width - 1 - PadX - size.Width, PadY + (num3 - size.Height) / 2, size.Width, size.Height), t, Allowed, locked: false);
		int num4 = Draw.Measure("Ag", Theme.Title).Height;
		int num5 = ((!string.IsNullOrEmpty(Desc)) ? (Draw.Measure(Desc, Theme.Small, num).Height + Theme.Px(5f)) : 0);
		int num6 = PadY + Math.Max(0, (num3 - num4 - num5) / 2);
		Draw.Text(graphics, TitleText, Theme.Title, Allowed ? Theme.Text : Theme.Dim, new Rectangle(num2, num6, num, num4), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		if (num5 > 0)
		{
			Draw.Text(graphics, Desc, Theme.Small, Allowed ? Theme.Muted : Theme.Dim, new Rectangle(num2, num6 + num4 + Theme.Px(5f), num, num5), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
	}

	private void Toggle()
	{
		if (Allowed)
		{
			set(!get());
			Animate();
		}
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		Focus();
		if (e.Button == MouseButtons.Left)
		{
			Toggle();
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
		{
			Toggle();
			e.Handled = true;
		}
	}
}
