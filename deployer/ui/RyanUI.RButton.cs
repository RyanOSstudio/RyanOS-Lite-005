using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RyanUI;

public class RButton : Button
{
	public bool Primary;

	public int Radius = 10;

	private bool _hover;

	private bool _down;

	public RButton()
	{
		base.FlatStyle = FlatStyle.Flat;
		base.FlatAppearance.BorderSize = 0;
		base.UseVisualStyleBackColor = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		Cursor = Cursors.Hand;
		Font = UiTheme.Semi(10.5f);
		ForeColor = UiTheme.TextMain;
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

	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		Invalidate();
	}

	protected override void OnGotFocus(EventArgs e)
	{
		base.OnGotFocus(e);
		Invalidate();
	}

	protected override void OnLostFocus(EventArgs e)
	{
		base.OnLostFocus(e);
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Rectangle rect = new Rectangle(0, 0, base.Width - 1, base.Height - 1);
		UiTheme.PaintBackdropSlice(graphics, this, new Rectangle(0, 0, base.Width, base.Height));

		Color color;
		if (Primary)
		{
			// V3 主按钮：999px 胶囊
			UiTheme.PaintCta(graphics, rect, Math.Max(10, Radius), _hover, _down, base.Enabled);
			color = base.Enabled ? Color.White : UiTheme.TextFaint;
		}
		else
		{
			UiTheme.PaintGhost(graphics, rect, Math.Max(8, Radius), _hover, _down, base.Enabled);
			color = base.Enabled ? UiTheme.TextMain : UiTheme.TextFaint;
		}

		StringFormat stringFormat = new StringFormat
		{
			Alignment = StringAlignment.Center,
			LineAlignment = StringAlignment.Center
		};
		RectangleF textRect = new RectangleF(0f, 1f, base.Width, base.Height);
		if (Primary && base.Enabled && !_down)
		{
			using SolidBrush shadow = new SolidBrush(Color.FromArgb(60, 10, 12, 16));
			graphics.DrawString(Text, Font, shadow, new RectangleF(0f, 2f, base.Width, base.Height), stringFormat);
		}
		using SolidBrush brush = new SolidBrush(color);
		graphics.DrawString(Text, Font, brush, textRect, stringFormat);
	}
}
