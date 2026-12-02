using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class Stepper : Control
{
	private readonly TextBox box = new TextBox
	{
		BorderStyle = BorderStyle.None,
		BackColor = Theme.Surface2,
		ForeColor = Theme.Text,
		Font = Theme.BodyBold,
		TextAlign = HorizontalAlignment.Center
	};

	public int Min;

	public int Max;

	public int Step;

	private int value;

	public string Suffix;

	private int hot;

	private readonly Timer repeat = new Timer();

	private int repeatDir;

	private int repeatCount;

	public int Value
	{
		get
		{
			return value;
		}
		set
		{
			int num = Clamp(value);
			if (num == this.value)
			{
				box.Text = num.ToString();
				return;
			}
			this.value = num;
			box.Text = num.ToString();
			if (ValueChanged != null)
			{
				ValueChanged();
			}
			Invalidate();
		}
	}

	private int Btn => Height;

	public event Action ValueChanged;

	public Stepper(int min, int max, int step, int val, string suffix)
	{
		Min = min;
		Max = max;
		Step = step;
		Suffix = suffix;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Theme.Surface;
		Size = new Size(Theme.Px(170f), Theme.Px(40f));
		Controls.Add(box);
		value = Clamp(val);
		box.Text = value.ToString();
		box.KeyDown += (object s, KeyEventArgs e) =>
		{
			if (e.KeyCode == Keys.Return)
			{
				Commit();
				e.SuppressKeyPress = true;
			}
			else if (e.KeyCode == Keys.Up)
			{
				Bump(1);
				e.Handled = true;
			}
			else if (e.KeyCode == Keys.Down)
			{
				Bump(-1);
				e.Handled = true;
			}
		};
		box.KeyPress += (object s, KeyPressEventArgs e) =>
		{
			if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
			{
				e.Handled = true;
			}
		};
		box.Leave += (object s, EventArgs e) =>
		{
			Commit();
		};
		box.MouseWheel += (object s, MouseEventArgs e) =>
		{
			Bump((e.Delta > 0) ? 1 : (-1));
		};
		repeat.Tick += (object s, EventArgs e) =>
		{
			repeatCount++;
			repeat.Interval = ((repeatCount > 8) ? 40 : 90);
			Bump(repeatDir * ((repeatCount <= 20) ? 1 : 5));
		};
	}

	private int Clamp(int v)
	{
		return Math.Max(Min, Math.Min(Max, v));
	}

	private void Commit()
	{
		Value = (int.TryParse(box.Text, out var result) ? result : value);
	}

	private void Bump(int n)
	{
		Commit();
		Value = value + n * Step;
	}

	protected override void OnLayout(LayoutEventArgs e)
	{
		base.OnLayout(e);
		int num = ((!string.IsNullOrEmpty(Suffix)) ? (Draw.Measure(Suffix, Theme.Small).Width + Theme.Px(4f)) : 0);
		int val = Width - Btn * 2 - num;
		box.SetBounds(Btn, (Height - box.PreferredHeight) / 2 + 1, Math.Max(20, val), box.PreferredHeight);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		Draw.Hq(graphics);
		RectangleF r = new RectangleF(0.5f, 0.5f, (float)Width - 1.5f, (float)Height - 1.5f);
		Draw.Fill(graphics, r, r.Height / 2f, Theme.Surface2);
		Draw.Stroke(graphics, r, r.Height / 2f, box.Focused ? Theme.A(Theme.Accent, 160) : Theme.Line);
		float num = Theme.Px(5f);
		RectangleF r2 = new RectangleF(num, num, (float)Btn - num * 2f, (float)Height - num * 2f);
		RectangleF r3 = new RectangleF((float)(Width - Btn) + num, num, (float)Btn - num * 2f, (float)Height - num * 2f);
		Draw.Fill(graphics, r2, r2.Height / 2f, (hot == -1) ? Theme.Surface3 : Theme.A(Theme.Surface3, 120));
		if (hot == 1)
		{
			using LinearGradientBrush b = Draw.Grad(r3, Theme.Accent, Theme.Accent2);
			Draw.Fill(graphics, r3, r3.Height / 2f, b);
		}
		else
		{
			Draw.Fill(graphics, r3, r3.Height / 2f, Theme.A(Theme.Surface3, 120));
		}
		float num2 = Theme.Px(14f);
		Icons.Draw(graphics, "minus", new RectangleF(r2.X + (r2.Width - num2) / 2f, r2.Y + (r2.Height - num2) / 2f, num2, num2), Theme.Text);
		Icons.Draw(graphics, "plus", new RectangleF(r3.X + (r3.Width - num2) / 2f, r3.Y + (r3.Height - num2) / 2f, num2, num2), Theme.Text);
		if (!string.IsNullOrEmpty(Suffix))
		{
			Size size = Draw.Measure(Suffix, Theme.Small);
			Draw.Text(graphics, Suffix, Theme.Small, Theme.Muted, Width - Btn - size.Width - Theme.Px(2f), (Height - size.Height) / 2);
		}
	}

	private int Zone(Point p)
	{
		if (p.X >= Btn)
		{
			return (p.X > Width - Btn) ? 1 : 0;
		}
		return -1;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int num = Zone(e.Location);
		if (num != hot)
		{
			hot = num;
			Cursor = ((num != 0) ? Cursors.Hand : Cursors.Default);
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hot = 0;
		repeat.Stop();
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		int num = Zone(e.Location);
		if (num == 0)
		{
			box.Focus();
			return;
		}
		Bump(num);
		repeatDir = num;
		repeatCount = 0;
		repeat.Interval = 400;
		repeat.Start();
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		repeat.Stop();
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Bump((e.Delta > 0) ? 1 : (-1));
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			repeat.Dispose();
		}
		base.Dispose(disposing);
	}
}
