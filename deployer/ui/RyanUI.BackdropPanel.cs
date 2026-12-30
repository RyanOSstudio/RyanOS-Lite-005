using System.Drawing;
using System.Windows.Forms;

namespace RyanUI;

public class BackdropPanel : Panel
{
	public BackdropPanel()
	{
		SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		UiTheme.PaintBackdropSlice(e.Graphics, this, new Rectangle(0, 0, base.Width, base.Height));
	}
}
