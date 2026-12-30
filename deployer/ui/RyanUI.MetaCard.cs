using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RyanUI;

public class MetaCard : Panel
{
	public MetaCard()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		UiTheme.PaintGlassCard(rect: new Rectangle(0, 0, base.Width, base.Height), g: e.Graphics, owner: this, radius: 14, darken: 0.48f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle r = new Rectangle(0, 14, 3, base.Height - 28);
		using GraphicsPath path = UiTheme.RoundRect(r, 2);
		using (LinearGradientBrush brush = new LinearGradientBrush(r, UiTheme.Accent, UiTheme.Cyan, LinearGradientMode.Vertical))
		{
			graphics.FillPath(brush, path);
		}
		base.OnPaint(e);
	}
}
