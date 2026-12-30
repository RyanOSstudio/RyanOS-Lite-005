using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RyanUI;

/// <summary>无边框窗体右上角的最小化 / 关闭按钮：hover 显示圆角底色，关闭为警示红。</summary>
public class CaptionButton : Control
{
	private bool _hover;
	private bool _down;

	/// <summary>true = 关闭按钮（hover 红底）；false = 最小化。</summary>
	public bool Danger { get; set; }

	public CaptionButton()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
		Cursor = Cursors.Hand;
		Size = new Size(36, 32);
		Font = UiTheme.Reg(11f);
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
			Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		_down = false;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

		Rectangle bg = new Rectangle(3, 3, Width - 6, Height - 6);
		if (_hover || _down)
		{
			Color c = Danger
				? Color.FromArgb(_down ? 235 : 214, 229, 72, 77)
				: Color.FromArgb(_down ? 46 : 28, 255, 255, 255);
			using GraphicsPath path = UiTheme.RoundRect(bg, 8);
			using SolidBrush br = new SolidBrush(c);
			g.FillPath(br, path);
		}

		Color fg;
		if (Danger && _hover)
		{
			fg = Color.White;
		}
		else if (_hover)
		{
			fg = UiTheme.TextMain;
		}
		else
		{
			fg = UiTheme.TextDim;
		}
		TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 1, Width, Height), fg,
			TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}
}
