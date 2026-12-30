using System;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSLitePostdeploy
{
	/// <summary>
	/// 部署完成后协助弹窗：字标 + 标题 + 说明 + 两个头像卡（点击直达抖音主页）+ 单独「我知道了」；自删逻辑保留。
	/// </summary>
	public class PostdeployLiteForm : Form
	{
		private const int W = 660;
		private const int H = 500;

		private const string UrlZw = "https://www.douyin.com/user/MS4wLjABAAAAzuSS0WX5aU_Z4hSc2jjp9i30AgLC-e7UnO0TN8zVIf6N09SAPa2QxqwQivLNxDcR?from_tab_name=main";
		private const string UrlYy = "https://www.douyin.com/user/MS4wLjABAAAArpFkPNrgcCoJt5L5jbN4JM_U0ldQNR6ZQHHiH-W0B2o-w7BAZ-Ob-fHvruTm516K?from_tab_name=main";

		private Point _drag;
		private bool _dragging;

		private readonly float _k = 1f;

		private Point Log(Point p)
		{
			return new Point((int)Math.Round(p.X / _k), (int)Math.Round(p.Y / _k));
		}
		private int _downBtn = -1;   // 0=我知道了 1=小周头像 2=yanyan头像 -1=无
		private int _hoverBtn = -1;
		private Rectangle _av1;
		private Rectangle _av2;
		private Rectangle _btnClose;

		private Image _av1Img;
		private Image _av2Img;

		private static readonly Font FTitle = UiTheme.Semi(20.25f);  // 27px
		private static readonly Font FDesc = UiTheme.Reg(8.6f);      // 11.5px
		private static readonly Font FBtn = UiTheme.Semi(9.75f);     // 13px
		private static readonly Font FPerson = UiTheme.Semi(9.4f);   // 12.5px
		private static readonly Font FOnce = UiTheme.Reg(6.75f);     // 9px

		public PostdeployLiteForm()
		{
			Text = "RyanOS lite 005";
		try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
			FormBorderStyle = FormBorderStyle.None;
			StartPosition = FormStartPosition.CenterScreen;
			float k = UiTheme.GetScale(this);
			_k = k;
			UiTheme.K = k;
			AutoScaleMode = AutoScaleMode.None;
			ClientSize = new Size(UiTheme.Sc(W), UiTheme.Sc(H));
			BackColor = UiTheme.Bg;
			ShowInTaskbar = true;
			TopMost = true;
			KeyPreview = true;
			Font = UiTheme.Reg(9f);
			try
			{
				_av1Img = UiTheme.LoadResourceImage("RyanOS.av1");
				_av2Img = UiTheme.LoadResourceImage("RyanOS.av2");
			}
			catch { }
			try
			{
				string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RyanOS", "Logs");
				Directory.CreateDirectory(logDir);
				File.AppendAllText(Path.Combine(logDir, "thanks-shown.txt"),
					DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " Lite thanks shown\r\n");
			}
			catch { }
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			_av1 = new Rectangle(194, 222, 92, 92);
			_av2 = new Rectangle(374, 222, 92, 92);
			_btnClose = new Rectangle(225, 380, 210, 44);

			MouseDown += (s, e) =>
			{
				_dragging = true;
				_drag = e.Location;
				_downBtn = HitTest(Log(e.Location));
				Invalidate();
			};
			MouseMove += (s, e) =>
			{
				if (_dragging) Location = new Point(Location.X + e.X - _drag.X, Location.Y + e.Y - _drag.Y);
				int h = HitTest(Log(e.Location));
				if (h != _hoverBtn) { _hoverBtn = h; Invalidate(); }
				Cursor = h >= 0 ? Cursors.Hand : Cursors.Arrow;
			};
			MouseUp += (s, e) =>
			{
				int hit = HitTest(Log(e.Location));
				if (_downBtn >= 0 && _downBtn == hit)
				{
					switch (_downBtn)
					{
						case 0: CleanupSelf(); Close(); break;
						case 1: TopMost = false; OpenUrl(UrlZw); break;
						case 2: TopMost = false; OpenUrl(UrlYy); break;
					}
				}
				_downBtn = -1;
				_dragging = false;
				Invalidate();
			};
			KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) { CleanupSelf(); Close(); } };
			MouseDown += (s, e) => { try { UiTheme.PulseLinesAt(e.X / (float)Width, e.Y / (float)Height); } catch { } };
			MouseMove += (s, e) => { try { UiTheme.SetLinePointerTarget((e.X - Width / 2f) / (Width / 2f), (e.Y - Height / 2f) / (Height / 2f)); } catch { } };
			UiTheme.RoundForm(this, (int)Math.Round(24f * _k));
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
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

		private int HitTest(Point p)
		{
			if (_btnClose.Contains(p)) return 0;
			if (_av1.Contains(p)) return 1;
			if (_av2.Contains(p)) return 2;
			return -1;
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
				MessageBox.Show("无法打开链接：" + ex.Message, "RyanOS lite 005", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}

		private static void CleanupSelf()
		{
			try
			{
				string self = Application.ExecutablePath;
				string dir = Path.GetDirectoryName(self);
				string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
				if (dir == null || !dir.StartsWith(windows + "\\", StringComparison.OrdinalIgnoreCase)) return;
				if (!Path.GetFileName(dir).Equals("RyanOS", StringComparison.OrdinalIgnoreCase)) return;
				Process.Start(new ProcessStartInfo("cmd.exe",
					"/c (timeout /t 2 /nobreak >nul) & del /f /q \"" + self + "\" & rmdir \"" + dir + "\" /q")
				{ CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
			}
			catch
			{
			}
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			e.Graphics.ScaleTransform(_k, _k);
			UiTheme.DrawBackdropImage(e.Graphics, W, H);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.ScaleTransform(_k, _k);
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;

			// 2026-12-28 黑白线条皮肤：不再盖大玻璃卡，让黑色线稿底直接露出来（背景已在 OnPaintBackground 画好）

			var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

			// logo.png 145px 居中
			UiTheme.DrawWordmark(g, new RectangleF(0, 48, W, 39));

			// 标题
			using (var b = new SolidBrush(UiTheme.TextMain))
				UiTheme.DrawText(g, "部署已完成", FTitle, b, new RectangleF(0, 116, W, 32), sf);

			// 说明（新文案）
			using (var b = new SolidBrush(UiTheme.TextDim))
				UiTheme.DrawText(g, "系统部署已全部完成。如需更多进阶调试精进提升，可联系小周fps/yanyan 进行远程协助", FDesc, b, new RectangleF(96, 160, 468, 50), sf);

			// 两个头像（点击直达抖音主页）
			DrawAvatar(g, _av1, _av1Img, "小周", _hoverBtn == 1, _downBtn == 1);
			DrawAvatar(g, _av2, _av2Img, "yanyan", _hoverBtn == 2, _downBtn == 2);

			// 单独一个「我知道了」
			UiTheme.PaintCta(g, _btnClose, 999, _hoverBtn == 0, _downBtn == 0, true);
			using (var b = new SolidBrush(Color.White))
				UiTheme.DrawText(g, "我知道了", FBtn, b, new RectangleF(_btnClose.X, _btnClose.Y + 1, _btnClose.Width, _btnClose.Height), sf);

			// 一次性提示
			using (var b = new SolidBrush(Color.FromArgb(77, 83, 90)))
				UiTheme.DrawText(g, "此提示仅在部署完成后显示一次", FOnce, b, new RectangleF(0, 445, W, 14), sf);
		}

		private void DrawAvatar(Graphics g, Rectangle r, Image img, string name, bool hover, bool down)
		{
			using (GraphicsPath ap = UiTheme.RoundRect(r, 28))
			{
				GraphicsState st = g.Save();
				g.SetClip(ap);
				if (img != null)
				{
					g.DrawImage(img, r);
				}
				else
				{
					using (var b = new SolidBrush(Color.FromArgb(31, 157, 204, 255)))
						g.FillPath(b, ap);
				}
				if (hover)
				{
					using (var hb = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
						g.FillPath(hb, ap);
				}
				g.Restore(st);
				using (var pen = new Pen(hover ? Color.FromArgb(210, 157, 204, 255) : Color.FromArgb(36, 157, 204, 255), 1f))
					g.DrawPath(pen, ap);
			}
			using (var tb = new SolidBrush(hover ? Color.White : UiTheme.TextMain))
				UiTheme.DrawText(g, name, FPerson, tb, new RectangleF(r.X - 10, r.Bottom + 8, r.Width + 20, 16),
					new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
		}
	}

	public static class Program
	{
		[STAThread]
		public static void Main()
		{
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			Application.Run(new PostdeployLiteForm());
		}
	}
}
