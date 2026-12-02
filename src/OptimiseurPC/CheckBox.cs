using System.Drawing;
using System.Drawing.Drawing2D;

namespace OptimiseurPC;

internal static class CheckBox
{
	public static Size Size => new Size(Theme.Px(24f), Theme.Px(24f));

	public static void Draw(Graphics g, Rectangle r, float t, bool enabled)
	{
		int num = (enabled ? 255 : 110);
		float rad = Theme.Px(7f);
		OptimiseurPC.Draw.Fill(g, r, rad, Theme.A(Theme.Surface3, num));
		OptimiseurPC.Draw.Stroke(g, r, rad, Theme.A(Theme.Mix(Theme.Line, Theme.Muted, 0.4f), num), 1.4f);
		if (t > 0.01f)
		{
			using (LinearGradientBrush b = OptimiseurPC.Draw.Grad(r, Theme.A(Theme.Accent, (int)((float)num * t)), Theme.A(Theme.Accent2, (int)((float)num * t))))
			{
				OptimiseurPC.Draw.Fill(g, r, rad, b);
			}
			Icons.Draw(g, "check", RectangleF.Inflate(r, -Theme.Px(3f), -Theme.Px(3f)), Theme.A(Color.White, (int)((float)num * t)));
		}
	}
}
