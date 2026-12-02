using System.Windows.Forms;

namespace OptimiseurPC;

internal class XPanel : Panel
{
	public XPanel()
	{
		SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void WndProc(ref Message m)
	{
		if (!Chrome.Pass(ref m))
		{
			base.WndProc(ref m);
		}
	}
}
