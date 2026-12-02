using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class ScanHero : Control, IRow, IKeep
{
	public enum St
	{
		Idle,
		Scanning,
		Done,
		Installing
	}

	private St state;

	public int Step;

	public readonly string[] StepRes = new string[3];

	public int Found;

	public int InstTotal;

	public int InstDone;

	public string Head = "Analyse complète du PC";

	public string Sub = "Clique sur le rond : je passe tout ton PC en revue (config, antivirus, réglages, BIOS) et je cherche les mises à jour de Windows, des pilotes et de tes logiciels.";

	public bool CanInstall;

	private static readonly string[] StepNames = new string[3] { "Ton PC : config et inventaire", "Windows Update : mises à jour et pilotes", "Logiciels à mettre à jour" };

	private Rectangle circle;

	private Rectangle bInstall;

	private Rectangle bScan;

	private int hot = -1;

	private float spin;

	private float ex = 1f;

	private readonly Timer anim = new Timer
	{
		Interval = 16
	};

	private bool Big
	{
		get
		{
			if (state != St.Idle)
			{
				return state == St.Scanning;
			}
			return true;
		}
	}

	public St State
	{
		get
		{
			return state;
		}
		set
		{
			bool big = Big;
			state = value;
			if (Big && !big)
			{
				ex = 1f;
				if (HeightChanged != null)
				{
					HeightChanged();
				}
			}
			anim.Start();
			Invalidate();
		}
	}

	private int BigH => P(560f);

	private int SmallH => P(214f);

	public event Action ScanClicked;

	public event Action InstallClicked;

	public event Action HeightChanged;

	public ScanHero()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		anim.Tick += (object s, EventArgs e) =>
		{
			bool flag = state == St.Scanning || state == St.Installing;
			if (flag)
			{
				spin = (spin + 0.012f) % 1f;
			}
			float num = (Big ? 1f : 0f);
			if (Math.Abs(ex - num) > 0.002f)
			{
				ex += (num - ex) * 0.16f;
				if (Math.Abs(ex - num) < 0.004f)
				{
					ex = num;
				}
				if (HeightChanged != null)
				{
					HeightChanged();
				}
			}
			else if (!flag)
			{
				anim.Stop();
			}
			Invalidate();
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

	public int MeasureHeight(int width)
	{
		return (int)Math.Round((float)SmallH + (float)(BigH - SmallH) * ex);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		Rectangle rectangle = new Rectangle(0, 0, Width - 1, Height - P(14f));
		using GraphicsPath graphicsPath = Draw.Round(rectangle, P(28f));
		using (SolidBrush brush = new SolidBrush(Theme.Surface))
		{
			graphics.FillPath(brush, graphicsPath);
		}
		Glow.Paint(graphics, graphicsPath, new RectangleF((float)Width * 0.1f, (float)(-rectangle.Height) * 0.9f, (float)Width * 0.8f, (float)rectangle.Height * 1.9f), Theme.Accent, 50);
		Glow.Paint(graphics, graphicsPath, new RectangleF((float)Width * 0.45f, (float)rectangle.Height * 0.2f, (float)Width * 0.7f, (float)rectangle.Height * 1.6f), Theme.Accent2, 34);
		using (Pen pen = new Pen(Theme.LineSoft))
		{
			graphics.DrawPath(pen, graphicsPath);
		}
		GraphicsState gstate = graphics.Save();
		graphics.SetClip(graphicsPath);
		if (Big)
		{
			PaintBig(graphics, rectangle);
		}
		else
		{
			PaintSmall(graphics, rectangle);
		}
		graphics.Restore(gstate);
	}

	private void PaintBig(Graphics g, Rectangle card)
	{
		int num = card.Width / 2;
		int num2 = P(40f);
		Size size = Draw.Measure(Head, Theme.H1);
		Draw.Text(g, Head, Theme.H1, Theme.Text, num - size.Width / 2, num2);
		num2 += size.Height + P(6f);
		int num3 = Math.Min(P(620f), card.Width - P(80f));
		int num4 = Math.Min(Draw.Measure(Sub, Theme.Small, num3).Height, Draw.Measure("A\nA", Theme.Small).Height);
		Draw.Text(g, Sub, Theme.Small, Theme.Muted, new Rectangle(num - num3 / 2, num2, num3, num4 + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		num2 += num4 + P(30f);
		int num5 = P(236f);
		circle = new Rectangle(num - num5 / 2, num2, num5, num5);
		PaintCircle(g, new RectangleF(circle.X, circle.Y, num5, num5), P(14f), big: true);
		num2 += num5 + P(30f);
		int num6 = Math.Min(P(460f), card.Width - P(80f));
		int num7 = num - num6 / 2;
		PaintSteps(g, num7, num2, num6, P(32f));
	}

	private void PaintSmall(Graphics g, Rectangle card)
	{
		int num = P(132f);
		int num2 = Math.Max(P(20f), (card.Height - num) / 2);
		circle = new Rectangle(P(34f), num2, num, num);
		PaintCircle(g, new RectangleF(circle.X, circle.Y, num, num), P(10f), big: false);
		int num3 = circle.Right + P(36f);
		int num4 = Math.Max(P(200f), card.Width - num3 - P(32f));
		int num5 = P(30f) + P(22f) + P(22f) + P(16f) + P(42f);
		int num6 = Math.Max(P(16f), (card.Height - num5) / 2);
		Size size = Draw.Measure(Head, Theme.H3);
		Draw.Text(g, Head, Theme.H3, Theme.Text, new Rectangle(num3, num6, num4, size.Height + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		num6 += size.Height + P(2f);
		Draw.Text(g, Sub, Theme.Small, Theme.Muted, new Rectangle(num3, num6, num4, P(20f)), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		num6 += P(22f);
		string[] array = StepRes.Where((string r) => !string.IsNullOrEmpty(r)).ToArray();
		if (array.Length != 0)
		{
			Icons.Draw(g, "check", new RectangleF(num3, num6 + P(2f), P(14f), P(14f)), Theme.Safe);
			Draw.Text(g, string.Join("   ·   ", array), Theme.SmallBold, Theme.Dim, new Rectangle(num3 + P(22f), num6, num4 - P(22f), P(20f)), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
		num6 += P(22f) + P(16f);
		string t = ((state == St.Installing) ? "Installation en cours…" : ("Tout mettre à jour" + ((Found > 0) ? (" (" + Found + ")") : "")));
		Size size2 = Draw.Measure(t, Theme.BodyBold);
		bInstall = new Rectangle(num3, num6, size2.Width + P(64f), P(42f));
		bool flag = CanInstall && state == St.Done && Found > 0;
		if (flag)
		{
			using (LinearGradientBrush b = Draw.Grad(bInstall, Theme.Accent, Theme.Accent2))
			{
				Draw.Fill(g, bInstall, (float)bInstall.Height / 2f, b);
			}
			if (hot == 1)
			{
				Draw.Fill(g, bInstall, (float)bInstall.Height / 2f, Theme.A(Color.White, 28));
			}
		}
		else
		{
			Draw.Fill(g, bInstall, (float)bInstall.Height / 2f, Theme.Surface3);
		}
		Color c = (flag ? Color.White : Theme.Dim);
		Icons.Draw(g, "download", new RectangleF(bInstall.X + P(20f), (float)bInstall.Y + (float)(bInstall.Height - P(17f)) / 2f, P(17f), P(17f)), c);
		Draw.Text(g, t, Theme.BodyBold, c, bInstall.X + P(44f), bInstall.Y + (bInstall.Height - size2.Height) / 2);
		string t2 = "Analyser à nouveau";
		Size size3 = Draw.Measure(t2, Theme.BodyBold);
		bScan = new Rectangle(bInstall.Right + P(10f), num6, size3.Width + P(60f), P(42f));
		bool flag2 = state == St.Done;
		Draw.Fill(g, bScan, (float)bScan.Height / 2f, ((hot == 2) & flag2) ? Theme.Surface3 : Theme.Surface2);
		Draw.Stroke(g, bScan, (float)bScan.Height / 2f, Theme.Line);
		Color c2 = (flag2 ? Theme.Text : Theme.Dim);
		Icons.Draw(g, "refresh", new RectangleF(bScan.X + P(18f), (float)bScan.Y + (float)(bScan.Height - P(16f)) / 2f, P(16f), P(16f)), c2);
		Draw.Text(g, t2, Theme.BodyBold, c2, bScan.X + P(42f), bScan.Y + (bScan.Height - size3.Height) / 2);
	}

	private void PaintCircle(Graphics g, RectangleF cr, float thick, bool big)
	{
		float num = cr.Width;
		if (state == St.Idle)
		{
			using (GraphicsPath graphicsPath = new GraphicsPath())
			{
				graphicsPath.AddEllipse(RectangleF.Inflate(cr, P(26f), P(26f)));
				PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
				pathGradientBrush.CenterColor = Theme.A(Theme.Accent, (hot == 0) ? 120 : 80);
				pathGradientBrush.SurroundColors = new Color[1] { Theme.A(Theme.Accent, 0) };
				using PathGradientBrush brush = pathGradientBrush;
				g.FillPath(brush, graphicsPath);
			}
			using (Pen pen = new Pen(Theme.A(Theme.Accent, (hot == 0) ? 110 : 60), P(2f)))
			{
				g.DrawEllipse(pen, RectangleF.Inflate(cr, -P(2f), -P(2f)));
			}
			RectangleF rectangleF = RectangleF.Inflate(cr, -P(16f), -P(16f));
			using (LinearGradientBrush brush2 = Draw.Grad(rectangleF, Theme.Accent, Theme.Accent2, 45f))
			{
				g.FillEllipse(brush2, rectangleF);
			}
			if (hot == 0)
			{
				using SolidBrush brush3 = new SolidBrush(Theme.A(Color.White, 26));
				g.FillEllipse(brush3, rectangleF);
			}
			float num2 = (big ? P(46f) : P(30f));
			Icons.Draw(g, "search", new RectangleF(rectangleF.X + (rectangleF.Width - num2) / 2f, rectangleF.Y + rectangleF.Height / 2f - num2 - (float)P(4f), num2, num2), Color.White);
			CenterText(g, "ANALYSER", big ? Theme.H2 : Theme.BodyBold, Color.White, rectangleF, rectangleF.Y + rectangleF.Height / 2f + (float)P(8f));
			return;
		}
		if (state == St.Scanning)
		{
			using (Pen pen2 = new Pen(Theme.Surface3, thick))
			{
				g.DrawEllipse(pen2, RectangleF.Inflate(cr, (0f - thick) / 2f, (0f - thick) / 2f));
			}
			Draw.Ring(g, cr, thick, 0.28f, spin * 360f - 90f, track: false);
			using (Pen pen3 = new Pen(Theme.A(Theme.Accent2, 90), P(3f))
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			})
			{
				g.DrawArc(pen3, RectangleF.Inflate(cr, 0f - thick - (float)P(12f), 0f - thick - (float)P(12f)), (0f - spin) * 540f, 70f);
			}
			CenterBig(g, Math.Min(99, (int)((float)Step * 33.3f + 10f + 20f * (float)Math.Abs(Math.Sin((double)spin * Math.PI)))) + " %", "ANALYSE EN COURS", cr, Theme.Text);
			return;
		}
		if (state == St.Installing)
		{
			float num3 = ((InstTotal > 0) ? ((float)InstDone / (float)InstTotal) : 0f);
			using (Pen pen4 = new Pen(Theme.Surface3, thick))
			{
				g.DrawEllipse(pen4, RectangleF.Inflate(cr, (0f - thick) / 2f, (0f - thick) / 2f));
			}
			if (num3 > 0.005f)
			{
				Draw.Ring(g, cr, thick, num3, -90f, track: false);
			}
			using (Pen pen5 = new Pen(Theme.A(Color.White, 70), P(3f))
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			})
			{
				g.DrawArc(pen5, RectangleF.Inflate(cr, 0f - thick - (float)P(7f), 0f - thick - (float)P(7f)), spin * 360f, 50f);
			}
			CenterBig(g, InstDone + "/" + InstTotal, "INSTALLÉES", cr, Theme.Text);
			return;
		}
		if (Found == 0)
		{
			using (Pen pen6 = new Pen(Theme.Safe, thick))
			{
				g.DrawEllipse(pen6, RectangleF.Inflate(cr, (0f - thick) / 2f, (0f - thick) / 2f));
			}
			float num4 = P(38f);
			Icons.Draw(g, "check", new RectangleF(cr.X + (num - num4) / 2f, cr.Y + num / 2f - num4 + (float)P(4f), num4, num4), Theme.Safe);
			CenterText(g, "À JOUR", Theme.Tiny, Theme.Muted, cr, cr.Y + num / 2f + (float)P(10f));
		}
		else
		{
			Draw.Ring(g, cr, thick, 1f);
			CenterBig(g, Found.ToString(), "À INSTALLER", cr, Theme.Text);
		}
		if (hot != 0)
		{
			return;
		}
		using Pen pen7 = new Pen(Theme.A(Color.White, 40), P(2f));
		g.DrawEllipse(pen7, RectangleF.Inflate(cr, P(3f), P(3f)));
	}

	private void PaintSteps(Graphics g, int x, int y, int w, int lh)
	{
		for (int i = 0; i < 3; i++)
		{
			RectangleF rect = new RectangleF(x, (float)y + (float)(lh - P(20f)) / 2f, P(20f), P(20f));
			bool flag = state == St.Scanning && Step > i;
			bool flag2 = state == St.Scanning && Step == i;
			if (flag)
			{
				using (SolidBrush brush = new SolidBrush(Theme.A(Theme.Safe, 40)))
				{
					g.FillEllipse(brush, rect);
				}
				Icons.Draw(g, "check", RectangleF.Inflate(rect, -P(4f), -P(4f)), Theme.Safe);
			}
			else if (flag2)
			{
				using (Pen pen = new Pen(Theme.Surface3, P(2.5f)))
				{
					g.DrawEllipse(pen, RectangleF.Inflate(rect, -P(2f), -P(2f)));
				}
				using Pen pen2 = new Pen(Theme.Accent, P(2.5f))
				{
					StartCap = LineCap.Round,
					EndCap = LineCap.Round
				};
				g.DrawArc(pen2, RectangleF.Inflate(rect, -P(2f), -P(2f)), spin * 1080f, 100f);
			}
			else
			{
				using Pen pen3 = new Pen(Theme.Line, P(2f));
				g.DrawEllipse(pen3, RectangleF.Inflate(rect, -P(3f), -P(3f)));
			}
			Font f = (flag2 ? Theme.SmallBold : Theme.Small);
			Draw.Text(g, StepNames[i], f, (flag | flag2) ? Theme.Text : Theme.Dim, new Rectangle(x + P(32f), y, w - P(32f), lh), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			string text = StepRes[i];
			if (!string.IsNullOrEmpty(text) && (flag | flag2))
			{
				Size size = Draw.Measure(text, Theme.SmallBold);
				Draw.Text(g, text, Theme.SmallBold, Theme.Muted, x + w - size.Width, y + (lh - size.Height) / 2);
			}
			y += lh;
		}
	}

	private static void CenterText(Graphics g, string t, Font f, Color c, RectangleF r, float y)
	{
		Size size = Draw.Measure(t, f);
		Draw.Text(g, t, f, c, (int)(r.X + (r.Width - (float)size.Width) / 2f), (int)y);
	}

	private static void CenterBig(Graphics g, string big, string small, RectangleF r, Color c)
	{
		Size size = Draw.Measure(big, Theme.Score);
		Size size2 = Draw.Measure(small, Theme.Tiny);
		float num = r.Y + (r.Height - (float)size.Height - (float)size2.Height) / 2f;
		Draw.Text(g, big, Theme.Score, c, (int)(r.X + (r.Width - (float)size.Width) / 2f), (int)num);
		Draw.Text(g, small, Theme.Tiny, Theme.Dim, (int)(r.X + (r.Width - (float)size2.Width) / 2f), (int)(num + (float)size.Height));
	}

	private int Hit(Point p)
	{
		Point point = new Point(circle.X + circle.Width / 2, circle.Y + circle.Height / 2);
		int num = p.X - point.X;
		int num2 = p.Y - point.Y;
		if (num * num + num2 * num2 <= circle.Width * circle.Width / 4 && (state == St.Idle || state == St.Done))
		{
			return 0;
		}
		if (!Big && ex < 0.05f)
		{
			if (bInstall.Contains(p) && CanInstall && state == St.Done && Found > 0)
			{
				return 1;
			}
			if (bScan.Contains(p) && state == St.Done)
			{
				return 2;
			}
		}
		return -1;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int num = Hit(e.Location);
		if (num != hot)
		{
			hot = num;
			Cursor = ((num >= 0) ? Cursors.Hand : Cursors.Default);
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
		int num = Hit(e.Location);
		if ((num == 0 || num == 2) && ScanClicked != null)
		{
			ScanClicked();
		}
		else if (num == 1 && InstallClicked != null)
		{
			InstallClicked();
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
