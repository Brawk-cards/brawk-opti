using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class NoteRow : Control, IRow
{
	private readonly string text;

	private readonly string icon;

	private readonly Color color;

	private readonly bool plain;

	private int Pad
	{
		get
		{
			if (!plain)
			{
				return Theme.Px(16f);
			}
			return 0;
		}
	}

	private int IconW
	{
		get
		{
			if (!string.IsNullOrEmpty(icon))
			{
				return Theme.Px(30f);
			}
			return 0;
		}
	}

	public NoteRow(string text, string icon, Color color, bool plain = false)
	{
		this.text = text;
		this.icon = icon;
		this.color = color;
		this.plain = plain;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	public int MeasureHeight(int width)
	{
		return Draw.Measure(text, Theme.Small, width - Pad * 2 - IconW).Height + Pad * 2 + Theme.Px(plain ? 8 : 10);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		Draw.Hq(graphics);
		Rectangle rectangle = new Rectangle(0, 0, Width - 1, Height - Theme.Px(plain ? 8 : 10) - 1);
		if (!plain)
		{
			Draw.Fill(graphics, rectangle, Theme.Px(16f), Theme.A(color, 18));
			Draw.Stroke(graphics, rectangle, Theme.Px(16f), Theme.A(color, 50));
		}
		if (IconW > 0)
		{
			Icons.Draw(graphics, icon, new RectangleF(Pad, Pad, Theme.Px(18f), Theme.Px(18f)), color);
		}
		Draw.Text(graphics, text, Theme.Small, plain ? Theme.Muted : Theme.Text, new Rectangle(Pad + IconW, Pad + Theme.Px(1f), Width - Pad * 2 - IconW, rectangle.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
