using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

internal abstract class CardRow : Control, IRow
{
	protected bool hover;

	protected float t;

	private Timer anim;

	protected int Gap => Theme.Px(8f);

	protected abstract bool IsOn { get; }

	protected Rectangle Card => new Rectangle(0, 0, Width - 1, Height - Gap - 1);

	protected CardRow()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		TabStop = true;
		Cursor = Cursors.Hand;
	}

	public abstract int MeasureHeight(int width);

	protected void Animate()
	{
		if (anim == null)
		{
			anim = new Timer
			{
				Interval = 15
			};
			anim.Tick += (object s, EventArgs e) =>
			{
				float num = (IsOn ? 1f : 0f);
				t += (num - t) * 0.35f;
				if (Math.Abs(num - t) < 0.02f)
				{
					t = num;
					anim.Stop();
				}
				Invalidate();
			};
		}
		anim.Start();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && anim != null)
		{
			anim.Dispose();
		}
		base.Dispose(disposing);
	}

	protected void PaintCard(Graphics g, bool on, bool enabled = true)
	{
		g.Clear(Theme.Bg);
		Draw.Hq(g);
		Rectangle card = Card;
		float num = Theme.Px(16f);
		Color c;
		if (on)
		{
			c = Theme.Mix(Theme.Surface, Theme.Accent, 0.06f);
		}
		else
		{
			c = ((hover & enabled) ? Theme.Surface2 : Theme.Surface);
		}
		Draw.Fill(g, card, num, c);
		if (on)
		{
			RectangleF rectangleF = new RectangleF(card.X, card.Y, (float)card.Width * 0.6f, card.Height);
			using GraphicsPath clip = Draw.Round(card, num);
			GraphicsState gstate = g.Save();
			g.SetClip(clip);
			using (LinearGradientBrush brush = Draw.Grad(rectangleF, Theme.A(Theme.Accent, 38), Theme.A(Theme.Accent2, 0)))
			{
				g.FillRectangle(brush, rectangleF);
			}
			g.Restore(gstate);
		}
		Graphics g2 = g;
		RectangleF r = card;
		float rad = num;
		Color c2;
		if (on)
		{
			c2 = Theme.A(Theme.Accent, 120);
		}
		else
		{
			c2 = ((hover & enabled) ? Theme.Line : Theme.LineSoft);
		}
		Draw.Stroke(g2, r, rad, c2);
		if (Focused && ShowFocusCues)
		{
			Draw.Stroke(g, new RectangleF(card.X + 2, card.Y + 2, card.Width - 4, card.Height - 4), num - 2f, Theme.A(Theme.Accent, 200), 1.5f);
		}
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

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
