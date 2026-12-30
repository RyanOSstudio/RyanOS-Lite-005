using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RyanUI;

public class StatusDot : Control
{
	private Color _color = UiTheme.TextDim;

	public Color DotColor
	{
		get
		{
			return _color;
		}
		set
		{
			_color = value;
			Invalidate();
		}
	}

	public StatusDot()
	{
		base.Size = new Size(10, 10);
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (SolidBrush brush = new SolidBrush(Color.FromArgb(55, _color.R, _color.G, _color.B)))
		{
			graphics.FillEllipse(brush, 0, 0, base.Width, base.Height);
		}
		using (Pen pen = new Pen(Color.FromArgb(120, _color.R, _color.G, _color.B), 1f))
		{
			graphics.DrawEllipse(pen, 1f, 1f, base.Width - 3, base.Height - 3);
		}
		using SolidBrush brush2 = new SolidBrush(_color);
		graphics.FillEllipse(brush2, 3f, 3f, base.Width - 7, base.Height - 7);
	}
}
