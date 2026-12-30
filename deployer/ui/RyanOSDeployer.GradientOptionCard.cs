using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSDeployer;

public class GradientOptionCard : Control
{
	public string OptionName = "";

	public string OptionText = "";

	private static readonly Color Accent = Color.FromArgb(157, 204, 255);

	private static readonly Color AccentHover = Color.FromArgb(184, 219, 255);

	private Color _top = Color.FromArgb(45, 45, 55);

	private Color _bottom = Color.FromArgb(25, 25, 31);

	private bool _checked;

	private bool _hover;

	public Color TopColor
	{
		get
		{
			return _top;
		}
		set
		{
			_top = value;
			Invalidate();
		}
	}

	public Color BottomColor
	{
		get
		{
			return _bottom;
		}
		set
		{
			_bottom = value;
			Invalidate();
		}
	}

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
				this.CheckedChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler CheckedChanged;

	public GradientOptionCard()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Cursor = Cursors.Hand;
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
		Invalidate();
	}

	protected override void OnClick(EventArgs e)
	{
		base.OnClick(e);
		if (!_checked && base.Parent != null)
		{
			foreach (Control control in base.Parent.Controls)
			{
				if (control is GradientOptionCard gradientOptionCard && gradientOptionCard != this && gradientOptionCard.Checked)
				{
					gradientOptionCard.Checked = false;
				}
			}
		}
		Checked = true;
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		Invalidate();
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.KeyCode == Keys.Return || e.KeyCode == Keys.Space)
		{
			Checked = true;
			e.Handled = true;
		}
	}

	private static GraphicsPath RoundRect(Rectangle r, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = radius * 2;
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		float k = UiTheme.K;
		int S(float v) => (int)Math.Round(v * k);
		// 行 hover 底色
		if (base.Enabled && _hover)
		{
			Rectangle hr = new Rectangle(0, S(2), base.Width - 1, base.Height - S(4));
			using (GraphicsPath hp = RoundRect(hr, S(8)))
			using (SolidBrush hb = new SolidBrush(Color.FromArgb(8, 255, 255, 255)))
			{
				graphics.FillPath(hb, hp);
			}
		}
		// 左文本（V4 row）
		Font font = Font ?? UiTheme.Semi(8.6f * k);
		Color foreColor = base.Enabled ? Color.FromArgb(205, 211, 219) : Color.FromArgb(84, 82, 78);
		TextRenderer.DrawText(graphics, OptionText, font, new Rectangle(0, 0, base.Width - S(92), base.Height), foreColor, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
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
