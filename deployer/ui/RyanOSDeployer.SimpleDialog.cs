using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSDeployer
{
	/// <summary>
	/// 简洁深色确认/提示弹窗（替代系统 MessageBox：无蓝色高亮、黑底细线、金属按钮）。
	/// 供 RyanOSDeployer 命名空间里的 MessageBox.Show 调用（见文件末尾的 MessageBox shim）。
	/// </summary>
	public class SimpleDialog : Form
	{
		private readonly string _text;
		private readonly string _caption;
		private readonly bool _hasCancel;
		private readonly float _k;
		private readonly float _w = 560f;
		private readonly float _h;
		private RectangleF _okRect;
		private RectangleF _cancelRect;
		private int _hover = -1;
		private int _down = -1;
		private readonly Font _bodyFont = UiTheme.Reg(11.25f);
		private readonly Font _capFont = UiTheme.Semi(9.25f);
		private readonly Font _btnFont = UiTheme.Semi(9.75f);

		public SimpleDialog(string text, string caption, bool hasCancel)
		{
			_text = text ?? "";
			if (_text.Length > 700)
			{
				_text = _text.Substring(0, 700) + "\r\n…（内容过长，已截断）";
			}
			_caption = caption ?? "";
			_hasCancel = hasCancel;
			Text = _caption;
		try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
			FormBorderStyle = FormBorderStyle.None;
			StartPosition = FormStartPosition.CenterParent;
			float k = UiTheme.GetScale(this);
			_k = k;
			UiTheme.K = k;
			AutoScaleMode = AutoScaleMode.None;
			BackColor = Color.FromArgb(5, 6, 8);
			ShowInTaskbar = false;
			KeyPreview = true;
			Font = UiTheme.Reg(9f);
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

			float textW = _w - 60f;
			float textH;
			using (Graphics gg = CreateGraphics())
			{
				textH = gg.MeasureString(_text, _bodyFont, (int)textW).Height;
			}
			if (textH < 24f) textH = 24f;
			float btnY = 46f + textH + 26f;
			_h = btnY + 42f + 24f;
			_okRect = new RectangleF(_w - 30f - 128f, btnY, 128f, 42f);
			_cancelRect = new RectangleF(_okRect.X - 12f - 96f, btnY, 96f, 42f);

			ClientSize = new Size(UiTheme.Sc(_w), UiTheme.Sc(_h));

			MouseMove += delegate(object s, MouseEventArgs e)
			{
				int h = Hit(e.Location);
				if (h != _hover)
				{
					_hover = h;
					Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
					Invalidate();
				}
			};
			MouseDown += delegate(object s, MouseEventArgs e)
			{
				_down = Hit(e.Location);
				Invalidate();
			};
			MouseUp += delegate(object s, MouseEventArgs e)
			{
				int h = Hit(e.Location);
				int d = _down;
				_down = -1;
				if (d >= 0 && d == h)
				{
					Finish(d);
					return;
				}
				Invalidate();
			};
			KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Enter)
				{
					Finish(0);
				}
				else if (e.KeyCode == Keys.Escape)
				{
					Finish(_hasCancel ? 1 : 0);
				}
			};
			UiTheme.RoundForm(this, 20);
			UiTheme.FadeIn(this);
		}

		private void Finish(int which)
		{
			DialogResult = which == 0 ? DialogResult.OK : DialogResult.Cancel;
			Close();
		}

		private int Hit(Point physical)
		{
			float x = physical.X / _k;
			float y = physical.Y / _k;
			if (_okRect.Contains(x, y)) return 0;
			if (_hasCancel && _cancelRect.Contains(x, y)) return 1;
			return -1;
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			try
			{
				if (Owner != null)
				{
					Rectangle scr = Screen.FromControl(Owner).WorkingArea;
					int x = Owner.Left + (Owner.Width - Width) / 2;
					int y = Owner.Top + (Owner.Height - Height) / 2;
					if (x < scr.X) x = scr.X;
					if (y < scr.Y) y = scr.Y;
					if (x + Width > scr.Right) x = scr.Right - Width;
					if (y + Height > scr.Bottom) y = scr.Bottom - Height;
					Location = new Point(x, y);
				}
				else
				{
					Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
					Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
				}
			}
			catch
			{
			}
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			// 全部在 OnPaint 里画
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			UiTheme.DrawBackdropImage(g, ClientSize.Width, ClientSize.Height);

			g.ScaleTransform(_k, _k);

			// 顶部小标题
			using (SolidBrush cb = new SolidBrush(Color.FromArgb(150, 162, 176)))
			using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoClip })
			{
				g.DrawString(_caption, _capFont, cb, new RectangleF(30f, 16f, _w - 60f, 22f), sf);
			}
			// 细横线
			using (Pen lp = new Pen(Color.FromArgb(34, 255, 255, 255), 1f))
			{
				g.DrawLine(lp, 30f, 42f, _w - 30f, 42f);
			}
			// 正文
			using (SolidBrush tb = new SolidBrush(UiTheme.TextMain))
			using (StringFormat bf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter })
			{
				g.DrawString(_text, _bodyFont, tb, new RectangleF(30f, 52f, _w - 60f, _h - 52f - 60f), bf);
			}

			// 按钮：取消（ghost） + 确定（金属 CTA）
			using (StringFormat cs = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
			{
				if (_hasCancel)
				{
					Rectangle cr = Rectangle.Round(_cancelRect);
					UiTheme.PaintGhost(g, cr, 999, _hover == 1, _down == 1, true);
					using (SolidBrush b = new SolidBrush(UiTheme.TextMain))
					{
						g.DrawString("取消", _btnFont, b, cr, cs);
					}
				}
				Rectangle or = Rectangle.Round(_okRect);
				UiTheme.PaintCta(g, or, 999, _hover == 0, _down == 0, true);
				using (SolidBrush b = new SolidBrush(Color.White))
				{
					g.DrawString("确定", _btnFont, b, or, cs);
				}
			}
		}
	}

	/// <summary>RyanOSDeployer 命名空间内的 MessageBox shim：全部走 SimpleDialog（深色简洁，无系统蓝）。</summary>
	public static class MessageBox
	{
		public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
		{
			bool cancel = buttons == MessageBoxButtons.OKCancel || buttons == MessageBoxButtons.YesNo || buttons == MessageBoxButtons.YesNoCancel;
			using (SimpleDialog d = new SimpleDialog(text, caption, cancel))
			{
				if (owner != null)
				{
					return d.ShowDialog(owner);
				}
				return d.ShowDialog();
			}
		}

		public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons)
		{
			return Show(owner, text, caption, buttons, MessageBoxIcon.None);
		}

		public static DialogResult Show(IWin32Window owner, string text, string caption)
		{
			return Show(owner, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
		}

		public static DialogResult Show(IWin32Window owner, string text)
		{
			return Show(owner, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
		}

		public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
		{
			return Show(null, text, caption, buttons, icon);
		}

		public static DialogResult Show(string text, string caption, MessageBoxButtons buttons)
		{
			return Show(null, text, caption, buttons, MessageBoxIcon.None);
		}

		public static DialogResult Show(string text, string caption)
		{
			return Show(null, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
		}

		public static DialogResult Show(string text)
		{
			return Show(null, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
		}
	}
}
