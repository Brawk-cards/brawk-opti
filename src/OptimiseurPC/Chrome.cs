using System;
using System.Drawing;
using System.Windows.Forms;

namespace OptimiseurPC;

internal static class Chrome
{
	public static Form Main;

	public const int HTTRANSPARENT = -1;

	public static bool NearEdge(IntPtr lParam)
	{
		Form main = Main;
		if (main == null || !Installer.IsWindows || main.WindowState != FormWindowState.Normal)
		{
			return false;
		}
		int num = (short)((long)lParam & 0xFFFF);
		int num2 = (short)(((long)lParam >> 16) & 0xFFFF);
		Rectangle bounds = main.Bounds;
		int num3 = Theme.Px(6f);
		if (num >= bounds.Left + num3 && num < bounds.Right - num3 && num2 >= bounds.Top + num3)
		{
			return num2 >= bounds.Bottom - num3;
		}
		return true;
	}

	public static bool Pass(ref Message m)
	{
		if (m.Msg == 132 && NearEdge(m.LParam))
		{
			m.Result = (IntPtr)(-1);
			return true;
		}
		return false;
	}
}
