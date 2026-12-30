using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSDeployer;

public class ThanksForm : Form
{
	private const int W = 660;

	private const int H = 520;

	private static readonly Color TBg = Color.FromArgb(5, 4, 9);

	private static readonly Color TGold = Color.FromArgb(111, 163, 232);

	private static readonly Color TText = Color.FromArgb(232, 238, 248);

	private static readonly Color TDim = Color.FromArgb(147, 161, 184);

	private const string UrlZw = "https://www.douyin.com/user/MS4wLjABAAAAzuSS0WX5aU_Z4hSc2jjp9i30AgLC-e7UnO0TN8zVIf6N09SAPa2QxqwQivLNxDcR?from_tab_name=main";

	private const string UrlYy = "https://www.douyin.com/user/MS4wLjABAAAArpFkPNrgcCoJt5L5jbN4JM_U0ldQNR6ZQHHiH-W0B2o-w7BAZ-Ob-fHvruTm516K?from_tab_name=main";

	private Point _drag;

	private bool _dragging;

	private int _hoverBtn = -1;

	private int _downBtn = -1;

	private readonly Rectangle _btnRect = new Rectangle(240, 418, 180, 44);

	private readonly Rectangle _btn1 = new Rectangle(100, 348, 220, 46);

	private readonly Rectangle _btn2 = new Rectangle(340, 348, 220, 46);

	private readonly float _k = 1f;

	private Point Log(Point p)
	{
		return new Point((int)Math.Round(p.X / _k), (int)Math.Round(p.Y / _k));
	}

