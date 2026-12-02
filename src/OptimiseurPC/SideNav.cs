using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class SideNav : Control
{
	public class Entry
	{
		public string Key;

		public string Label;

		public string Icon;

		public string Group;
	}

	public readonly List<Entry> Entries = new List<Entry>();

	public readonly Dictionary<string, string> Badges = new Dictionary<string, string>();

	public string Selected;

	public RamInfo Ram;

	public bool RamAuto;

	private readonly List<Tuple<Entry, Rectangle>> rects = new List<Tuple<Entry, Rectangle>>();

	private readonly List<Tuple<string, int>> groups = new List<Tuple<string, int>>();

	private Rectangle ramRect;

	private string hot;

	public event Action<string> PageClicked;

	public SideNav()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Width = Theme.Px(248f);
		BackColor = Theme.Side;
		TabStop = true;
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

	private void Compute()
	{
		rects.Clear();
		groups.Clear();
		int num = P(86f);
		int num2 = Entries.Select((Entry x) => x.Group).Distinct().Count();
		int num3 = P(38f);
		int num4 = P(34f);
		int num5 = P(14f) + num2 * num4 + Entries.Count * num3 + num + P(16f);
		bool flag = true;
		if (num5 > Height)
		{
			num3 = P(34f);
			num4 = P(28f);
			num5 = P(10f) + num2 * num4 + Entries.Count * num3 + num + P(12f);
		}
		if (num5 > Height)
		{
			num3 = P(31f);
			num4 = P(24f);
			num5 = P(8f) + num2 * num4 + Entries.Count * num3 + num + P(10f);
		}
		if (num5 > Height)
		{
			flag = false;
		}
		int num6 = P(10f);
		string text = null;
		foreach (Entry entry in Entries)
		{
			if (entry.Group != text)
			{
				text = entry.Group;
				groups.Add(Tuple.Create(text, num6));
				num6 += num4;
			}
			rects.Add(Tuple.Create(entry, new Rectangle(P(12f), num6, Width - P(24f), num3 - P(4f))));
			num6 += num3;
		}
		ramRect = (flag ? new Rectangle(P(12f), Height - num - P(4f), Width - P(24f), num - P(12f)) : Rectangle.Empty);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Side);
		Draw.Hq(graphics);
		Compute();
		foreach (Tuple<string, int> group in groups)
		{
			string t = group.Item1.ToUpperInvariant();
			Draw.Measure(t, Theme.Tiny);
			int num = ((rects.Count > 0 && rects.Count > 1) ? 0 : 0);
			Draw.Text(graphics, t, Theme.Tiny, Theme.Dim, P(24f), group.Item2 + P(14f) + num);
		}
		foreach (Tuple<Entry, Rectangle> rect in rects)
		{
			Entry item = rect.Item1;
			Rectangle item2 = rect.Item2;
			bool flag = item.Key == Selected;
			bool flag2 = item.Key == hot;
			if (flag)
			{
				using (LinearGradientBrush b = Draw.Grad(item2, Theme.A(Theme.Accent, 60), Theme.A(Theme.Accent2, 22)))
				{
					Draw.Fill(graphics, item2, P(13f), b);
				}
				Draw.Stroke(graphics, item2, P(13f), Theme.A(Theme.Accent, 70));
				using LinearGradientBrush b2 = Draw.Grad(new RectangleF(item2.X, item2.Y + P(9f), P(3f), item2.Height - P(18f)), Theme.Accent, Theme.Accent2, 90f);
				Draw.Fill(graphics, new RectangleF(item2.X - P(1f), item2.Y + P(9f), P(3f), item2.Height - P(18f)), P(1.5f), b2);
			}
			else if (flag2)
			{
				Draw.Fill(graphics, item2, P(13f), Theme.Surface2);
			}
			float num2 = P(18f);
			Graphics g = graphics;
			string icon = item.Icon;
			RectangleF r = new RectangleF(item2.X + P(14f), (float)item2.Y + ((float)item2.Height - num2) / 2f, num2, num2);
			Color c;
			if (flag)
			{
				c = Theme.Text;
			}
			else
			{
				c = (flag2 ? Theme.Text : Theme.Muted);
			}
			Icons.Draw(g, icon, r, c);
			Font font = (flag ? Theme.NavSel : Theme.Nav);
			Size size = Draw.Measure(item.Label, font);
			int num3 = 0;
			if (Badges.TryGetValue(item.Key, out var value) && !string.IsNullOrEmpty(value))
			{
				Size size2 = Draw.Measure(value, Theme.Tiny);
				Rectangle rectangle = new Rectangle(item2.Right - size2.Width - P(24f), item2.Y + (item2.Height - size2.Height - P(6f)) / 2, size2.Width + P(14f), size2.Height + P(6f));
				Draw.Fill(graphics, rectangle, (float)rectangle.Height / 2f, flag ? Theme.A(Color.White, 30) : Theme.Surface3);
				Draw.Text(graphics, value, Theme.Tiny, flag ? Theme.Text : Theme.Muted, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				num3 = rectangle.Width + P(8f);
			}
			Graphics g2 = graphics;
			string label = item.Label;
			Font f = font;
			Color c2;
			if (flag)
			{
				c2 = Theme.Text;
			}
			else
			{
				c2 = (flag2 ? Theme.Text : Theme.Muted);
			}
			Draw.Text(g2, label, f, c2, new Rectangle(item2.X + P(44f), item2.Y + (item2.Height - size.Height) / 2, item2.Width - P(54f) - num3, size.Height + 2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
		if (!ramRect.IsEmpty)
		{
			Rectangle rectangle2 = ramRect;
			bool flag3 = hot == "#ram";
			Draw.Fill(graphics, rectangle2, P(18f), flag3 ? Theme.Surface2 : Theme.Surface);
			Draw.Stroke(graphics, rectangle2, P(18f), Theme.LineSoft);
			int num4 = rectangle2.X + P(14f);
			int num5 = rectangle2.Y + P(12f);
			Draw.Text(graphics, "RAM", Theme.Tiny, Theme.Dim, num4, num5 + P(2f));
			string t2 = (RamAuto ? "AUTO" : "MANUEL");
			Size size3 = Draw.Measure(t2, Theme.Tiny);
			Color color = (RamAuto ? Theme.Safe : Theme.Dim);
			using (SolidBrush brush = new SolidBrush(color))
			{
				graphics.FillEllipse(brush, rectangle2.Right - P(14f) - size3.Width - P(12f), (float)(num5 + P(2f)) + (float)(size3.Height - P(7f)) / 2f, P(7f), P(7f));
			}
			Draw.Text(graphics, t2, Theme.Tiny, color, rectangle2.Right - P(14f) - size3.Width, num5 + P(2f));
			num5 += size3.Height + P(8f);
			double num6 = ((Ram != null && Ram.TotalMB > 0.0) ? Ram.FreePct : 0.0);
			string t3 = ((Ram != null && Ram.TotalMB > 0.0) ? (Math.Round(num6) + " % libre") : "–");
			Draw.Text(graphics, t3, Theme.BodyBold, Theme.Text, num4, num5);
			if (Ram != null && Ram.TotalMB > 0.0)
			{
				string t4 = RamApi.Gb(Ram.TotalMB);
				Size size4 = Draw.Measure(t4, Theme.Small);
				Draw.Text(graphics, t4, Theme.Small, Theme.Muted, rectangle2.Right - P(14f) - size4.Width, num5 + P(1f));
			}
			num5 += Draw.Measure(t3, Theme.BodyBold).Height + P(8f);
			RectangleF r2 = new RectangleF(num4, num5, rectangle2.Width - P(28f), P(6f));
			Draw.Fill(graphics, r2, P(3f), Theme.Surface3);
			float num7 = (float)Math.Max(0.0, Math.Min(1.0, 1.0 - num6 / 100.0));
			if (num7 > 0f)
			{
				using LinearGradientBrush b3 = Draw.Grad(r2, Theme.Accent, Theme.Accent2);
				Draw.Fill(graphics, new RectangleF(r2.X, r2.Y, Math.Max(P(6f), r2.Width * num7), r2.Height), P(3f), b3);
			}
		}
		using Pen pen = new Pen(Theme.LineSoft);
		graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
	}

	private string HitKey(Point p)
	{
		foreach (Tuple<Entry, Rectangle> rect in rects)
		{
			if (rect.Item2.Contains(p))
			{
				return rect.Item1.Key;
			}
		}
		if (ramRect.Contains(p))
		{
			return "#ram";
		}
		return null;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		string text = HitKey(e.Location);
		if (text != hot)
		{
			hot = text;
			Cursor = ((text != null) ? Cursors.Hand : Cursors.Default);
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hot = null;
		Invalidate();
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		string text = HitKey(e.Location);
		if (text != null && PageClicked != null)
		{
			PageClicked((text == "#ram") ? "ram" : text);
		}
	}

	protected override bool IsInputKey(Keys k)
	{
		if (k != Keys.Up && k != Keys.Down)
		{
			return base.IsInputKey(k);
		}
		return true;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		int num = Entries.FindIndex((Entry x) => x.Key == Selected);
		if (e.KeyCode == Keys.Down && num < Entries.Count - 1 && PageClicked != null)
		{
			PageClicked(Entries[num + 1].Key);
		}
		if (e.KeyCode == Keys.Up && num > 0 && PageClicked != null)
		{
			PageClicked(Entries[num - 1].Key);
		}
	}
}
