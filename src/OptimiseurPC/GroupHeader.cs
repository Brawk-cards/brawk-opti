using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class GroupHeader : Control, IRow
{
	private readonly string text;

	public GroupHeader(string text)
	{
		this.text = text;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	public int MeasureHeight(int width)
	{
		return Draw.Measure("AG", Theme.Tiny).Height + Theme.Px(26f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Bg);
		string t = text.ToUpperInvariant();
		Size size = Draw.Measure(t, Theme.Tiny);
		int num = Height - size.Height - Theme.Px(10f);
		Draw.Text(graphics, t, Theme.Tiny, Theme.Dim, 2, num);
		using Pen pen = new Pen(Theme.LineSoft);
		graphics.DrawLine(pen, size.Width + Theme.Px(14f), num + size.Height / 2, Width, num + size.Height / 2);
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		Rows.Wheel(this, e);
	}
}
