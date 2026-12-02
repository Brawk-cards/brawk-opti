using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class ActionBar : Control
{
	public string Active = "reco";

	public int Count;

	public int Warn;

	public int Adv;

	private bool busy;

	public string BusyText = "Application en cours…";

	private static readonly string[][] Presets = new string[4][]
	{
		new string[2] { "best", "Optimal" },
		new string[2] { "reco", "Prudent" },
		new string[2] { "max", "Performance max" },
		new string[2] { "none", "Rien" }
	};

	private readonly List<Rectangle> seg = new List<Rectangle>();

	private Rectangle apply;

	private int hot = -2;

	private float shimmer;

	private readonly Timer anim = new Timer
	{
		Interval = 30
	};

	public bool Busy
	{
		get
		{
			return busy;
		}
		set
		{
			busy = value;
			if (busy)
			{
				anim.Start();
			}
			else
			{
				anim.Stop();
			}
			Invalidate();
		}
	}

	public event Action<string> PresetClicked;

	public event Action ApplyClicked;

	public ActionBar()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Height = Theme.Px(80f);
		BackColor = Theme.Side;
		anim.Tick += (object s, EventArgs e) =>
		{
			shimmer = (shimmer + 0.025f) % 1f;
			Invalidate(apply);
		};
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			anim.Dispose();
		}
		base.Dispose(disposing);
	}

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	protected override void WndProc(ref Message m)
	{
		if (!Chrome.Pass(ref m))
		{
			base.WndProc(ref m);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Side);
		Draw.Hq(graphics);
		using (Pen pen = new Pen(Theme.LineSoft))
		{
			graphics.DrawLine(pen, 0, 0, Width, 0);
		}
		int num = P(28f);
		seg.Clear();
		int num2 = P(40f);
		int num3 = (Height - num2) / 2;
		int[] array = Presets.Select((string[] pz) => Draw.Measure(pz[1], Theme.SmallBold).Width + P(30f)).ToArray();
		Rectangle rectangle = new Rectangle(num, num3, array.Sum() + P(8f), num2);
		Draw.Fill(graphics, rectangle, (float)num2 / 2f, Theme.Surface2);
		Draw.Stroke(graphics, rectangle, (float)num2 / 2f, Theme.LineSoft);
		int num4 = rectangle.X + P(4f);
		for (int num5 = 0; num5 < Presets.Length; num5++)
		{
			Rectangle rectangle2 = new Rectangle(num4, num3 + P(4f), array[num5], num2 - P(8f));
			seg.Add(rectangle2);
			bool flag = Active == Presets[num5][0];
			if (flag)
			{
				using LinearGradientBrush b = Draw.Grad(rectangle2, Theme.A(Theme.Accent, 70), Theme.A(Theme.Accent2, 70));
				Draw.Fill(graphics, rectangle2, (float)rectangle2.Height / 2f, b);
			}
			else if (hot == num5 && !busy)
			{
				Draw.Fill(graphics, rectangle2, (float)rectangle2.Height / 2f, Theme.Surface3);
			}
			Graphics g = graphics;
			string t = Presets[num5][1];
			Font smallBold = Theme.SmallBold;
			Color c;
			if (flag)
			{
				c = Theme.Text;
			}
			else
			{
				c = (busy ? Theme.Dim : Theme.Muted);
			}
			Draw.Text(g, t, smallBold, c, rectangle2, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			num4 += array[num5];
		}
		string t2;
		if (busy)
		{
			t2 = BusyText;
		}
		else
		{
			t2 = ((Count > 0) ? ("Appliquer les " + Count + " actions") : "Rien à appliquer");
		}
		Size size = Draw.Measure(t2, Theme.BodyBold);
		int num6 = size.Width + P(70f);
		int num7 = P(48f);
		apply = new Rectangle(Width - num - num6, (Height - num7) / 2, num6, num7);
		bool flag2 = !busy && Count > 0;
		if (flag2 || busy)
		{
			using (LinearGradientBrush b2 = Draw.Grad(apply, Theme.Accent, Theme.Accent2))
			{
				Draw.Fill(graphics, apply, (float)num7 / 2f, b2);
			}
			if (busy)
			{
				using GraphicsPath clip = Draw.Round(apply, (float)num7 / 2f);
				GraphicsState gstate = graphics.Save();
				graphics.SetClip(clip);
				float num8 = (float)apply.X - (float)apply.Width * 0.4f + shimmer * (float)apply.Width * 1.8f;
				RectangleF rect = new RectangleF(num8, apply.Y, (float)apply.Width * 0.4f, apply.Height);
				using (LinearGradientBrush linearGradientBrush = new LinearGradientBrush(rect, Theme.A(Color.White, 0), Theme.A(Color.White, 0), 0f))
				{
					ColorBlend colorBlend = new ColorBlend();
					colorBlend.Colors = new Color[3]
					{
						Theme.A(Color.White, 0),
						Theme.A(Color.White, 60),
						Theme.A(Color.White, 0)
					};
					colorBlend.Positions = new float[3] { 0f, 0.5f, 1f };
					ColorBlend interpolationColors = colorBlend;
					linearGradientBrush.InterpolationColors = interpolationColors;
					graphics.FillRectangle(linearGradientBrush, rect);
				}
				graphics.Restore(gstate);
			}
			else if (hot == -1)
			{
				Draw.Fill(graphics, apply, (float)num7 / 2f, Theme.A(Color.White, 28));
			}
		}
		else
		{
			Draw.Fill(graphics, apply, (float)num7 / 2f, Theme.Surface2);
		}
		Color c2 = ((flag2 || busy) ? Color.White : Theme.Dim);
		Icons.Draw(graphics, "bolt", new RectangleF(apply.X + P(22f), (float)apply.Y + (float)(num7 - P(18f)) / 2f, P(18f), P(18f)), c2);
		Draw.Text(graphics, t2, Theme.BodyBold, c2, apply.X + P(48f), apply.Y + (num7 - size.Height) / 2);
		int num9 = rectangle.Right + P(24f);
		int num10 = apply.X - P(20f) - num9;
		if (num10 > P(120f) && !busy)
		{
			string t3 = Count + ((Count > 1) ? " actions choisies" : " action choisie");
			List<string> list = new List<string>();
			if (Warn > 0)
			{
				list.Add(Warn + " à savoir");
			}
			if (Adv > 0)
			{
				list.Add(Adv + ((Adv > 1) ? " avancées" : " avancée"));
			}
			string t4 = ((list.Count > 0) ? string.Join(" · ", list) : "Que des réglages sûrs");
			Size size2 = Draw.Measure(t3, Theme.SmallBold);
			Size size3 = Draw.Measure(t4, Theme.Small);
			int num11 = (Height - size2.Height - size3.Height - P(3f)) / 2;
			Draw.Text(graphics, t3, Theme.SmallBold, Theme.Text, new Rectangle(num9, num11, num10, size2.Height + 1), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
			Draw.Text(graphics, t4, Theme.Small, Theme.Muted, new Rectangle(num9, num11 + size2.Height + P(3f), num10, size3.Height + 1), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
	}

	private int Hit(Point p)
	{
		if (apply.Contains(p))
		{
			return -1;
		}
		for (int i = 0; i < seg.Count; i++)
		{
			if (seg[i].Contains(p))
			{
				return i;
			}
		}
		return -2;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int num = Hit(e.Location);
		if (num != hot)
		{
			hot = num;
			Cursor = ((num != -2 && !busy && (num != -1 || Count > 0)) ? Cursors.Hand : Cursors.Default);
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hot = -2;
		Invalidate();
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		if (!busy)
		{
			int num = Hit(e.Location);
			if (num == -1 && Count > 0 && ApplyClicked != null)
			{
				ApplyClicked();
			}
			else if (num >= 0 && PresetClicked != null)
			{
				PresetClicked(Presets[num][0]);
			}
		}
	}
}