	public ThanksForm()
	{
		Text = "RyanOS Free";
		try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.CenterScreen;
		float k = UiTheme.GetScale(this);
		_k = k;
		UiTheme.K = k;
		AutoScaleMode = AutoScaleMode.None;
		base.ClientSize = new Size(UiTheme.Sc(660), UiTheme.Sc(520));
		BackColor = TBg;
		base.ShowInTaskbar = false;
		base.TopMost = true;
		base.KeyPreview = true;
		Font = UiTheme.Reg(9f);
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		base.MouseDown += delegate(object s, MouseEventArgs e)
		{
			_dragging = true;
			_drag = e.Location;
			Point p = Log(e.Location);
			if (_btnRect.Contains(p))
			{
				_downBtn = 0;
			}
			else if (_btn1.Contains(p))
			{
				_downBtn = 1;
			}
			else if (_btn2.Contains(p))
			{
				_downBtn = 2;
			}
			else
			{
				_downBtn = -1;
			}
			Invalidate();
		};
		base.MouseMove += delegate(object s, MouseEventArgs e)
		{
			if (_dragging)
			{
				base.Location = new Point(base.Location.X + e.X - _drag.X, base.Location.Y + e.Y - _drag.Y);
			}
			int num;
			Point p = Log(e.Location);
			if (_btnRect.Contains(p))
			{
				num = 0;
			}
			else if (_btn1.Contains(p))
			{
				num = 1;
			}
			else if (_btn2.Contains(p))
			{
				num = 2;
			}
			else
			{
				num = -1;
			}
			if (num != _hoverBtn)
			{
				_hoverBtn = num;
				Invalidate();
			}
			Cursor = ((num >= 0) ? Cursors.Hand : Cursors.Arrow);
		};
		base.MouseUp += delegate(object s, MouseEventArgs e)
		{
			_dragging = false;
			int downBtn = _downBtn;
			_downBtn = -1;
			Invalidate();
			Point p = Log(e.Location);
			if (downBtn == 0 && _btnRect.Contains(p))
			{
				Close();
			}
			else if (downBtn == 1 && _btn1.Contains(p))
			{
				OpenLink(UrlZw);
			}
			else if (downBtn == 2 && _btn2.Contains(p))
			{
				OpenLink(UrlYy);
			}
		};
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				Close();
			}
		};
		UiTheme.RoundForm(this, 15);
		UiTheme.FadeIn(this);
	}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			CenterOnScreen();
		}

		/// <summary>显式居中：DPI 缩放下 WinForms 自带 CenterScreen 会按错误尺寸算偏，这里用工作区重新算。</summary>
		private void CenterOnScreen()
		{
			try
			{
				Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
				int x = wa.X + (wa.Width - Width) / 2;
				int y = wa.Y + (wa.Height - Height) / 2;
				if (x < wa.X) x = wa.X;
				if (y < wa.Y) y = wa.Y;
				Location = new Point(x, y);
			}
			catch
			{
			}
		}

	private static void OpenLink(string url)
	{
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			MessageBox.Show("无法打开链接：" + ex.Message, "RyanOS Free", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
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

	private void DrawLinkBtn(Graphics g, Rectangle r, string text, bool hover, bool down)
	{
		UiTheme.PaintGhost(g, r, 10, hover, down, true);
		using Font font = UiTheme.Semi(9.5f);
		using SolidBrush brush = new SolidBrush(hover ? UiTheme.AccentHover : UiTheme.TextMain);
		StringFormat stringFormat = new StringFormat
		{
			Alignment = StringAlignment.Center,
			LineAlignment = StringAlignment.Center
		};
		g.DrawString(text, font, brush, r, stringFormat);
		stringFormat.Dispose();
	}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		UiTheme.PaintBackdrop(e.Graphics, base.Width, base.Height, watermark: true);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		graphics.ScaleTransform(_k, _k);
		UiTheme.DrawLogoMark(graphics, new Rectangle(20, 18, 30, 30));
		StringFormat stringFormat = new StringFormat();
		stringFormat.Alignment = StringAlignment.Center;
		stringFormat.LineAlignment = StringAlignment.Center;
		StringFormat format = stringFormat;
		using (Font font = UiTheme.Num(30f))
		{
			RectangleF metalRect = new RectangleF(0f, 42f, 660f, 68f);
			using Brush metal = UiTheme.MetalBrush(metalRect);
			graphics.DrawString("RYANOS", font, metal, metalRect, format);
		}
		using (Font font2 = UiTheme.Reg(10f))
		{
			using SolidBrush brush2 = new SolidBrush(TDim);
			graphics.DrawString("R Y A N O S   F R E E", font2, brush2, new RectangleF(0f, 110f, 660f, 26f), format);
		}
		using (Font font3 = UiTheme.Semi(17f))
		{
			using SolidBrush brush3 = new SolidBrush(TText);
			graphics.DrawString("感谢使用 RyanOS free", font3, brush3, new RectangleF(0f, 150f, 660f, 44f), format);
		}
		using (Font font4 = UiTheme.Reg(13.5f))
		{
			using SolidBrush brush4 = new SolidBrush(TText);
			graphics.DrawString("旨在让你的 DIY 优化，更轻便、更快捷", font4, brush4, new RectangleF(0f, 204f, 660f, 34f), format);
		}
		using (Font font5 = UiTheme.Reg(12f, FontStyle.Italic))
		{
			using SolidBrush brush5 = new SolidBrush(TGold);
			graphics.DrawString("希望你能喜欢 —— Become the ryan of games.", font5, brush5, new RectangleF(0f, 244f, 660f, 34f), format);
		}
		using (Font font6 = UiTheme.Reg(11f))
		{
			using SolidBrush brush6 = new SolidBrush(TDim);
			graphics.DrawString("如需教程以及精进优化方案，可联系作者", font6, brush6, new RectangleF(0f, 288f, 660f, 28f), format);
		}
		using (Pen pen = new Pen(Color.FromArgb(38, 47, 66), 1f))
		{
			graphics.DrawLine(pen, 140, 326, 520, 326);
		}
		DrawLinkBtn(graphics, _btn1, "小周fps 抖音主页", _hoverBtn == 1, _downBtn == 1);
		DrawLinkBtn(graphics, _btn2, "yanyan调机器 抖音主页", _hoverBtn == 2, _downBtn == 2);
		UiTheme.PaintCta(graphics, _btnRect, 10, _hoverBtn == 0, _downBtn == 0, true);
		using (Font font7 = UiTheme.Semi(11f))
		{
			using SolidBrush shadow = new SolidBrush(Color.FromArgb(70, 0, 20, 60));
			graphics.DrawString("开始使用", font7, shadow, new RectangleF(_btnRect.X, _btnRect.Y + 1f, _btnRect.Width, _btnRect.Height), format);
			using SolidBrush brush7 = new SolidBrush(Color.White);
			graphics.DrawString("开始使用", font7, brush7, _btnRect, format);
		}
		using Font font8 = UiTheme.Reg(8f);
		using SolidBrush brush8 = new SolidBrush(TDim);
		graphics.DrawString("Esc 关闭", font8, brush8, new RectangleF(0f, 494f, 640f, 20f), new StringFormat
		{
			Alignment = StringAlignment.Far
		});
	}
}
