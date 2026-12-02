using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

/// <summary>Grande carte du Mode Gaming : bouton rond, animation pendant l'optimisation, étapes cochées.</summary>
internal class GameHero : Control, IRow, IKeep
{
	public enum St
	{
		Off,
		Applying,
		On,
		Restoring
	}

	private St state;

	private string[] names = GamingMode.OnSteps;

	private string[] res = new string[GamingMode.OnSteps.Length];

	private int step = -1;

	private bool restoredMsg;

	public string Since = "";

	private Rectangle circle;

	private bool hot;

	private float spin;

	private float shown;

	private readonly Timer anim = new Timer
	{
		Interval = 16
	};

	public St State => state;

	public bool Busy
	{
		get
		{
			if (state != St.Applying)
			{
				return state == St.Restoring;
			}
			return true;
		}
	}

	public event Action ToggleClicked;

	public GameHero()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		anim.Tick += (object s, EventArgs e) =>
		{
			spin = (spin + 0.012f) % 1f;
			float target = Target();
			shown += (target - shown) * 0.12f;
			if (!Busy && Math.Abs(target - shown) < 0.003f)
			{
				shown = target;
				anim.Stop();
			}
			if (Visible)
			{
				Invalidate();
			}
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

	private float Target()
	{
		if (state == St.On)
		{
			return 1f;
		}
		if (state == St.Off)
		{
			return 0f;
		}
		return Math.Max(0f, Math.Min(1f, (float)Math.Max(0, step) / (float)names.Length));
	}

	public int MeasureHeight(int width)
	{
		return P(150f) + P(236f) + P(40f) + names.Length * P(32f) + P(56f);
	}

	/// <summary>État au lancement de l'appli, sans animation.</summary>
	public void SetIdle(bool active)
	{
		state = active ? St.On : St.Off;
		names = GamingMode.OnSteps;
		res = new string[names.Length];
		step = active ? names.Length : -1;
		shown = active ? 1f : 0f;
		restoredMsg = false;
		Invalidate();
	}

	public void Begin(bool on)
	{
		state = on ? St.Applying : St.Restoring;
		names = on ? GamingMode.OnSteps : GamingMode.OffSteps;
		res = new string[names.Length];
		step = 0;
		shown = 0f;
		restoredMsg = false;
		anim.Start();
		Invalidate();
	}

	public void SetStep(int i, string result)
	{
		if (i < 0 || i >= names.Length)
		{
			return;
		}
		if (result == null)
		{
			step = Math.Max(step, i);
		}
		else
		{
			res[i] = result;
			step = Math.Max(step, i + 1);
		}
		Invalidate();
	}

	public void Finish(bool active)
	{
		restoredMsg = !active && state == St.Restoring;
		state = active ? St.On : St.Off;
		step = names.Length;
		anim.Start();
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(Theme.Bg);
		Draw.Hq(g);
		Rectangle card = new Rectangle(0, 0, Width - 1, Height - P(14f));
		using GraphicsPath path = Draw.Round(card, P(28f));
		using (SolidBrush b = new SolidBrush(Theme.Surface))
		{
			g.FillPath(b, path);
		}
		bool on = state == St.On;
		Glow.Paint(g, path, new RectangleF((float)Width * 0.1f, (float)(-card.Height) * 0.9f, (float)Width * 0.8f, (float)card.Height * 1.9f), on ? Theme.Safe : Theme.Accent, on ? 38 : 50);
		Glow.Paint(g, path, new RectangleF((float)Width * 0.45f, (float)card.Height * 0.2f, (float)Width * 0.7f, (float)card.Height * 1.6f), Theme.Accent2, 34);
		using (Pen pen = new Pen(on ? Theme.A(Theme.Safe, 90) : Theme.LineSoft))
		{
			g.DrawPath(pen, path);
		}
		GraphicsState gs = g.Save();
		g.SetClip(path);
		int cx = card.Width / 2;
		int y = P(36f);
		string head = on ? "Mode Gaming actif" : "Mode Gaming";
		Size hs = Draw.Measure(head, Theme.H1);
		Draw.Text(g, head, Theme.H1, Theme.Text, cx - hs.Width / 2, y);
		y += hs.Height + P(6f);
		string sub;
		switch (state)
		{
		case St.Applying:
			sub = "J'optimise ton PC pour le jeu… Ne ferme pas l'appli, ça prend quelques secondes.";
			break;
		case St.Restoring:
			sub = "Je remets ton PC exactement comme avant…";
			break;
		case St.On:
			sub = "Ton PC est prêt pour jouer" + ((Since.Length > 0) ? (" (depuis le " + Since + ")") : "") + ". Tu peux fermer la fenêtre : le Mode Gaming reste actif près de l'horloge. Reclique sur le rond pour tout remettre comme avant.";
			break;
		default:
			sub = restoredMsg ? "C'est fait : ton PC est revenu exactement comme avant. Reclique sur le rond quand tu veux rejouer." : "Un clic avant de jouer : je ferme ce qui ne sert à rien, je passe ton PC en performances maximales et je vide la RAM. Reclique pour tout remettre comme avant.";
			break;
		}
		int tw = Math.Min(P(640f), card.Width - P(80f));
		int th = Math.Min(Draw.Measure(sub, Theme.Small, tw).Height, Draw.Measure("A\nA", Theme.Small).Height);
		Draw.Text(g, sub, Theme.Small, Theme.Muted, new Rectangle(cx - tw / 2, y, tw, th + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		y += th + P(30f);
		int d = P(236f);
		circle = new Rectangle(cx - d / 2, y, d, d);
		PaintCircle(g, new RectangleF(circle.X, circle.Y, d, d), P(14f));
		y += d + P(34f);
		int sw = Math.Min(P(480f), card.Width - P(80f));
		PaintSteps(g, cx - sw / 2, y, sw, P(32f));
		g.Restore(gs);
	}

	private void PaintCircle(Graphics g, RectangleF cr, float thick)
	{
		float w = cr.Width;
		if (state == St.Off)
		{
			using (GraphicsPath gp = new GraphicsPath())
			{
				gp.AddEllipse(RectangleF.Inflate(cr, P(26f), P(26f)));
				using PathGradientBrush pg = new PathGradientBrush(gp)
				{
					CenterColor = Theme.A(Theme.Accent, hot ? 120 : 80),
					SurroundColors = new Color[1] { Theme.A(Theme.Accent, 0) }
				};
				g.FillPath(pg, gp);
			}
			using (Pen pen = new Pen(Theme.A(Theme.Accent, hot ? 110 : 60), P(2f)))
			{
				g.DrawEllipse(pen, RectangleF.Inflate(cr, -P(2f), -P(2f)));
			}
			RectangleF inner = RectangleF.Inflate(cr, -P(16f), -P(16f));
			using (LinearGradientBrush lg = Draw.Grad(inner, Theme.Accent, Theme.Accent2, 45f))
			{
				g.FillEllipse(lg, inner);
			}
			if (hot)
			{
				using SolidBrush hb = new SolidBrush(Theme.A(Color.White, 26));
				g.FillEllipse(hb, inner);
			}
			float ic = P(54f);
			Icons.Draw(g, "game", new RectangleF(inner.X + (inner.Width - ic) / 2f, inner.Y + inner.Height / 2f - ic - P(2f), ic, ic), Color.White);
			Center(g, "ACTIVER", Theme.H2, Color.White, inner, inner.Y + inner.Height / 2f + P(8f));
			return;
		}
		if (state == St.On)
		{
			using (GraphicsPath gp2 = new GraphicsPath())
			{
				gp2.AddEllipse(RectangleF.Inflate(cr, P(22f), P(22f)));
				using PathGradientBrush pg2 = new PathGradientBrush(gp2)
				{
					CenterColor = Theme.A(Theme.Safe, hot ? 90 : 60),
					SurroundColors = new Color[1] { Theme.A(Theme.Safe, 0) }
				};
				g.FillPath(pg2, gp2);
			}
			RectangleF inner2 = RectangleF.Inflate(cr, -thick, -thick);
			using (SolidBrush ib = new SolidBrush(Theme.Mix(Theme.Surface, Theme.Safe, hot ? 0.2f : 0.12f)))
			{
				g.FillEllipse(ib, inner2);
			}
			using (Pen ring = new Pen(Theme.Safe, thick))
			{
				g.DrawEllipse(ring, RectangleF.Inflate(cr, (0f - thick) / 2f, (0f - thick) / 2f));
			}
			float ic2 = P(50f);
			Icons.Draw(g, "game", new RectangleF(cr.X + (w - ic2) / 2f, cr.Y + w / 2f - ic2 - P(4f), ic2, ic2), Theme.Safe);
			Center(g, "ACTIF", Theme.H2, Theme.Text, cr, cr.Y + w / 2f + P(6f));
			Center(g, hot ? "cliquer pour désactiver" : "optimisé pour le jeu", Theme.Tiny, Theme.Muted, cr, cr.Y + w / 2f + P(38f));
			return;
		}
		// Applying / Restoring : anneau qui se remplit étape par étape + arc qui tourne
		using (Pen track = new Pen(Theme.Surface3, thick))
		{
			g.DrawEllipse(track, RectangleF.Inflate(cr, (0f - thick) / 2f, (0f - thick) / 2f));
		}
		float frac = Math.Max(0.02f, shown);
		Draw.Ring(g, cr, thick, frac, -90f, track: false);
		using (Pen arc = new Pen(Theme.A(Theme.Accent2, 110), P(3f))
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round
		})
		{
			g.DrawArc(arc, RectangleF.Inflate(cr, 0f - thick - P(12f), 0f - thick - P(12f)), spin * 540f, 70f);
		}
		int pct = Math.Min(99, (int)Math.Round(shown * 100f + 6f * (float)Math.Abs(Math.Sin(spin * Math.PI))));
		string big = pct + " %";
		Size bs = Draw.Measure(big, Theme.Score);
		Draw.Text(g, big, Theme.Score, Theme.Text, (int)(cr.X + (w - bs.Width) / 2f), (int)(cr.Y + w / 2f - bs.Height + P(6f)));
		Center(g, (state == St.Applying) ? "OPTIMISATION" : "RESTAURATION", Theme.Tiny, Theme.Muted, cr, cr.Y + w / 2f + P(12f));
	}

	private void PaintSteps(Graphics g, int x, int y, int w, int lh)
	{
		bool busy = Busy;
		for (int i = 0; i < names.Length; i++)
		{
			RectangleF dot = new RectangleF(x, y + (lh - P(20f)) / 2f, P(20f), P(20f));
			bool done = (busy && step > i) || (!busy && res[i] != null);
			bool doing = busy && step == i;
			if (done)
			{
				bool off = res[i] == "Désactivé";
				Color c = off ? Theme.Dim : Theme.Safe;
				using (SolidBrush b = new SolidBrush(Theme.A(c, 40)))
				{
					g.FillEllipse(b, dot);
				}
				Icons.Draw(g, off ? "minus" : "check", RectangleF.Inflate(dot, -P(4f), -P(4f)), c);
			}
			else if (doing)
			{
				using (Pen p1 = new Pen(Theme.Surface3, P(2.5f)))
				{
					g.DrawEllipse(p1, RectangleF.Inflate(dot, -P(2f), -P(2f)));
				}
				using Pen p2 = new Pen(Theme.Accent, P(2.5f))
				{
					StartCap = LineCap.Round,
					EndCap = LineCap.Round
				};
				g.DrawArc(p2, RectangleF.Inflate(dot, -P(2f), -P(2f)), spin * 1080f, 100f);
			}
			else if (state == St.On)
			{
				using (SolidBrush b2 = new SolidBrush(Theme.A(Theme.Safe, 40)))
				{
					g.FillEllipse(b2, dot);
				}
				Icons.Draw(g, "check", RectangleF.Inflate(dot, -P(4f), -P(4f)), Theme.Safe);
			}
			else
			{
				using Pen p3 = new Pen(Theme.Line, P(2f));
				g.DrawEllipse(p3, RectangleF.Inflate(dot, -P(3f), -P(3f)));
			}
			bool lit = done || doing || state == St.On;
			Draw.Text(g, names[i], doing ? Theme.SmallBold : Theme.Small, lit ? Theme.Text : Theme.Muted, new Rectangle(x + P(32f), y, w - P(32f), lh), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			string r = res[i];
			if (!string.IsNullOrEmpty(r) && (done || doing))
			{
				Size rs = Draw.Measure(r, Theme.SmallBold);
				Draw.Text(g, r, Theme.SmallBold, Theme.Muted, x + w - rs.Width, y + (lh - rs.Height) / 2);
			}
			y += lh;
		}
	}

	private static void Center(Graphics g, string t, Font f, Color c, RectangleF r, float y)
	{
		Size s = Draw.Measure(t, f);
		Draw.Text(g, t, f, c, (int)(r.X + (r.Width - s.Width) / 2f), (int)y);
	}

	private bool InCircle(Point p)
	{
		if (circle.Width == 0)
		{
			return false;
		}
		float dx = p.X - (circle.X + circle.Width / 2f);
		float dy = p.Y - (circle.Y + circle.Height / 2f);
		return dx * dx + dy * dy <= circle.Width * circle.Width / 4f;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		bool h = !Busy && InCircle(e.Location);
		if (h != hot)
		{
			hot = h;
			Cursor = h ? Cursors.Hand : Cursors.Default;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (hot)
		{
			hot = false;
			Cursor = Cursors.Default;
			Invalidate();
		}
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		if (e.Button == MouseButtons.Left && !Busy && InCircle(e.Location) && this.ToggleClicked != null)
		{
			this.ToggleClicked();
		}
	}
}
