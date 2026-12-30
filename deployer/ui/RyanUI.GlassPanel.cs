using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RyanUI;

public class GlassPanel : Panel
{
	public int Radius = 10;

	public float Darken = 0.45f;

	public Color GlassBorder = Color.FromArgb(52, 255, 255, 255);

	public DashStyle BorderDash;

	public bool BorderGlow;

	public GlassPanel()
	{
		SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		UiTheme.PaintGlass(rect: new Rectangle(0, 0, base.Width, base.Height), g: e.Graphics, owner: this, radius: Radius, overlay: Color.FromArgb(18, 31, 54), overlayAlpha: (int)(255f * Darken), borderColor: GlassBorder, dash: BorderDash, glow: BorderGlow);
	}
}
