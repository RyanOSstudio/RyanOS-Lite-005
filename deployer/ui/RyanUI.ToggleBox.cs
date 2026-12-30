using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RyanUI;

public class ToggleBox : Control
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

	public ToggleBox()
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
		if (_down)
		{
			_down = false;
			if (base.ClientRectangle.Contains(e.Location))
			{
				Checked = !Checked;
			}
			Invalidate();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		float k = UiTheme.K;
		int S(float v) => (int)Math.Round(v * k);
		// 行 hover 底色
		if (base.Enabled && (_hover || _down))
		{
			Rectangle hr = new Rectangle(0, S(2), base.Width - 1, base.Height - S(4));
			using (GraphicsPath hp = UiTheme.RoundRect(hr, S(8)))
			using (SolidBrush hb = new SolidBrush(Color.FromArgb(_down ? 14 : 8, 255, 255, 255)))
			{
				graphics.FillPath(hb, hp);
			}
		}
		// 左文本（V4 row：11.5px rgba(239,246,255,.86)）
		Color foreColor = base.Enabled ? Color.FromArgb(205, 211, 219) : Color.FromArgb(84, 82, 78);
		TextRenderer.DrawText(graphics, Text, Font, new Rectangle(0, 0, base.Width - S(56), base.Height), foreColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		// 右侧 V4 switch 开关条（38×22）
		Rectangle sw = new Rectangle(base.Width - S(39), (base.Height - S(22)) / 2, S(38), S(22));
		using (GraphicsPath sp = UiTheme.RoundRect(sw, S(11)))
		{
			if (_checked && base.Enabled)
			{
				// 2026-12-28 透明玻璃开关：低 alpha 白渐变 + 亮边 + 白 knob
				using (LinearGradientBrush sb = new LinearGradientBrush(sw, Color.FromArgb(78, 255, 255, 255), Color.FromArgb(30, 255, 255, 255), LinearGradientMode.Horizontal))
				{
					graphics.FillPath(sb, sp);
				}
				using (Pen spen = new Pen(Color.FromArgb(130, 255, 255, 255), Math.Max(1f, k)))
				{
					graphics.DrawPath(spen, sp);
				}
				using (SolidBrush knob = new SolidBrush(Color.White))
				{
					graphics.FillEllipse(knob, sw.X + S(19), sw.Y + S(3), S(16), S(16));
				}
			}
			else
			{
				using (SolidBrush sb = new SolidBrush(Color.FromArgb(31, 255, 255, 255)))
				{
					graphics.FillPath(sb, sp);
				}
				using (SolidBrush knob = new SolidBrush(base.Enabled ? Color.FromArgb(154, 167, 186) : Color.FromArgb(96, 104, 116)))
				{
					graphics.FillEllipse(knob, sw.X + S(3), sw.Y + S(3), S(16), S(16));
				}
			}
		}
	}
}
