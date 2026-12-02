using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class PillButton : Control
{
	public bool Primary;

	public string Icon;

	private bool hover;

	private bool down;

	public PillButton(string text, bool primary, string icon = null)
	{
		Primary = primary;
		Icon = icon;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Theme.Bg;
		Cursor = Cursors.Hand;
		TabStop = true;
		AccessibleRole = AccessibleRole.PushButton;
		Text = text;
	}

	public void Fit()
	{
		Size size = Draw.Measure(Text, Theme.BodyBold);
		int num = ((!string.IsNullOrEmpty(Icon)) ? Theme.Px(24f) : 0);
		Size = new Size(size.Width + Theme.Px(36f) + num, Theme.Px(38f));
	}

	protected override void OnTextChanged(EventArgs e)
	{
		base.OnTextChanged(e);
		AccessibleName = Text;
		Fit();
		Invalidate();
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		Draw.Hq(graphics);
		RectangleF r = new RectangleF(0.5f, 0.5f, (float)Width - 1.5f, (float)Height - 1.5f);
		float num = r.Height / 2f;
		int a = (Enabled ? 255 : 90);
		if (Primary)
		{
			using (LinearGradientBrush b = Draw.Grad(r, Theme.A(Theme.Accent, a), Theme.A(Theme.Accent2, a)))
			{
				Draw.Fill(graphics, r, num, b);
			}
			if (Enabled && (hover || down))
			{
				Draw.Fill(graphics, r, num, Theme.A(down ? Color.Black : Color.White, down ? 40 : 28));
			}
		}
		else
		{
			Draw.Fill(graphics, r, num, (Enabled && hover) ? Theme.Surface3 : Theme.Surface2);
			Draw.Stroke(graphics, r, num, (Enabled && hover) ? Theme.A(Theme.Accent, 140) : Theme.Line);
		}
		if (Focused && ShowFocusCues)
		{
			Draw.Stroke(graphics, new RectangleF(r.X + 2f, r.Y + 2f, r.Width - 4f, r.Height - 4f), num - 2f, Theme.A(Color.White, 160), 1.2f);
		}
		Color c = (Primary ? Theme.A(Color.White, a) : Theme.A(Theme.Text, a));
		Size size = Draw.Measure(Text, Theme.BodyBold);
		int num2 = ((!string.IsNullOrEmpty(Icon)) ? Theme.Px(24f) : 0);
		int num3 = (Width - size.Width - num2) / 2;
		if (num2 > 0)
		{
			Icons.Draw(graphics, Icon, new RectangleF(num3, (float)(Height - Theme.Px(17f)) / 2f, Theme.Px(17f), Theme.Px(17f)), c);
		}
		Draw.Text(graphics, Text, Theme.BodyBold, c, num3 + num2, (Height - size.Height) / 2);
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		base.OnMouseEnter(e);
		hover = true;
		Invalidate();
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hover = false;
		down = false;
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		down = true;
		Invalidate();
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		down = false;
		Invalidate();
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

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
		{
			OnClick(EventArgs.Empty);
		}
	}
}
