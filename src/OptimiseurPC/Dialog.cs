using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class Dialog : Form
{
	private readonly string title;

	private readonly string text;

	private readonly string kind;

	private readonly List<PillButton> buttons = new List<PillButton>();

	private int result = -1;

	private Point dragFrom;

	private bool dragging;

	private int AcceptButtonIndex;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

	public static int Show(IWin32Window owner, string title, string text, string kind, params string[] labels)
	{
		using Dialog dialog = new Dialog(title, text, kind, labels);
		dialog.StartPosition = ((owner == null) ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent);
		if (owner != null)
		{
			dialog.ShowDialog(owner);
		}
		else
		{
			dialog.ShowDialog();
		}
		return (dialog.result < 0) ? (labels.Length - 1) : dialog.result;
	}

	private Dialog(string title, string text, string kind, string[] labels)
	{
		this.title = title;
		this.text = text;
		this.kind = kind;
		FormBorderStyle = FormBorderStyle.None;
		ShowInTaskbar = false;
		BackColor = Theme.Surface;
		AutoScaleMode = AutoScaleMode.None;
		Font = Theme.Body;
		KeyPreview = true;
		Text = title;
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		for (int i = 0; i < labels.Length; i++)
		{
			int idx = i;
			PillButton pillButton = new PillButton(labels[i], i == 0)
			{
				BackColor = Theme.Surface
			};
			pillButton.Click += (object s, EventArgs e) =>
			{
				result = idx;
				Close();
			};
			buttons.Add(pillButton);
			Controls.Add(pillButton);
		}
		int num = Theme.Px(480f);
		int num2 = num - Theme.Px(48f) - Theme.Px(56f);
		int num3 = Theme.Px(28f) + Math.Max(Theme.Px(44f), Draw.Measure(title, Theme.H2, num2).Height + Theme.Px(8f) + Draw.Measure(text, Theme.Body, num2).Height) + Theme.Px(28f) + Theme.Px(38f) + Theme.Px(24f);
		ClientSize = new Size(num, num3);
		int num4 = num - Theme.Px(24f);
		for (int num5 = 0; num5 < buttons.Count; num5++)
		{
			PillButton pillButton2 = buttons[num5];
			num4 -= pillButton2.Width;
			pillButton2.Location = new Point(num4, num3 - Theme.Px(24f) - pillButton2.Height);
			num4 -= Theme.Px(10f);
		}
		AcceptButtonIndex = 0;
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		try
		{
			if (Installer.IsWindows)
			{
				int value = 2;
				DwmSetWindowAttribute(Handle, 33, ref value, 4);
				int value2 = 1;
				DwmSetWindowAttribute(Handle, 20, ref value2, 4);
			}
		}
		catch
		{
		}
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		if (buttons.Count > 0)
		{
			buttons[AcceptButtonIndex].Focus();
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Escape)
		{
			result = buttons.Count - 1;
			Close();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Surface);
		Draw.Hq(graphics);
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddRectangle(ClientRectangle);
			Glow.Paint(graphics, graphicsPath, new RectangleF((float)Width * 0.4f, (float)(-Height) * 0.8f, Width, (float)Height * 1.6f), Theme.Accent2, 45);
		}
		using (Pen pen = new Pen(Theme.Line))
		{
			graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
		}
		Color c;
		if (kind == "warn")
		{
			c = Theme.Warn;
		}
		else if (kind == "error")
		{
			c = Theme.Adv;
		}
		else
		{
			c = ((kind == "safe") ? Theme.Safe : Theme.Accent);
		}
		string name;
		if (kind == "warn" || kind == "error")
		{
			name = "alert";
		}
		else if (kind == "safe")
		{
			name = "check";
		}
		else
		{
			name = ((kind == "bios") ? "chip" : "info");
		}
		RectangleF rect = new RectangleF(Theme.Px(24f), Theme.Px(28f), Theme.Px(44f), Theme.Px(44f));
		using (SolidBrush brush = new SolidBrush(Theme.A(c, 36)))
		{
			graphics.FillEllipse(brush, rect);
		}
		Icons.Draw(graphics, name, new RectangleF(rect.X + (float)Theme.Px(11f), rect.Y + (float)Theme.Px(11f), Theme.Px(22f), Theme.Px(22f)), c);
		int num = Theme.Px(80f);
		int num2 = Width - num - Theme.Px(24f);
		Size size = Draw.Measure(title, Theme.H2, num2);
		Draw.Text(graphics, title, Theme.H2, Theme.Text, new Rectangle(num, Theme.Px(28f), num2, size.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		Draw.Text(graphics, text, Theme.Body, Theme.Muted, new Rectangle(num, Theme.Px(28f) + size.Height + Theme.Px(8f), num2, Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			dragging = true;
			dragFrom = e.Location;
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (dragging)
		{
			Location = new Point(Left + e.X - dragFrom.X, Top + e.Y - dragFrom.Y);
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		dragging = false;
	}
}
