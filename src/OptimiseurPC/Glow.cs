using System.Drawing;
using System.Drawing.Drawing2D;

namespace OptimiseurPC;

internal static class Glow
{
	public static void Paint(Graphics g, GraphicsPath clip, RectangleF ell, Color c, int alpha)
	{
		GraphicsState gstate = g.Save();
		g.SetClip(clip);
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddEllipse(ell);
			PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
			pathGradientBrush.CenterColor = Theme.A(c, alpha);
			pathGradientBrush.SurroundColors = new Color[1] { Theme.A(c, 0) };
			using PathGradientBrush brush = pathGradientBrush;
			g.FillPath(brush, graphicsPath);
		}
		g.Restore(gstate);
	}
}
