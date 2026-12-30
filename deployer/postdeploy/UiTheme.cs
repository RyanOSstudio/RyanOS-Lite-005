using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace RyanUI
{
	/// <summary>
	/// RyanOS 弹窗主题库（V3 材质）：bg-dark 壁纸 + 左侧压暗 + 玻璃卡片 + 透明字标。
	/// 独立弹窗（pre/post deploy）共用，配色对齐 HTML 原型 V3 色板。
	/// </summary>
	public static class UiTheme
	{
		// ===== DPI 缩放（96dpi 基准；窗体物理尺寸 = 逻辑 × K，绘制时 ScaleTransform(K,K)） =====
		public static float K = 1f;

		public static float OverrideScale = 0f;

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
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		System.Drawing.Drawing2D.Matrix save = g.Transform;
		g.ResetTransform();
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

		public static Image LoadResourceImage(string name)
		{
			try
			{
				var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
				if (s == null) return null;
				using (var ms = new MemoryStream())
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

public static int Sc(float v)
		{
			return (int)Math.Round(v * K);
		}
		// ===== V3 色板 =====
		public static readonly Color Bg = Color.FromArgb(5, 9, 18);
		public static readonly Color Bg2 = Color.FromArgb(7, 12, 25);
		public static readonly Color Card = Color.FromArgb(18, 31, 54);
		public static readonly Color Card2 = Color.FromArgb(7, 13, 26);
		public static readonly Color CardHover = Color.FromArgb(27, 44, 73);
		public static readonly Color CardDown = Color.FromArgb(10, 17, 32);

		public static readonly Color Accent = Color.FromArgb(157, 204, 255);        // --blue #9dccff
		public static readonly Color AccentHover = Color.FromArgb(184, 219, 255);
		public static readonly Color AccentDown = Color.FromArgb(91, 147, 240);      // --blue-strong #5b93f0
		public static readonly Color AccentSoft = Color.FromArgb(36, 62, 110);
		public static readonly Color Cyan = Color.FromArgb(125, 180, 255);           // #7db4ff

		public static readonly Color TextMain = Color.FromArgb(238, 245, 255);       // --text #eef5ff
		public static readonly Color TextDim = Color.FromArgb(142, 151, 165);        // --muted rgba(226,238,255,.62)
		public static readonly Color TextFaint = Color.FromArgb(89, 96, 108);        // --faint rgba(226,238,255,.38)

		public static readonly Color Ok = Color.FromArgb(145, 232, 204);             // --green #91e8cc
		public static readonly Color Err = Color.FromArgb(255, 129, 117);            // --error #ff8175（V4）
		public static readonly Color Warn = Color.FromArgb(255, 217, 154);           // --amber #ffd99a

		public static readonly Color Border = Color.FromArgb(34, 48, 73);
		public static readonly Color BorderHover = Color.FromArgb(58, 82, 125);

		private static readonly Color DimDark = Color.FromArgb(2, 6, 14);
		private static readonly Color GlassEdge = Color.FromArgb(190, 216, 255);

		// ===== 字体 =====
	
	// 2026-12-28：Noto Sans SC（回退 微软雅黑 UI），与部署器主程序一致
	private static string _uiFamily2;
	public static string UiFontFamily
	{
		get
		{
			if (_uiFamily2 == null)
			{
				try { using (FontFamily probe = new FontFamily("Noto Sans SC")) { } _uiFamily2 = "Noto Sans SC"; }
				catch { _uiFamily2 = "Microsoft YaHei UI"; }
			}
			return _uiFamily2;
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

		public static Font Display(float size, bool bold)
		{
			return new Font(UiFontFamily, Math.Max(12f, size * 4f / 3f), bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
		}

		// ===== 嵌入资源 =====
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
						var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("RyanOS.png");
						if (s != null)
							_logo = new Bitmap(s);
					}
					catch
					{
					}
				}
				return _logo;
			}
		}

		public static Image Wallpaper
		{
			get
			{
				if (_wallpaper == null)
				{
					try
					{
						var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("RyanOS.bgdark");
						if (s != null)
							_wallpaper = new Bitmap(s);
					}
					catch
					{
					}
				}
				return _wallpaper;
			}
		}

		public static Image Wordmark
		{
			get
			{
				if (_wordmark == null)
				{
					try
					{
						var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("RyanOS.wordmark");
						if (s != null)
							_wordmark = new Bitmap(s);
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
			var img = Wordmark;
			if (img == null) return;
			float scale = Math.Min(bounds.Width / (float)img.Width, bounds.Height / (float)img.Height);
			float w = img.Width * scale;
			float h = img.Height * scale;
			var dst = new RectangleF(bounds.X + (bounds.Width - w) / 2f, bounds.Y + (bounds.Height - h) / 2f, w, h);
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.DrawImage(img, dst);
		}

		// ===== 圆角 =====
		public static GraphicsPath RoundRect(Rectangle r, int radius)
		{
			var path = new GraphicsPath();
			int d = radius * 2;
			if (d > r.Width) d = r.Width;
			if (d > r.Height) d = r.Height;
			if (d <= 0)
			{
				path.AddRectangle(r);
				path.CloseFigure();
				return path;
			}
			path.AddArc(r.X, r.Y, d, d, 180, 90);
			path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
			path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
			path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
			path.CloseFigure();
			return path;
		}

		public static GraphicsPath RoundRectF(RectangleF r, float radius)
		{
			var path = new GraphicsPath();
			float d = radius * 2f;
			if (d > r.Width) d = r.Width;
			if (d > r.Height) d = r.Height;
			if (d <= 0f)
			{
				path.AddRectangle(r);
				path.CloseFigure();
				return path;
			}
			path.AddArc(r.X, r.Y, d, d, 180, 90);
			path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
			path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
			path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
			path.CloseFigure();
			return path;
		}

		public static Color ParseHex(string hex)
		{
			try
			{
				string h = (hex ?? "").Trim().TrimStart('#');
				if (h.Length == 6)
				{
					int v = Convert.ToInt32(h, 16);
					return Color.FromArgb((v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
				}
			}
			catch
			{
			}
			return Color.FromArgb(35, 37, 42);
		}

		public static void FadeIn(Form form)
		{
			form.Opacity = 0.0;
			var t = new Timer { Interval = 16 };
			t.Tick += (s, e) =>
			{
				form.Opacity = Math.Min(1.0, form.Opacity + 0.13);
				if (form.Opacity >= 1.0)
				{
					t.Stop();
					t.Dispose();
				}
			};
			t.Start();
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
				int bc = unchecked((int)0x0080746E); // DWMWA_BORDER_COLOR：系统圆角描边
				DwmSetWindowAttribute(f.Handle, 34, ref bc, 4);
			}
			catch
			{
			}
		}

		public static void RoundForm(Form f, int radius)
		{
			try
			{
				if (Environment.OSVersion.Version.Build >= 22000)
				{
					f.Region = null;
					if (f.IsHandleCreated) ApplyDwmRound(f);
					else f.HandleCreated += delegate { ApplyDwmRound(f); };
					return;
				}
				using (var path = RoundRect(new Rectangle(0, 0, f.Width - 1, f.Height - 1), 12))
					f.Region = new Region(path);
			}
			catch
			{
			}
		}

		public static void PaintGlow(Graphics g, float cx, float cy, float radius, Color color)
		{
			var r = new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2);
			using (var path = new GraphicsPath())
			{
				path.AddEllipse(r);
				using (var pb = new PathGradientBrush(path))
				{
					pb.CenterPoint = new PointF(cx, cy);
					pb.CenterColor = color;
					pb.SurroundColors = new[] { Color.FromArgb(0, color.R, color.G, color.B) };
					g.FillPath(pb, path);
				}
			}
		}

		private static void PaintEllipseGlow(Graphics g, RectangleF rect, Color color)
		{
			using (var path = new GraphicsPath())
			{
				path.AddEllipse(rect);
				using (var pb = new PathGradientBrush(path))
				{
					pb.CenterColor = color;
					pb.SurroundColors = new[] { Color.FromArgb(0, color.R, color.G, color.B) };
					g.FillPath(pb, path);
				}
			}
		}

		// ===== 背景（V4 Flow Deck：bg.png cover + 76%/34% radial + 左暗渐变 .82→.03 + 底部 .34，缓存） =====
		private static Bitmap _backdrop;
		private static int _bw, _bh, _bmode;

		public static void EnsureBackdrop(int w, int h)
		{
			EnsureBackdrop(w, h, 0);
		}

		public static void EnsureBackdrop(int w, int h, int mode)
		{
			if (_backdrop != null && _bw == w && _bh == h && _bmode == mode) return;
			if (_backdrop != null) { _backdrop.Dispose(); _backdrop = null; }
			_bw = w;
			_bh = h;
			_bmode = mode;
			_backdrop = new Bitmap(w, h);
			using (var g = Graphics.FromImage(_backdrop))
			{
				g.SmoothingMode = SmoothingMode.AntiAlias;
				g.InterpolationMode = InterpolationMode.HighQualityBicubic;
				g.PixelOffsetMode = PixelOffsetMode.HighQuality;
				g.Clear(Color.FromArgb(4, 5, 7));
				PaintEllipseGlow(g, new RectangleF(w * 0.50f, -h * 0.38f, w * 0.95f, h * 1.30f), Color.FromArgb(26, 255, 255, 255));
				using (var vg = new LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(96, 0, 0, 0), LinearGradientMode.Vertical))
				{
					g.FillRectangle(vg, 0, 0, w, h);
				}
			}
		}

		public static void DrawBackdropImage(Graphics g, int w, int h)
		{
			DrawBackdropImage(g, w, h, 0);
		}

		public static void DrawBackdropImage(Graphics g, int w, int h, int mode)
		{
			// 壁纸按物理尺寸缓存，逻辑坐标绘制（调用方 g 已 ScaleTransform(K,K)）
			EnsureBackdrop((int)(w * K), (int)(h * K), mode);
			if (_backdrop != null) g.DrawImage(_backdrop, 0, 0, w, h);
			else g.Clear(Bg);
			DrawLineArt(g, w, h);
		}


		// ===== 黑白线条背景 + 点击脉冲 + 鼠标视差（2026-12-28，与部署器同款）=====
		public static int LinePhase = 0;
		public static float LineAnimForce = -1f;
		public static float LinePointerTargetX = 0f;
		public static float LinePointerTargetY = 0f;
		private static float _lpX = 0f;
		private static float _lpY = 0f;
		private static long _linePulseTicks = long.MinValue;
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
		private static System.Windows.Forms.Timer _lineTimer;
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

		private static void LineAnimTick()
		{
			long now = DateTime.UtcNow.Ticks / 10000L;
			double dt = (_lastLineTickMs == 0L) ? 0.008 : Math.Max(0.001, Math.Min(0.05, (now - _lastLineTickMs) / 1000.0));
			_lastLineTickMs = now;
			bool active = false;
			if (LineAnimForce < 0f && _linePulseTicks != long.MinValue && (now - _linePulseTicks) <= 1100) active = true;
			float dx = LinePointerTargetX - _lpX;
			float dy = LinePointerTargetY - _lpY;
			if (Math.Abs(dx) + Math.Abs(dy) > 0.002f)
			{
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
			}
			finally
			{
				g.Restore(st);
			}
		}


		public static void PaintBackdrop(Graphics g, int w, int h, bool watermark)
		{
			// 壁纸按物理尺寸 1:1 缓存，逻辑坐标绘制（调用方 g 已 ScaleTransform(K,K)）
			EnsureBackdrop((int)(w * K), (int)(h * K), 0);
			if (_backdrop != null) g.DrawImage(_backdrop, 0, 0, w, h);
			else g.Clear(Bg);
			DrawLineArt(g, w, h);
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (var path = RoundRect(new Rectangle(0, 0, w - 1, h - 1), 24))
			using (var pen = new Pen(Color.FromArgb(41, GlassEdge), 1f))
				g.DrawPath(pen, path);
		}

		/// <summary>V3 玻璃面：背景取样 + 深蓝渐变遮罩 + 顶部内高光 + 冷白描边。</summary>
		public static void PaintGlass(Graphics g, Control owner, Rectangle rect, int radius,
			Color overlay, int overlayAlpha, Color borderColor, DashStyle dash, bool glow, bool clipSlice = false)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			Rectangle src = rect;
			if (_backdrop != null && owner != null)
			{
				try
				{
					var form = owner.FindForm();
					if (form != null && form.IsHandleCreated)
					{
						var abs = form.PointToClient(owner.PointToScreen(Point.Empty));
						src = new Rectangle(abs.X + rect.X, abs.Y + rect.Y, rect.Width, rect.Height);
					}
				}
				catch
				{
					src = rect;
				}
			}

			using (var path = RoundRect(rect, radius))
			{
				if (_backdrop != null)
				{
					if (clipSlice)
					{
						var state = g.Save();
						g.SetClip(path);
						g.DrawImage(_backdrop, rect, src, GraphicsUnit.Pixel);
						g.Restore(state);
					}
					else
					{
						g.DrawImage(_backdrop, rect, src, GraphicsUnit.Pixel);
					}
				}
				using (var ob = new LinearGradientBrush(rect, Color.FromArgb(overlayAlpha, overlay), Color.FromArgb(Math.Max(10, overlayAlpha * 42 / 100), overlay), LinearGradientMode.Vertical))
					g.FillPath(ob, path);
				if (rect.Height > 14)
				{
					var sh = new Rectangle(rect.X, rect.Y, rect.Width, Math.Max(10, rect.Height * 3 / 5));
					var state = g.Save();
					g.SetClip(path);
					using (var sb = new LinearGradientBrush(sh, Color.FromArgb(16, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
						g.FillRectangle(sb, sh);
					g.Restore(state);
				}
				using (var pen = new Pen(borderColor, 1f))
				{
					pen.DashStyle = dash;
					g.DrawPath(pen, path);
				}
				if (glow)
				{
					var gr = new Rectangle(rect.X - 2, rect.Y - 2, rect.Width + 4, rect.Height + 4);
					using (var gp = RoundRect(gr, radius + 2))
					using (var gpen = new Pen(Color.FromArgb(64, 96, 156, 255), 2f))
						g.DrawPath(gpen, gp);
				}
			}
		}

		/// <summary>V3 主按钮：垂直蓝渐变 #9BC8FF→#5A91ED + 顶部内高光 + 柔和蓝阴影。</summary>
		public static void PaintCta(Graphics g, Rectangle rect, int radius, bool hover, bool down, bool enabled)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			int rad = Math.Min(radius, rect.Height / 2);
			using (var path = RoundRect(rect, rad))
			{
				if (!enabled)
				{
					using (var db = new SolidBrush(Color.FromArgb(70, 38, 46, 60)))
						g.FillPath(db, path);
					using (var dp = new Pen(Color.FromArgb(38, 255, 255, 255), 1f))
						g.DrawPath(dp, path);
					return;
				}
				if (hover && !down)
				{
					var gr = Rectangle.Inflate(rect, 2, 2);
					using (var gp = RoundRect(gr, rad + 2))
					using (var glow2 = new Pen(Color.FromArgb(56, 190, 196, 208), 2.5f))
						g.DrawPath(glow2, gp);
				}
				ColorBlend cb = new ColorBlend(4);
				cb.Positions = new float[4] { 0f, 0.42f, 0.78f, 1f };
				if (down) { cb.Colors = new Color[4] { Color.FromArgb(32, 255, 255, 255), Color.FromArgb(20, 255, 255, 255), Color.FromArgb(14, 255, 255, 255), Color.FromArgb(22, 255, 255, 255) }; }
				else if (hover) { cb.Colors = new Color[4] { Color.FromArgb(88, 255, 255, 255), Color.FromArgb(52, 255, 255, 255), Color.FromArgb(36, 255, 255, 255), Color.FromArgb(62, 255, 255, 255) }; }
				else { cb.Colors = new Color[4] { Color.FromArgb(54, 255, 255, 255), Color.FromArgb(32, 255, 255, 255), Color.FromArgb(22, 255, 255, 255), Color.FromArgb(40, 255, 255, 255) }; }
				using (var br = new LinearGradientBrush(rect, Color.White, Color.White, LinearGradientMode.Vertical))
				{
					br.InterpolationColors = cb;
					g.FillPath(br, path);
				}
				var hi = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, Math.Max(8, rect.Height * 2 / 5));
				var state = g.Save();
				g.SetClip(path);
				using (var hb = new LinearGradientBrush(hi, Color.FromArgb(down ? 16 : (hover ? 42 : 30), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
					g.FillRectangle(hb, hi);
				g.Restore(state);
				using (var edge = new Pen(Color.FromArgb(down ? 55 : (hover ? 175 : 108), 255, 255, 255), 1.15f))
					g.DrawPath(edge, path);
			}
		}

		/// <summary>V3 幽灵按钮：半透明白底 + 内描边 + 顶部内高光。</summary>
		public static void PaintGhost(Graphics g, Rectangle rect, int radius, bool hover, bool down, bool enabled)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			int rad = Math.Min(radius, rect.Height / 2);
			using (var path = RoundRect(rect, rad))
			{
				int a = down ? 26 : (hover ? 32 : 14);
				using (var b = new SolidBrush(Color.FromArgb(a, 255, 255, 255)))
					g.FillPath(b, path);
				using (var pen = new Pen(Color.FromArgb(hover ? 60 : 23, 255, 255, 255), 1f))
					g.DrawPath(pen, path);
				var hi = new Rectangle(rect.X, rect.Y, rect.Width, Math.Max(6, rect.Height / 3));
				var state = g.Save();
				g.SetClip(path);
				using (var hb = new LinearGradientBrush(hi, Color.FromArgb(down ? 8 : 22, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
					g.FillRectangle(hb, hi);
				g.Restore(state);
			}
		}

		// ===== 矢量图标 =====
		public static void DrawCheck(Graphics g, RectangleF r, Color color, float width)
		{
			using (var p = new Pen(color, width))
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

		public static void DrawHeadset(Graphics g, RectangleF r, Color color, float width)
		{
			using (var p = new Pen(color, width))
			{
				p.StartCap = LineCap.Round;
				p.EndCap = LineCap.Round;
				p.LineJoin = LineJoin.Round;
				float u = r.Width / 24f;
				g.DrawArc(p, r.X + 2f * u, r.Y + 2f * u, 20f * u, 13f * u, 200f, 140f);
				g.DrawLine(p, r.X + 4f * u, r.Y + 13f * u, r.X + 4f * u, r.Y + 17f * u);
				g.DrawLine(p, r.X + 20f * u, r.Y + 13f * u, r.X + 20f * u, r.Y + 17f * u);
				using (var cup = RoundRectF(new RectangleF(r.X + 1.5f * u, r.Y + 16f * u, 6f * u, 6f * u), 2.2f * u))
					g.DrawPath(p, cup);
				using (var cup2 = RoundRectF(new RectangleF(r.X + 16.5f * u, r.Y + 16f * u, 6f * u, 6f * u), 2.2f * u))
					g.DrawPath(p, cup2);
				g.DrawArc(p, r.X + 19f * u, r.Y + 18.6f * u, 4.4f * u, 4.4f * u, 300f, 110f);
			}
		}

		public static void DrawLogoMark(Graphics g, Rectangle r)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (var halo = new SolidBrush(Color.FromArgb(30, 200, 207, 217)))
				g.FillEllipse(halo, r.X - 6, r.Y - 6, r.Width + 12, r.Height + 12);
			using (var plate = RoundRect(r, Math.Max(6, r.Width / 4)))
			{
				using (var pb = new SolidBrush(Color.FromArgb(14, 255, 255, 255)))
					g.FillPath(pb, plate);
				using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
					g.DrawPath(pen, plate);
			}
			var img = LogoImage;
			if (img == null) return;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			int pad = Math.Max(2, r.Width / 12);
			var dst = new Rectangle(r.X + pad, r.Y + pad, r.Width - pad * 2, r.Height - pad * 2);
			g.DrawImage(img, dst);
		}

		// ===== 兼容旧脚本的附加成员（V3 视觉下仍可用） =====
		public static Font Num(float size)
		{
			return new Font("Bahnschrift SemiBold", size * 4f / 3f, FontStyle.Regular, GraphicsUnit.Pixel);
		}

		public static Brush MetalBrush(RectangleF rect)
		{
			var lb = new LinearGradientBrush(rect, Color.White, Color.FromArgb(232, 237, 245), LinearGradientMode.Vertical);
			lb.InterpolationColors = new ColorBlend(4)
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
			return lb;
		}

		public static void PaintBackdropSlice(Graphics g, Control owner, Rectangle rect)
		{
			Rectangle src = rect;
			if (_backdrop != null && owner != null)
			{
				try
				{
					var form = owner.FindForm();
					if (form != null && form.IsHandleCreated)
					{
						var abs = form.PointToClient(owner.PointToScreen(Point.Empty));
						src = new Rectangle(abs.X + rect.X, abs.Y + rect.Y, rect.Width, rect.Height);
					}
				}
				catch
				{
					src = rect;
				}
			}
			if (_backdrop != null)
				g.DrawImage(_backdrop, rect, src, GraphicsUnit.Pixel);
		}

		public static void PaintGlassCard(Graphics g, Control owner, Rectangle rect, int radius, float darken)
		{
			PaintGlass(g, owner, rect, radius, Card, (int)(255 * darken), Color.FromArgb(34, 255, 255, 255), DashStyle.Solid, false);
		}

		// ===== V4 Flow Deck 原语 =====

		/// <summary>V4 玻璃卡：160° 渐变 + 顶部内高光（可选柔影），无外描边。</summary>
		public static void PaintDeckGlass(Graphics g, Rectangle rect, int radius, Color topColor, Color bottomColor, int topAlpha, int bottomAlpha, bool insetHighlight, bool shadow)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			if (shadow)
			{
				var sh = new Rectangle(rect.X, rect.Y + 12, rect.Width, rect.Height);
				using (var sp = RoundRect(sh, radius))
				using (var pen = new Pen(Color.FromArgb(38, 0, 0, 0), 16f))
					g.DrawPath(pen, sp);
			}
			using (var path = RoundRect(rect, radius))
			{
				// CSS linear-gradient(160deg, top, bottom)：方向向量 (sin160°, -cos160°) ≈ (.342, .940)
				float len = Math.Max(rect.Width, rect.Height) * 1.25f;
				float cx = rect.X + rect.Width / 2f;
				float cy = rect.Y + rect.Height / 2f;
				var start = new PointF(cx - 0.342f * len / 2f, cy - 0.940f * len / 2f);
				var end = new PointF(cx + 0.342f * len / 2f, cy + 0.940f * len / 2f);
				using (var br = new LinearGradientBrush(start, end, Color.FromArgb(topAlpha, topColor), Color.FromArgb(bottomAlpha, bottomColor)))
					g.FillPath(br, path);
				if (insetHighlight)
				{
					using (var hi = new Pen(Color.FromArgb(20, 255, 255, 255), 1f))
						g.DrawLine(hi, rect.X + radius, rect.Y + 0.5f, rect.Right - radius, rect.Y + 0.5f);
				}
			}
		}

		/// <summary>V4 胶囊徽章（校验通过 / 等待载入 等）。</summary>
		public static void DrawCapsule(Graphics g, RectangleF r, string text, Font f, Color textColor, Color bgColor, Color ringColor)
		{
			using (var cp = RoundRectF(r, r.Height / 2f))
			{
				using (var cb = new SolidBrush(bgColor))
					g.FillPath(cb, cp);
				if (ringColor.A > 0)
				{
					using (var cpen = new Pen(ringColor, 1f))
						g.DrawPath(cpen, cp);
				}
			}
			using (var tb = new SolidBrush(textColor))
			{
				var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
				g.DrawString(text, f, tb, r, sf);
				sf.Dispose();
			}
		}

		/// <summary>V4 加密包图标（pkg-ic 六面体盒）。</summary>
		public static void DrawPackageIcon(Graphics g, RectangleF r, Color color, float width)
		{
			using (var p = new Pen(color, width))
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
			using (var p = new Pen(color, width))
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
			using (var p = new Pen(color, width))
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
			using (var lb = new LinearGradientBrush(r, color, Color.FromArgb(0, color), LinearGradientMode.Horizontal))
				g.FillRectangle(lb, r);
		}
	}

	/// <summary>自绘圆角按钮（V3：主按钮胶囊渐变 / 幽灵玻璃）。</summary>
	public class RButton : Button
	{
		public bool Primary;
		public int Radius = 10;

		private bool _hover;
		private bool _down;

		public RButton()
		{
			FlatStyle = FlatStyle.Flat;
			FlatAppearance.BorderSize = 0;
			UseVisualStyleBackColor = false;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			Cursor = Cursors.Hand;
			Font = UiTheme.Semi(10.5f);
			ForeColor = UiTheme.TextMain;
		}

		protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
		protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
		protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } }
		protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }
		protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			var rect = new Rectangle(0, 0, Width - 1, Height - 1);
			UiTheme.PaintBackdropSlice(g, this, new Rectangle(0, 0, Width, Height));
			Color text;
			if (Primary)
			{
				UiTheme.PaintCta(g, rect, Math.Max(10, Radius), _hover, _down, Enabled);
				text = Enabled ? Color.White : UiTheme.TextFaint;
			}
			else
			{
				UiTheme.PaintGhost(g, rect, Math.Max(8, Radius), _hover, _down, Enabled);
				text = Enabled ? UiTheme.TextMain : UiTheme.TextFaint;
			}
			var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
			using (var b = new SolidBrush(text))
				g.DrawString(Text, Font, b, new RectangleF(0, 1, Width, Height), sf);
		}
	}

	/// <summary>状态指示灯。</summary>
	public class StatusDot : Control
	{
		private Color _color = UiTheme.TextDim;

		public Color DotColor
		{
			get { return _color; }
			set { _color = value; Invalidate(); }
		}

		public StatusDot()
		{
			Size = new Size(10, 10);
			SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (var glowB = new SolidBrush(Color.FromArgb(55, _color.R, _color.G, _color.B)))
				g.FillEllipse(glowB, 0, 0, Width, Height);
			using (var ring = new Pen(Color.FromArgb(120, _color.R, _color.G, _color.B), 1f))
				g.DrawEllipse(ring, 1f, 1f, Width - 3, Height - 3);
			using (var b = new SolidBrush(_color))
				g.FillEllipse(b, 3f, 3f, Width - 7, Height - 7);
		}
	}

	/// <summary>自绘玻璃复选框。</summary>
	public class ToggleBox : Control
	{
		public event EventHandler CheckedChanged;
		private bool _checked;
		private bool _hover;
		private bool _down;

		public string OptionName;
		public bool Checked
		{
			get { return _checked; }
			set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
		}

		public ToggleBox()
		{
			SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
			Cursor = Cursors.Hand;
			Font = UiTheme.Reg(9.5f);
			ForeColor = UiTheme.TextMain;
			Height = 28;
		}

		protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
		protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
		protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _down = true; Capture = true; Invalidate(); } }
		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			if (e.Button == MouseButtons.Left)
			{
				Capture = false;
				if (_down)
				{
					_down = false;
					if (ClientRectangle.Contains(e.Location))
						Checked = !Checked;
					Invalidate();
				}
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			if (Enabled && (_hover || _down))
			{
				using (var hp = UiTheme.RoundRect(new Rectangle(0, 2, Width - 1, Height - 4), 8))
				using (var hb = new SolidBrush(Color.FromArgb(_down ? 26 : 15, 255, 255, 255)))
					g.FillPath(hb, hp);
			}
			var box = new Rectangle(1, (Height - 17) / 2, 17, 17);
			Color border = !Enabled ? Color.FromArgb(40, 42, 48)
				: (_checked || _hover ? UiTheme.AccentHover : Color.FromArgb(90, 255, 255, 255));
			using (var path = UiTheme.RoundRect(box, 5))
			{
				using (var b = new SolidBrush(_checked ? UiTheme.Accent : Color.FromArgb(24, 28, 36)))
					g.FillPath(b, path);
				using (var p = new Pen(border, 1.2f))
					g.DrawPath(p, path);
			}
			if (_checked)
			{
				using (var p = new Pen(Color.White, 2f))
				{
					p.StartCap = LineCap.Round;
					p.EndCap = LineCap.Round;
					p.LineJoin = LineJoin.Round;
					g.DrawLines(p, new[]
					{
						new Point(box.X + 3, box.Y + 9),
						new Point(box.X + 7, box.Y + 13),
						new Point(box.X + 14, box.Y + 4)
					});
				}
			}
			Color tc = Enabled ? ForeColor : Color.FromArgb(84, 82, 78);
			TextRenderer.DrawText(g, Text, Font, new Rectangle(26, 0, Width - 28, Height), tc,
				TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
		}
	}

	/// <summary>自绘玻璃单选框。</summary>
	public class ToggleRadio : Control
	{
		public event EventHandler CheckedChanged;
		private bool _checked;
		private bool _hover;
		private bool _down;

		public string OptionName;
		public bool Checked
		{
			get { return _checked; }
			set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
		}

		public ToggleRadio()
		{
			SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
			Cursor = Cursors.Hand;
			Font = UiTheme.Reg(9.5f);
			ForeColor = UiTheme.TextMain;
			Height = 28;
		}

		protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
		protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
		protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _down = true; Capture = true; Invalidate(); } }
		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			if (e.Button != MouseButtons.Left) return;
			Capture = false;
			_down = false;
			Invalidate();
			if (!ClientRectangle.Contains(e.Location)) return;
			if (!_checked)
			{
				foreach (Control c in Parent.Controls)
				{
					var other = c as ToggleRadio;
					if (other != null && other != this && other.Checked)
						other.Checked = false;
				}
				Checked = true;
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			var circle = new Rectangle(1, (Height - 17) / 2, 17, 17);
			Color border = !Enabled ? Color.FromArgb(40, 42, 48)
				: (_checked || _hover ? UiTheme.AccentHover : Color.FromArgb(90, 255, 255, 255));
			using (var b = new SolidBrush(_checked ? UiTheme.Accent : Color.FromArgb(24, 28, 36)))
				g.FillEllipse(b, circle);
			using (var p = new Pen(border, 1.2f))
				g.DrawEllipse(p, circle);
			if (_checked)
			{
				using (var b = new SolidBrush(Color.White))
					g.FillEllipse(b, circle.X + 5, circle.Y + 5, 7, 7);
			}
			Color tc = Enabled ? ForeColor : Color.FromArgb(84, 82, 78);
			TextRenderer.DrawText(g, Text, Font, new Rectangle(26, 0, Width - 28, Height), tc,
				TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
		}
	}

	/// <summary>磨砂玻璃面板。</summary>
	public class GlassPanel : Panel
	{
		public int Radius = 10;
		public float Darken = 0.45f;
		public Color GlassBorder = Color.FromArgb(52, 255, 255, 255);
		public DashStyle BorderDash = DashStyle.Solid;
		public bool BorderGlow;

		public GlassPanel()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			var rect = new Rectangle(0, 0, Width, Height);
			UiTheme.PaintGlass(e.Graphics, this, rect, Radius, UiTheme.Card, (int)(255 * Darken), GlassBorder, BorderDash, BorderGlow);
		}
	}

	/// <summary>背景面板。</summary>
	public class BackdropPanel : Panel
	{
		public BackdropPanel()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			UiTheme.PaintBackdropSlice(e.Graphics, this, new Rectangle(0, 0, Width, Height));
		}
	}

	/// <summary>元信息卡片。</summary>
	public class MetaCard : Panel
	{
		public MetaCard()
		{
			SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			BackColor = Color.Transparent;
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			var rect = new Rectangle(0, 0, Width, Height);
			UiTheme.PaintGlassCard(e.Graphics, this, rect, 14, 0.48f);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			var bar = new Rectangle(0, 14, 3, Height - 28);
			using (var bp = UiTheme.RoundRect(bar, 2))
			using (var b = new SolidBrush(UiTheme.Accent)) g.FillPath(b, bp);
		}
	}

	/// <summary>自绘玻璃滚动条。</summary>
	public class GlassScrollbar : Control
	{
		public event Action<int> ValueChanged;

		private int _total = 1;
		private int _view = 1;
		private int _value;
		private bool _drag;
		private bool _hover;
		private int _dragStart;
		private int _dragValue;

		public int Value
		{
			get { return _value; }
			set
			{
				int max = Math.Max(0, _total - _view);
				int v = Math.Max(0, Math.Min(max, value));
				if (v != _value)
				{
					_value = v;
					Invalidate();
					if (ValueChanged != null) ValueChanged(_value);
				}
			}
		}

		public GlassScrollbar()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
			Width = 14;
			Cursor = Cursors.Hand;
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			UiTheme.PaintBackdropSlice(e.Graphics, this, new Rectangle(0, 0, Width, Height));
		}

		public int Total { get { return _total; } }
		public int ViewSize { get { return _view; } }

		public void SetRange(int total, int view)
		{
			_total = Math.Max(total, view);
			_view = view;
			if (_value > _total - _view) _value = Math.Max(0, _total - _view);
			Invalidate();
		}

		public void HandleWheel(int delta)
		{
			Value = _value - delta * 3 / 4;
		}

		private Rectangle ThumbRect()
		{
			int arrowH = 22;
			var track = new Rectangle(2, arrowH, Width - 5, Height - arrowH * 2);
			float ratio = _view / (float)_total;
			if (ratio > 1f) ratio = 1f;
			int thumbH = Math.Max(36, (int)(track.Height * ratio));
			int usable = track.Height - thumbH;
			int maxScroll = Math.Max(1, _total - _view);
			int ty = track.Y + (int)((_value / (float)maxScroll) * usable);
			return new Rectangle(track.X, ty, track.Width, thumbH);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			int arrowH = 22;
			var track = new Rectangle(2, arrowH, Width - 5, Height - arrowH * 2);
			UiTheme.PaintGlass(g, this, track, 7, Color.FromArgb(10, 12, 18), 155, Color.FromArgb(40, 255, 255, 255), DashStyle.Solid, false);
			var up = new Rectangle(2, 1, Width - 5, arrowH - 2);
			var down = new Rectangle(2, Height - arrowH + 1, Width - 5, arrowH - 2);
			UiTheme.PaintGlass(g, this, up, 6, Color.FromArgb(10, 12, 18), 155, Color.FromArgb(40, 255, 255, 255), DashStyle.Solid, false);
			UiTheme.PaintGlass(g, this, down, 6, Color.FromArgb(10, 12, 18), 155, Color.FromArgb(40, 255, 255, 255), DashStyle.Solid, false);
			using (var pen = new Pen(Color.FromArgb(150, 255, 255, 255), 1.6f))
			{
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				int cux = up.X + up.Width / 2;
				g.DrawLine(pen, cux - 4, up.Y + up.Height / 2 + 2, cux, up.Y + up.Height / 2 - 2);
				g.DrawLine(pen, cux + 4, up.Y + up.Height / 2 + 2, cux, up.Y + up.Height / 2 - 2);
				int cdx = down.X + down.Width / 2;
				g.DrawLine(pen, cdx - 4, down.Y + down.Height / 2 - 2, cdx, down.Y + down.Height / 2 + 2);
				g.DrawLine(pen, cdx + 4, down.Y + down.Height / 2 - 2, cdx, down.Y + down.Height / 2 + 2);
			}
			var thumb = ThumbRect();
			UiTheme.PaintGlass(g, this, thumb, 6, UiTheme.Accent, _hover || _drag ? 175 : 130, Color.FromArgb(120, 255, 255, 255), DashStyle.Solid, false);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			base.OnMouseDown(e);
			if (e.Button != MouseButtons.Left) return;
			int arrowH = 22;
			if (e.Y < arrowH) { Value = _value - 48; return; }
			if (e.Y > Height - arrowH) { Value = _value + 48; return; }
			var thumb = ThumbRect();
			if (thumb.Contains(e.Location))
			{
				_drag = true;
				_dragStart = e.Y;
				_dragValue = _value;
			}
			else
			{
				float ratio = (e.Y - (arrowH + 2) - thumb.Height / 2f) / Math.Max(1, Height - arrowH * 2 - 4 - thumb.Height);
				Value = (int)(ratio * (_total - _view));
			}
			Invalidate();
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			if (_drag)
			{
				int arrowH = 22;
				var track = new Rectangle(2, arrowH + 2, Width - 5, Height - arrowH * 2 - 4);
				int usable = Math.Max(1, track.Height - ThumbRect().Height);
				int maxScroll = Math.Max(1, _total - _view);
				int nv = _dragValue + (int)((e.Y - _dragStart) * (maxScroll / (float)usable));
				Value = nv;
			}
			else
			{
				bool h = ThumbRect().Contains(e.Location);
				if (h != _hover) { _hover = h; Invalidate(); }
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
}
