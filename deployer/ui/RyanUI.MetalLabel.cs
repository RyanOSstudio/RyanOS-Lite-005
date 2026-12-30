using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RyanUI;

/// <summary>银金属渐变文字标签（用于主标题）。</summary>
public class MetalLabel : Label
{
	public MetalLabel()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		BackColor = Color.Transparent;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
		if (string.IsNullOrEmpty(Text))
		{
			return;
		}
		StringFormat sf = new StringFormat
		{
			FormatFlags = StringFormatFlags.NoWrap
		};
		switch (TextAlign)
		{
			case ContentAlignment.TopLeft:
				sf.Alignment = StringAlignment.Near; sf.LineAlignment = StringAlignment.Near; break;
			case ContentAlignment.TopCenter:
				sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Near; break;
			case ContentAlignment.TopRight:
				sf.Alignment = StringAlignment.Far; sf.LineAlignment = StringAlignment.Near; break;
			case ContentAlignment.MiddleLeft:
				sf.Alignment = StringAlignment.Near; sf.LineAlignment = StringAlignment.Center; break;
			case ContentAlignment.MiddleCenter:
				sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; break;
			case ContentAlignment.MiddleRight:
				sf.Alignment = StringAlignment.Far; sf.LineAlignment = StringAlignment.Center; break;
			case ContentAlignment.BottomLeft:
				sf.Alignment = StringAlignment.Near; sf.LineAlignment = StringAlignment.Far; break;
			case ContentAlignment.BottomCenter:
				sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Far; break;
			case ContentAlignment.BottomRight:
				sf.Alignment = StringAlignment.Far; sf.LineAlignment = StringAlignment.Far; break;
		}
		RectangleF rect = new RectangleF(0, 0, Width, Height);
		float em = Font.GetHeight(g);
		float top;
		if (sf.LineAlignment == StringAlignment.Center)
		{
			top = (Height - em) / 2f;
		}
		else if (sf.LineAlignment == StringAlignment.Far)
		{
			top = Height - em;
		}
		else
		{
			top = 0f;
		}
		RectangleF band = new RectangleF(0, top - 1f, Width, em + 2f);
		using (Brush b = UiTheme.MetalBrush(band))
		{
			g.DrawString(Text, Font, b, rect, sf);
		}
	}
}
