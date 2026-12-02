using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class RowsPanel : XPanel
{
	private readonly Panel inner = new Panel();

	private bool laying;

	public int Pad = Theme.Px(28f);

	public IEnumerable<Control> Rows => inner.Controls.Cast<Control>();

	public RowsPanel()
	{
		AutoScroll = false;
		HorizontalScroll.Maximum = 0;
		HorizontalScroll.Visible = false;
		AutoScroll = true;
		BackColor = Theme.Bg;
		inner.BackColor = Theme.Bg;
		inner.Location = Point.Empty;
		Controls.Add(inner);
	}

	[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
	private static extern int SetWindowTheme(IntPtr hWnd, string app, string idList);

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		try
		{
			if (Installer.IsWindows)
			{
				SetWindowTheme(Handle, "DarkMode_Explorer", null);
			}
		}
		catch
		{
		}
	}

	public void Clear()
	{
		inner.SuspendLayout();
		foreach (Control item in inner.Controls.Cast<Control>().ToList())
		{
			if (item is IKeep)
			{
				inner.Controls.Remove(item);
			}
			else
			{
				item.Dispose();
			}
		}
		inner.Controls.Clear();
		inner.ResumeLayout();
	}

	public void Add(Control c)
	{
		inner.Controls.Add(c);
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		Relayout();
	}

	public void Relayout()
	{
		if (laying)
		{
			return;
		}
		laying = true;
		try
		{
			int num = Theme.Px(6f);
			int num2 = Math.Max(200, Width);
			int num3 = num;
			foreach (Control control3 in inner.Controls)
			{
				if (control3.Visible)
				{
					num3 += (control3 as IRow)?.MeasureHeight(num2 - 2 * Pad) ?? control3.Height;
				}
			}
			if (num3 + Pad > Height)
			{
				num2 = Math.Max(200, Width - SystemInformation.VerticalScrollBarWidth - 1);
			}
			int val = Theme.Px(1100f);
			int num4 = Math.Min(num2 - 2 * Pad, val);
			int pad = Pad;
			int num5 = num;
			inner.SuspendLayout();
			foreach (Control control4 in inner.Controls)
			{
				if (control4.Visible)
				{
					int num6 = ((control4 is IRow row) ? row.MeasureHeight(num4) : control4.Height);
					control4.SetBounds(pad, num5, num4, num6);
					num5 += num6;
				}
			}
			inner.ResumeLayout();
			inner.SetBounds(0, AutoScrollPosition.Y, num2, num5 + Pad);
			AutoScrollMinSize = new Size(0, num5 + Pad);
		}
		finally
		{
			laying = false;
		}
	}

	public void ScrollTo(Control c)
	{
		AutoScrollPosition = new Point(0, Math.Max(0, c.Top - Theme.Px(8f)));
	}

	public void Wheel(int delta)
	{
		int val = -AutoScrollPosition.Y - delta;
		AutoScrollPosition = new Point(0, Math.Max(0, val));
	}
}
