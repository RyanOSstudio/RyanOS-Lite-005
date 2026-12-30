using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace RyanUI;

public static class UiTheme
{
	// ===== DPI 缩放（96dpi 基准；绘制/命中全部保持逻辑坐标，窗体物理尺寸 = 逻辑 × K） =====
	public static float K = 1f;

	public static float OverrideScale = 0f;

	/// <summary>取当前控件所在进程/屏幕的缩放系数（渲染工具可用 OverrideScale 强制）。</summary>
	public static float GetScale(Control c)
	{
		if (OverrideScale > 0.5f)
		{
			return OverrideScale;
		}
		try
		{
			using (Graphics g = c.CreateGraphics())
			{
				float dpi = g.DpiX;
				if (dpi >= 96f)
				{
				return dpi / 96f;
				}
			}
		}
		catch
		{
		}
		try
		{
			int d = c.DeviceDpi;
			if (d >= 96)
			{
				return d / 96f;
			}
		}
		catch
		{
		}
		return 1f;
	}

	/// <summary>逻辑值 → 物理值（窗体尺寸/控件布局用）。</summary>
	public static int Sc(float v)
	{
		return (int)Math.Round(v * K);
	}

	// ===== RyanOS V4 Design Tokens（对齐 HTML 原型 --text/--muted/--faint/--blue/--blue-strong/--green/--amber）=====
	public static readonly Color Bg = Color.FromArgb(5, 6, 8);
	public static readonly Color Bg2 = Color.FromArgb(8, 8, 10);
	public static readonly Color Card = Color.FromArgb(26, 28, 32);
	public static readonly Color Card2 = Color.FromArgb(12, 13, 16);
	public static readonly Color CardHover = Color.FromArgb(38, 40, 45);
	public static readonly Color CardDown = Color.FromArgb(16, 17, 20);

	public static readonly Color Accent = Color.FromArgb(157, 204, 255);          // --blue #9dccff
	public static readonly Color AccentHover = Color.FromArgb(184, 219, 255);
	public static readonly Color AccentDown = Color.FromArgb(91, 147, 240);       // --blue-strong #5b93f0
	public static readonly Color AccentSoft = Color.FromArgb(42, 45, 52);
	public static readonly Color Cyan = Color.FromArgb(125, 180, 255);            // #7db4ff

	public static readonly Color TextMain = Color.FromArgb(238, 245, 255);        // --text #eef5ff
	public static readonly Color TextDim = Color.FromArgb(142, 151, 165);         // --muted rgba(226,238,255,.62)
	public static readonly Color TextFaint = Color.FromArgb(89, 96, 108);         // --faint rgba(226,238,255,.38)

	public static readonly Color Ok = Color.FromArgb(145, 232, 204);              // --green #91e8cc
	public static readonly Color Err = Color.FromArgb(255, 129, 117);             // --error #ff8175（V4）
	public static readonly Color Warn = Color.FromArgb(255, 217, 154);            // --amber #ffd99a

	public static readonly Color Border = Color.FromArgb(52, 56, 64);
	public static readonly Color BorderHover = Color.FromArgb(88, 92, 100);

	// 壁纸压暗色
	private static readonly Color DimDark = Color.FromArgb(2, 6, 14);
	// 玻璃边（V3 统一 1px 冷白描边）
	private static readonly Color GlassEdge = Color.FromArgb(214, 220, 230);

	// ===== Fonts =====
	// 2026-12-28：界面字体升级为 Noto Sans SC（更现代、字面更匀）；若系统没有该字族则自动回退微软雅黑 UI
	private static string _uiFamily;
	public static string UiFontFamily
	{
		get
		{
			if (_uiFamily == null)
			{
				try { using (FontFamily probe = new FontFamily("Noto Sans SC")) { } _uiFamily = "Noto Sans SC"; }
				catch { _uiFamily = "Microsoft YaHei UI"; }
			}
			return _uiFamily;
		}
	}

	public static Font Reg(float size, FontStyle style = FontStyle.Regular)
	{
		return new Font(UiFontFamily, Math.Max(12f, size * 4f / 3f), style, GraphicsUnit.Pixel);
	}

	public static Font Semi(float size)
	{
		return new Font(UiFontFamily, size * 4f / 3f, FontStyle.Bold, GraphicsUnit.Pixel);
	}

