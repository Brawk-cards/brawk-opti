using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class Dashboard : Control, IRow, IKeep
{
	public List<Tuple<string, string, string>> Tiles = new List<Tuple<string, string, string>>();

	public List<Alert> Alerts = new List<Alert>();

	public int Score = -1;

	public string Headline = "";

	public string Sub = "";

	public bool Scanning;

	private float spin;

	private readonly Timer spinT = new Timer
	{
		Interval = 16
	};

	private Rectangle cta;

	private readonly List<Rectangle> alertRects = new List<Rectangle>();

	private int hotAlert = -1;

	private bool hotCta;

	private int HeroH => P(196f);

	private int LabelH => P(46f);

	private int AlertH => P(56f);

	public event Action<Alert> AlertClicked;

	public event Action DiagClicked;

	public Dashboard()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		spinT.Tick += (object s, EventArgs e) =>
		{
			spin = (spin + 6f) % 360f;
			Invalidate(new Rectangle(0, 0, Width, HeroH));
		};
	}

	public void SetScanning(bool on)
	{
		Scanning = on;
		if (on)
		{
			spinT.Start();
		}
		else
		{
			spinT.Stop();
		}
		Invalidate();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			spinT.Dispose();
		}
		base.Dispose(disposing);
	}

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	private int Cols(int w)
	{
		if (w < P(760f))
		{
			return 2;
		}
		return 3;
	}

	private int TileW(int w)
	{
		int num = Cols(w);
		return (w - P(12f) * (num - 1)) / num;
	}

	private int TileH(Tuple<string, string, string> t, int tw)
	{
		int num = tw - P(84f);
		int num2 = P(16f) + Draw.Measure("A", Theme.Tiny).Height + P(4f) + Draw.Measure(t.Item2, Theme.BodyBold, num).Height;
		if (!string.IsNullOrEmpty(t.Item3))
		{
			num2 += P(3f) + Draw.Measure(t.Item3, Theme.Small, num).Height;
		}
		return Math.Max(P(76f), num2 + P(16f));
	}

	private int TilesH(int w)
	{
		if (Tiles.Count == 0)
		{
			return 0;
		}
		int num = Cols(w);
		int tw = TileW(w);
		int num2 = LabelH;
		for (int i = 0; i < Tiles.Count; i += num)
		{
			num2 += Tiles.Skip(i).Take(num).Max((Tuple<string, string, string> t) => TileH(t, tw)) + P(12f);
		}
		return num2;
	}

	public int MeasureHeight(int width)
	{
		int num = HeroH + TilesH(width);
		if (Alerts.Count > 0)
		{
			num += LabelH + Alerts.Count * (AlertH + P(8f));
		}
		return num + P(6f);
	}

	private void Label(Graphics g, string t, int y)
	{
		t = t.ToUpperInvariant();
		Size size = Draw.Measure(t, Theme.Tiny);
		int num = y + LabelH - size.Height - P(14f);
		Draw.Text(g, t, Theme.Tiny, Theme.Dim, 2, num);
		using Pen pen = new Pen(Theme.LineSoft);
		g.DrawLine(pen, size.Width + P(14f), num + size.Height / 2, Width, num + size.Height / 2);
	}

	private static string TileIcon(string l)
	{
		return l switch
		{
			"Processeur" => "chip", 
			"Carte graphique" => "gpu", 
			"Mémoire" => "ram", 
			"Windows" => "window", 
			"Stockage" => "disk", 
			_ => "pc", 
		};
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		int num = Width;
		Rectangle rectangle = new Rectangle(0, 0, num - 1, HeroH - P(14f));
		using (GraphicsPath graphicsPath = Draw.Round(rectangle, P(26f)))
		{
			using (SolidBrush brush = new SolidBrush(Theme.Surface))
			{
				graphics.FillPath(brush, graphicsPath);
			}
			Glow.Paint(graphics, graphicsPath, new RectangleF((float)num * 0.45f, (float)(-rectangle.Height) * 0.9f, (float)num * 0.8f, (float)rectangle.Height * 2.2f), Theme.Accent2, 70);
			Glow.Paint(graphics, graphicsPath, new RectangleF((float)(-num) * 0.15f, (float)rectangle.Height * 0.2f, (float)num * 0.5f, (float)rectangle.Height * 1.6f), Theme.Accent, 38);
			using Pen pen = new Pen(Theme.LineSoft);
			graphics.DrawPath(pen, graphicsPath);
		}
		int num2 = P(132f);
		RectangleF r = new RectangleF(P(30f), (float)(rectangle.Height - num2) / 2f, num2, num2);
		float thick = P(11f);
		if (Scanning)
		{
			Draw.Ring(graphics, r, thick, 0f);
			Draw.Ring(graphics, r, thick, 0.22f, spin, track: false);
			Icons.Draw(graphics, "search", new RectangleF(r.X + (float)num2 / 2f - (float)P(14f), r.Y + (float)num2 / 2f - (float)P(14f), P(28f), P(28f)), Theme.Muted);
		}
		else if (Score >= 0)
		{
			Draw.Ring(graphics, r, thick, (float)Score / 100f);
			string t = Score.ToString();
			Size size = Draw.Measure(t, Theme.Score);
			Size size2 = Draw.Measure("%", Theme.BodyBold);
			int num3 = (int)(r.X + (float)(num2 - size.Width - size2.Width) / 2f);
			int num4 = (int)(r.Y + (float)num2 / 2f - (float)size.Height / 2f - (float)P(6f));
			Draw.Text(graphics, t, Theme.Score, Theme.Text, num3, num4);
			Draw.Text(graphics, "%", Theme.BodyBold, Theme.Muted, num3 + size.Width, num4 + P(8f));
			Size size3 = Draw.Measure("OPTIMISÉ", Theme.Tiny);
			Draw.Text(graphics, "OPTIMISÉ", Theme.Tiny, Theme.Dim, (int)(r.X + (float)(num2 - size3.Width) / 2f), num4 + size.Height);
		}
		else
		{
			Draw.Ring(graphics, r, thick, 0f);
			Icons.Draw(graphics, "gauge", new RectangleF(r.X + (float)num2 / 2f - (float)P(16f), r.Y + (float)num2 / 2f - (float)P(16f), P(32f), P(32f)), Theme.Dim);
		}
		int num5 = (int)r.Right + P(34f);
		int num6 = num - num5 - P(30f);
		Size size4 = Draw.Measure(Headline, Theme.H3, num6);
		Size size5 = Draw.Measure(Sub, Theme.Small, num6);
		int num7 = ((!Scanning) ? (Draw.Measure("A", Theme.SmallBold).Height + P(16f)) : 0);
		int num8 = size4.Height + P(8f) + size5.Height + ((num7 > 0) ? (P(14f) + num7) : 0);
		int num9 = Math.Max(P(16f), (rectangle.Height - num8) / 2);
		Draw.Text(graphics, Headline, Theme.H3, Theme.Text, new Rectangle(num5, num9, num6, size4.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		num9 += size4.Height + P(8f);
		Draw.Text(graphics, Sub, Theme.Small, Theme.Muted, new Rectangle(num5, num9, num6, size5.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		num9 += size5.Height + P(14f);
		cta = Rectangle.Empty;
		if (num7 > 0)
		{
			Size size6 = Draw.Measure("Voir ce que je te recommande", Theme.SmallBold);
			cta = new Rectangle(num5, num9, size6.Width + P(46f), num7);
			Draw.Fill(graphics, cta, (float)cta.Height / 2f, hotCta ? Theme.A(Theme.Accent, 60) : Theme.A(Theme.Accent, 34));
			Draw.Text(graphics, "Voir ce que je te recommande", Theme.SmallBold, Theme.Text, cta.X + P(16f), cta.Y + (cta.Height - size6.Height) / 2);
			Icons.Draw(graphics, "chevdown", new RectangleF(cta.Right - P(26f), (float)cta.Y + (float)(cta.Height - P(14f)) / 2f, P(14f), P(14f)), Theme.Accent);
		}
		int num10 = HeroH;
		if (Tiles.Count > 0)
		{
			Label(graphics, "Ta config", num10);
			num10 += LabelH;
			int num11 = Cols(num);
			int tw2 = TileW(num);
			for (int i = 0; i < Tiles.Count; i += num11)
			{
				List<Tuple<string, string, string>> list = Tiles.Skip(i).Take(num11).ToList();
				int num12 = list.Max((Tuple<string, string, string> t3) => TileH(t3, tw2));
				for (int num13 = 0; num13 < list.Count; num13++)
				{
					Tuple<string, string, string> tuple = list[num13];
					Rectangle rectangle2 = new Rectangle(num13 * (tw2 + P(12f)), num10, tw2 - 1, num12 - 1);
					Draw.Fill(graphics, rectangle2, P(18f), Theme.Surface);
					Draw.Stroke(graphics, rectangle2, P(18f), Theme.LineSoft);
					RectangleF r2 = new RectangleF(rectangle2.X + P(16f), rectangle2.Y + P(16f), P(38f), P(38f));
					using (LinearGradientBrush b = Draw.Grad(r2, Theme.A(Theme.Accent, 50), Theme.A(Theme.Accent2, 50), 45f))
					{
						Draw.Fill(graphics, r2, P(11f), b);
					}
					Icons.Draw(graphics, TileIcon(tuple.Item1), new RectangleF(r2.X + (float)P(9f), r2.Y + (float)P(9f), P(20f), P(20f)), Theme.Text);
					int num14 = rectangle2.X + P(68f);
					int num15 = rectangle2.Width - P(84f);
					int num16 = rectangle2.Y + P(16f);
					string t2 = tuple.Item1.ToUpperInvariant();
					Draw.Text(graphics, t2, Theme.Tiny, Theme.Dim, num14, num16);
					num16 += Draw.Measure(t2, Theme.Tiny).Height + P(4f);
					Size size7 = Draw.Measure(tuple.Item2, Theme.BodyBold, num15);
					Draw.Text(graphics, tuple.Item2, Theme.BodyBold, Theme.Text, new Rectangle(num14, num16, num15, size7.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
					num16 += size7.Height + P(3f);
					if (!string.IsNullOrEmpty(tuple.Item3))
					{
						Draw.Text(graphics, tuple.Item3, Theme.Small, Theme.Muted, new Rectangle(num14, num16, num15, rectangle2.Bottom - num16), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
					}
				}
				num10 += num12 + P(12f);
			}
		}
		alertRects.Clear();
		if (Alerts.Count <= 0)
		{
			return;
		}
		Label(graphics, "À regarder", num10);
		num10 += LabelH;
		for (int num17 = 0; num17 < Alerts.Count; num17++)
		{
			Alert alert = Alerts[num17];
			Rectangle rectangle3 = new Rectangle(0, num10, num - 1, AlertH - 1);
			alertRects.Add(rectangle3);
			bool flag = hotAlert == num17 && alert.Target != null;
			Draw.Fill(graphics, rectangle3, P(18f), flag ? Theme.Surface2 : Theme.Surface);
			Draw.Stroke(graphics, rectangle3, P(18f), flag ? Theme.Line : Theme.LineSoft);
			Color c;
			if (alert.Kind == "adv")
			{
				c = Theme.Adv;
			}
			else
			{
				c = ((alert.Kind == "warn") ? Theme.Warn : Theme.Safe);
			}
			RectangleF rect = new RectangleF(rectangle3.X + P(14f), (float)rectangle3.Y + (float)(rectangle3.Height - P(32f)) / 2f, P(32f), P(32f));
			using (SolidBrush brush2 = new SolidBrush(Theme.A(c, 34)))
			{
				graphics.FillEllipse(brush2, rect);
			}
			Graphics g = graphics;
			string name;
			if (alert.Kind == "safe")
			{
				name = ((alert.Target == "diag") ? "sparkle" : "check");
			}
			else
			{
				name = ((alert.Kind == "adv") ? "alert" : "info");
			}
			Icons.Draw(g, name, new RectangleF(rect.X + (float)P(7f), rect.Y + (float)P(7f), P(18f), P(18f)), c);
			int num18 = (int)rect.Right + P(14f);
			Size size8 = Draw.Measure(alert.Num, Theme.BodyBold);
			int num19 = rectangle3.Y + (rectangle3.Height - size8.Height) / 2;
			Draw.Text(graphics, alert.Num, Theme.BodyBold, c, num18, num19);
			int num20 = ((alert.Target != null) ? (rectangle3.Right - P(40f)) : (rectangle3.Right - P(16f)));
			Draw.Text(graphics, alert.Text, Theme.Body, Theme.Text, new Rectangle(num18 + size8.Width + P(8f), num19, Math.Max(10, num20 - num18 - size8.Width - P(8f)), size8.Height + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
			if (alert.Target != null)
			{
				Icons.Draw(graphics, "chev", new RectangleF(rectangle3.Right - P(32f), (float)rectangle3.Y + (float)(rectangle3.Height - P(16f)) / 2f, P(16f), P(16f)), flag ? Theme.Text : Theme.Dim);
			}
			num10 += AlertH + P(8f);
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int num = -1;
		for (int i = 0; i < alertRects.Count; i++)
		{
			if (alertRects[i].Contains(e.Location))
			{
				num = i;
			}
		}
		bool flag = cta.Contains(e.Location);
		if (num != hotAlert || flag != hotCta)
		{
			hotAlert = num;
			hotCta = flag;
			Invalidate();
		}
		Cursor = ((flag || (num >= 0 && num < Alerts.Count && Alerts[num].Target != null)) ? Cursors.Hand : Cursors.Default);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hotAlert = -1;
		hotCta = false;
		Invalidate();
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		if (cta.Contains(e.Location))
		{
			if (DiagClicked != null)
			{
				DiagClicked();
			}
			return;
		}
		for (int i = 0; i < alertRects.Count && i < Alerts.Count; i++)
		{
			if (alertRects[i].Contains(e.Location) && Alerts[i].Target != null && AlertClicked != null)
			{
				AlertClicked(Alerts[i]);
			}
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
