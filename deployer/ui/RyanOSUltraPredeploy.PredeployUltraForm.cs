using System;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSUltraPredeploy
{
	/// <summary>
	/// 部署前确认弹窗（V3 材质）：bg-dark 壁纸 + 左侧压暗 + 玻璃卡片 + 字标。
	/// 业务逻辑保持：拖拽 / Esc 关闭 / 两个抖音主页按钮（TopMost=false 直启浏览器）/ 开始部署。
	/// </summary>
	public class PredeployUltraForm : Form
	{
		private const int W = 660;
		private const int H = 560;

		private const string UrlZw = "https://www.douyin.com/user/MS4wLjABAAAAzuSS0WX5aU_Z4hSc2jjp9i30AgLC-e7UnO0TN8zVIf6N09SAPa2QxqwQivLNxDcR?from_tab_name=main";
		private const string UrlYy = "https://www.douyin.com/user/MS4wLjABAAAArpFkPNrgcCoJt5L5jbN4JM_U0ldQNR6ZQHHiH-W0B2o-w7BAZ-Ob-fHvruTm516K?from_tab_name=main";

		private Point _drag;
		private bool _dragging;
		private int _hoverBtn = -1;
		private int _downBtn = -1;
		private readonly Rectangle _btnRect = new Rectangle(225, 448, 210, 44);
		private readonly Rectangle _btn1 = new Rectangle(218, 322, 72, 72);

		private Image _av1Img;
		private Image _av2Img;
		private readonly Rectangle _btn2 = new Rectangle(370, 322, 72, 72);

		private static readonly Font FTitle = UiTheme.Semi(16.5f);   // 22px
		private static readonly Font FSlogan = UiTheme.Semi(9.75f);   // 13px
		private static readonly Font FBody = UiTheme.Reg(9f);         // 12px
		private static readonly Font FDim = UiTheme.Reg(7.9f);        // 10.5px
		private static readonly Font FMeta = UiTheme.Display(6.4f, true); // 8.5px
		private static readonly Font FFoot = UiTheme.Reg(6.75f);      // 9px
		private static readonly Font FBtn = UiTheme.Semi(9.75f);      // 13px
		private static readonly Font FGhost = UiTheme.Semi(9f);       // 12px

		private readonly float _k = 1f;

		private Point Log(Point p)
		{
			return new Point((int)Math.Round(p.X / _k), (int)Math.Round(p.Y / _k));
		}

		public PredeployUltraForm()
		{
			Text = "RyanOS 0.0.5";
		try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
			FormBorderStyle = FormBorderStyle.None;
			StartPosition = FormStartPosition.CenterScreen;
			float k = UiTheme.GetScale(this);
			_k = k;
			UiTheme.K = k;
			AutoScaleMode = AutoScaleMode.None;
			ClientSize = new Size(UiTheme.Sc(W), UiTheme.Sc(H));
			BackColor = UiTheme.Bg;
			ShowInTaskbar = false;
			TopMost = true;
			KeyPreview = true;
			Font = UiTheme.Reg(9f);
			try { _av1Img = UiTheme.LoadResourceImage("RyanOS.av1"); _av2Img = UiTheme.LoadResourceImage("RyanOS.av2"); } catch { }
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

			MouseDown += (s, e) =>
			{
				_dragging = true;
				_drag = e.Location;
				Point p = Log(e.Location);
				if (_btnRect.Contains(p)) _downBtn = 0;
				else if (_btn1.Contains(p)) _downBtn = 1;
				else if (_btn2.Contains(p)) _downBtn = 2;
				else _downBtn = -1;
				Invalidate();
			};
			MouseMove += (s, e) =>
			{
				if (_dragging) Location = new Point(Location.X + e.X - _drag.X, Location.Y + e.Y - _drag.Y);
				int n;
				Point p = Log(e.Location);
				if (_btnRect.Contains(p)) n = 0;
				else if (_btn1.Contains(p)) n = 1;
				else if (_btn2.Contains(p)) n = 2;
				else n = -1;
				if (n != _hoverBtn) { _hoverBtn = n; Invalidate(); }
				Cursor = (n >= 0) ? Cursors.Hand : Cursors.Arrow;
			};
			MouseUp += (s, e) =>
			{
				_dragging = false;
				int wasDown = _downBtn;
				_downBtn = -1;
				Invalidate();
				Point p = Log(e.Location);
				// 按下与松开都落在按钮上才算点击，避免拖拽窗口时误触发
				if (wasDown == 0 && _btnRect.Contains(p)) { DialogResult = DialogResult.OK; Close(); }
				else if (wasDown == 1 && _btn1.Contains(p)) { TopMost = false; OpenUrl(UrlZw); }
				else if (wasDown == 2 && _btn2.Contains(p)) { TopMost = false; OpenUrl(UrlYy); }
			};
			KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
			UiTheme.RoundForm(this, 24);
			UiTheme.FadeIn(this);
		}

		private static void OpenUrl(string url)
		{
			string[] browsers = new string[]
			{
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft\\Edge\\Application\\msedge.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft\\Edge\\Application\\msedge.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google\\Chrome\\Application\\chrome.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google\\Chrome\\Application\\chrome.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Mozilla Firefox\\firefox.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Mozilla Firefox\\firefox.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "BraveSoftware\\Brave-Browser\\Application\\brave.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "BraveSoftware\\Brave-Browser\\Application\\brave.exe")
			};
			foreach (string exe in browsers)
			{
				if (File.Exists(exe))
				{
					try
					{
						Process.Start(new ProcessStartInfo(exe, url) { UseShellExecute = false });
						return;
					}
					catch
					{
					}
				}
			}
			try
			{
				Process.Start(new ProcessStartInfo("explorer.exe", url) { UseShellExecute = false });
				return;
			}
			catch
			{
			}
			try
			{
				Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
			}
			catch (Exception ex)
			{
				MessageBox.Show("无法打开链接：" + ex.Message, "RyanOS 0.0.5", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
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
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;

			UiTheme.DrawBackdropImage(g, Width, Height);
			g.ScaleTransform(_k, _k);

			// 2026-12-28：去掉深蓝玻璃卡（蓝色背景）→ 黑底线稿底直接露出来；所有元素（字标/说明/头像直达抖音/开始部署）保留

			var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

			// logo.png 170px 居中
			UiTheme.DrawWordmark(g, new RectangleF(0, 74, W, 45));

			// meta（8.5px，字距）
			using (var b = new SolidBrush(Color.FromArgb(92, 98, 107)))
			{
				string meta = "";
				foreach (char c in "V 0 . 0 . 5   ·   极 致 电 竞 体 验")
				{
					meta += c + "\u2009";
				}
				UiTheme.DrawText(g, meta.TrimEnd('\u2009'), FMeta, b, new RectangleF(0, 132, W, 13), sf);
			}

			using (var b = new SolidBrush(UiTheme.TextMain))
				UiTheme.DrawText(g, "RyanOS 0.0.5 即将开始部署", FTitle, b, new RectangleF(0, 166, W, 28), sf);

			using (var b = new SolidBrush(UiTheme.Accent))
				UiTheme.DrawText(g, "自研纯血 · 为帧而生", FSlogan, b, new RectangleF(0, 202, W, 18), sf);

			using (var b = new SolidBrush(UiTheme.TextMain))
			{
				UiTheme.DrawText(g, "此优化方案由抖音「小周fps」与「yanyan调机器」联合自研", FBody, b, new RectangleF(0, 238, W, 18), sf);
				UiTheme.DrawText(g, "部署前请备份重要数据，并退出所有安全软件", FBody, b, new RectangleF(0, 264, W, 18), sf);
				UiTheme.DrawText(g, "请尊重创作成果，为爱发电，请勿倒卖", FBody, b, new RectangleF(0, 290, W, 18), sf);
			}

			// 两个头像（点击直达抖音主页）
			DrawAvatar(g, _btn1, _av1Img, "小周", _hoverBtn == 1, _downBtn == 1);
			DrawAvatar(g, _btn2, _av2Img, "yanyan", _hoverBtn == 2, _downBtn == 2);

			// 开始部署按钮（210px primary，无外圈描边）
			UiTheme.PaintCta(g, _btnRect, 999, _hoverBtn == 0, _downBtn == 0, true);
			using (var b = new SolidBrush(Color.White))
				UiTheme.DrawText(g, "开始部署", FBtn, b, new RectangleF(_btnRect.X, _btnRect.Y + 1, _btnRect.Width, _btnRect.Height), sf);

			// dlg-foot：卡下方 40px 留白区
			using (var b = new SolidBrush(Color.FromArgb(77, 83, 90)))
			{
				UiTheme.DrawText(g, "RYANOS 0.0.5  ·  小周fps & yanyan调机器", FFoot, b, new RectangleF(64, 529, 300, 15), new StringFormat { Alignment = StringAlignment.Near });
				UiTheme.DrawText(g, "Esc 关闭", FFoot, b, new RectangleF(296, 529, 300, 15), new StringFormat { Alignment = StringAlignment.Far });
			}
		}

		private void DrawAvatar(Graphics g, Rectangle r, Image img, string name, bool hover, bool down)
		{
			using (GraphicsPath ap = UiTheme.RoundRect(r, 20))
			{
				GraphicsState st = g.Save();
				g.SetClip(ap);
				if (img != null)
				{
					g.DrawImage(img, r);
				}
				else
				{
					using (var b = new SolidBrush(Color.FromArgb(31, 210, 215, 225)))
						g.FillPath(b, ap);
				}
				if (hover)
				{
					using (var hb = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
						g.FillPath(hb, ap);
				}
				g.Restore(st);
				using (var pen = new Pen(hover ? Color.FromArgb(210, 235, 239, 247) : Color.FromArgb(48, 210, 215, 225), 1f))
					g.DrawPath(pen, ap);
			}
			using (var tb = new SolidBrush(hover ? Color.White : UiTheme.TextMain))
				UiTheme.DrawText(g, name, FBtn, tb, new RectangleF(r.X - 16, r.Bottom + 8, r.Width + 32, 18),
					new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
		}
	}
}
