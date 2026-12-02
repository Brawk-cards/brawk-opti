using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace OptimiseurPC;

internal class ItemRow : CardRow
{
	public readonly Item It;

	public string Why;

	private string DescText
	{
		get
		{
			if (!string.IsNullOrEmpty(Why))
			{
				return "Pour ton PC : " + Why;
			}
			return It.Desc;
		}
	}

	protected override bool IsOn => It.Checked;

	private int PadX => Theme.Px(18f);

	private int PadY => Theme.Px(It.Compact ? 11 : 15);

	public bool IsInstall
	{
		get
		{
			if (!(It.Sec == "upd") && !(It.Sec == "maj"))
			{
				return It.Id == "def-update";
			}
			return true;
		}
	}

	private string StateText
	{
		get
		{
			if (!It.Checked)
			{
				return "Désactivé";
			}
			return "Activé";
		}
	}

	private int StateW
	{
		get
		{
			if (!IsInstall)
			{
				return Draw.Measure("Désactivé", Theme.SmallBold).Width + Theme.Px(10f);
			}
			return 0;
		}
	}

	private Size Ctl
	{
		get
		{
			if (!IsInstall)
			{
				return Switch.Size;
			}
			return CheckBox.Size;
		}
	}

	public event Action Toggled;

	public ItemRow(Item it)
	{
		It = it;
		t = (it.Checked ? 1f : 0f);
		Cursor = (it.Locked ? Cursors.Default : Cursors.Hand);
		AccessibleRole = AccessibleRole.CheckButton;
		AccessibleName = it.Label;
	}

	public void Sync()
	{
		float num = (It.Checked ? 1f : 0f);
		if (Math.Abs(t - num) > 0.01f)
		{
			Animate();
		}
		else
		{
			Invalidate();
		}
	}

	private int TextW(int width)
	{
		return Math.Max(80, width - PadX * 2 - Ctl.Width - StateW - Theme.Px(16f));
	}

	public override int MeasureHeight(int width)
	{
		int num = TextW(width);
		int num2 = PadY + Math.Max(Draw.Measure("Ag", Theme.Title).Height, Ctl.Height);
		if (!string.IsNullOrEmpty(It.Meta))
		{
			num2 += Draw.Measure(It.Meta, Theme.Mono, num).Height + Theme.Px(4f);
		}
		if (!string.IsNullOrEmpty(DescText))
		{
			num2 += Draw.Measure(DescText, Theme.Small, num).Height + Theme.Px(5f);
		}
		return num2 + PadY + Gap;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		PaintCard(graphics, It.Checked);
		int num = TextW(Width);
		Size ctl = Ctl;
		int num2 = Draw.Measure("Ag", Theme.Title).Height;
		int num3 = Math.Max(num2, ctl.Height);
		Rectangle r = new Rectangle(Width - 1 - PadX - ctl.Width, PadY + (num3 - ctl.Height) / 2, ctl.Width, ctl.Height);
		if (IsInstall)
		{
			CheckBox.Draw(graphics, r, t, !It.Locked);
		}
		else
		{
			Switch.Draw(graphics, r, t, !It.Locked, It.Locked);
			Size size = Draw.Measure(StateText, Theme.SmallBold);
			Draw.Text(graphics, StateText, Theme.SmallBold, It.Checked ? Theme.Accent : Theme.Dim, r.X - Theme.Px(10f) - size.Width, PadY + (num3 - size.Height) / 2);
		}
		int padX = PadX;
		int num4 = PadY + (num3 - num2) / 2;
		List<Tuple<string, Color>> list = new List<Tuple<string, Color>>();
		if (!(It.Sec == "apps") || !(It.Group == "other"))
		{
			list.Add(Tuple.Create(It.RiskLabel ?? Theme.RiskText(It.Risk), Theme.RiskColor(It.Risk)));
		}
		if (It.Done)
		{
			list.Add(Tuple.Create(It.DoneLabel ?? "Déjà fait", Theme.Safe));
		}
		if (!string.IsNullOrEmpty(It.ExtraTag))
		{
			list.Add(Tuple.Create(It.ExtraTag, It.Kept ? Theme.Warn : Theme.Dim));
		}
		int gapT = Theme.Px(6f);
		int num5 = list.Sum((Tuple<string, Color> tg) => Draw.PillSize(tg.Item1).Width + gapT);
		int num6 = Math.Min(Draw.Measure(It.Label, Theme.Title).Width + 2, Math.Max(Theme.Px(60f), num - num5));
		Draw.Text(graphics, It.Label, Theme.Title, (It.Done && !It.Checked) ? Theme.Muted : Theme.Text, new Rectangle(padX, num4, num6, num2), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		int num7 = padX + num6 + Theme.Px(8f);
		foreach (Tuple<string, Color> item in list)
		{
			Size size2 = Draw.PillSize(item.Item1);
			if (num7 + size2.Width > padX + num + Theme.Px(10f))
			{
				break;
			}
			num7 += Draw.Pill(graphics, item.Item1, num7, num4 + (num2 - size2.Height) / 2, item.Item2) + gapT;
		}
		num4 = PadY + num3;
		if (!string.IsNullOrEmpty(It.Meta))
		{
			Size size3 = Draw.Measure(It.Meta, Theme.Mono, num);
			Draw.Text(graphics, It.Meta, Theme.Mono, Theme.Dim, new Rectangle(padX, num4 + Theme.Px(4f), num, size3.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
			num4 += size3.Height + Theme.Px(4f);
		}
		if (!string.IsNullOrEmpty(DescText))
		{
			Size size4 = Draw.Measure(DescText, Theme.Small, num);
			Draw.Text(graphics, DescText, Theme.Small, string.IsNullOrEmpty(Why) ? Theme.Muted : Theme.Text, new Rectangle(padX, num4 + Theme.Px(5f), num, size4.Height), TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		}
	}

	private void Toggle()
	{
		if (!It.Locked)
		{
			It.Checked = !It.Checked;
			Animate();
			if (Toggled != null)
			{
				Toggled();
			}
		}
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		Focus();
		if (e.Button == MouseButtons.Left)
		{
			Toggle();
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
		{
			Toggle();
			e.Handled = true;
		}
	}
}
