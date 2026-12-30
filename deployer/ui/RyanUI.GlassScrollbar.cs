using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RyanUI;

public class GlassScrollbar : Control
{
	private int _total = 1;

	private int _view = 1;

	private int _value;

	private bool _drag;

	private bool _hover;

	private int _dragStart;

	private int _dragValue;

	public int Value
	{
		get
		{
			return _value;
		}
		set
		{
			int val = Math.Max(0, _total - _view);
			int num = Math.Max(0, Math.Min(val, value));
			if (num != _value)
			{
				_value = num;
				Invalidate();
				if (this.ValueChanged != null)
				{
					this.ValueChanged(_value);
				}
			}
		}
	}

	public int Total => _total;

	public int ViewSize => _view;

	public event Action<int> ValueChanged;

	public GlassScrollbar()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		base.Width = 14;
		Cursor = Cursors.Hand;
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		UiTheme.PaintBackdropSlice(e.Graphics, this, new Rectangle(0, 0, base.Width, base.Height));
	}

	public void SetRange(int total, int view)
	{
		_total = Math.Max(total, view);
		_view = view;
		if (_value > _total - _view)
		{
			_value = Math.Max(0, _total - _view);
		}
		Invalidate();
	}

	public void HandleWheel(int delta)
	{
		Value = _value - (int)Math.Round(delta * 3f * UiTheme.K / 4f);
	}

	private Rectangle ThumbRect()
	{
		int S(float v) => (int)Math.Round(v * UiTheme.K);
		int num = S(22);
		Rectangle rectangle = new Rectangle(S(2), num, base.Width - S(5), base.Height - num * 2);
		float num2 = (float)_view / (float)_total;
		if (num2 > 1f)
		{
			num2 = 1f;
		}
		int num3 = Math.Max(S(36), (int)((float)rectangle.Height * num2));
		int num4 = rectangle.Height - num3;
		int num5 = Math.Max(1, _total - _view);
		int num6 = rectangle.Y + (int)((float)_value / (float)num5 * (float)num4);
		return new Rectangle(rectangle.X, num6, rectangle.Width, num3);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		int S(float v) => (int)Math.Round(v * UiTheme.K);
		int num = S(22);
		Rectangle rect = new Rectangle(S(2), num, base.Width - S(5), base.Height - num * 2);
		UiTheme.PaintGlass(graphics, this, rect, S(7), Color.FromArgb(10, 12, 18), 120, Color.FromArgb(22, 255, 255, 255), DashStyle.Solid, glow: false);
		Rectangle rect2 = new Rectangle(S(2), S(1), base.Width - S(5), num - S(2));
		Rectangle rect3 = new Rectangle(S(2), base.Height - num + S(1), base.Width - S(5), num - S(2));
		UiTheme.PaintGlass(graphics, this, rect2, S(6), Color.FromArgb(10, 12, 18), 120, Color.FromArgb(22, 255, 255, 255), DashStyle.Solid, glow: false);
		UiTheme.PaintGlass(graphics, this, rect3, S(6), Color.FromArgb(10, 12, 18), 120, Color.FromArgb(22, 255, 255, 255), DashStyle.Solid, glow: false);
		using (Pen pen = new Pen(Color.FromArgb(105, 214, 224, 238), Math.Max(1.2f, 1.6f * UiTheme.K)))
		{
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			int num2 = rect2.X + rect2.Width / 2;
			graphics.DrawLine(pen, num2 - S(4), rect2.Y + rect2.Height / 2 + S(2), num2, rect2.Y + rect2.Height / 2 - S(2));
			graphics.DrawLine(pen, num2 + S(4), rect2.Y + rect2.Height / 2 + S(2), num2, rect2.Y + rect2.Height / 2 - S(2));
			int num3 = rect3.X + rect3.Width / 2;
			graphics.DrawLine(pen, num3 - S(4), rect3.Y + rect3.Height / 2 - S(2), num3, rect3.Y + rect3.Height / 2 + S(2));
			graphics.DrawLine(pen, num3 + S(4), rect3.Y + rect3.Height / 2 - S(2), num3, rect3.Y + rect3.Height / 2 + S(2));
		}
		Rectangle rect4 = ThumbRect();
		bool active = _hover || _drag;
		using (GraphicsPath tp = UiTheme.RoundRect(rect4, S(5)))
		using (SolidBrush tb = new SolidBrush(active ? Color.FromArgb(210, 214, 220, 228) : Color.FromArgb(96, 148, 152, 160)))
		{
			graphics.FillPath(tb, tp);
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button != MouseButtons.Left)
		{
			return;
		}
		int S(float v) => (int)Math.Round(v * UiTheme.K);
		int num = S(22);
		if (e.Y < num)
		{
			Value = _value - S(48);
			return;
		}
		if (e.Y > base.Height - num)
		{
			Value = _value + S(48);
			return;
		}
		Rectangle rectangle = ThumbRect();
		if (rectangle.Contains(e.Location))
		{
			_drag = true;
			_dragStart = e.Y;
			_dragValue = _value;
		}
		else
		{
			float num2 = ((float)(e.Y - (num + S(2))) - (float)rectangle.Height / 2f) / (float)Math.Max(1, base.Height - num * 2 - S(4) - rectangle.Height);
			Value = (int)(num2 * (float)(_total - _view));
		}
		Invalidate();
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (_drag)
		{
			int S(float v) => (int)Math.Round(v * UiTheme.K);
			int num = S(22);
			int num2 = Math.Max(1, new Rectangle(S(2), num + S(2), base.Width - S(5), base.Height - num * 2 - S(4)).Height - ThumbRect().Height);
			int num3 = Math.Max(1, _total - _view);
			int value = _dragValue + (int)((float)(e.Y - _dragStart) * ((float)num3 / (float)num2));
			Value = value;
		}
		else
		{
			bool flag = ThumbRect().Contains(e.Location);
			if (flag != _hover)
			{
				_hover = flag;
				Invalidate();
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		_drag = false;
		Invalidate();
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		_hover = false;
		Invalidate();
	}
}
