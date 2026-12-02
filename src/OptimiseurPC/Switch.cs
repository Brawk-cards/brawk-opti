using System.Drawing;
using System.Drawing.Drawing2D;

namespace OptimiseurPC;

internal static class Switch
{
	public static Size Size => new Size(Theme.Px(40f), Theme.Px(22f));

	public static void Draw(Graphics g, Rectangle r, float t, bool enabled, bool locked)
	{
		Draw2(g, r, t, enabled ? 255 : 110, locked);
	}

	private static void Draw2(Graphics g, Rectangle r, float t, int alpha, bool locked)
	{
		float rad = (float)r.Height / 2f;
		OptimiseurPC.Draw.Fill(g, r, rad, Theme.A(Theme.Surface3, alpha));
		OptimiseurPC.Draw.Stroke(g, r, rad, Theme.A(Theme.Line, alpha));
		if (t > 0.01f)
		{
			using LinearGradientBrush b = OptimiseurPC.Draw.Grad(r, Theme.A(Theme.Accent, (int)((float)alpha * t)), Theme.A(Theme.Accent2, (int)((float)alpha * t)));
			OptimiseurPC.Draw.Fill(g, r, rad, b);
		}
		float num = Theme.Px(3f);
		float num2 = (float)r.Height - num * 2f;
		float num3 = (float)r.X + num + t * ((float)r.Width - num2 - num * 2f);
		Color c = Theme.Mix(Theme.Muted, Color.White, t);
		using (SolidBrush brush = new SolidBrush(Theme.A(Color.Black, alpha / 4)))
		{
			g.FillEllipse(brush, num3, (float)r.Y + num + 1f, num2, num2);
		}
		using (SolidBrush brush2 = new SolidBrush(Theme.A(c, alpha)))
		{
			g.FillEllipse(brush2, num3, (float)r.Y + num, num2, num2);
		}
		if (locked)
		{
			Icons.Draw(g, "lock", new RectangleF(num3 + num2 * 0.2f, (float)r.Y + num + num2 * 0.2f, num2 * 0.6f, num2 * 0.6f), Theme.A(Theme.Accent, alpha));
		}
	}
}
