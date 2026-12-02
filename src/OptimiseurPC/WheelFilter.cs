using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class WheelFilter : IMessageFilter
{
	[DllImport("user32.dll")]
	private static extern IntPtr WindowFromPoint(Point p);

	public bool PreFilterMessage(ref Message m)
	{
		if (m.Msg != 522)
		{
			return false;
		}
		Control control = null;
		try
		{
			control = Control.FromChildHandle(WindowFromPoint(Cursor.Position));
		}
		catch
		{
		}
		if (control is Stepper || (control != null && control.Parent is Stepper))
		{
			return false;
		}
		while (control != null && !(control is RowsPanel))
		{
			control = control.Parent;
		}
		if (!(control is RowsPanel rowsPanel))
		{
			return false;
		}
		int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
		rowsPanel.Wheel(delta);
		return true;
	}
}
