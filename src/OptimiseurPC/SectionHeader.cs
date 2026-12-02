using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class SectionHeader : Control, IRow
{
	private string title;

	private readonly string desc;

	public string Count;

	private readonly bool intro;

	public string TitleText
	{
		get
		{
			return title;
		}
		set
		{
			title = value;
			Invalidate();
		}
	}

	private int CountW
	{
		get
		{
			if (!string.IsNullOrEmpty(Count))
			{
				return Draw.Measure(Count, Theme.SmallBold).Width + Theme.Px(28f);
			}
			return 0;
		}
	}

	public SectionHeader(string title, string desc, bool intro)
	{
		this.title = title;
		this.desc = desc;
		this.intro = intro;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	public int MeasureHeight(int width)
	{
		int num = (intro ? Theme.Px(6f) : (Theme.Px(22f) + Draw.Measure(title, Theme.H2).Height + Theme.Px(6f)));
		if (!string.IsNullOrEmpty(desc))
		{
			num += Draw.Measure(desc, Theme.Small, width - Theme.Px(intro ? 120 : 0)).Height;
		}
		return num + Theme.Px(16f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		int num = (intro ? Theme.Px(6f) : Theme.Px(22f));
		int countW = CountW;
		if (countW > 0)
		{
			Size size = Draw.Measure(Count, Theme.SmallBold);
			Rectangle rectangle = new Rectangle(Width - countW, num, countW, size.Height + Theme.Px(10f));
			Draw.Fill(graphics, rectangle, (float)rectangle.Height / 2f, Theme.Surface2);
			Draw.Stroke(graphics, rectangle, (float)rectangle.Height / 2f, Theme.LineSoft);
			Draw.Text(graphics, Count, Theme.SmallBold, Theme.Muted, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		}
		if (!intro)
		{
			Size size2 = Draw.Measure(title, Theme.H2);
			Draw.Text(graphics, title, Theme.H2, Theme.Text, 0, num);
			num += size2.Height + Theme.Px(6f);
		}
		if (!string.IsNullOrEmpty(desc))
		{
			int num2 = Width - (intro ? Theme.Px(120f) : 0);
			Draw.Text(graphics, desc, Theme.Small, Theme.Muted, new Rectangle(0, num, num2, Height - num), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
