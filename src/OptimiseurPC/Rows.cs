using System.Windows.Forms;

namespace OptimiseurPC;

internal static class Rows
{
	public static void Wheel(Control c, MouseEventArgs e)
	{
		Control parent = c.Parent;
		while (parent != null && !(parent is RowsPanel))
		{
			parent = parent.Parent;
		}
		if (parent is RowsPanel rowsPanel)
		{
			rowsPanel.Wheel(e.Delta);
		}
	}
}
