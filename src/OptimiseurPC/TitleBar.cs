using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class TitleBar : Control
{
	private readonly Form form;

	private readonly Image logo;

	private int hot = -1;

	private Point dragFrom;

	private bool dragging;

	private int BtnW => Theme.Px(48f);

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

	public TitleBar(Form form, Image logo)
	{
		this.form = form;
		this.logo = logo;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Height = Theme.Px(52f);
		BackColor = Theme.Side;
	}

	private Rectangle Btn(int i)
	{
		return new Rectangle(Width - BtnW * (3 - i), 0, BtnW, Height);
	}

	private int HitBtn(Point p)
	{
		for (int i = 0; i < 3; i++)
		{
			if (Btn(i).Contains(p))
			{
				return i;
			}
		}
		return -1;
	}

	protected override void WndProc(ref Message m)
	{
		if (!Chrome.Pass(ref m))
		{
			base.WndProc(ref m);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(Theme.Side);
		Draw.Hq(graphics);
		int num = Theme.Px(18f);
		int num2 = Theme.Px(28f);
		if (logo != null)
		{
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.DrawImage(logo, num, (Height - num2) / 2, num2, num2);
			num += num2 + Theme.Px(12f);
		}
		try
		{
			FontFamily fontFamily = Theme.Brand.FontFamily;
			float num3 = Theme.Brand.SizeInPoints * graphics.DpiY / 72f;
			using GraphicsPath graphicsPath = new GraphicsPath();
			using GraphicsPath graphicsPath2 = new GraphicsPath();
			StringFormat genericTypographic = StringFormat.GenericTypographic;
			graphicsPath.AddString("Brawk", fontFamily, 0, num3, new PointF(0f, 0f), genericTypographic);
			RectangleF bounds = graphicsPath.GetBounds();
			float num4 = num3 * 0.22f;
			graphicsPath2.AddString("Opti", fontFamily, 0, num3, new PointF(bounds.Right + num4, 0f), genericTypographic);
			RectangleF bounds2 = graphicsPath2.GetBounds();
			float num5 = Math.Min(bounds.Top, bounds2.Top);
			float num6 = Math.Max(bounds.Bottom, bounds2.Bottom);
			Matrix matrix = new Matrix();
			matrix.Translate((float)num - bounds.Left, ((float)Height - (num6 - num5)) / 2f - num5);
			graphicsPath.Transform(matrix);
			graphicsPath2.Transform(matrix);
			using (SolidBrush brush = new SolidBrush(Theme.Text))
			{
				graphics.FillPath(brush, graphicsPath);
			}
			using LinearGradientBrush brush2 = Draw.Grad(graphicsPath2.GetBounds(), Theme.Accent, Theme.Accent2);
			graphics.FillPath(brush2, graphicsPath2);
		}
		catch
		{
			Draw.Text(graphics, "Brawk Opti", Theme.Brand, Theme.Text, num, (Height - Draw.Measure("A", Theme.Brand).Height) / 2);
		}
		string[] array = new string[3]
		{
			"min",
			(form.WindowState == FormWindowState.Maximized) ? "restore" : "max",
			"x"
		};
		for (int i = 0; i < 3; i++)
		{
			Rectangle rect = Btn(i);
			if (hot == i)
			{
				using SolidBrush brush3 = new SolidBrush((i == 2) ? Color.FromArgb(232, 17, 35) : Theme.Surface3);
				graphics.FillRectangle(brush3, rect);
			}
			float num7 = Theme.Px(14f);
			Icons.Draw(graphics, array[i], new RectangleF((float)rect.X + ((float)rect.Width - num7) / 2f, (float)rect.Y + ((float)rect.Height - num7) / 2f, num7, num7), (hot == i) ? Color.White : Theme.Muted);
		}
		using Pen pen = new Pen(Theme.LineSoft);
		graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
	}

	public void ToggleMax()
	{
		if (form.WindowState == FormWindowState.Maximized)
		{
			form.WindowState = FormWindowState.Normal;
		}
		else
		{
			try
			{
				Screen screen = Screen.FromControl(form);
				Rectangle workingArea = screen.WorkingArea;
				if (form is ChromeForm chromeForm)
				{
					chromeForm.SetMaxBounds(new Rectangle(workingArea.X - screen.Bounds.X, workingArea.Y - screen.Bounds.Y, workingArea.Width, workingArea.Height));
				}
			}
			catch
			{
			}
			form.WindowState = FormWindowState.Maximized;
		}
		Invalidate();
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (dragging)
		{
			Point point = PointToScreen(e.Location);
			form.Location = new Point(point.X - dragFrom.X, point.Y - dragFrom.Y);
			return;
		}
		int num = HitBtn(e.Location);
		if (num != hot)
		{
			hot = num;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		hot = -1;
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left || HitBtn(e.Location) >= 0)
		{
			return;
		}
		if (e.Clicks == 2)
		{
			ToggleMax();
			return;
		}
		if (Installer.IsWindows)
		{
			try
			{
				ReleaseCapture();
				SendMessage(form.Handle, 161, (IntPtr)2, IntPtr.Zero);
				return;
			}
			catch
			{
			}
		}
		if (form.WindowState == FormWindowState.Normal)
		{
			dragging = true;
			Point point = PointToScreen(e.Location);
			dragFrom = new Point(point.X - form.Left, point.Y - form.Top);
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		dragging = false;
		if (e.Button == MouseButtons.Left)
		{
			switch (HitBtn(e.Location))
			{
			case 0:
				form.WindowState = FormWindowState.Minimized;
				break;
			case 1:
				ToggleMax();
				break;
			case 2:
				form.Close();
				break;
			}
		}
	}
}
