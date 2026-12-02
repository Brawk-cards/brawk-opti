using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class SearchBox : Control
{
	public readonly TextBox Box = new TextBox
	{
		BorderStyle = BorderStyle.None,
		BackColor = Theme.Surface2,
		ForeColor = Theme.Text,
		Font = Theme.Body
	};

	private readonly string placeholder;

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

	public SearchBox(string placeholder)
	{
		SearchBox searchBox = this;
		this.placeholder = placeholder;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Theme.Bg;
		Size = new Size(Theme.Px(260f), Theme.Px(38f));
		Controls.Add(Box);
		Box.GotFocus += (object s, EventArgs e) =>
		{
			searchBox.Invalidate();
		};
		Box.LostFocus += (object s, EventArgs e) =>
		{
			searchBox.Invalidate();
		};
		Box.TextChanged += (object s, EventArgs e) =>
		{
			searchBox.Invalidate();
		};
		Box.HandleCreated += (object s, EventArgs e) =>
		{
			try
			{
				if (Installer.IsWindows)
				{
					SendMessage(searchBox.Box.Handle, 5377, (IntPtr)1, placeholder);
				}
			}
			catch
			{
			}
		};
		Cursor = Cursors.IBeam;
	}

	protected override void OnLayout(LayoutEventArgs e)
	{
		base.OnLayout(e);
		int num = Theme.Px(38f);
		Box.SetBounds(num, (Height - Box.PreferredHeight) / 2 + 1, Width - num - Theme.Px(14f), Box.PreferredHeight);
	}

	protected override void OnClick(EventArgs e)
	{
		base.OnClick(e);
		Box.Focus();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		Draw.Hq(graphics);
		RectangleF r = new RectangleF(0.5f, 0.5f, (float)Width - 1.5f, (float)Height - 1.5f);
		Draw.Fill(graphics, r, r.Height / 2f, Theme.Surface2);
		Draw.Stroke(graphics, r, r.Height / 2f, Box.Focused ? Theme.A(Theme.Accent, 160) : Theme.Line);
		Icons.Draw(graphics, "search", new RectangleF(Theme.Px(14f), (float)(Height - Theme.Px(16f)) / 2f, Theme.Px(16f), Theme.Px(16f)), Theme.Dim);
		if (Box.TextLength == 0 && !Box.Focused && !Installer.IsWindows)
		{
			Draw.Text(graphics, placeholder, Theme.Body, Theme.Dim, Theme.Px(38f), (Height - Draw.Measure("A", Theme.Body).Height) / 2);
		}
	}
}