	public static Font Light(float size)
	{
		return new Font(UiFontFamily, Math.Max(12f, size * 4f / 3f), FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Font Num(float size)
	{
		return new Font("Bahnschrift SemiBold", size * 4f / 3f, FontStyle.Regular, GraphicsUnit.Pixel);
	}

	/// <summary>英文展示字体（SF Pro 回退 Segoe UI）。</summary>

	/// <summary>
	/// 清晰文字渲染：以物理像素尺寸绘制（字号取整），小字号走 ClearType、大字号走灰度抗锯齿。
	/// 在 1K/2K/4K 各缩放比下都保持清晰、无锯齿。
	/// </summary>
	public static void DrawText(Graphics g, string s, Font f, Brush b, RectangleF rect, StringFormat sf, float? k = null)
	{
		if (string.IsNullOrEmpty(s) || f == null)
		{
			return;
		}
		float scale = k ?? K;
		if (scale <= 0f || float.IsNaN(scale))
		{
			scale = 1f;
		}
		TextRenderingHint prevHint = g.TextRenderingHint;
		g.TextRenderingHint = f.Size < 12f ? TextRenderingHint.ClearTypeGridFit : TextRenderingHint.ClearTypeGridFit;
		System.Drawing.Drawing2D.Matrix save = g.Transform;
		g.ResetTransform();
		// 对齐整像素：亚像素原点会让 ClearType 字变软/发虚（1K/2K/4K 各种缩放下都按整数像素落笔）
		float rx = (float)Math.Round(rect.X * scale);
		float ry = (float)Math.Round(rect.Y * scale);
		float rw = (float)Math.Ceiling(rect.Width * scale);
		float rh = (float)Math.Ceiling(rect.Height * scale);
		RectangleF r = new RectangleF(rx, ry, rw, rh);
		Font pf = f;
		if (f.Unit == GraphicsUnit.Pixel)
		{
			pf = new Font(f.FontFamily, (float)Math.Round(f.Size * scale), f.Style, GraphicsUnit.Pixel);
		}
		else
		{
			pf = new Font(f.FontFamily, f.Size * scale, f.Style, f.Unit);
		}
		try
		{
			if (sf != null && (sf.FormatFlags & StringFormatFlags.NoClip) == 0)
			{
				sf.FormatFlags |= StringFormatFlags.NoClip;
			}
			g.DrawString(s, pf, b, r, sf);
		}
		finally
		{
			if (!ReferenceEquals(pf, f))
			{
				pf.Dispose();
			}
			g.Transform = save;
			g.TextRenderingHint = prevHint;
		}
	}

	public static Font Display(float size, bool bold)
	{
		return new Font(UiFontFamily, Math.Max(12f, size * 4f / 3f), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
	}

	// ===== 嵌入资源：壁纸 / 字标 / Logo =====
	private static Image _logo;
	private static Image _wallpaper;
	private static Image _wordmark;

	public static Image LogoImage
	{
		get
		{
			if (_logo == null)
			{
				try
				{
					Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RyanOS.png");
					if (manifestResourceStream != null)
					{
						_logo = new Bitmap(manifestResourceStream);
					}
				}
				catch
				{
				}
			}
			return _logo;
		}
	}

	/// <summary>深色丝绸壁纸（bg-dark.png，嵌入资源 RyanOS.bgdark）。</summary>
	public static Image Wallpaper
	{
		get
		{
			if (_wallpaper == null)
			{
				try
				{
					Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("RyanOS.bgdark");
					if (s != null)
					{
						_wallpaper = new Bitmap(s);
					}
				}
				catch
				{
				}
			}
			return _wallpaper;
		}
	}

	/// <summary>RyanOS 透明字标（ryan-wordmark-tight.png，嵌入资源 RyanOS.wordmark）。</summary>
	public static Image Wordmark
	{
		get
		{
			if (_wordmark == null)
			{
				try
				{
					Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("RyanOS.wordmark");
					if (s != null)
					{
						_wordmark = new Bitmap(s);
					}
				}
				catch
				{
				}
			}
			return _wordmark;
		}
	}

	/// <summary>在指定区域按比例居中绘制透明字标。</summary>
	public static void DrawWordmark(Graphics g, RectangleF bounds)
	{
		Image img = Wordmark;
		if (img == null)
		{
			return;
		}
		float scale = Math.Min(bounds.Width / (float)img.Width, bounds.Height / (float)img.Height);
		float w = img.Width * scale;
		float h = img.Height * scale;
		RectangleF dst = new RectangleF(bounds.X + (bounds.Width - w) / 2f, bounds.Y + (bounds.Height - h) / 2f, w, h);
		g.InterpolationMode = InterpolationMode.HighQualityBicubic;
		g.PixelOffsetMode = PixelOffsetMode.HighQuality;
		g.DrawImage(img, dst);
	}

	public static GraphicsPath RoundRect(Rectangle r, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = radius * 2;
		if (num > r.Width)
		{
			num = r.Width;
		}
		if (num > r.Height)
		{
			num = r.Height;
		}
		if (num <= 0)
		{
			graphicsPath.AddRectangle(r);
			graphicsPath.CloseFigure();
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static GraphicsPath RoundRectF(RectangleF r, float radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		float num = radius * 2f;
		if (num > r.Width)
		{
			num = r.Width;
		}
		if (num > r.Height)
		{
			num = r.Height;
		}
		if (num <= 0f)
		{
			graphicsPath.AddRectangle(r);
			graphicsPath.CloseFigure();
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static Color ParseHex(string hex)
	{
		try
		{
			string text = (hex ?? "").Trim().TrimStart('#');
			if (text.Length == 6)
			{
				int num = Convert.ToInt32(text, 16);
				return Color.FromArgb((num >> 16) & 0xFF, (num >> 8) & 0xFF, num & 0xFF);
			}
		}
		catch
		{
		}
		return Color.FromArgb(35, 41, 54);
	}

	public static Image LoadResourceImage(string name)
	{
		try
		{
			Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
			if (s == null) return null;
			using (MemoryStream ms = new MemoryStream())
			{
				s.CopyTo(ms);
				return Image.FromStream(ms);
			}
		}
		catch
		{
			return null;
		}
	}

	public static void FadeIn(Form form)
	{
		// 2026-12-28：快速渐入（约 80ms ease-out；原来 7 帧线性步进，每帧全窗重绘看着卡）
		try
		{
			form.Opacity = 0.0;
			System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
			Timer t = new Timer
			{
				Interval = 12
			};
			t.Tick += delegate
			{
				try
				{
					if (form.IsDisposed || !form.IsHandleCreated)
					{
						t.Stop();
						t.Dispose();
						return;
					}
					double p = Math.Min(1.0, sw.ElapsedMilliseconds / 80.0);
					double e = 1.0 - Math.Pow(1.0 - p, 2.2);
					form.Opacity = p >= 1.0 ? 1.0 : e;
					if (p >= 1.0)
					{
						form.Opacity = 1.0;
						t.Stop();
						t.Dispose();
					}
				}
				catch
				{
					try { t.Stop(); t.Dispose(); } catch { }
				}
			};
			t.Start();
		}
		catch
		{
		}
	}

	/// <summary>径向柔光：PathGradientBrush 中心色 → 透明边缘。</summary>
	public static void PaintGlow(Graphics g, float cx, float cy, float radius, Color color)
	{
		RectangleF rect = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddEllipse(rect);
			using (PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath))
			{
				pathGradientBrush.CenterPoint = new PointF(cx, cy);
				pathGradientBrush.CenterColor = color;
				pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, color.R, color.G, color.B) };
				g.FillPath(pathGradientBrush, graphicsPath);
			}
		}
	}

	/// <summary>椭圆径向柔光（V3 壁纸 73%/39% 处蓝光团）。</summary>
	public static void PaintEllipseGlow(Graphics g, RectangleF rect, Color color)
	{
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddEllipse(rect);
			using (PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath))
			{
				pathGradientBrush.CenterColor = color;
				pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, color.R, color.G, color.B) };
				g.FillPath(pathGradientBrush, graphicsPath);
			}
		}
	}

	[System.Runtime.InteropServices.DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

	private static void ApplyDwmRound(Form f)
	{
		try
		{
			int v = 2; // DWMWCP_ROUND
			DwmSetWindowAttribute(f.Handle, 33, ref v, 4);
		}
		catch
		{
		}
		try
		{
			// DWMWA_BORDER_COLOR (34)：让 DWM 画一条贴合圆角的 1px 系统描边（COLORREF = 0x00BBGGRR）
			int bc = unchecked((int)0x0080746E); // COLORREF: R=0x6E(110) G=0x74(116) B=0x80(128)
			DwmSetWindowAttribute(f.Handle, 34, ref bc, 4);
		}
		catch
		{
		}
	}

	public static void SetDwmCornerPreference(Form f, int pref)
	{
		try
		{
			int v = pref;
			DwmSetWindowAttribute(f.Handle, 33, ref v, 4);
		}
		catch
		{
		}
	}

	public static void RoundForm(Form f, int radius)
	{
		try
		{
			// Win11 (build 22000+)：去掉 1-bit Region，交给 DWM 做窗口圆角（系统级抗锯齿 → 无锯齿）
			if (Environment.OSVersion.Version.Build >= 22000)
			{
				f.Region = null;
				if (f.IsHandleCreated) ApplyDwmRound(f);
				else f.HandleCreated += delegate { ApplyDwmRound(f); };
				return;
			}
			// Win10 回退：沿用 Region 圆角
			int r = (int)Math.Round(12 * K);
			using GraphicsPath path = RoundRect(new Rectangle(0, 0, f.Width - 1, f.Height - 1), r);
			f.Region = new Region(path);
		}
		catch
		{
		}
	}

	/// <summary>银色金属渐变画刷（V3：白→#d9e1ec→#98a5b8→#e8edf5 垂直）。</summary>
	public static Brush MetalBrush(RectangleF rect)
	{
		LinearGradientBrush lb = new LinearGradientBrush(rect, Color.White, Color.FromArgb(232, 237, 245), LinearGradientMode.Vertical);
		ColorBlend cb = new ColorBlend(4)
		{
			Positions = new float[4] { 0f, 0.44f, 0.76f, 1f },
			Colors = new Color[4]
			{
				Color.FromArgb(255, 255, 255, 255),
				Color.FromArgb(255, 217, 225, 236),
				Color.FromArgb(255, 152, 165, 184),
				Color.FromArgb(255, 232, 237, 245)
			}
		};
		lb.InterpolationColors = cb;
		return lb;
	}

	/// <summary>透明玻璃 CTA：低 alpha 白渐变（透出背后黑底/线稿）+ 亮边 —— 白字高对比，干净高级。</summary>
	public static LinearGradientBrush AccentBrush(Rectangle rect, bool hover, bool down)
	{
		ColorBlend cb = new ColorBlend(4);
		cb.Positions = new float[4] { 0f, 0.42f, 0.78f, 1f };
		if (down)
		{
			cb.Colors = new Color[4] { Color.FromArgb(32, 255, 255, 255), Color.FromArgb(20, 255, 255, 255), Color.FromArgb(14, 255, 255, 255), Color.FromArgb(22, 255, 255, 255) };
		}
		else if (hover)
		{
			cb.Colors = new Color[4] { Color.FromArgb(88, 255, 255, 255), Color.FromArgb(52, 255, 255, 255), Color.FromArgb(36, 255, 255, 255), Color.FromArgb(62, 255, 255, 255) };
		}
		else
		{
			cb.Colors = new Color[4] { Color.FromArgb(54, 255, 255, 255), Color.FromArgb(32, 255, 255, 255), Color.FromArgb(22, 255, 255, 255), Color.FromArgb(40, 255, 255, 255) };
		}
		LinearGradientBrush lb = new LinearGradientBrush(rect, Color.White, Color.White, LinearGradientMode.Vertical);
		lb.InterpolationColors = cb;
		return lb;
	}

	/// <summary>透明玻璃主按钮：低 alpha 白渐变 + 顶部内高光 + 1px 亮边（hover 提亮 / down 压暗）。</summary>
	public static void PaintCta(Graphics g, Rectangle rect, int radius, bool hover, bool down, bool enabled)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		int rad = Math.Min(radius, rect.Height / 2);
		using GraphicsPath path = RoundRect(rect, rad);
		if (!enabled)
		{
			using SolidBrush db = new SolidBrush(Color.FromArgb(70, 38, 46, 60));
			g.FillPath(db, path);
			using Pen dp = new Pen(Color.FromArgb(38, 255, 255, 255), 1f);
			g.DrawPath(dp, path);
			return;
		}
		if (hover && !down)
		{
			Rectangle gr = Rectangle.Inflate(rect, 2, 2);
			using (GraphicsPath gp = RoundRect(gr, rad + 2))
			using (Pen glow = new Pen(Color.FromArgb(56, 190, 196, 208), 2.5f))
			{
				g.DrawPath(glow, gp);
			}
		}
		using (LinearGradientBrush br = AccentBrush(rect, hover, down))
		{
			g.FillPath(br, path);
		}
		Rectangle hi = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, Math.Max(8, rect.Height * 2 / 5));
		GraphicsState gs = g.Save();
		g.SetClip(path);
		using (LinearGradientBrush hb = new LinearGradientBrush(hi, Color.FromArgb(down ? 16 : (hover ? 42 : 30), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
		{
			g.FillRectangle(hb, hi);
		}
		g.Restore(gs);
		// 金属细边：上缘亮线 + 整体 1px 亮边（简洁）
		using (Pen edge = new Pen(Color.FromArgb(down ? 55 : (hover ? 175 : 108), 255, 255, 255), 1.15f))
		{
			g.DrawPath(edge, path);
		}
	}

	/// <summary>V3 幽灵按钮：半透明白底 + 内描边 + 顶部内高光。</summary>
	public static void PaintGhost(Graphics g, Rectangle rect, int radius, bool hover, bool down, bool enabled)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		int rad = Math.Min(radius, rect.Height / 2);
		using GraphicsPath path = RoundRect(rect, rad);
		int a = down ? 26 : (hover ? 32 : 14); // rgba(255,255,255,.055)≈14, hover 提亮
		using (SolidBrush b = new SolidBrush(Color.FromArgb(a, 255, 255, 255)))
		{
			g.FillPath(b, path);
		}
		using (Pen pen = new Pen(Color.FromArgb(hover ? 60 : 23, 255, 255, 255), 1f))
		{
			g.DrawPath(pen, path);
		}
		GraphicsState gs = g.Save();
		g.SetClip(path);
		using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(rect.X, rect.Y, rect.Width, Math.Max(6, rect.Height / 3)), Color.FromArgb(down ? 8 : 22, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
		{
			g.FillRectangle(hb, new Rectangle(rect.X, rect.Y, rect.Width, Math.Max(6, rect.Height / 3)));
		}
		g.Restore(gs);
	}

	// ===== 背景（V4 Flow Deck：bg.png cover + 76%/34% radial + 左暗渐变 .82→.03 + 底部 .34，缓存） =====
	// 缓存位图为物理尺寸；内部绘制先 ScaleTransform(K,K) 再按逻辑坐标画（壁纸/渐变均原生分辨率）。
	private static Bitmap _backdrop;
	private static int _bw;
	private static int _bh;
	private static int _bmode;
	private static int _bdpi;

	public static void EnsureBackdrop(int w, int h)
	{
		EnsureBackdrop(w, h, 0);
	}

	public static void EnsureBackdrop(int w, int h, int mode)
	{
		int dpi = (int)Math.Round(K * 96f);
		if (_backdrop != null && _bw == w && _bh == h && _bmode == mode && _bdpi == dpi)
		{
			return;
		}
		if (_backdrop != null)
		{
			_backdrop.Dispose();
			_backdrop = null;
		}
		_bw = w;
		_bh = h;
		_bmode = mode;
		_bdpi = dpi;
		_backdrop = new Bitmap(w, h);
		using (Graphics g = Graphics.FromImage(_backdrop))
		{
			// 2026-12-28 黑白线条皮肤：纯黑底；线稿在 DrawLineArt 里按点击相位动态画
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.Clear(Color.FromArgb(4, 5, 7));
			// 极淡的右上白晕，避免黑底死黑（mode 1 选项窗更平一些）
			PaintEllipseGlow(g, new RectangleF(w * 0.50f, -h * 0.38f, w * 0.95f, h * 1.30f), Color.FromArgb(mode == 1 ? 14 : 26, 255, 255, 255));
			using (LinearGradientBrush vg = new LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(96, 0, 0, 0), LinearGradientMode.Vertical))
			{
				g.FillRectangle(vg, 0, 0, w, h);
			}
		}
	}

	// ===== 黑白线条背景（v18 风格）：细线弧 / 斜线扇 / 十字 / 圆环；点击换相位 + 脉冲 =====
	public static int LinePhase = 0;
	public static float LineAnimForce = -1f;
	public static float LinePointerTargetX = 0f;
	public static float LinePointerTargetY = 0f;
	private static float _lpX = 0f;
	private static float _lpY = 0f;
	public static float LinePulseNX = 0.5f;
	public static float LinePulseNY = 0.5f;
	private static long _lastLineTickMs = 0;
	private static bool _lineTimerResSet;

	[System.Runtime.InteropServices.DllImport("winmm.dll")]
	private static extern uint timeBeginPeriod(uint uMilliseconds);

	private static void EnsureLineTimerResolution()
	{
		if (_lineTimerResSet) return;
		_lineTimerResSet = true;
		try { timeBeginPeriod(1); } catch { }
	}
	private static long _linePulseTicks = long.MinValue;
	// 2026-12-28：鼠标滑动特效 —— 光标光晕 + 涟漪拖尾（每 70ms 落一个环）
	private const int HoverRingN = 14;
	private static readonly float[] _hoverNX = new float[HoverRingN];
	private static readonly float[] _hoverNY = new float[HoverRingN];
	private static readonly long[] _hoverT = new long[HoverRingN];
	private static int _hoverIdx = 0;
	private static long _lastHoverEmitMs = 0L;
	private static System.Windows.Forms.Timer _lineTimer;
	private static bool _lineFilterInstalled;

	private static readonly float[] LineFanTilt = new float[5] { 33f, 37f, 29f, 40f, 26f };
	private static readonly float[] LineFanShift = new float[5] { 0f, 0.014f, -0.010f, 0.022f, -0.016f };
	private static readonly float[] LineArcScale = new float[5] { 1f, 1.08f, 0.94f, 1.04f, 1.12f };
	private static readonly float[] LinePlusRot = new float[5] { 0f, 45f, 90f, 135f, 180f };
	private static readonly float[] LineRingR = new float[5] { 0.018f, 0.026f, 0.013f, 0.022f, 0.030f };

	private static float LerpF(float a, float b, float t) { return a + (b - a) * t; }
	private static int ClampA(float v) { if (v < 0f) return 0; if (v > 255f) return 255; return (int)v; }

	private static float LinePulseProgress()
	{
		if (LineAnimForce >= 0f) return Math.Min(1f, LineAnimForce);
		if (_linePulseTicks == long.MinValue) return 1f;
		double age = ((DateTime.UtcNow.Ticks / 10000L) - _linePulseTicks) / 1000.0;
		if (age <= 0.0) return 0f;
		if (age >= 1.0) return 1f;
		return (float)age;
	}

	private static void InvalidateAllForms()
	{
		try
		{
			foreach (Form f in Application.OpenForms)
			{
				if (f != null && f.IsHandleCreated) { try { f.Invalidate(); } catch { } }
			}
		}
		catch { }
	}

	private static void EnsureLineTimer()
	{
		if (_lineTimer != null) return;
		_lineTimer = new System.Windows.Forms.Timer { Interval = 5 };
		_lineTimer.Tick += delegate { LineAnimTick(); };
	}

	public static int LineTickCount = 0;

	private static void LineAnimTick()
	{
		LineTickCount++;
		long now = DateTime.UtcNow.Ticks / 10000L;
		double dt = (_lastLineTickMs == 0L) ? 0.008 : Math.Max(0.001, Math.Min(0.05, (now - _lastLineTickMs) / 1000.0));
		_lastLineTickMs = now;
		bool active = false;
		if (LineAnimForce < 0f && _linePulseTicks != long.MinValue && (now - _linePulseTicks) <= 1100) active = true;
		float dx = LinePointerTargetX - _lpX;
		float dy = LinePointerTargetY - _lpY;
		if (Math.Abs(dx) + Math.Abs(dy) > 0.002f)
		{
			// 时间相关缓动（跟帧率无关）：60fps 下每帧约 21%
			float k = (float)(1.0 - Math.Exp(-dt * 14.0));
			_lpX += dx * k;
			_lpY += dy * k;
			active = true;
		}
		else
		{
			_lpX = LinePointerTargetX;
			_lpY = LinePointerTargetY;
		}
		for (int hi = 0; hi < HoverRingN; hi++)
		{
			if (_hoverT[hi] > 0 && now - _hoverT[hi] <= 700) { active = true; break; }
		}
		if (_lastHoverEmitMs > 0 && now - _lastHoverEmitMs <= 640) active = true;
		InvalidateAllForms();
		if (!active && _lineTimer != null) _lineTimer.Stop();
	}

	public static void PulseLines()
	{
		PulseLinesAt(0.5f, 0.5f);
	}

	public static void PulseLinesAt(float nx, float ny)
	{
		if (nx < 0f) nx = 0f;
		if (nx > 1f) nx = 1f;
		if (ny < 0f) ny = 0f;
		if (ny > 1f) ny = 1f;
		LinePulseNX = nx;
		LinePulseNY = ny;
		LinePhase++;
		_linePulseTicks = (DateTime.UtcNow.Ticks / 10000L);
		_lastLineTickMs = 0L;
		EnsureLineTimerResolution();
		EnsureLineTimer();
		_lineTimer.Stop();
		_lineTimer.Start();
		InvalidateAllForms();
	}

	public static void SetLinePointerTarget(float nx, float ny)
	{
		if (nx < -1f) nx = -1f;
		if (nx > 1f) nx = 1f;
		if (ny < -1f) ny = -1f;
		if (ny > 1f) ny = 1f;
		if (Math.Abs(nx - LinePointerTargetX) < 0.002f && Math.Abs(ny - LinePointerTargetY) < 0.002f) return;
		LinePointerTargetX = nx;
		LinePointerTargetY = ny;
		EnsureLineTimer();
		if (!_lineTimer.Enabled) _lineTimer.Start();
	}

	public static void EmitHoverTrail(float nx, float ny)
	{
		try
		{
			if (nx < 0f || nx > 1f || ny < 0f || ny > 1f) return;
			long now = DateTime.UtcNow.Ticks / 10000L;
			if (now - _lastHoverEmitMs < 70) return;
			int prev = (_hoverIdx + HoverRingN - 1) % HoverRingN;
			if (_hoverT[prev] > 0 && now - _hoverT[prev] < 1000)
			{
				double ddx = nx - _hoverNX[prev], ddy = ny - _hoverNY[prev];
				if (ddx * ddx + ddy * ddy < 0.00004) return;
			}
			_hoverNX[_hoverIdx] = nx;
			_hoverNY[_hoverIdx] = ny;
			_hoverT[_hoverIdx] = now;
			_hoverIdx = (_hoverIdx + 1) % HoverRingN;
			_lastHoverEmitMs = now;
			EnsureLineTimerResolution();
			EnsureLineTimer();
			if (_lineTimer != null && !_lineTimer.Enabled) _lineTimer.Start();
		}
		catch { }
	}

	private sealed class LineClickFilter : IMessageFilter
	{
		public bool PreFilterMessage(ref Message m)
		{
			if (m.Msg == 0x0201)
			{
				try
				{
					Control ctl = Control.FromHandle(m.HWnd);
					Form f = ((ctl != null) ? ctl.FindForm() : null);
					if (f != null && f.Width > 0 && f.Height > 0)
					{
						Point p = f.PointToClient(Cursor.Position);
						PulseLinesAt((p.X - 0f) / f.Width, (p.Y - 0f) / f.Height);
					}
					else { PulseLines(); }
				}
				catch { }
			}
			else if (m.Msg == 0x0200)
			{
				try
				{
					Control ctl = Control.FromHandle(m.HWnd);
					Form f = ((ctl != null) ? ctl.FindForm() : null);
					if (f != null && f.Width > 0 && f.Height > 0)
					{
						Point p = f.PointToClient(Cursor.Position);
						SetLinePointerTarget((p.X - f.Width / 2f) / (f.Width / 2f), (p.Y - f.Height / 2f) / (f.Height / 2f));
						EmitHoverTrail(p.X / (float)f.Width, p.Y / (float)f.Height);
					}
				}
				catch { }
			}
			return false;
		}
	}

	public static void InstallLineClickFilter()
	{
		if (_lineFilterInstalled) return;
		_lineFilterInstalled = true;
		try { Application.AddMessageFilter(new LineClickFilter()); } catch { }
	}

	public static void DrawLineArt(Graphics g, int w, int h)
	{
		if (w < 40 || h < 40) return;
		float t = LinePulseProgress();
		float e = t * t * (3f - 2f * t);
		int cur = ((LinePhase % 5) + 5) % 5;
		int prv = LinePhase <= 0 ? cur : ((((LinePhase - 1) % 5) + 5) % 5);
		float fanTilt = LerpF(LineFanTilt[prv], LineFanTilt[cur], e) + _lpX * 1.6f;
		float fanShift = LerpF(LineFanShift[prv], LineFanShift[cur], e);
		float arcScale = LerpF(LineArcScale[prv], LineArcScale[cur], e);
		float plusRot = LerpF(LinePlusRot[prv], LinePlusRot[cur], e);
		float ringR = LerpF(LineRingR[prv], LineRingR[cur], e);
		float boost = 1f + (float)Math.Sin(Math.PI * Math.Min(1f, t)) * 0.85f;
		float pw = Math.Max(0.8f, w / 1200f);
		// 鼠标视差：不同层按不同方向 / 幅度偏移（前景扇+环→，背景弧←，十字更大）
		float mx = _lpX, my = _lpY;
		float oxF = mx * w * 0.020f, oyF = my * h * 0.014f;
		float oxA = -mx * w * 0.011f, oyA = -my * h * 0.009f;
		float oxR = mx * w * 0.032f, oyR = my * h * 0.024f;
		float oxP = mx * w * 0.024f, oyP = my * h * 0.017f;
		float oxB = mx * w * 0.007f, oyB = my * h * 0.005f;

		GraphicsState st = g.Save();
		try
		{
			g.ResetTransform();
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.Half;

			// ---- 左上 / 右下 角标 ----
			using (Pen p = new Pen(Color.FromArgb(ClampA(92 * boost), 235, 240, 250), 1.4f * pw))
			{
				g.DrawLine(p, w * 0.022f + oxB, h * 0.032f + oyB, w * 0.046f + oxB, h * 0.032f + oyB);
				g.DrawLine(p, w * 0.022f + oxB, h * 0.032f + oyB, w * 0.022f + oxB, h * 0.032f + w * 0.020f + oyB);
				g.DrawLine(p, w * 0.978f - oxB, h * 0.968f - oyB, w * 0.954f - oxB, h * 0.968f - oyB);
				g.DrawLine(p, w * 0.978f - oxB, h * 0.968f - oyB, w * 0.978f - oxB, h * 0.968f - w * 0.020f - oyB);
			}

			// ---- 右侧斜线扇 ----
			float dx = (float)Math.Tan(fanTilt * Math.PI / 180.0) * h * 1.08f;
			for (int i = 0; i < 5; i++)
			{
				float x0 = w * (0.585f + i * 0.034f) + fanShift * w + oxF;
				int a = ClampA((i == 0 ? 92 : (i == 3 ? 56 : 38)) * boost);
				using (Pen p = new Pen(Color.FromArgb(a, 235, 240, 250), (i == 0 ? 1.25f : 0.9f) * pw))
				{
					g.DrawLine(p, x0, -h * 0.04f + oyF, x0 + dx, h * 1.04f + oyF);
				}
			}
			using (SolidBrush b = new SolidBrush(Color.FromArgb(ClampA(150 * boost), 240, 245, 255)))
			{
				g.FillEllipse(b, w * 0.585f + fanShift * w - 2.5f * pw + oxF, -1f + oyF, 5f * pw, 5f * pw);
			}

			// ---- 左下同心弧 ----
			float acx = -w * 0.06f + oxA, acy = h * 1.08f + oyA;
			float[] rr = new float[3] { 0.27f, 0.36f, 0.45f };
			for (int i = 0; i < 3; i++)
			{
				float r = rr[i] * w * arcScale;
				int a = ClampA((i == 0 ? 84 : (i == 1 ? 54 : 34)) * boost);
				using (Pen p = new Pen(Color.FromArgb(a, 235, 240, 250), (i == 0 ? 1.2f : 0.9f) * pw))
				{
					g.DrawArc(p, acx - r, acy - r, r * 2f, r * 2f, 270f, 90f);
				}
			}

			// ---- 右上小圆环 ----
			float ringX = w * 0.862f + oxR, ringY = h * 0.16f + oyR, rw = ringR * w;
			using (Pen p = new Pen(Color.FromArgb(ClampA(96 * boost), 235, 240, 250), 1.1f * pw))
			{
				g.DrawEllipse(p, ringX - rw, ringY - rw, rw * 2f, rw * 2f);
			}
			if (rw > 16f)
			{
				using (Pen p2 = new Pen(Color.FromArgb(ClampA(34 * boost), 235, 240, 250), 0.9f * pw))
				{
					g.DrawEllipse(p2, ringX - rw * 0.55f, ringY - rw * 0.55f, rw * 1.1f, rw * 1.1f);
				}
			}

			// ---- 小十字 ----
			float[] px = new float[3] { 0.048f, 0.951f, 0.63f };
			float[] py = new float[3] { 0.855f, 0.755f, 0.082f };
			float rad = plusRot * (float)Math.PI / 180f;
			float co = (float)Math.Cos(rad), si = (float)Math.Sin(rad), len = w * 0.0062f;
			for (int i = 0; i < 3; i++)
			{
				float cx = w * px[i] + oxP, cy = h * py[i] + oyP;
				using (Pen p = new Pen(Color.FromArgb(ClampA(110 * boost), 235, 240, 250), 1.1f * pw))
				{
					g.DrawLine(p, cx - len * co, cy - len * si, cx + len * co, cy + len * si);
					g.DrawLine(p, cx + len * si, cy - len * co, cx - len * si, cy + len * co);
				}
			}

			// ---- 顶部细横线 ----
			using (Pen p = new Pen(Color.FromArgb(ClampA(42 * boost), 235, 240, 250), 0.9f * pw))
			{
				g.DrawLine(p, w * 0.022f + oxB, h * 0.094f + oyB, w * 0.30f + oxB, h * 0.094f + oyB);
			}

			// ---- 点击脉冲环 ----
			if (t < 0.999f)
			{
				float pcx = w * LinePulseNX, pcy = h * LinePulseNY;
				float pr1 = w * (0.03f + 0.42f * e);
				int a1 = ClampA(95 * (1f - t));
				using (Pen p = new Pen(Color.FromArgb(a1, 235, 240, 250), 1.6f * pw))
				{
					g.DrawEllipse(p, pcx - pr1, pcy - pr1, pr1 * 2f, pr1 * 2f);
				}
				float t2 = Math.Max(0f, (t - 0.22f) / 0.78f);
				float e2 = t2 * t2 * (3f - 2f * t2);
				float pr2 = w * (0.03f + 0.32f * e2);
				int a2 = ClampA(65 * (1f - t2));
				using (Pen p2 = new Pen(Color.FromArgb(a2, 235, 240, 250), 1.1f * pw))
				{
					g.DrawEllipse(p2, pcx - pr2, pcy - pr2, pr2 * 2f, pr2 * 2f);
				}
			}
			// ---- 鼠标滑动：光标柔光 + 涟漪拖尾 ----
			{
				long hn = DateTime.UtcNow.Ticks / 10000L;
				float hAge = (_lastHoverEmitMs > 0) ? (hn - _lastHoverEmitMs) / 1000f : 999f;
				if (hAge <= 0.62f)
				{
					float gf = hAge <= 0.15f ? 1f : Math.Max(0f, 1f - (hAge - 0.15f) / 0.45f);
					float hx = w * (0.5f + _lpX * 0.5f);
					float hy = h * (0.5f + _lpY * 0.5f);
					float gr = Math.Max(70f, Math.Min(w, h) * 0.19f);
					using (GraphicsPath gp = new GraphicsPath())
					{
						gp.AddEllipse(hx - gr, hy - gr, gr * 2f, gr * 2f);
						using (PathGradientBrush pb = new PathGradientBrush(gp))
						{
							pb.CenterColor = Color.FromArgb((int)(26f * gf), 255, 255, 255);
							pb.SurroundColors = new Color[1] { Color.FromArgb(0, 255, 255, 255) };
							pb.CenterPoint = new PointF(hx, hy);
							g.FillPath(pb, gp);
						}
					}
				}
				for (int hi = 0; hi < HoverRingN; hi++)
				{
					long at = _hoverT[hi];
					if (at <= 0) continue;
					double age = (hn - at) / 1000.0;
					if (age < 0.0 || age > 0.65) continue;
					float htt = (float)(age / 0.65);
					float hee = 1f - (1f - htt) * (1f - htt);
					float hrr = w * (0.006f + 0.070f * hee);
					int haa = ClampA(72f * (1f - htt));
					if (haa <= 1) continue;
					using (Pen hp = new Pen(Color.FromArgb(haa, 235, 240, 250), 1.2f * pw))
					{
						g.DrawEllipse(hp, w * _hoverNX[hi] - hrr, h * _hoverNY[hi] - hrr, hrr * 2f, hrr * 2f);
					}
				}
			}
		}
		finally
		{
			g.Restore(st);
		}
	}

	/// <summary>直接贴 V4 背景位图（不含边框，1:1 物理，调用前 Graphics 无缩放变换）。mode 0=主窗口/弹窗，1=选项窗平暗。</summary>
	public static void DrawBackdropImage(Graphics g, int w, int h)
	{
		DrawBackdropImage(g, w, h, 0);
	}

	public static void DrawBackdropImage(Graphics g, int w, int h, int mode)
	{
		EnsureBackdrop(w, h, mode);
		if (_backdrop != null)
		{
			g.DrawImage(_backdrop, 0, 0, w, h);
		}
		else
		{
			g.Clear(Bg);
		}
		DrawLineArt(g, w, h);
	}

	public static void PaintBackdrop(Graphics g, int w, int h, bool watermark)
	{
		// 圆角 + 描边由 Win11 DWM 负责（见 ApplyDwmRound），这里只铺背景
		DrawBackdropImage(g, w, h);
	}

	/// <summary>V3 玻璃面：背景取样 + 深蓝渐变遮罩 + 顶部内高光 + 冷白描边。</summary>
	public static void PaintGlass(Graphics g, Control owner, Rectangle rect, int radius, Color overlay, int overlayAlpha, Color borderColor, DashStyle dash, bool glow, bool clipSlice = false)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle srcRect = rect;
		if (_backdrop != null && owner != null)
		{
			try
			{
				Form form = owner.FindForm();
				if (form != null && form.IsHandleCreated)
				{
					Point point = form.PointToClient(owner.PointToScreen(Point.Empty));
					srcRect = new Rectangle(point.X + rect.X, point.Y + rect.Y, rect.Width, rect.Height);
				}
			}
			catch
			{
				srcRect = rect;
			}
		}
		using GraphicsPath graphicsPath = RoundRect(rect, radius);
		if (_backdrop != null)
		{
			if (clipSlice)
			{
				GraphicsState gstate = g.Save();
				g.SetClip(graphicsPath);
				g.DrawImage(_backdrop, rect, srcRect, GraphicsUnit.Pixel);
				g.Restore(gstate);
			}
			else
			{
				g.DrawImage(_backdrop, rect, srcRect, GraphicsUnit.Pixel);
			}
		}
		// V3 soft-panel 渐变：上 rgba 半透明深蓝 → 下更暗
		using (LinearGradientBrush brush = new LinearGradientBrush(rect, Color.FromArgb(overlayAlpha, overlay), Color.FromArgb(Math.Max(10, overlayAlpha * 42 / 100), overlay), LinearGradientMode.Vertical))
		{
			g.FillPath(brush, graphicsPath);
		}
		if (rect.Height > 18)
		{
			Rectangle rect2 = new Rectangle(rect.X, rect.Y, rect.Width, Math.Max(10, rect.Height * 3 / 5));
			GraphicsState gstate2 = g.Save();
			g.SetClip(graphicsPath);
			using (LinearGradientBrush brush2 = new LinearGradientBrush(rect2, Color.FromArgb(16, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
			{
				g.FillRectangle(brush2, rect2);
			}
			g.Restore(gstate2);
		}
		using (Pen pen = new Pen(borderColor, 1f))
		{
			pen.DashStyle = dash;
			g.DrawPath(pen, graphicsPath);
		}
		if (glow)
		{
			Rectangle r = new Rectangle(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4);
			using GraphicsPath path = RoundRect(r, radius + 2);
			using Pen pen2 = new Pen(Color.FromArgb(64, 96, 156, 255), 2f);
			g.DrawPath(pen2, path);
		}
	}

	public static void PaintBackdropSlice(Graphics g, Control owner, Rectangle rect)
	{
		Rectangle srcRect = rect;
		if (_backdrop != null && owner != null)
		{
			try
			{
				Form form = owner.FindForm();
				if (form != null && form.IsHandleCreated)
				{
					Point point = form.PointToClient(owner.PointToScreen(Point.Empty));
					srcRect = new Rectangle(point.X + rect.X, point.Y + rect.Y, rect.Width, rect.Height);
				}
			}
			catch
			{
				srcRect = rect;
			}
		}
		if (_backdrop != null)
		{
			g.DrawImage(_backdrop, rect, srcRect, GraphicsUnit.Pixel);
		}
	}

	public static void PaintGlassCard(Graphics g, Control owner, Rectangle rect, int radius, float darken)
	{
		PaintGlass(g, owner, rect, radius, Color.FromArgb(26, 28, 32), (int)(255f * darken), Color.FromArgb(34, 255, 255, 255), DashStyle.Solid, glow: false);
		try
		{
			using GraphicsPath path = RoundRect(new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2), radius - 1);
			using Pen hi = new Pen(Color.FromArgb(22, 255, 255, 255), 1f);
			g.DrawPath(hi, path);
		}
		catch
		{
		}
	}

	public static void DrawLogoMark(Graphics g, Rectangle r)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		using (SolidBrush brush = new SolidBrush(Color.FromArgb(28, 200, 207, 217)))
		{
			g.FillEllipse(brush, r.X - 6, r.Y - 6, r.Width + 12, r.Height + 12);
		}
		using (GraphicsPath path = RoundRect(r, Math.Max(6, r.Width / 4)))
		{
			using (LinearGradientBrush lb = new LinearGradientBrush(r, Color.FromArgb(28, 255, 255, 255), Color.FromArgb(8, 255, 255, 255), LinearGradientMode.Vertical))
			{
				g.FillPath(lb, path);
			}
			using Pen pen = new Pen(Color.FromArgb(46, 255, 255, 255), 1f);
			g.DrawPath(pen, path);
		}
		Image logoImage = LogoImage;
		if (logoImage != null)
		{
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			int num = Math.Max(2, r.Width / 12);
			Rectangle rect = new Rectangle(r.X + num, r.Y + num, r.Width - num * 2, r.Height - num * 2);
			g.DrawImage(logoImage, rect);
		}
	}

	// ===== 常用矢量图标 =====
	/// <summary>对勾（绿色校验 / 白色完成）。</summary>
	public static void DrawCheck(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			p.LineJoin = LineJoin.Round;
			g.DrawLines(p, new PointF[3]
			{
				new PointF(r.X + r.Width * 0.14f, r.Y + r.Height * 0.52f),
				new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.78f),
				new PointF(r.X + r.Width * 0.86f, r.Y + r.Height * 0.22f)
			});
		}
	}

	/// <summary>警示三角（amber 描边 + 感叹号 + 圆点）。</summary>
	public static void DrawWarnTriangle(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.LineJoin = LineJoin.Round;
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			g.DrawLines(p, new PointF[4]
			{
				new PointF(r.X + r.Width / 2f, r.Y),
				new PointF(r.X + r.Width, r.Y + r.Height),
				new PointF(r.X, r.Y + r.Height),
				new PointF(r.X + r.Width / 2f, r.Y)
			});
			g.DrawLine(p, r.X + r.Width / 2f, r.Y + r.Height * 0.38f, r.X + r.Width / 2f, r.Y + r.Height * 0.68f);
		}
		using (SolidBrush b = new SolidBrush(color))
		{
			g.FillEllipse(b, r.X + r.Width / 2f - width * 0.6f, r.Y + r.Height * 0.8f, width * 1.2f, width * 1.2f);
		}
	}

	/// <summary>头戴式耳机图标（协助卡片）。</summary>
	public static void DrawHeadset(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			p.LineJoin = LineJoin.Round;
			float u = r.Width / 24f;
			g.DrawArc(p, r.X + 2f * u, r.Y + 2f * u, 20f * u, 13f * u, 200f, 140f);
			g.DrawLine(p, r.X + 4f * u, r.Y + 13f * u, r.X + 4f * u, r.Y + 17f * u);
			g.DrawLine(p, r.X + 20f * u, r.Y + 13f * u, r.X + 20f * u, r.Y + 17f * u);
			using (GraphicsPath cup = RoundRectF(new RectangleF(r.X + 1.5f * u, r.Y + 16f * u, 6f * u, 6f * u), 2.2f * u))
			{
				g.DrawPath(p, cup);
			}
			using (GraphicsPath cup2 = RoundRectF(new RectangleF(r.X + 16.5f * u, r.Y + 16f * u, 6f * u, 6f * u), 2.2f * u))
			{
				g.DrawPath(p, cup2);
			}
			g.DrawArc(p, r.X + 19f * u, r.Y + 18.6f * u, 4.4f * u, 4.4f * u, 300f, 110f);
		}
	}

	/// <summary>重启箭头图标。</summary>
	public static void DrawRestart(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			p.LineJoin = LineJoin.Round;
			float u = r.Width / 24f;
			g.DrawArc(p, r.X + 2f * u, r.Y + 2f * u, 20f * u, 20f * u, 15f, 330f);
			g.DrawLine(p, r.X + 20.5f * u, r.Y + 2f * u, r.X + 20.5f * u, r.Y + 7.5f * u);
			g.DrawLine(p, r.X + 20.5f * u, r.Y + 2f * u, r.X + 15f * u, r.Y + 2f * u);
		}
	}

	/// <summary>右侧小箭头（文字动作）。</summary>
	public static void DrawArrow(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			p.LineJoin = LineJoin.Round;
			float u = r.Width / 16f;
			g.DrawLine(p, r.X + 4f * u, r.Y + 5f * u, r.X + 10f * u, r.Y + 10f * u);
			g.DrawLine(p, r.X + 10f * u, r.Y + 10f * u, r.X + 4f * u, r.Y + 15f * u);
		}
	}

	// ==================== V4 Flow Deck 原语 ====================

	/// <summary>V4 玻璃卡：160° 渐变 + 顶部内高光（可选柔影），无外描边。</summary>
	public static void PaintDeckGlass(Graphics g, Rectangle rect, int radius, Color topColor, Color bottomColor, int topAlpha, int bottomAlpha, bool insetHighlight, bool shadow)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		// 2026-12-28：去掉 16px/α38 的厚阴影描边 —— 它在卡片下方形成一圈“另一个圆角框”的暗边，像按钮绘制残留/界面重叠；整个删掉
		using (GraphicsPath path = RoundRect(rect, radius))
		{
			// CSS linear-gradient(160deg, top, bottom)：方向向量 (sin160°, -cos160°) ≈ (.342, .940)
			float len = Math.Max(rect.Width, rect.Height) * 1.25f;
			float cx = rect.X + rect.Width / 2f;
			float cy = rect.Y + rect.Height / 2f;
			PointF start = new PointF(cx - 0.342f * len / 2f, cy - 0.940f * len / 2f);
			PointF end = new PointF(cx + 0.342f * len / 2f, cy + 0.940f * len / 2f);
			using (LinearGradientBrush br = new LinearGradientBrush(start, end, Color.FromArgb(topAlpha, topColor), Color.FromArgb(bottomAlpha, bottomColor)))
			{
				g.FillPath(br, path);
			}
			if (insetHighlight)
			{
				using (Pen hi = new Pen(Color.FromArgb(20, 255, 255, 255), 1f))
				{
					g.DrawLine(hi, rect.X + radius, rect.Y + 0.5f, rect.Right - radius, rect.Y + 0.5f);
				}
			}
		}
	}

	/// <summary>V4 胶囊徽章（校验通过 / 等待载入 等）。</summary>
	public static void DrawCapsule(Graphics g, RectangleF r, string text, Font f, Color textColor, Color bgColor, Color ringColor)
	{
		using (GraphicsPath cp = RoundRectF(r, r.Height / 2f))
		{
			using (SolidBrush cb = new SolidBrush(bgColor))
			{
				g.FillPath(cb, cp);
			}
			if (ringColor.A > 0)
			{
				using (Pen cpen = new Pen(ringColor, 1f))
				{
					g.DrawPath(cpen, cp);
				}
			}
		}
		using (SolidBrush tb = new SolidBrush(textColor))
		{
			StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
			g.DrawString(text, f, tb, r, sf);
			sf.Dispose();
		}
	}

	/// <summary>V4 加密包图标（pkg-ic 六面体盒）。</summary>
	public static void DrawPackageIcon(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.LineJoin = LineJoin.Round;
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			float u = r.Width / 24f;
			g.DrawLines(p, new PointF[7]
			{
				new PointF(r.X + 12f * u, r.Y + 3f * u),
				new PointF(r.X + 19f * u, r.Y + 7f * u),
				new PointF(r.X + 19f * u, r.Y + 17f * u),
				new PointF(r.X + 12f * u, r.Y + 21f * u),
				new PointF(r.X + 5f * u, r.Y + 17f * u),
				new PointF(r.X + 5f * u, r.Y + 7f * u),
				new PointF(r.X + 12f * u, r.Y + 3f * u)
			});
			g.DrawLine(p, r.X + 5f * u, r.Y + 7f * u, r.X + 12f * u, r.Y + 11f * u);
			g.DrawLine(p, r.X + 12f * u, r.Y + 11f * u, r.X + 19f * u, r.Y + 7f * u);
			g.DrawLine(p, r.X + 12f * u, r.Y + 11f * u, r.X + 12f * u, r.Y + 21f * u);
		}
	}

	/// <summary>右向箭头（CTA 内 M5 12h14 M13 6l6 6-6 6）。</summary>
	public static void DrawArrowRight(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			p.LineJoin = LineJoin.Round;
			float u = r.Width / 24f;
			g.DrawLine(p, r.X + 5f * u, r.Y + 12f * u, r.X + 19f * u, r.Y + 12f * u);
			g.DrawLine(p, r.X + 13f * u, r.Y + 6f * u, r.X + 19f * u, r.Y + 12f * u);
			g.DrawLine(p, r.X + 13f * u, r.Y + 18f * u, r.X + 19f * u, r.Y + 12f * u);
		}
	}

	/// <summary>✕ 图标（error 视图）。</summary>
	public static void DrawCross(Graphics g, RectangleF r, Color color, float width)
	{
		using (Pen p = new Pen(color, width))
		{
			p.StartCap = LineCap.Round;
			p.EndCap = LineCap.Round;
			g.DrawLine(p, r.X, r.Y, r.Right, r.Bottom);
			g.DrawLine(p, r.Right, r.Y, r.X, r.Bottom);
		}
	}

	/// <summary>水平渐隐线（eyebrow 前缀细线）。</summary>
	public static void FillHorizontalFade(Graphics g, RectangleF r, Color color)
	{
		using (LinearGradientBrush lb = new LinearGradientBrush(r, color, Color.FromArgb(0, color), LinearGradientMode.Horizontal))
		{
			g.FillRectangle(lb, r);
		}
	}
}
