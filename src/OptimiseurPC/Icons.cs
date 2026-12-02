using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace OptimiseurPC;

internal static class Icons
{
	public static void Draw(Graphics g, string name, RectangleF r, Color c)
	{
		if (string.IsNullOrEmpty(name))
		{
			return;
		}
		GraphicsState gstate = g.Save();
		g.SmoothingMode = SmoothingMode.AntiAlias;
		float num = r.Width / 24f;
		g.TranslateTransform(r.X, r.Y);
		g.ScaleTransform(num, num);
		Pen pen = new Pen(c, 1.9f)
		{
			StartCap = LineCap.Round,
			EndCap = LineCap.Round,
			LineJoin = LineJoin.Round
		};
		try
		{
			SolidBrush br = new SolidBrush(c);
			try
			{
				Action<float, float, float, float> action = (float a, float b, float x, float y) =>
				{
					g.DrawLine(pen, a, b, x, y);
				};
				Action<float, float, float, float, float> action2 = (float x, float y, float w, float h, float rad) =>
				{
					using GraphicsPath path = OptimiseurPC.Draw.Round(new RectangleF(x, y, w, h), rad);
					g.DrawPath(pen, path);
				};
				Action<float, float, float> action3 = (float x, float y, float rad) =>
				{
					g.DrawEllipse(pen, x - rad, y - rad, rad * 2f, rad * 2f);
				};
				Action<float, float, float> action4 = (float x, float y, float rad) =>
				{
					g.FillEllipse(br, x - rad, y - rad, rad * 2f, rad * 2f);
				};
				Action<float[]> action5 = (float[] pts) =>
				{
					PointF[] array2 = new PointF[pts.Length / 2];
					for (int i = 0; i < array2.Length; i++)
					{
						array2[i] = new PointF(pts[i * 2], pts[i * 2 + 1]);
					}
					g.DrawLines(pen, array2);
				};
				Action<float[]> action6 = (float[] pts) =>
				{
					PointF[] array2 = new PointF[pts.Length / 2];
					for (int i = 0; i < array2.Length; i++)
					{
						array2[i] = new PointF(pts[i * 2], pts[i * 2 + 1]);
					}
					g.DrawPolygon(pen, array2);
				};
				Action<float, float, float, bool> action7 = (float cx, float cy, float rad, bool fill) =>
				{
					using GraphicsPath graphicsPath2 = new GraphicsPath();
					float num5 = rad * 0.16f;
					graphicsPath2.AddBezier(cx, cy - rad, cx + num5, cy - num5, cx + num5, cy - num5, cx + rad, cy);
					graphicsPath2.AddBezier(cx + rad, cy, cx + num5, cy + num5, cx + num5, cy + num5, cx, cy + rad);
					graphicsPath2.AddBezier(cx, cy + rad, cx - num5, cy + num5, cx - num5, cy + num5, cx - rad, cy);
					graphicsPath2.AddBezier(cx - rad, cy, cx - num5, cy - num5, cx - num5, cy - num5, cx, cy - rad);
					graphicsPath2.CloseFigure();
					if (fill)
					{
						g.FillPath(br, graphicsPath2);
					}
					else
					{
						g.DrawPath(pen, graphicsPath2);
					}
				};
				switch (name)
				{
				case "game":
					action2(2.5f, 7f, 19f, 11.5f, 5.5f);
					action(7.5f, 10.5f, 7.5f, 15f);
					action(5.25f, 12.75f, 9.75f, 12.75f);
					action4(15.5f, 11.2f, 1.25f);
					action4(17.8f, 13.9f, 1.25f);
					break;
				case "pc":
					action2(3f, 4f, 18f, 12f, 2.5f);
					action(12f, 16f, 12f, 20f);
					action(8f, 20f, 16f, 20f);
					break;
				case "shield":
				{
					using (GraphicsPath graphicsPath = new GraphicsPath())
					{
						graphicsPath.AddLine(12f, 3f, 19.5f, 6f);
						graphicsPath.AddLine(19.5f, 6f, 19.5f, 11.5f);
						graphicsPath.AddBezier(19.5f, 11.5f, 19.5f, 16f, 16.5f, 19.5f, 12f, 21f);
						graphicsPath.AddBezier(12f, 21f, 7.5f, 19.5f, 4.5f, 16f, 4.5f, 11.5f);
						graphicsPath.AddLine(4.5f, 11.5f, 4.5f, 6f);
						graphicsPath.CloseFigure();
						g.DrawPath(pen, graphicsPath);
					}
					action5(new float[6] { 9f, 12f, 11.2f, 14.2f, 15.2f, 9.8f });
					break;
				}
				case "sliders":
					action(4f, 7f, 6.8f, 7f);
					action(11.2f, 7f, 20f, 7f);
					action3(9f, 7f, 2.2f);
					action(4f, 12f, 12.8f, 12f);
					action(17.2f, 12f, 20f, 12f);
					action3(15f, 12f, 2.2f);
					action(4f, 17f, 4.8f, 17f);
					action(9.2f, 17f, 20f, 17f);
					action3(7f, 17f, 2.2f);
					break;
				case "chip":
				{
					action2(6.5f, 6.5f, 11f, 11f, 2.2f);
					action2(10f, 10f, 4f, 4f, 0.8f);
					float[] array = new float[2] { 10f, 14f };
					foreach (float num4 in array)
					{
						action(num4, 3f, num4, 6.5f);
						action(num4, 17.5f, num4, 21f);
						action(3f, num4, 6.5f, num4);
						action(17.5f, num4, 21f, num4);
					}
					break;
				}
				case "refresh":
					g.DrawArc(pen, 5, 5, 14, 14, 200, 130);
					g.DrawArc(pen, 5, 5, 14, 14, 20, 130);
					action5(new float[6] { 18.6f, 4.6f, 18.1f, 8.5f, 14.4f, 7.7f });
					action5(new float[6] { 5.4f, 19.4f, 5.9f, 15.5f, 9.6f, 16.3f });
					break;
				case "record":
					action3(12f, 12f, 8.5f);
					action4(12f, 12f, 3.4f);
					break;
				case "live":
					action4(12f, 12f, 2.3f);
					g.DrawArc(pen, 7, 7, 10, 10, 140, 80);
					g.DrawArc(pen, 7, 7, 10, 10, -40, 80);
					g.DrawArc(pen, 3, 3, 18, 18, 145, 70);
					g.DrawArc(pen, 3, 3, 18, 18, -35, 70);
					break;
				case "layers":
					action6(new float[8] { 12f, 3.5f, 20.5f, 8.2f, 12f, 13f, 3.5f, 8.2f });
					action5(new float[6] { 3.5f, 12.4f, 12f, 17.2f, 20.5f, 12.4f });
					action5(new float[6] { 3.5f, 16.4f, 12f, 21.2f, 20.5f, 16.4f });
					break;
				case "grid":
					action2(4f, 4f, 7f, 7f, 2f);
					action2(13f, 4f, 7f, 7f, 2f);
					action2(4f, 13f, 7f, 7f, 2f);
					action2(13f, 13f, 7f, 7f, 2f);
					break;
				case "power":
					g.DrawArc(pen, 4.5f, 5f, 15f, 15f, -60f, 300f);
					action(12f, 3f, 12f, 11f);
					break;
				case "bag":
					action2(4.5f, 8f, 15f, 12.5f, 2.5f);
					g.DrawArc(pen, 8.5f, 3.5f, 7f, 9f, 180f, 180f);
					break;
				case "sparkle":
					action7(10f, 13.5f, 7.5f, arg4: false);
					action7(18.5f, 5.5f, 3f, arg4: true);
					break;
				case "ram":
				{
					action2(3f, 7f, 18f, 10f, 1.8f);
					float[] array = new float[4] { 7f, 10.3f, 13.7f, 17f };
					foreach (float num3 in array)
					{
						action(num3, 17f, num3, 19.5f);
					}
					array = new float[3] { 6f, 10.25f, 14.5f };
					foreach (float arg in array)
					{
						action2(arg, 9.8f, 3.5f, 4.4f, 0.6f);
					}
					break;
				}
				case "terminal":
					action2(3f, 4.5f, 18f, 15f, 2.5f);
					action5(new float[6] { 7f, 9.5f, 10f, 12f, 7f, 14.5f });
					action(12f, 15f, 16.5f, 15f);
					break;
				case "check":
					action5(new float[6] { 5f, 12.5f, 10f, 17f, 19f, 7.5f });
					break;
				case "chev":
					action5(new float[6] { 9f, 6f, 15f, 12f, 9f, 18f });
					break;
				case "chevdown":
					action5(new float[6] { 6f, 9f, 12f, 15f, 18f, 9f });
					break;
				case "x":
					action(6.5f, 6.5f, 17.5f, 17.5f);
					action(17.5f, 6.5f, 6.5f, 17.5f);
					break;
				case "min":
					action(6f, 12f, 18f, 12f);
					break;
				case "max":
					action2(6f, 6f, 12f, 12f, 1.6f);
					break;
				case "restore":
					action2(5.5f, 8.5f, 10f, 10f, 1.6f);
					action5(new float[6] { 8.5f, 5.5f, 18.5f, 5.5f, 18.5f, 15.5f });
					break;
				case "minus":
					action(6f, 12f, 18f, 12f);
					break;
				case "plus":
					action(6f, 12f, 18f, 12f);
					action(12f, 6f, 12f, 18f);
					break;
				case "alert":
					action6(new float[6] { 12f, 3.5f, 21f, 19.5f, 3f, 19.5f });
					action(12f, 9.5f, 12f, 13.5f);
					action4(12f, 16.5f, 1.2f);
					break;
				case "info":
					action3(12f, 12f, 9f);
					action(12f, 11f, 12f, 16.5f);
					action4(12f, 7.8f, 1.2f);
					break;
				case "bolt":
					g.FillPolygon(br, new PointF[6]
					{
						new PointF(13.5f, 2.5f),
						new PointF(5f, 13.5f),
						new PointF(11f, 13.5f),
						new PointF(10f, 21.5f),
						new PointF(19f, 10f),
						new PointF(13f, 10f)
					});
					break;
				case "search":
					action3(10.5f, 10.5f, 6.5f);
					action(15.5f, 15.5f, 20f, 20f);
					break;
				case "lock":
					action2(5f, 10.5f, 14f, 10f, 2.2f);
					g.DrawArc(pen, 8, 4, 8, 11, 180, 180);
					break;
				case "gpu":
					action2(2.5f, 6.5f, 19f, 11f, 2.2f);
					action3(9f, 12f, 2.8f);
					action(15f, 10f, 18.5f, 10f);
					action(15f, 14f, 18.5f, 14f);
					action(6f, 17.5f, 6f, 20f);
					action(10f, 17.5f, 10f, 20f);
					break;
				case "disk":
					action2(3.5f, 5f, 17f, 14f, 2.5f);
					action(3.5f, 13f, 20.5f, 13f);
					action4(16.5f, 16f, 1.2f);
					break;
				case "window":
					action2(3f, 5f, 18f, 14f, 2.5f);
					action(3f, 9.5f, 21f, 9.5f);
					action4(6.5f, 7.2f, 0.9f);
					action4(9.2f, 7.2f, 0.9f);
					break;
				case "laptop":
					action2(5f, 5f, 14f, 10f, 2f);
					action(2.5f, 18.5f, 21.5f, 18.5f);
					break;
				case "download":
					action(12f, 4f, 12f, 15f);
					action5(new float[6] { 7.5f, 10.5f, 12f, 15f, 16.5f, 10.5f });
					action(5f, 19.5f, 19f, 19.5f);
					break;
				case "trash":
					action(4f, 7f, 20f, 7f);
					action2(6f, 7f, 12f, 13.5f, 2f);
					action5(new float[8] { 9.5f, 7f, 9.5f, 4f, 14.5f, 4f, 14.5f, 7f });
					action(10f, 11f, 10f, 16.5f);
					action(14f, 11f, 14f, 16.5f);
					break;
				case "gauge":
					g.DrawArc(pen, 3, 4, 18, 18, 160, 220);
					action(12f, 13f, 16f, 9f);
					action4(12f, 13f, 1.6f);
					break;
				default:
					action3(12f, 12f, 8f);
					break;
				}
			}
			finally
			{
				if (br != null)
				{
					((IDisposable)br).Dispose();
				}
			}
		}
		finally
		{
			if (pen != null)
			{
				((IDisposable)pen).Dispose();
			}
		}
		g.Restore(gstate);
	}
}
