using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class RamCard : Control, IRow, IKeep
{
	public RamInfo Info = new RamInfo();

	public string Status = "Pas encore de nettoyage.";

	public bool Busy;

	private Rectangle btn;

	private bool hotBtn;

	public event Action CleanClicked;

	public RamCard()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	private static int P(float v)
	{
		return Theme.Px(v);
	}

	public int MeasureHeight(int width)
	{
		return P(236f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		Rectangle rectangle = new Rectangle(0, 0, Width - 1, Height - P(14f));
		using (GraphicsPath graphicsPath = Draw.Round(rectangle, P(26f)))
		{
			using (SolidBrush brush = new SolidBrush(Theme.Surface))
			{
				graphics.FillPath(brush, graphicsPath);
			}
			Glow.Paint(graphics, graphicsPath, new RectangleF((float)Width * 0.5f, -rectangle.Height, (float)Width * 0.8f, (float)rectangle.Height * 2.4f), Theme.Accent2, 60);
			using Pen pen = new Pen(Theme.LineSoft);
			graphics.DrawPath(pen, graphicsPath);
		}
		RamInfo info = Info;
		int num = P(148f);
		RectangleF r = new RectangleF(P(30f), (float)(rectangle.Height - num) / 2f, num, num);
		Draw.Ring(graphics, r, P(12f), (info.TotalMB > 0.0) ? ((float)(info.FreePct / 100.0)) : 0f);
		string t = ((info.TotalMB > 0.0) ? Math.Round(info.FreePct).ToString() : "–");
		Size size = Draw.Measure(t, Theme.Score);
		Size size2 = Draw.Measure("%", Theme.BodyBold);
		int num2 = (int)(r.X + (float)(num - size.Width - size2.Width) / 2f);
		int num3 = (int)(r.Y + (float)num / 2f - (float)size.Height / 2f - (float)P(6f));
		Draw.Text(graphics, t, Theme.Score, Theme.Text, num2, num3);
		Draw.Text(graphics, "%", Theme.BodyBold, Theme.Muted, num2 + size.Width, num3 + P(8f));
		Size size3 = Draw.Measure("LIBRE", Theme.Tiny);
		Draw.Text(graphics, "LIBRE", Theme.Tiny, Theme.Dim, (int)(r.X + (float)(num - size3.Width) / 2f), num3 + size.Height);
		int num4 = (int)r.Right + P(36f);
		int num5 = Width - num4 - P(30f);
		int num6 = P(26f);
		string t2 = ((info.TotalMB > 0.0) ? ("RAM : " + RamApi.Gb(info.TotalMB)) : "RAM");
		Draw.Text(graphics, t2, Theme.H3, Theme.Text, num4, num6);
		num6 += Draw.Measure(t2, Theme.H3).Height + P(12f);
		Tuple<string, double, Color>[] array = new Tuple<string, double, Color>[3]
		{
			Tuple.Create("Utilisée par les programmes", info.InUseMB + info.ModifiedMB, Theme.Accent),
			Tuple.Create("Cache (ce que le nettoyeur vide)", info.StandbyMB, Theme.Warn),
			Tuple.Create("Libre", info.FreeMB, Theme.Safe)
		};
		foreach (Tuple<string, double, Color> tuple in array)
		{
			if (info.ListOk || !(tuple.Item3 == Theme.Warn))
			{
				int num7 = Draw.Measure("A", Theme.Small).Height;
				using (SolidBrush brush2 = new SolidBrush(tuple.Item3))
				{
					graphics.FillEllipse(brush2, num4, (float)num6 + (float)(num7 - P(9f)) / 2f, P(9f), P(9f));
				}
				Draw.Text(graphics, tuple.Item1, Theme.Small, Theme.Muted, num4 + P(18f), num6);
				string t3 = RamApi.Gb(tuple.Item2);
				Size size4 = Draw.Measure(t3, Theme.SmallBold);
				Draw.Text(graphics, t3, Theme.SmallBold, Theme.Text, Math.Min(num4 + num5 - size4.Width, num4 + P(330f)), num6);
				num6 += num7 + P(9f);
			}
		}
		num6 += P(6f);
		string t4 = (Busy ? "Nettoyage…" : "Nettoyer maintenant");
		Size size5 = Draw.Measure(t4, Theme.BodyBold);
		btn = new Rectangle(num4, num6, size5.Width + P(62f), P(42f));
		using (LinearGradientBrush b = Draw.Grad(btn, Theme.Accent, Theme.Accent2))
		{
			Draw.Fill(graphics, btn, (float)btn.Height / 2f, b);
		}
		if (hotBtn && !Busy)
		{
			Draw.Fill(graphics, btn, (float)btn.Height / 2f, Theme.A(Color.White, 28));
		}
		Icons.Draw(graphics, "bolt", new RectangleF(btn.X + P(18f), (float)btn.Y + (float)(btn.Height - P(17f)) / 2f, P(17f), P(17f)), Color.White);
		Draw.Text(graphics, t4, Theme.BodyBold, Color.White, btn.X + P(42f), btn.Y + (btn.Height - size5.Height) / 2);
		int num8 = btn.Right + P(16f);
		Draw.Text(graphics, Status, Theme.Small, Theme.Muted, new Rectangle(num8, btn.Y, Math.Max(10, Width - num8 - P(26f)), btn.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		bool flag = btn.Contains(e.Location);
		if (flag != hotBtn)
		{
			hotBtn = flag;
			Cursor = (flag ? Cursors.Hand : Cursors.Default);
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hotBtn = false;
		Invalidate();
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		if (btn.Contains(e.Location) && !Busy && CleanClicked != null)
		{
			CleanClicked();
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
