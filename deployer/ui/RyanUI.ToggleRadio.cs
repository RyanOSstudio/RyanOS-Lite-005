using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RyanUI;

public class ToggleRadio : Control
{
	private bool _checked;

	private bool _hover;

	private bool _down;

	public string OptionName;

	public bool Checked
	{
		get
		{
			return _checked;
		}
		set
		{
			if (_checked != value)
			{
				_checked = value;
				Invalidate();
				if (this.CheckedChanged != null)
				{
					this.CheckedChanged(this, EventArgs.Empty);
				}
			}
		}
	}

	public event EventHandler CheckedChanged;

	public ToggleRadio()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		Cursor = Cursors.Hand;
		Font = UiTheme.Reg(9.5f);
		ForeColor = UiTheme.TextMain;
		base.Height = 28;
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		base.OnMouseEnter(e);
		_hover = true;
		Invalidate();
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		_hover = false;
		_down = false;
		Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			_down = true;
			base.Capture = true;
			Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		base.Capture = false;
		_down = false;
		Invalidate();
		if (!base.ClientRectangle.Contains(e.Location) || _checked)
		{
			return;
		}
		foreach (Control control in base.Parent.Controls)
		{
			if (control is ToggleRadio toggleRadio && toggleRadio != this && toggleRadio.Checked)
			{
				toggleRadio.Checked = false;
			}
		}
		Checked = true;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		float k = UiTheme.K;
		int S(float v) => (int)Math.Round(v * k);
		if (base.Enabled && (_hover || _down))
		{
			Rectangle hr = new Rectangle(0, S(2), base.Width - 1, base.Height - S(4));
			using (GraphicsPath hp = UiTheme.RoundRect(hr, S(8)))
			using (SolidBrush hb = new SolidBrush(Color.FromArgb(_down ? 14 : 8, 255, 255, 255)))
			{
				graphics.FillPath(hb, hp);
			}
		}
		// 左文本（V4 row）
		Color foreColor = base.Enabled ? Color.FromArgb(205, 211, 219) : Color.FromArgb(84, 82, 78);
		TextRenderer.DrawText(graphics, Text, Font, new Rectangle(0, 0, base.Width - S(92), base.Height), foreColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		// 右侧 V4 radio-pill：已选 / 可选
		string pillText = _checked ? "已选" : "可选";
		using (Font pf = UiTheme.Semi(7.5f * k))
		{
			Size ts = TextRenderer.MeasureText(pillText, pf);
			int pw = ts.Width + S(22);
			RectangleF pill = new RectangleF(base.Width - S(16) - pw, (base.Height - S(26)) / 2f, pw, S(26));
			float ringW = Math.Max(1f, k);
			using (GraphicsPath pp = UiTheme.RoundRectF(pill, S(13)))
			{
				if (_checked && base.Enabled)
				{
					using (SolidBrush pb = new SolidBrush(Color.FromArgb(56, 255, 255, 255)))
					{
						graphics.FillPath(pb, pp);
					}
					using (Pen ring = new Pen(Color.FromArgb(130, 255, 255, 255), ringW))
					{
						graphics.DrawPath(ring, pp);
					}
					TextRenderer.DrawText(graphics, pillText, pf, Rectangle.Round(pill), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
				}
				else
				{
					using (Pen ring = new Pen(Color.FromArgb(26, 255, 255, 255), ringW))
					{
						graphics.DrawPath(ring, pp);
					}
					TextRenderer.DrawText(graphics, pillText, pf, Rectangle.Round(pill), base.Enabled ? UiTheme.TextDim : Color.FromArgb(84, 82, 78), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
				}
			}
		}
	}
}
