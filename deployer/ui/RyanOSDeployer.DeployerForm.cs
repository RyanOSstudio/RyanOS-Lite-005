using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Win32;
using RyanUI;

namespace RyanOSDeployer
{
	/// <summary>
	/// RyanOS 部署器主窗口（V3 高保真 UI）：
	/// 1200×750 无边框圆角窗口，丝绸壁纸 + 左侧压暗背景，
	/// welcome / progress / done / error 四个视图单一 Form 内切换。
	/// 业务逻辑（.ryan 载入校验、选项解析、payload 释放、引擎拉起与进度解析）保持不变。
	/// </summary>
	public class DeployerForm : Form
	{
		// ==================== 硬件检测（业务逻辑，保持原样） ====================
		private static class HwDetect
		{
			public static string FormType()
			{
				try
				{
					using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT PCSystemType FROM Win32_ComputerSystem"))
					{
						foreach (ManagementObject item in managementObjectSearcher.Get())
						{
							if (Convert.ToInt32(item["PCSystemType"]) == 2)
							{
								return "form-laptop";
							}
						}
					}
					using ManagementObjectSearcher managementObjectSearcher2 = new ManagementObjectSearcher("SELECT BatteryStatus FROM Win32_Battery");
					using ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator2 = managementObjectSearcher2.Get().GetEnumerator();
					if (managementObjectEnumerator2.MoveNext())
					{
						_ = (ManagementObject)managementObjectEnumerator2.Current;
						return "form-laptop";
					}
				}
				catch
				{
				}
				return "form-desktop";
			}

			public static string CpuType()
			{
				try
				{
					using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Manufacturer, NumberOfCores, NumberOfLogicalProcessors, Name FROM Win32_Processor");
					foreach (ManagementObject item in managementObjectSearcher.Get())
					{
						string text = (item["Manufacturer"] ?? "").ToString().ToLowerInvariant();
						if (text.Contains("intel") || text.Contains("genuineintel"))
						{
							int num = Convert.ToInt32(item["NumberOfCores"] ?? ((object)1));
							int num2 = Convert.ToInt32(item["NumberOfLogicalProcessors"] ?? ((object)num));
							string text2 = (item["Name"] ?? "").ToString();
							if (num > 0 && num2 > 0 && (double)num2 / (double)num < 1.9)
							{
								return "cpu-intel-hybrid";
							}
							if (text2.Contains("Ultra") || text2.Contains("12th") || text2.Contains("13th") || text2.Contains("14th") || text2.Contains("15th"))
							{
								return "cpu-intel-hybrid";
							}
							return "cpu-intel-big";
						}
						if (text.Contains("amd") || text.Contains("authenticamd"))
						{
							return "cpu-amd";
						}
					}
				}
				catch
				{
				}
				return "cpu-intel-big";
			}

			public static string GpuType()
			{
				try
				{
					using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
					{
						foreach (ManagementObject item in managementObjectSearcher.Get())
						{
							string text = (item["Name"] ?? "").ToString().ToLowerInvariant();
							if (text.Contains("nvidia") || text.Contains("geforce") || text.Contains("rtx") || text.Contains("gtx"))
							{
								return "gpu-nvidia";
							}
							if (text.Contains("amd") || text.Contains("radeon"))
							{
								return "gpu-amd";
							}
						}
					}
					using ManagementObjectSearcher managementObjectSearcher2 = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
					foreach (ManagementObject item2 in managementObjectSearcher2.Get())
					{
						if ((item2["Name"] ?? "").ToString().ToLowerInvariant().Contains("intel"))
						{
							return "gpu-intel";
						}
					}
				}
				catch
				{
				}
				return "gpu-intel";
			}
		}

		// ==================== 视图 ====================
		private enum View
		{
			Welcome,
			Progress,
			Done,
			Error
		}

		private const int WinW = 1200;
		private const int WinH = 750;

		// ==================== V4 字体（px * 0.75 = pt） ====================
		private static readonly Font FMeta = UiTheme.Display(7.1f, true);          // 9.5px
		private static readonly Font FClock = UiTheme.Display(7.8f, true);         // 10.4px 版本/日期时钟
		private static readonly Font FEyebrow = UiTheme.Display(7.8f, true);        // 10.5px
		private static readonly Font FTitle = UiTheme.Semi(23.25f);                 // 31px
		private static readonly Font FTitleProgress = UiTheme.Semi(21.75f);         // 29px
		private static readonly Font FTitleDone = UiTheme.Semi(36f);                // 48px
		private static readonly Font FDesc = UiTheme.Reg(9.4f);                     // 12.5px
		private static readonly Font FTip = UiTheme.Reg(8.9f);                      // 11.9px
		private static readonly Font FNotice = UiTheme.Reg(8.5f);                   // 11.3px
		private static readonly Font FCardTitle = UiTheme.Semi(12f);                // 16px
		private static readonly Font FCardTitle2 = UiTheme.Semi(13.5f);             // 18px
		private static readonly Font FFlowEn = UiTheme.Display(7.1f, true);         // 9.5px
		private static readonly Font FFlowName = UiTheme.Semi(9.6f);                // 12.8px
		private static readonly Font FFlowSub = UiTheme.Reg(8.1f);                  // 10.8px
		private static readonly Font FFlowFoot = UiTheme.Reg(8.5f);                 // 11.3px
		private static readonly Font FBtn = UiTheme.Semi(9.75f);                    // 13px
		private static readonly Font FTextAction = UiTheme.Semi(9.3f);               // 12.4px
		private static readonly Font FPercent = UiTheme.Display(88.5f, true);       // 118px
		private static readonly Font FWaveMeta = UiTheme.Display(7.1f, true);       // 9.5px
		private static readonly Font FChip = UiTheme.Semi(8.3f);                    // 11.1px bold
		private static readonly Font FPkgName = UiTheme.Semi(9.6f);                 // 12.8px
		private static readonly Font FPkgSmall = UiTheme.Reg(8.1f);                 // 10.8px
		private static readonly Font FPkgState = UiTheme.Semi(8.0f);                // 10.7px bold
		private static readonly Font FPerson = UiTheme.Semi(9f);                    // 12px
		private static readonly Font FPersonSub = UiTheme.Reg(7.8f);                // 10.5px

		// ==================== V4 统一布局矩形表 ====================
		// 绘制、Hover、MouseDown、MouseUp、HotRects() 一律引用本组常量，禁止散落魔法数字。
		private static readonly Rectangle BtnMin = new Rectangle(1104, 20, 30, 30);
		private static readonly Rectangle BtnClose = new Rectangle(1142, 20, 30, 30);
		private static readonly Rectangle BtnStart = new Rectangle(64, 520, 130, 46);
		private static readonly Rectangle BtnGuide = new Rectangle(215, 520, 170, 46);
		private static readonly Rectangle PkgDeck = new Rectangle(64, 389, 500, 72);
		private static readonly Rectangle BtnReboot = new Rectangle(64, 505, 148, 46);
		private static readonly Rectangle BtnLater = new Rectangle(215, 505, 190, 46);
		private static readonly Rectangle AvZw = new Rectangle(863, 361, 84, 84);
		private static readonly Rectangle AvYy = new Rectangle(995, 361, 84, 84);
		private DateTime _restartAt = DateTime.MaxValue;
		private bool _restartScheduled;
		private Image _av1Img;
		private Image _av2Img;
		private static readonly Rectangle BtnErrorClose = new Rectangle(64, 448, 170, 46);

		// ==================== 业务字段（与原实现一致） ====================
		private string _title = "RyanOS Deployer";

		private string _version = "1.0开发版";

		private string _extension = ".ryan";

		private string _engineExe = "RyanOS 引擎.exe";

		private string _packagePath;

		private string _playbookName = "";

		private string _playbookVersion = "";

		private string _playbookUser = "";

		private string _playbookDesc = "";

		private int _fileCount;

		private List<FeaturePageModel> _pages = new List<FeaturePageModel>();

		private int _percent;

		private bool _running;

		private bool _finished;

		private Process _engine;



		private Point _dragPoint;

		private bool _dragging;

		private System.Windows.Forms.Timer _animTimer;
		private System.Windows.Forms.Timer _clockTimer;
		private string _clockText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
		private const string AppVersion = "1.0.0";

		private int _animTick;

		private readonly List<string> _engineTail = new List<string>();

		private string EngineDir => Program.PayloadDir ?? AppDomain.CurrentDomain.BaseDirectory;

		private string EnginePath => Path.Combine(EngineDir, _engineExe);

		private static string RunLogPath => Path.Combine(Path.GetDirectoryName(Application.ExecutablePath) ?? AppDomain.CurrentDomain.BaseDirectory, "deployer-run.log");

		// ==================== V3 UI 状态 ====================
		private View _view = View.Welcome;

		private string _pkgLabel = "";            // 如 "RYANOS LITE 005"

		private string _status = "就绪";

		private Color _statusColor = UiTheme.TextDim;

		private float _displayPercent;
		private DateTime _doneHoldAt = DateTime.MinValue;

		private string _stageEn = "INITIALIZING";

		private string _stageCn = "正在初始化";

		private string _stageDesc = "正在校验部署包与释放加密资源，请稍候。";

		private string _errTitle = "";

		private string _errHint = "";

		private DateTime _lastEngineLine = DateTime.Now;

		private bool _hadMatch;

		private int _hotIndex = -1;

		// ==================== DPI 缩放（96dpi 基准，K = DeviceDpi/96） ====================
		private readonly float _k = 1f;

		/// <summary>物理鼠标坐标 → 逻辑坐标（最大化时减去居中偏移）。</summary>
		private Point Logical(Point p)
		{
			return new Point((int)Math.Round(p.X / _k), (int)Math.Round(p.Y / _k));
		}

		private static string ApplyHardwareDefaults(FeaturePageModel page)
		{
			try
			{
				HashSet<string> hashSet = new HashSet<string>();
				foreach (OptionModel option in page.Options)
				{
					if (!string.IsNullOrEmpty(option.Name))
					{
						hashSet.Add(option.Name);
					}
				}
				if (hashSet.Contains("form-laptop") || hashSet.Contains("form-desktop"))
				{
					return HwDetect.FormType();
				}
				if (hashSet.Contains("cpu-intel-big") || hashSet.Contains("cpu-intel-hybrid") || hashSet.Contains("cpu-amd"))
				{
					return HwDetect.CpuType();
				}
				if (hashSet.Contains("gpu-nvidia") || hashSet.Contains("gpu-amd") || hashSet.Contains("gpu-intel"))
				{
					return HwDetect.GpuType();
				}
			}
			catch
			{
			}
			return page.DefaultOption;
		}

		public DeployerForm()
		{
			LoadConfig();
			Text = _title;
			// DPI：物理尺寸 = 逻辑 × K；AutoScaleMode.None 阻止字体自动缩放
			float k = UiTheme.GetScale(this);
			_k = k;
			UiTheme.K = k;
			AutoScaleMode = AutoScaleMode.None;
			base.ClientSize = new Size(UiTheme.Sc(WinW), UiTheme.Sc(WinH));
			base.FormBorderStyle = FormBorderStyle.None;
			base.StartPosition = FormStartPosition.CenterScreen;
			base.MaximumSize = new Size(UiTheme.Sc(WinW), UiTheme.Sc(WinH));
			base.MinimumSize = new Size(UiTheme.Sc(WinW), UiTheme.Sc(WinH));
			BackColor = UiTheme.Bg;
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			AllowDrop = false; // 用 WM_DROPFILES（管理员进程 OLE 拖放被 UIPI 拦）——见 OnHandleCreated/WndProc
			KeyPreview = true;
			Font = UiTheme.Reg(9f);
			base.Icon = null;
			try
			{
				base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			}
			catch
			{
			}
		try { _av1Img = UiTheme.LoadResourceImage("RyanOS.av1"); _av2Img = UiTheme.LoadResourceImage("RyanOS.av2"); } catch { }
		_animTimer = new System.Windows.Forms.Timer
			{
				Interval = 16
			};
			_animTimer.Tick += delegate
			{
				OnAnimTick();
			};
			_clockTimer = new System.Windows.Forms.Timer
			{
				Interval = 500
			};
			_clockTimer.Tick += delegate
			{
				try
				{
					if (IsDisposed) { _clockTimer.Stop(); return; }
					string s = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
					if (s != _clockText) { _clockText = s; Invalidate(); }
				}
				catch { }
			};
			_clockTimer.Start();
			base.DragEnter += delegate(object s, DragEventArgs e)
			{
				if (e.Data.GetDataPresent(DataFormats.FileDrop))
				{
					e.Effect = DragDropEffects.Copy;
				}
			};
			base.DragDrop += delegate(object s, DragEventArgs e)
			{
				string[] array = (string[])e.Data.GetData(DataFormats.FileDrop);
				if (array != null && array.Length > 0)
				{
					LoadPackage(array[0]);
				}
			};
			base.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Escape && !_running)
				{
					Close();
				}
			};
			base.MouseDown += delegate(object s, MouseEventArgs e)
			{
				OnFormMouseDown(e);
			};
			base.MouseMove += delegate(object s, MouseEventArgs e)
			{
				OnFormMouseMove(e);
			};
			base.MouseUp += delegate(object s, MouseEventArgs e)
			{
				OnFormMouseUp(e);
			};
			base.MouseLeave += delegate
			{
				if (_hotIndex != -1)
				{
					_hotIndex = -1;
					Invalidate();
				}
				Cursor = Cursors.Default;
			};
			base.MouseDoubleClick += delegate(object s, MouseEventArgs e)
			{
				// 双击选择剧本只认部署包框（PkgDeck）内；其他空白处不弹
				if (_view == View.Welcome && !_running && PkgDeck.Contains(Logical(e.Location)))
				{
					Browse();
				}
			};
			base.FormClosing += delegate(object s, FormClosingEventArgs e)
			{
				if (_running)
				{
					e.Cancel = true;
					MessageBox.Show(this, "部署正在进行，请等待结束。", _title);
					return;
				}
				if (_restartScheduled)
				{
					_restartScheduled = false;
					RunShutdown("/a");
				}
			};
			// Win11：DWM 系统圆角 + 系统描边（抗锯齿；不再用 Region 裁切）
			UiTheme.RoundForm(this, 28);
			UiTheme.FadeIn(this);
		}

		// ---- 管理员权限下也要能拖入部署包：WM_DROPFILES + 放开消息过滤（UIPI） ----
		// 注意：DragAcceptFiles 没有 W 变体，不能加 CharSet.Unicode（否则 EntryPointNotFound 被 catch 吞掉 → 拖放失效）
		[System.Runtime.InteropServices.DllImport("shell32.dll")]
		private static extern void DragAcceptFiles(IntPtr hWnd, bool fAccept);
		[System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
		private static extern uint DragQueryFile(IntPtr hDrop, uint iFile, System.Text.StringBuilder lpszFile, uint cch);
		[System.Runtime.InteropServices.DllImport("shell32.dll")]
		private static extern void DragFinish(IntPtr hDrop);
		[System.Runtime.InteropServices.DllImport("user32.dll")]
		private static extern bool ChangeWindowMessageFilterEx(IntPtr hwnd, uint message, uint action, IntPtr pChangeFilterStruct);

		private void EnableFileDrop()
		{
			try
			{
				ChangeWindowMessageFilterEx(Handle, 0x0233u, 1u, IntPtr.Zero); // WM_DROPFILES
				ChangeWindowMessageFilterEx(Handle, 0x004Au, 1u, IntPtr.Zero); // WM_COPYDATA
				ChangeWindowMessageFilterEx(Handle, 0x0049u, 1u, IntPtr.Zero); // WM_COPYGLOBALDATA
				DragAcceptFiles(Handle, true);
			}
			catch { }
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			EnableFileDrop();
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 0x0233)
			{
				try
				{
					uint n = DragQueryFile(m.WParam, 0xFFFFFFFFu, null, 0);
					if (n > 0)
					{
						System.Text.StringBuilder sb = new System.Text.StringBuilder(1024);
						DragQueryFile(m.WParam, 0, sb, (uint)sb.Capacity);
						DragFinish(m.WParam);
						string dropped = sb.ToString();
						BeginInvoke((Action)delegate { LoadPackage(dropped); });
						return;
					}
				}
				catch { }
				try { DragFinish(m.WParam); } catch { }
				return;
			}
			base.WndProc(ref m);
		}

		protected override void OnShown(EventArgs e)
		{
			// 先居中再触发 Shown：Program 的 Shown 回调里 LoadInitial 会阻塞，若先 base.OnShown 会先在错误位置露出再跳
			CenterOnScreen();
			base.OnShown(e);
			// FadeIn 改 Opacity 会触发 UpdateStyles（可能清掉 WS_EX_ACCEPTFILES）→ 渐入完成后再补一次
			EnableFileDrop();
			System.Windows.Forms.Timer dropTimer = new System.Windows.Forms.Timer { Interval = 180 };
			dropTimer.Tick += delegate
			{
				dropTimer.Stop();
				dropTimer.Dispose();
				try { if (!IsDisposed) EnableFileDrop(); } catch { }
			};
			dropTimer.Start();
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
				Invalidate();
			}
			catch
			{
			}
		}

		// ==================== 配置加载（原逻辑） ====================
		private void LoadConfig()
		{
			try
			{
				string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ryan.ini");
				if (!File.Exists(path))
				{
					return;
				}
				string text = "";
				string[] array = File.ReadAllLines(path, Encoding.UTF8);
				foreach (string text2 in array)
				{
					string text3 = text2.Trim();
					if (text3.Length == 0 || text3.StartsWith(";") || text3.StartsWith("#"))
					{
						continue;
					}
					if (text3.StartsWith("[") && text3.EndsWith("]"))
					{
						text = text3.Substring(1, text3.Length - 2).Trim();
						continue;
					}
					int num = text3.IndexOf('=');
					if (num > 0)
					{
						string text4 = (text + "." + text3.Substring(0, num).Trim()).ToLowerInvariant();
						string text5 = text3.Substring(num + 1).Trim();
						switch (text4)
						{
						case "brand.title":
							_title = text5;
							break;
						case "brand.version":
							_version = text5;
							break;
						case "engine.path":
							_engineExe = text5;
							break;
						}
					}
				}
			}
			catch
			{
			}
			_extension = ".ryan";
		}

		// ==================== 动画 ====================
		private void OnAnimTick()
		{
			_animTick++;
			if (_running)
			{
				// 无匹配输出时目标缓慢爬升（每秒约 0.02%）
				if (!_hadMatch && (DateTime.Now - _lastEngineLine).TotalSeconds > 1.0 && _percent < 95)
				{
					_percent = (int)Math.Min(95.0, _percent + 0.02);
				}
			}
			if (_displayPercent < _percent)
			{
				// 实时跟进：每段锚点跳变后约 2.5 秒内平滑追上；引擎退出后快速收尾到 100
				float gap = _percent - _displayPercent;
				float ratePerSec = _finished ? 40f : (gap > 4f ? Math.Max(0.8f, gap / 2.5f) : 0.8f);
				_displayPercent += ratePerSec * 0.016f;
				if (_displayPercent > _percent)
				{
					_displayPercent = _percent;
				}
			}
			else
			{
				_displayPercent = _percent;
			}
			if ((_animTick & 31) == 0)
			{
				FlushRunLog();
			}
			if (_finished && _view == View.Progress && _displayPercent >= 99.9f)
			{
				// 进度条必须走到 100% 并停留一下，再切换完成页进入重启倒计时
				if (_doneHoldAt == DateTime.MinValue)
				{
					_doneHoldAt = DateTime.Now.AddMilliseconds(900);
					Invalidate();
				}
				else if (DateTime.Now >= _doneHoldAt)
				{
					_view = View.Done;
					ScheduleRestart();
					_restartAt = DateTime.Now.AddSeconds(30.0);
					_restartScheduled = true;
					SetStatus("✓ 部署完成，30 秒后自动重启；需要可点“立即重启”，无需等待可点“稍后手动重启”", UiTheme.Ok);
				}
			}
			if (_restartScheduled && _view == View.Done)
			{
				double remain = (_restartAt - DateTime.Now).TotalSeconds;
				if (remain <= 0.0)
				{
					_restartScheduled = false;
					RestartNow();
				}
				else
				{
					SetStatus("✓ 部署完成，" + (int)Math.Ceiling(remain) + " 秒后自动重启；需要可点“立即重启”，无需等待可点“稍后手动重启”", UiTheme.Ok);
				}
			}
			if (_view == View.Progress || _view == View.Error || (_restartScheduled && _view == View.Done))
			{
				Invalidate();
			}
		}

		// ==================== 拖拽 ====================
		private void BeginDrag()
		{
			_dragging = true;
			_dragPoint = Cursor.Position;
		}

		private void DragMove()
		{
			if (_dragging)
			{
				Point position = Cursor.Position;
				base.Location = new Point(base.Location.X + position.X - _dragPoint.X, base.Location.Y + position.Y - _dragPoint.Y);
				_dragPoint = position;
			}
		}

		private bool InTopBar(Point p)
		{
			return p.Y < 54;
		}

		// ==================== 命中区 ====================
		// id: 1=最小化 3=关闭 10=开始部署 11=查看部署须知 20=立即重启 21=稍后手动重启 30=错误关闭
		// 全部引用 V4 统一布局矩形表，与绘制坐标一一对应（历史错位已修复）。
		private List<KeyValuePair<int, Rectangle>> HotRects()
		{
			List<KeyValuePair<int, Rectangle>> list = new List<KeyValuePair<int, Rectangle>>();
			list.Add(new KeyValuePair<int, Rectangle>(1, BtnMin));
			list.Add(new KeyValuePair<int, Rectangle>(3, BtnClose));
			switch (_view)
			{
			case View.Welcome:
				list.Add(new KeyValuePair<int, Rectangle>(10, BtnStart));
				list.Add(new KeyValuePair<int, Rectangle>(11, BtnGuide));
				list.Add(new KeyValuePair<int, Rectangle>(12, PkgDeck));
				break;
			case View.Done:
				list.Add(new KeyValuePair<int, Rectangle>(20, BtnReboot));
				list.Add(new KeyValuePair<int, Rectangle>(21, BtnLater));
				list.Add(new KeyValuePair<int, Rectangle>(40, AvZw));
				list.Add(new KeyValuePair<int, Rectangle>(41, AvYy));
				break;
			case View.Error:
				list.Add(new KeyValuePair<int, Rectangle>(30, BtnErrorClose));
				break;
			}
			return list;
		}

		private int HotIndexAt(Point p)
		{
			List<KeyValuePair<int, Rectangle>> list = HotRects();
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].Value.Contains(p))
				{
					return i;
				}
			}
			return -1;
		}

		private int HotIdAt(Point p)
		{
			int idx = HotIndexAt(p);
			if (idx < 0)
			{
				return -1;
			}
			return HotRects()[idx].Key;
		}

		private void OnFormMouseDown(MouseEventArgs e)
		{
			if (e.Button != MouseButtons.Left)
			{
				return;
			}
			Point lp = Logical(e.Location);
			int id = HotIdAt(lp);
			if (id == 3 || id == 1)
			{
				return;
			}
			if (id >= 0)
			{
				Invalidate();
				return;
			}
			if (InTopBar(lp))
			{
				BeginDrag();
			}
		}

		private void OnFormMouseMove(MouseEventArgs e)
		{
			DragMove();
			int idx = HotIndexAt(Logical(e.Location));
			if (idx != _hotIndex)
			{
				_hotIndex = idx;
				Invalidate();
			}
			Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
		}

		private void OnFormMouseUp(MouseEventArgs e)
		{
			_dragging = false;
			if (e.Button != MouseButtons.Left)
			{
				return;
			}
			int id = HotIdAt(Logical(e.Location));
			switch (id)
			{
			case 1:
				base.WindowState = FormWindowState.Minimized;
				break;
			case 3:
				if (!_running)
				{
					Close();
				}
				else
				{
					MessageBox.Show(this, "部署正在进行，请等待结束。", _title);
				}
				break;
			case 10:
				Deploy();
				break;
			case 11:
				ShowGuide();
				break;
			case 20:
				RestartNow();
				break;
			case 21:
				CancelRestart();
				break;
			case 40:
				OpenAuthorLink(40);
				break;
			case 41:
				OpenAuthorLink(41);
				break;
			case 30:
				ResetAfterFail();
				break;
			}
			Invalidate();
		}

		private int HotIdAtCurrent()
		{
			if (_hotIndex < 0)
			{
				return -1;
			}
			List<KeyValuePair<int, Rectangle>> list = HotRects();
			if (_hotIndex >= list.Count)
			{
				return -1;
			}
			return list[_hotIndex].Key;
		}

		// ==================== 载入部署包（业务逻辑保持，UI 反馈 V3 化） ====================
		private void Browse()
		{
			using OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.Title = "选择 RyanOS 部署包";
			openFileDialog.Filter = "RyanOS 部署包 (*" + _extension + ")|*" + _extension + "|所有文件 (*.*)|*.*";
			if (openFileDialog.ShowDialog(this) == DialogResult.OK)
			{
				LoadPackage(openFileDialog.FileName);
			}
		}

		public void LoadInitial(string path)
		{
			if (!string.IsNullOrEmpty(path))
			{
				LoadPackage(path);
			}
		}

		/// <summary>按文件名判断展示版本名（沿用现有判断逻辑，只改文案大小写）。</summary>
		private static string PackageDisplayName(string path)
		{
			try
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
				if (fileNameWithoutExtension.IndexOf("Ultra", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return "RYANOS ULTRA";
				}
				if (fileNameWithoutExtension.IndexOf("Extreme", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return "RYANOS EXTREME";
				}
				if (fileNameWithoutExtension.IndexOf("0.0.5", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return "RYANOS 0.0.5";
				}
				if (fileNameWithoutExtension.IndexOf("lite", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return "RYANOS LITE 005";
				}
				return "RYANOS";
			}
			catch
			{
				return "RYANOS";
			}
		}

		private void LoadPackage(string path)
		{
			SetStatus("正在读取部署包...", UiTheme.TextDim);
			Invalidate();
			Application.DoEvents();
			if (!File.Exists(path))
			{
				Fail("文件不存在。");
				return;
			}
			string extension = Path.GetExtension(path);
			if (!string.Equals(extension, _extension, StringComparison.OrdinalIgnoreCase))
			{
				Fail("格式不匹配：只支持 " + _extension + " 文件，当前是 " + extension + "。");
				return;
			}
			_packagePath = null;
			_playbookName = "";
			_playbookVersion = "";
			_playbookUser = "";
			_playbookDesc = "";
			_fileCount = 0;
			_pages.Clear();
			try
			{
				if (!RySeal.IsSealed(path))
				{
					throw new InvalidDataException("不是 RyanOS 部署包。");
				}
				RySeal.Info info = RySeal.Inspect(path);
				string conf = info.Conf ?? "";
				_playbookName = GetTag(conf, "Name");
				_playbookVersion = GetTag(conf, "Version");
				_playbookUser = GetTag(conf, "Username");
				_playbookDesc = GetTag(conf, "ShortDescription");
				ParseFeaturePages(conf);
				_fileCount = info.FileCount;
			}
			catch (Exception ex)
			{
				try
				{
					File.WriteAllText(Path.Combine(EngineDir, "deployer.error.log"), ex.ToString());
				}
				catch
				{
				}
				Fail("解密失败：部署包已损坏，或不是本程序生成的包。\r\n" + ex.Message);
				return;
			}
			_packagePath = path;
			_finished = false;
			_pkgLabel = PackageDisplayName(path);
			SetStatus("✓ 部署包校验通过，可以开始部署", UiTheme.Ok);
			Invalidate();
		}

		private void ParseFeaturePages(string conf)
		{
			_pages.Clear();
			try
			{
				XDocument xDocument = XDocument.Parse(conf);
				XElement xElement = xDocument.Element("RyanPlaybook");
				if (xElement == null)
				{
					return;
				}
				XElement xElement2 = xElement.Element("FeaturePages");
				if (xElement2 == null)
				{
					return;
				}
				foreach (XElement item in xElement2.Elements())
				{
					FeaturePageModel featurePageModel = new FeaturePageModel();
					string localName = item.Name.LocalName;
					featurePageModel.IsRadio = localName == "ChoicePage" || localName == "GalleryPage";
					featurePageModel.Description = ((string)item.Attribute("Description")) ?? "";
					featurePageModel.DependsOn = (string)item.Attribute("DependsOn");
					featurePageModel.DefaultOption = (string)item.Attribute("DefaultOption");
					featurePageModel.DefaultOption = ApplyHardwareDefaults(featurePageModel);
					featurePageModel.IsRequired = ((string)item.Attribute("IsRequired"))?.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false;
					XElement xElement3 = item.Element("TopLine");
					if (xElement3 != null)
					{
						featurePageModel.TopLine = ((string)xElement3.Attribute("Text")) ?? "";
					}
					XElement xElement4 = item.Element("Options");
					if (xElement4 != null)
					{
						foreach (XElement item2 in xElement4.Elements())
						{
							OptionModel optionModel = new OptionModel();
							optionModel.Text = ((item2.Element("Text") != null) ? item2.Element("Text").Value : "").Trim();
							optionModel.Name = ((item2.Element("Name") != null) ? item2.Element("Name").Value : "").Trim();
							optionModel.Checked = ((string)item2.Attribute("IsChecked"))?.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false;
							XElement xElement5 = item2.Element("GradientTopColor");
							XElement xElement6 = item2.Element("GradientBottomColor");
							if (xElement5 != null)
							{
								optionModel.GradientTop = xElement5.Value.Trim();
							}
							if (xElement6 != null)
							{
								optionModel.GradientBottom = xElement6.Value.Trim();
							}
							bool flag = ((string)item2.Attribute("None"))?.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false;
							if (flag)
							{
								if (optionModel.Text.Length == 0)
								{
									optionModel.Text = "不安装（保留默认）";
								}
								optionModel.Name = "";
							}
							if (optionModel.Text.Length > 0 && (optionModel.Name.Length > 0 || flag))
							{
								featurePageModel.Options.Add(optionModel);
							}
						}
					}
					if (featurePageModel.Options.Count > 0)
					{
						_pages.Add(featurePageModel);
					}
				}
			}
			catch
			{
			}
		}

		private static string GetTag(string text, string tag)
		{
			Match match = Regex.Match(text, "<" + tag + ">(.*?)</" + tag + ">", RegexOptions.Singleline);
			if (!match.Success)
			{
				return "";
			}
			return WebUtility.HtmlDecode(match.Groups[1].Value.Trim());
		}

		private void SetStatus(string text, Color color)
		{
			_status = text;
			_statusColor = color;
		}

		private void Fail(string msg)
		{
			_packagePath = null;
			_pkgLabel = "";
			_finished = false;
			SetStatus(msg.Split('\n')[0].Trim(), UiTheme.Err);
			Invalidate();
			MessageBox.Show(this, msg, _title, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}

		// ==================== 部署流程（业务逻辑保持） ====================
		private void Deploy()
		{
			if (string.IsNullOrEmpty(_packagePath) || _running)
			{
				return;
			}
			if (!File.Exists(EnginePath))
			{
				// 运行组件可能在部署完成后被清理，自动重新释放一次
				if (Program.PayloadDir != null)
				{
					try { Program.EnsureRuntime(); } catch { }
				}
			}
			if (!File.Exists(EnginePath))
			{
				MessageBox.Show(this, "未找到引擎：" + _engineExe + "\r\n请把 " + _engineExe + " 与部署器放在同一目录。", _title);
				return;
			}
			// 点开始部署后先弹部署前确认弹窗（含抖音主页按钮），确认后才继续
			using (RyanOSUltraPredeploy.PredeployUltraForm preForm = new RyanOSUltraPredeploy.PredeployUltraForm())
			{
				if (preForm.ShowDialog(this) != DialogResult.OK)
				{
					return;
				}
			}
			List<string> list = new List<string>();
			if (_pages.Count > 0)
			{
				using OptionsDialog optionsDialog = new OptionsDialog(_pages, _title);
				if (optionsDialog.ShowDialog(this) != DialogResult.OK)
				{
					return;
				}
				list = optionsDialog.Selected;
			}
			string deployTitle = _playbookName;
			// 2026-12-28：名称尾部的 “005” 与版本号 0.0.5 重复 → 去掉（"即将开始部署：RyanOS lite 0.0.5"）
			if (deployTitle.EndsWith(" 005", StringComparison.Ordinal))
			{
				deployTitle = deployTitle.Substring(0, deployTitle.Length - 4);
			}
			DialogResult dialogResult = MessageBox.Show(this, "即将开始部署：" + deployTitle + " " + _playbookVersion + "\r\n\r\n" + ((list.Count > 0) ? ("已选项目：" + list.Count + " 项\r\n") : "") + "部署会修改当前系统设置，过程中请勿关闭本窗口。确定继续？", _title, MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation);
			if (dialogResult == DialogResult.OK)
			{
				StartDeploy(list);
			}
		}

		private void StartDeploy(List<string> selected)
		{
			_running = true;
			_finished = false;
			_percent = 0;
			_displayPercent = 0f;
			_doneHoldAt = DateTime.MinValue;
			_hadMatch = false;
			_lastEngineLine = DateTime.Now;
			_animTick = 0;
			_stageEn = "INITIALIZING";
			_stageCn = "正在初始化";
			_stageDesc = "正在校验部署包与释放加密资源，请稍候。";
			_view = View.Progress;
			_animTimer.Start();
			SetStatus("引擎已启动，正在准备", UiTheme.Accent);
			Invalidate();
			Application.DoEvents();
			ResetRunLog();
			try
			{
				File.AppendAllText(RunLogPath, "部署包: " + _packagePath + " (" + new FileInfo(_packagePath).Length + " 字节, 修改时间 " + File.GetLastWriteTime(_packagePath).ToString("yyyy-MM-dd HH:mm:ss") + ")\r\n部署器: " + Application.ExecutablePath + "\r\n已选选项(" + selected.Count + "): " + string.Join(", ", selected.ToArray()) + "\r\n", Encoding.UTF8);
			}
			catch
			{
			}
			List<string> list = new List<string>();
			list.Add("\"" + _packagePath + "\"");
			foreach (string item in selected)
			{
				list.Add("\"" + item + "\"");
			}
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = EnginePath;
			processStartInfo.Arguments = string.Join(" ", list.ToArray());
			processStartInfo.WorkingDirectory = EngineDir;
			processStartInfo.UseShellExecute = false;
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.RedirectStandardError = true;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.StandardOutputEncoding = Encoding.UTF8;
			processStartInfo.StandardErrorEncoding = Encoding.UTF8;
			ProcessStartInfo startInfo = processStartInfo;
			try
			{
				Process p = new Process
				{
					StartInfo = startInfo,
					EnableRaisingEvents = true
				};
				p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
				{
					if (e.Data != null)
					{
						OnEngineLine(e.Data);
					}
				};
				p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
				{
					if (e.Data != null)
					{
						OnEngineError(e.Data);
					}
				};
				p.Exited += delegate
				{
					BeginInvoke((Action)delegate
					{
						OnEngineExit(p);
					});
				};
				p.Start();
				p.BeginOutputReadLine();
				p.BeginErrorReadLine();
				_engine = p;
			}
			catch (Exception ex)
			{
				_running = false;
				_animTimer.Stop();
				_view = View.Welcome;
				SetStatus("启动引擎失败", UiTheme.Err);
				Invalidate();
				MessageBox.Show(this, "启动引擎失败：" + ex.Message, _title, MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		}

		private static void ResetRunLog()
		{
			try
			{
				File.WriteAllText(RunLogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " 部署开始\r\n", Encoding.UTF8);
			}
			catch
			{
			}
		}

		private static readonly System.Text.StringBuilder LogBuffer = new System.Text.StringBuilder(65536);
		private static readonly object LogLock = new object();

		private static void AppendRunLog(string line)
		{
			try
			{
				bool flush;
				lock (LogLock)
				{
					LogBuffer.Append(DateTime.Now.ToString("HH:mm:ss.fff")).Append(' ').Append(line ?? "").Append("\r\n");
					flush = LogBuffer.Length > 65536;
				}
				if (flush)
				{
					FlushRunLog();
				}
			}
			catch
			{
			}
		}

		private static void FlushRunLog()
		{
			string text;
			lock (LogLock)
			{
				if (LogBuffer.Length == 0)
				{
					return;
				}
				text = LogBuffer.ToString();
				LogBuffer.Length = 0;
			}
			try
			{
				File.AppendAllText(RunLogPath, text, Encoding.UTF8);
			}
			catch
			{
			}
		}

		private void TrackEngineTail(string line)
		{
			try
			{
				_engineTail.Add(line);
				while (_engineTail.Count > 40)
				{
					_engineTail.RemoveAt(0);
				}
			}
			catch
			{
			}
		}

		// ==================== 引擎输出 → 5 步 + 估算百分比映射 ====================
		// 初始化 5% / PowerShell 10% / 软件 20% / Appx 35% / 服务 50% / 调整·性能 62-75% / 脚本 85% / 配置 92% / 完成 97%
		private static bool MatchStage(string line, out int percent, out string en, out string cn)
		{
			percent = 0;
			en = "";
			cn = "";
			if (line == null)
			{
				return false;
			}
			string t = line.ToLowerInvariant();
			if (t.Contains("驱动"))
			{
				percent = 72; en = "DRIVER & TUNING"; cn = "正在完成驱动与优化"; return true;
			}
			if (t.Contains("初始化") || t.Contains("init"))
			{
				percent = 5; en = "INITIALIZING"; cn = "正在初始化"; return true;
			}
			if (t.Contains("powershell"))
			{
				percent = 10; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("软件"))
			{
				percent = 20; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("appx"))
			{
				percent = 35; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("服务"))
			{
				percent = 50; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("调整"))
			{
				percent = 70; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("性能"))
			{
				percent = 72; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("脚本"))
			{
				percent = 85; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("清理") || t.Contains("cleanup"))
			{
				percent = 93; en = "FINALIZING"; cn = "正在收尾清理"; return true;
			}
			if (t.Contains("配置"))
			{
				percent = 92; en = "SYSTEM CONFIG"; cn = "正在完成系统配置"; return true;
			}
			if (t.Contains("部署完成") || t.Contains("部署即将完成"))
			{
				percent = 97; en = "COMPLETE"; cn = "部署即将完成"; return true;
			}
			return false;
		}

		private void ApplyPercent(int p, string rawLine)
		{
			if (p < 0)
			{
				p = 0;
			}
			if (p > 100)
			{
				p = 100;
			}
			if (p < _percent && p != 100)
			{
				return;
			}
			_percent = p;
			_hadMatch = true;
			_lastEngineLine = DateTime.Now;
			int dummyPct;
			string en, cn;
			_stageCn = rawLine.Trim().TrimEnd('.');
			if (_stageCn.Length > 24)
			{
				_stageCn = _stageCn.Substring(0, 24);
			}
			if (MatchStage(rawLine, out dummyPct, out en, out cn))
			{
				_stageEn = en;
				SetStageDesc(en);
			}
		}

		private void SetStageDesc(string en)
		{
			switch (en)
			{
			case "INITIALIZING":
				_stageDesc = "正在校验部署包与释放加密资源，请稍候。";
				break;
			case "DRIVER & TUNING":
				_stageDesc = "正在完成驱动适配与系统清理，请保持电源连接。";
				break;
			case "FINALIZING":
				_stageDesc = "正在清理部署缓存并完成最后的检查。";
				break;
			case "COMPLETE":
				_stageDesc = "所有阶段已执行完成，正在收尾。";
				break;
			default:
				_stageDesc = "性能策略、组件与系统服务正在按固定流程写入。此阶段耗时可能较长，请保持电源连接。";
				break;
			}
		}

		private void OnEngineLine(string line)
		{
			if (base.IsDisposed)
			{
				return;
			}
			AppendRunLog(line);
			TrackEngineTail(line);
			try
			{
				string text = line.Trim();
				if (text.Length == 0)
				{
					return;
				}
				Match i = Regex.Match(text, "^([0-9]+(?:\\.[0-9]+)?)%\\s*(.*)$");
				if (i.Success)
				{
					double a = double.Parse(i.Groups[1].Value, CultureInfo.InvariantCulture);
					int num = (int)Math.Round(a);
					string rest = i.Groups[2].Value.Trim().TrimEnd('.');
					if (!base.IsDisposed)
					{
						ApplyPercent(num, rest);
						if (rest.Length > 0)
						{
							SetStatus("正在处理：" + rest, UiTheme.Accent);
						}
					}
				}
				else
				{
					// 非数字行：只更新阶段显示，绝不改百分比（百分比只信引擎的数字行）
					string st = text.StartsWith("[Status]") ? text.Substring(8).Trim() : text;
					if (!base.IsDisposed)
					{
						int mappedPct;
						string en, cn;
						_stageCn = st.Trim().TrimEnd('.');
						if (_stageCn.Length > 24)
						{
							_stageCn = _stageCn.Substring(0, 24);
						}
						if (MatchStage(st, out mappedPct, out en, out cn))
						{
							_stageEn = en;
							SetStageDesc(en);
						}
						_lastEngineLine = DateTime.Now;
						if (st.Length > 0)
						{
							SetStatus("正在处理：" + st.TrimEnd('.'), UiTheme.Accent);
						}
					}
				}
			}
			catch
			{
			}
		}

		private void OnEngineError(string line)
		{
			if (base.IsDisposed || line == null)
			{
				return;
			}
			AppendRunLog("[ERR] " + line);
			TrackEngineTail("[ERR] " + line);
			try
			{
				string i = line.Trim();
				if (i.Length == 0)
				{
					return;
				}
				if (!base.IsDisposed)
				{
					_lastEngineLine = DateTime.Now;
				}
			}
			catch
			{
			}
		}

		private void OnEngineExit(Process p)
		{
			FlushRunLog();
			_running = false;
			_animTimer.Stop();
			int num = -999;
			try
			{
				num = p.ExitCode;
			}
			catch
			{
			}
			_engine = null;
			switch (num)
			{
			case 0:
				_finished = true;
				_percent = 100;
				_stageEn = "COMPLETE";
				_stageCn = "部署完成";
				SetStatus("✓ 部署完成", UiTheme.Ok);
				EnsureThanksPopup();
				CleanupRuntime();
				// 动画定时器在引擎退出时被停止：重启它，让进度条收尾到 100% 后自动切换完成页并开始倒计时
				_animTimer.Start();
				break;
			case 2:
				ShowErrorView("部署暂时中断", "引擎返回退出码 2：解密失败。部署包已损坏或密钥不匹配，请重新加载部署包。");
				SetStatus("✗ 解密失败", UiTheme.Err);
				CleanupRuntime();
				break;
			default:
			{
				ShowErrorView("部署暂时中断", "引擎返回退出码 " + num + "。请检查网络、安全软件拦截或磁盘空间；详细日志保留在引擎 Output.txt，可联系协助排查。");
				SetStatus("✗ 部署未正常完成，退出码 " + num, UiTheme.Err);
				string text = ((_engineTail.Count > 0) ? string.Join("\r\n", _engineTail) : "（无输出）");
				if (text.Length > 1600)
				{
					text = text.Substring(text.Length - 1600);
				}
				MessageBox.Show(this, "部署未正常完成，退出码 " + num + "。\r\n\r\n引擎输出：\r\n" + text, _title, MessageBoxButtons.OK, MessageBoxIcon.Hand);
				CleanupRuntime();
				break;
			}
			}
		}

		/// <summary>部署完成后由部署器直接落地感谢弹窗 + 注册 RunOnce（不依赖剧本 config 阶段）。</summary>
		private void EnsureThanksPopup()
		{
			try
			{
				string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "RyanOS");
				Directory.CreateDirectory(dir);
				string target = Path.Combine(dir, "RyanOSLite.exe");
				using (System.IO.Stream s = typeof(DeployerForm).Assembly.GetManifestResourceStream("RyanOS.postdeploy"))
				{
					if (s == null)
					{
						return;
					}
					using (System.IO.FileStream fs = System.IO.File.Create(target))
					{
						s.CopyTo(fs);
					}
				}
				using (RegistryKey rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\RunOnce", writable: true))
				{
					rk?.SetValue("RyanOSLiteThanks", "\"" + target + "\"", RegistryValueKind.String);
				}
			}
			catch
			{
			}
		}

		private void ShowErrorView(string title, string hint)
		{
			_errTitle = title;
			_errHint = hint;
			_view = View.Error;
			Invalidate();
		}

		private void ResetAfterFail()
		{
			_finished = false;
			_view = View.Welcome;
			Invalidate();
		}

		// 部署完成后清理解压出的运行组件（隐藏文件夹 .RyanOS_Runtime）
		private static void CleanupRuntime()
		{
			try
			{
				string dir = Program.PayloadDir;
				string root = null;
				if (!string.IsNullOrEmpty(dir))
				{
					root = Path.GetDirectoryName(dir);
					try
					{
						if (Directory.Exists(dir))
						{
							Directory.Delete(dir, true);
						}
					}
					catch
					{
					}
				}
				// 兜底：先清引擎残留进程，再重试删除整个隐藏文件夹（最多 20 秒）
				if (!string.IsNullOrEmpty(root))
				{
					Process.Start(new ProcessStartInfo("cmd.exe",
						"/c (taskkill /im \"RyanOS 引擎.exe\" /f >nul 2>&1 & for /l %i in (1,1,10) do (timeout /t 2 /nobreak >nul & rmdir /s /q \"" + root + "\" >nul 2>&1 & if not exist \"" + root + "\" exit))")
					{ CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
				}
			}
			catch
			{
			}
		}

		private void RestartNow()
		{
			_restartScheduled = false;
			try
			{
				RunShutdown("/a");
				bool ok = RunShutdown("/r /f /t 0 /c \"RyanOS 部署完成\"");
				if (!ok)
				{
					RunShutdown("/r /t 5");
				}
				if (!ok)
				{
					Win32ExitWindowsEx(2, 6);
				}
			}
			catch
			{
				try
				{
					Win32ExitWindowsEx(2, 6);
				}
				catch
				{
				}
			}
		}

		[System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
		private static extern bool ExitWindowsEx(uint uFlags, uint dwReason);

		private static void Win32ExitWindowsEx(uint flags, uint reason)
		{
			ExitWindowsEx(flags, reason);
		}

		private void CancelRestart()
		{
			_restartScheduled = false;
			RunShutdown("/a");
			Close();
		}

		private bool RunShutdown(string arg)
		{
			try
			{
				string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "shutdown.exe");
				if (!File.Exists(text))
				{
					text = "shutdown.exe";
				}
				ProcessStartInfo processStartInfo = new ProcessStartInfo();
				processStartInfo.FileName = text;
				processStartInfo.Arguments = arg;
				processStartInfo.UseShellExecute = false;
				processStartInfo.CreateNoWindow = true;
				Process proc = Process.Start(processStartInfo);
				proc?.WaitForExit(5000);
				return proc == null || proc.ExitCode == 0;
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, "执行重启命令失败：" + ex.Message, _title);
				return false;
			}
		}

		private void ScheduleRestart()
		{
			try
			{
				string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "shutdown.exe");
				if (!File.Exists(text))
				{
					text = "shutdown.exe";
				}
				ProcessStartInfo processStartInfo = new ProcessStartInfo();
				processStartInfo.FileName = text;
				processStartInfo.Arguments = "/r /t 30 /c \"RyanOS 部署完成，系统将在 30 秒后自动重启\"";
				processStartInfo.UseShellExecute = false;
				processStartInfo.CreateNoWindow = true;
				ProcessStartInfo startInfo = processStartInfo;
				Process.Start(startInfo);
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, "计划重启失败，请手动重启：" + ex.Message, _title);
			}
		}

		// ==================== 部署须知（玻璃弹窗） ====================
		private void ShowGuide()
		{
			using (GuideDialog guideDialog = new GuideDialog())
			{
				guideDialog.ShowDialog(this);
			}
		}

		// ==================== UI 渲染钩子（仅渲染工具使用） ====================
		public void UiRenderState(string state, int percent)
		{
			switch (state)
			{
			case "progress":
				_running = true;
				_percent = percent;
				_displayPercent = percent;
				_hadMatch = true;
				_stageEn = "SYSTEM CONFIG";
				_stageCn = "正在完成系统配置";
				SetStageDesc("SYSTEM CONFIG");
				_view = View.Progress;
				break;
			case "done":
				_running = false;
				_finished = true;
				_percent = 100;
				_displayPercent = 100f;
				_view = View.Done;
				break;
			case "error":
				_running = false;
				ShowErrorView("部署暂时中断", "引擎返回退出码 7。请检查网络、安全软件拦截或磁盘空间；详细日志保留在引擎 Output.txt，可联系协助排查。");
				break;
			}
			Invalidate();
			Application.DoEvents();
		}

		// ==================== 绘制 ====================
		protected override void OnPaintBackground(PaintEventArgs e)
		{
			// 全部在 OnPaint 中绘制
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			DrawAll(e.Graphics);
		}

		private void DrawAll(Graphics g)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			int w = base.ClientSize.Width;
			int h = base.ClientSize.Height;
			// 壁纸 1:1 铺满物理尺寸
			UiTheme.DrawBackdropImage(g, w, h);
			// 逻辑坐标绘制（1200×750 内容按 K 缩放，原生分辨率）
			float k = _k;
			g.ScaleTransform(k, k);
			// 圆角 + 边框：交给 Win11 DWM（DWMWA_WINDOW_CORNER_PREFERENCE=ROUND + DWMWA_BORDER_COLOR）——系统级抗锯齿
			DrawTopBar(g);
			switch (_view)
			{
			case View.Welcome:
				DrawWelcome(g);
				break;
			case View.Progress:
				DrawProgress(g);
				break;
			case View.Done:
				DrawDone(g);
				break;
			case View.Error:
				DrawError(g);
				break;
			}
		}

		private static string Ls(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				return "";
			}
			StringBuilder sb = new StringBuilder();
			foreach (char c in s)
			{
				if (c != ' ')
				{
					sb.Append(c).Append('\u2009');
				}
				else
				{
					sb.Append(' ');
				}
			}
			return sb.ToString().TrimEnd('\u2009');
		}

		private void Txt(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment a = StringAlignment.Near, StringAlignment l = StringAlignment.Near)
		{
			if (string.IsNullOrEmpty(s) || f == null)
			{
				return;
			}
			TextRenderingHint prev = g.TextRenderingHint;
			g.TextRenderingHint = f.Size < 12f ? TextRenderingHint.ClearTypeGridFit : TextRenderingHint.ClearTypeGridFit;
			using (SolidBrush b = new SolidBrush(c))
			{
				StringFormat sf = new StringFormat
				{
					Alignment = a,
					LineAlignment = l,
					Trimming = StringTrimming.EllipsisCharacter,
					FormatFlags = StringFormatFlags.NoClip
				};
				UiTheme.DrawText(g, s, f, b, r, sf);
				sf.Dispose();
			}
			g.TextRenderingHint = prev;
		}

		private string TopMeta()
		{
			string meta;
			if (_view == View.Progress)
			{
				meta = "FLOW DECK · DEPLOYING";
			}
			else if (_view == View.Done)
			{
				meta = "FLOW DECK · COMPLETE";
			}
			else if (_view == View.Error)
			{
				meta = "FLOW DECK · ERROR";
			}
			else
			{
				meta = "FLOW DECK · READY";
			}
			return meta;
		}

		private void DrawTopBar(Graphics g)
		{
			// 字标（logo.png 高 19px）+ meta
			UiTheme.DrawWordmark(g, new RectangleF(32, 23.5f, 71, 19));
			Txt(g, Ls(TopMeta()), FMeta, Color.FromArgb(92, 98, 107), new RectangleF(115, 18, 900, 30), StringAlignment.Near, StringAlignment.Center);
			// 版本号 + 当前日期时间（2026-12-28）
			Txt(g, "V" + AppVersion + "   ·   " + _clockText, FClock, Color.FromArgb(104, 112, 123), new RectangleF(600, 18, 484, 30), StringAlignment.Far, StringAlignment.Center);
			// 三个 29px 圆形玻璃窗口按钮（热区 = BtnMin/BtnMax/BtnClose）
			int cur = HotIdAtCurrent();
			DrawWinBtn(g, BtnMin, "min", cur == 1);
			DrawWinBtn(g, BtnClose, "close", cur == 3);
		}

		private void DrawWinBtn(Graphics g, Rectangle r, string kind, bool hover)
		{
			using (SolidBrush bg = new SolidBrush(Color.FromArgb(hover ? 26 : 13, 255, 255, 255)))
			{
				g.FillEllipse(bg, r);
			}
			// 内高光
			using (Pen hi = new Pen(Color.FromArgb(hover ? 34 : 18, 255, 255, 255), 1f))
			{
				g.DrawArc(hi, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4, 200f, 140f);
			}
			Color fg = hover ? Color.FromArgb(226, 238, 246) : Color.FromArgb(139, 149, 160);
			using (Pen p = new Pen(fg, 1.4f))
			{
				p.StartCap = LineCap.Round;
				p.EndCap = LineCap.Round;
				if (kind == "min")
				{
					g.DrawLine(p, r.X + 9, r.Y + 15, r.X + 21, r.Y + 15);
				}
				else if (kind == "max")
				{
					g.DrawRectangle(p, r.X + 9, r.Y + 9, 12, 12);
				}
				else
				{
					g.DrawLine(p, r.X + 10, r.Y + 10, r.X + 20, r.Y + 20);
					g.DrawLine(p, r.X + 20, r.Y + 10, r.X + 10, r.Y + 20);
				}
			}
		}

		// ==================== welcome（V4 Flow Deck） ====================
		private void DrawWelcome(Graphics g)
		{
			bool loaded = !string.IsNullOrEmpty(_packagePath);
			int leftX = 64;
			// eyebrow（细线 + 小字）
			UiTheme.FillHorizontalFade(g, new RectangleF(leftX, 191f, 30f, 1f), Color.FromArgb(191, 157, 204, 255));
			Txt(g, Ls(loaded ? (_pkgLabel + " · PACKAGE READY") : "RYANOS · PACKAGE READY"), FEyebrow, Color.FromArgb(120, 129, 143), new RectangleF(leftX + 39, 186, 500, 14), StringAlignment.Near, StringAlignment.Near);
			// hero 字标（logo.png 宽 248px）
			UiTheme.DrawWordmark(g, new RectangleF(leftX, 211, 248, 66));
			// 大标题（31px）
			Txt(g, loaded ? "环境已就绪，开始部署" : "拖入部署包，开始 RyanOS 部署", FTitle, UiTheme.TextMain, new RectangleF(leftX, 297, 560, 38), StringAlignment.Near, StringAlignment.Near);
			// 说明（V4 文案修订）
			Txt(g, loaded ? "环境与资源校验已通过，选择部署选项后即可开始，全程自动执行、无需干预。" : "把 .ryan 部署包拖进窗口，或双击下方方框选择剧本。", FDesc, UiTheme.TextDim, new RectangleF(leftX, 344, 520, 28), StringAlignment.Near, StringAlignment.Near);
			// 加密包信息甲板（玻璃卡 500px）
			DrawPkgDeck(g, PkgDeck, loaded, HotIdAtCurrent() == 12);
			// 2026-12-28：这三行“✓ 就绪/完整”是载入后校验的结果 —— 未载入时不画，避免看着像上一状态/图层没清干净
			if (loaded)
			{
				DrawChip(g, new PointF(leftX, 480), "适配 Windows 10 / 11", loaded);
				DrawChip(g, new PointF(leftX + 186 + 18, 480), "加密通道就绪", loaded);
				DrawChip(g, new PointF(leftX + 186 + 18 + 105 + 18, 480), "选项配置完整", loaded);
			}
			// actions：开始部署 CTA + 部署须知 textbtn（热区 = BtnStart / BtnGuide）
			bool hoverStart = HotIdAtCurrent() == 10;
			bool downStart = false;
			UiTheme.PaintCta(g, BtnStart, 999, hoverStart, downStart, loaded);
			Txt(g, "开始部署", FBtn, loaded ? Color.White : UiTheme.TextFaint, new RectangleF(BtnStart.X + 27, BtnStart.Y, BtnStart.Width - 54, BtnStart.Height), StringAlignment.Center, StringAlignment.Center);
			UiTheme.DrawArrowRight(g, new RectangleF(BtnStart.Right - 27 - 15, BtnStart.Y + 15, 15, 15), loaded ? Color.White : UiTheme.TextFaint, 2f);
			bool hoverGuide = HotIdAtCurrent() == 11;
			Color guideColor = hoverGuide ? Color.FromArgb(200, 228, 240) : Color.FromArgb(168, 186, 204);
			Txt(g, "部署须知", FTextAction, guideColor, new RectangleF(BtnGuide.X, BtnGuide.Y, BtnGuide.Width - 22, BtnGuide.Height), StringAlignment.Near, StringAlignment.Center);
			UiTheme.DrawArrow(g, new RectangleF(BtnGuide.X + 56, BtnGuide.Y + 15, 16, 16), guideColor, 1.8f);
			// amber 警告
			UiTheme.DrawWarnTriangle(g, new RectangleF(leftX + 1, 587, 12.6f, 11.4f), UiTheme.Warn, 1.3f);
			Txt(g, "接通电源并保持网络稳定；部署期间可能短暂黑屏、断网或自动重启，请勿强制关机。", FNotice, Color.FromArgb(148, 134, 113), new RectangleF(leftX + 22, 586, 480, 34), StringAlignment.Near, StringAlignment.Near);
			// 右侧轨道卡（330px 圆角 34）
			DrawRail(g, new Rectangle(816, 219, 330, 366), 4, true);
			// 开源许可与来源声明（首页底部）
			Txt(g, "基于 MIT 开源引擎深度定制，部署器 UI、剧本与优化逻辑为 RyanOS 原创", FFlowFoot, UiTheme.TextDim, new RectangleF(leftX, 700, 720, 18), StringAlignment.Near, StringAlignment.Near);
		}

		private void DrawChip(Graphics g, PointF pos, string text, bool ok)
		{
			Color mark = ok ? UiTheme.Ok : UiTheme.TextFaint;
			Color textColor = ok ? Color.FromArgb(162, 169, 178) : UiTheme.TextFaint;
			UiTheme.DrawCheck(g, new RectangleF(pos.X, pos.Y + 1, 14, 14), mark, 2f);
			Txt(g, text, FChip, textColor, new RectangleF(pos.X + 21, pos.Y, 165, 16), StringAlignment.Near, StringAlignment.Near);
		}

		private void DrawPkgDeck(Graphics g, Rectangle card, bool loaded, bool hover = false)
		{
			UiTheme.PaintDeckGlass(g, card, 22, Color.White, Color.White, 19, 8, true, true);
			if (hover)
			{
				using (GraphicsPath hp = UiTheme.RoundRect(card, 22))
				{
					using (SolidBrush hb = new SolidBrush(Color.FromArgb(8, 255, 255, 255))) g.FillPath(hb, hp);
					using (Pen hpen = new Pen(Color.FromArgb(84, 255, 255, 255), 1.2f)) g.DrawPath(hpen, hp);
				}
			}
			// 左 42px 图标方块
			Rectangle icon = new Rectangle(card.X + 16, card.Y + 15, 42, 42);
			using (GraphicsPath ip = UiTheme.RoundRect(icon, 15))
			{
				using (SolidBrush ib = new SolidBrush(Color.FromArgb(31, 210, 215, 225)))
				{
					g.FillPath(ib, ip);
				}
				using (Pen ie = new Pen(Color.FromArgb(51, 210, 215, 225), 1f))
				{
					g.DrawPath(ie, ip);
				}
			}
			UiTheme.DrawPackageIcon(g, new RectangleF(icon.X + 10.5f, icon.Y + 10.5f, 21, 21), loaded ? Color.FromArgb(214, 220, 230) : UiTheme.TextFaint, 1.8f);
			// 中部：包文件名（超长省略号）+ 小字
			string pkgName;
			if (loaded)
			{
				try
				{
					pkgName = Path.GetFileName(_packagePath);
				}
				catch
				{
					pkgName = _packagePath;
				}
			}
			else
			{
				pkgName = "未载入部署包";
			}
			int textX = card.X + 16 + 42 + 13;
			Txt(g, pkgName, FPkgName, loaded ? UiTheme.TextMain : UiTheme.TextDim, new RectangleF(textX, card.Y + 15, 285, 18), StringAlignment.Near, StringAlignment.Near);
			Txt(g, loaded ? ("本地加密包 · " + _fileCount + " 个文件 · 配置已解析") : "双击此处选择剧本   ·   也可以把 .ryan 拖进窗口", FPkgSmall, loaded ? UiTheme.TextFaint : UiTheme.TextDim, new RectangleF(textX, card.Y + 40, 285, 15), StringAlignment.Near, StringAlignment.Near);
			// 右侧胶囊：校验通过（绿）/ 等待载入（灰）
			string stateText = loaded ? "校验通过" : "等待载入";
			Color stateColor = loaded ? UiTheme.Ok : UiTheme.TextDim;
			Color stateBg = loaded ? Color.FromArgb(23, 255, 255, 255) : Color.FromArgb(18, 255, 255, 255);
			RectangleF capsule = new RectangleF(card.Right - 16 - 66, card.Y + 21, 66, 30);
			UiTheme.DrawCapsule(g, capsule, stateText, FPkgState, stateColor, stateBg, Color.Transparent);
		}

		private void DrawRail(Graphics g, Rectangle card, int stepCount, bool withFoot)
		{
			// V4 丝绸玻璃轨道卡：160° 深蓝渐变 + 顶部内高光，圆角 34，无硬边框
			UiTheme.PaintDeckGlass(g, card, 34, Color.FromArgb(30, 33, 39), Color.FromArgb(13, 15, 19), 128, 51, true, false);
			int pad = 25;
			int padTop = 27;
			int x = card.X + pad;
			// 头部
			string cardTitle = stepCount == 4 ? "部署轨道" : "当前轨道";
			Txt(g, cardTitle, FCardTitle, UiTheme.TextMain, new RectangleF(x, card.Y + padTop, 180, 22), StringAlignment.Near, StringAlignment.Near);
			string en = stepCount == 4 ? "FIXED FLOW" : CurrentStepFraction();
			Txt(g, Ls(en), FFlowEn, UiTheme.TextFaint, new RectangleF(x, card.Y + padTop + 6, card.Width - pad * 2, 14), StringAlignment.Far, StringAlignment.Near);
			// 时间线竖线：rgba(157,204,255,.45) → rgba(255,255,255,.08)
			int itemY0 = card.Y + padTop + 22 + 18;
			float stepH = 51.5f;
			float lineTop = itemY0 + 15f;
			float lineBot = itemY0 + 15f + (stepCount - 1) * stepH;
			using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(x + 14, lineTop), new PointF(x + 14, lineBot), Color.FromArgb(115, 210, 216, 226), Color.FromArgb(20, 255, 255, 255)))
			using (Pen linePen = new Pen(lb, 2f))
			{
				linePen.StartCap = LineCap.Round;
				linePen.EndCap = LineCap.Round;
				g.DrawLine(linePen, x + 14, lineTop, x + 14, lineBot);
			}
			string[] names;
			string[] subs;
			if (stepCount == 4)
			{
				names = new string[4] { "包体校验", "等待确认", "系统配置", "驱动优化" };
				subs = new string[4] { "密封格式、文件数量与配置匹配", "部署选项确认后释放运行资源", "组件、策略、服务与性能参数", "驱动适配、清理与收尾任务" };
			}
			else
			{
				names = new string[5] { "环境校验", "资源准备", "系统配置", "驱动与优化", "收尾清理" };
				subs = new string[5] { "已完成", "加密资源已释放", "正在写入性能与服务策略", "等待执行", "等待执行" };
			}
			for (int i = 0; i < stepCount; i++)
			{
				int status = StepStatus(i, stepCount); // 0 done 1 active 2 pending
				DrawTimelineItem(g, x, itemY0 + (int)Math.Round(i * stepH), names[i], subs[i], status);
			}
			if (withFoot)
			{
				// 2026-12-28 去掉内嵌浅色底框：它的底边正好在窗口 3/4 高度 → 那道硬边看起来像“色差”带；改为文字直接落在卡片上
				Rectangle foot = new Rectangle(x, itemY0 + (int)Math.Round(4 * stepH) + 14, card.Width - pad * 2, 58);
				Txt(g, "全自动执行，无需选择镜像、解压路径或手动输入密码。", FFlowFoot, UiTheme.TextDim, new RectangleF(foot.X + 14, foot.Y + 11, foot.Width - 28, 36), StringAlignment.Near, StringAlignment.Near);
			}
		}

		private string CurrentStepFraction()
		{
			int active = 0;
			for (int i = 0; i < 5; i++)
			{
				int s = StepStatus(i, 5);
				if (s == 1)
				{
					active = i;
				}
			}
			return string.Format("{0:00} / 05", Math.Min(5, active + 1));
		}

		private int StepStatus(int index, int stepCount)
		{
			// 4 步（welcome）：0 done，1 active，其余 pending
			if (stepCount == 4)
			{
				// 未载入：全部未开始（否则 4 步轨道会像“已载入状态”的残影）
				if (string.IsNullOrEmpty(_packagePath))
				{
					return 2;
				}
				if (index == 0)
				{
					return 0;
				}
				if (index == 1)
				{
					return 1;
				}
				return 2;
			}
			// 5 步（progress）：按百分比推进
			int pct = _percent;
			if (index == 0)
			{
				return pct >= 2 ? 0 : 1;
			}
			if (index == 1)
			{
				if (pct >= 8) return 0;
				return 1;
			}
			if (index == 2)
			{
				if (pct >= 75) return 0;
				if (pct >= 8) return 1;
				return 2;
			}
			if (index == 3)
			{
				if (pct >= 90) return 0;
				if (pct >= 75) return 1;
				return 2;
			}
			if (pct >= 97) return 0;
			if (pct >= 90) return 1;
			return 2;
		}

		private void DrawTimelineItem(Graphics g, int x, int y, string name, string sub, int status)
		{
			Rectangle dot = new Rectangle(x, y, 30, 30);
			if (status == 0)
			{
				using (SolidBrush db = new SolidBrush(Color.FromArgb(148, 18, 20, 24)))
				{
					g.FillEllipse(db, dot);
				}
				using (Pen ring = new Pen(Color.FromArgb(71, 200, 207, 217), 1f))
				{
					g.DrawEllipse(ring, dot);
				}
				UiTheme.PaintGlow(g, dot.X + 15, dot.Y + 15, 16f, Color.FromArgb(16, 200, 207, 217));
				UiTheme.DrawCheck(g, new RectangleF(dot.X + 8, dot.Y + 8, 14, 14), Color.FromArgb(210, 216, 226), 2.2f);
			}
			else if (status == 1)
			{
				using (SolidBrush db = new SolidBrush(Color.FromArgb(38, 190, 196, 208)))
				{
					g.FillEllipse(db, dot);
				}
				using (Pen ring = new Pen(Color.FromArgb(102, 216, 222, 232), 1f))
				{
					g.DrawEllipse(ring, dot);
				}
				UiTheme.PaintGlow(g, dot.X + 15, dot.Y + 15, 22f, Color.FromArgb(56, 190, 196, 208));
				using (SolidBrush core = new SolidBrush(Color.FromArgb(230, 236, 246)))
				{
					g.FillEllipse(core, dot.X + 11f, dot.Y + 11f, 8f, 8f);
				}
			}
			else
			{
				using (SolidBrush db = new SolidBrush(Color.FromArgb(100, 18, 20, 24)))
				{
					g.FillEllipse(db, dot);
				}
				using (Pen ring = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
				{
					g.DrawEllipse(ring, dot);
				}
			}
			Txt(g, name, FFlowName, Color.FromArgb(222, 230, 243), new RectangleF(x + 41, y + 7, 243, 18), StringAlignment.Near, StringAlignment.Near);
			Txt(g, sub, FFlowSub, UiTheme.TextFaint, new RectangleF(x + 41, y + 26, 243, 16), StringAlignment.Near, StringAlignment.Near);
		}

		// ==================== progress（V4 Flow Deck） ====================
		private void DrawProgress(Graphics g)
		{
			int leftX = 64;
			// eyebrow
			UiTheme.FillHorizontalFade(g, new RectangleF(leftX, 201f, 30f, 1f), Color.FromArgb(191, 157, 204, 255));
			Txt(g, Ls("DEPLOYING · " + _stageEn), FEyebrow, Color.FromArgb(120, 129, 143), new RectangleF(leftX + 39, 196, 560, 14), StringAlignment.Near, StringAlignment.Near);
			// 超大百分比（118px 金属渐变）
			RectangleF pctRect = new RectangleF(leftX, 223, 400, 106);
			using (Brush metal = UiTheme.MetalBrush(pctRect))
			using (StringFormat pctSf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
			{
				UiTheme.DrawText(g, ((int)Math.Round(_displayPercent)) + "%", FPercent, metal, pctRect, pctSf);
			}
			// 阶段标题（29px）
			Txt(g, _stageCn, FTitleProgress, UiTheme.TextMain, new RectangleF(leftX, 349, 560, 36), StringAlignment.Near, StringAlignment.Near);
			// 描述
			Txt(g, _stageDesc, FDesc, UiTheme.TextDim, new RectangleF(leftX, 392, 440, 44), StringAlignment.Near, StringAlignment.Near);
			// amber 警告
			UiTheme.DrawWarnTriangle(g, new RectangleF(leftX + 1, 457, 12.6f, 11.4f), UiTheme.Warn, 1.3f);
			Txt(g, "短暂黑屏、断网或多次重启属于正常流程，请勿手动关机。", FNotice, Color.FromArgb(158, 143, 121), new RectangleF(leftX + 22, 456, 480, 34), StringAlignment.Near, StringAlignment.Near);
			// 右侧 5 步「当前轨道」
			DrawRail(g, new Rectangle(816, 156, 330, 348), 5, false);
			// 丝绸曲线进度（V4 新路径）
			DrawWave(g);
			// 曲线下方小字
			Txt(g, Ls("RYANOS" + (_pkgLabel.Length > 7 ? " " + _pkgLabel.Substring(7) : "")), FWaveMeta, Color.FromArgb(74, 80, 87), new RectangleF(64, 713, 500, 14), StringAlignment.Near, StringAlignment.Near);
			Txt(g, Ls(((int)Math.Round(_displayPercent)) + "% · " + _stageEn), FWaveMeta, Color.FromArgb(74, 80, 87), new RectangleF(500, 713, 636, 14), StringAlignment.Far, StringAlignment.Near);
		}

		// ==================== 丝绸曲线（V4 路径：viewBox 1200×125，区域 (0,577,1200,125)） ====================
		private static readonly PointF[] WavePath = BuildWavePath();

		private static PointF[] BuildWavePath()
		{
			List<PointF> pts = new List<PointF>();
			// M-25 80 C130 28 245 104 405 70 S680 22 855 60 S1085 102 1225 48（y += 577）
			// S 首控制点为前一段第二控制点的镜像
			AddCubic(pts, 120, new PointF(-25, 657), new PointF(130, 605), new PointF(245, 681), new PointF(405, 647));
			AddCubic(pts, 120, new PointF(405, 647), new PointF(565, 613), new PointF(680, 599), new PointF(855, 637));
			AddCubic(pts, 120, new PointF(855, 637), new PointF(1030, 675), new PointF(1085, 679), new PointF(1225, 625));
			return pts.ToArray();
		}

		private static void AddCubic(List<PointF> pts, int steps, PointF p0, PointF c1, PointF c2, PointF p1)
		{
			for (int i = 1; i <= steps; i++)
			{
				float t = i / (float)steps;
				float mt = 1f - t;
				float x = mt * mt * mt * p0.X + 3f * mt * mt * t * c1.X + 3f * mt * t * t * c2.X + t * t * t * p1.X;
				float y = mt * mt * mt * p0.Y + 3f * mt * mt * t * c1.Y + 3f * mt * t * t * c2.Y + t * t * t * p1.Y;
				pts.Add(new PointF(x, y));
			}
		}

		// V4 渐变：#5b93f0(a.1) → #9dccff(.5) → #e3f1ff(1)，整体 opacity .45
		private static Color WaveColorAt(float x)
		{
			float u = (x + 25f) / 1250f;
			if (u < 0f)
			{
				u = 0f;
			}
			if (u > 1f)
			{
				u = 1f;
			}
			Color c0 = Color.FromArgb(120, 124, 130);
			Color c1 = Color.FromArgb(190, 195, 203);
			Color c2 = Color.FromArgb(242, 245, 250);
			float[] stops = new float[3] { 0.1f, 0.5f, 1f };
			Color[] cols = new Color[3] { c0, c1, c2 };
			int[] alphas = new int[3] { 11, 115, 115 };
			if (u <= stops[0])
			{
				float t = u / Math.Max(0.0001f, stops[0]);
				return Color.FromArgb((int)(alphas[0] * t), c0);
			}
			for (int i = 0; i < 2; i++)
			{
				if (u >= stops[i] && u <= stops[i + 1])
				{
					float t = (u - stops[i]) / Math.Max(0.0001f, stops[i + 1] - stops[i]);
					return Color.FromArgb(
						(int)(alphas[i] + (alphas[i + 1] - alphas[i]) * t),
						(int)(cols[i].R + (cols[i + 1].R - cols[i].R) * t),
						(int)(cols[i].G + (cols[i + 1].G - cols[i].G) * t),
						(int)(cols[i].B + (cols[i + 1].B - cols[i].B) * t));
				}
			}
			return Color.FromArgb(alphas[2], c2);
		}

		private void DrawWave(Graphics g)
		{
			float pct = Math.Max(0f, Math.Min(100f, _displayPercent));
			int cut = (int)((WavePath.Length - 1) * pct / 100f);
			if (cut < 1 && pct > 0f)
			{
				cut = 1;
			}
			// 第 1 层：2px 半透明白描边（全路径）
			using (Pen basePen = new Pen(Color.FromArgb(23, 255, 255, 255), 2f))
			{
				basePen.StartCap = LineCap.Round;
				basePen.EndCap = LineCap.Round;
				g.DrawLines(basePen, WavePath);
			}
			// 第 2 层：9px 渐变粗线 + 光晕（模糊近似，参考渲染实测亮度校准），进度截取
			if (cut >= 1)
			{
				DrawWaveSegments(g, WavePath, cut, 15f, 0.04f);
				DrawWaveSegments(g, WavePath, cut, 9f, 0.2f);
			}
			// 第 3 层：3px 渐变细线
			if (cut >= 1)
			{
				DrawWaveSegments(g, WavePath, cut, 3f, 0.5f);
			}
		}

		private void DrawWaveSegments(Graphics g, PointF[] pts, int cut, float width, float alphaScale)
		{
			int end = Math.Min(pts.Length - 1, cut + 6);
			using (Pen p = new Pen(Color.White, width))
			{
				p.StartCap = LineCap.Round;
				p.EndCap = LineCap.Round;
				for (int i = 0; i < end; i++)
				{
					Color c = WaveColorAt(pts[i].X);
					p.Color = Color.FromArgb((int)Math.Min(255f, c.A * alphaScale), c.R, c.G, c.B);
					g.DrawLine(p, pts[i], pts[i + 1]);
				}
			}
		}

		// ==================== done（V4 Flow Deck） ====================
		private void DrawDone(Graphics g)
		{
			int leftX = 64;
			// 64px 绿色玻璃圆角方块 + 对勾
			Rectangle mark = new Rectangle(leftX, 253, 64, 64);
			UiTheme.PaintGlow(g, mark.X + 32, mark.Y + 32, 46f, Color.FromArgb(36, 200, 207, 217));
			using (GraphicsPath mp = UiTheme.RoundRect(mark, 22))
			{
				using (SolidBrush mb = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
				{
					g.FillPath(mb, mp);
				}
				using (Pen mb2 = new Pen(Color.FromArgb(61, 220, 226, 236), 1f))
				{
					g.DrawPath(mb2, mp);
				}
				GraphicsState gs = g.Save();
				g.SetClip(mp);
				using (LinearGradientBrush hb = new LinearGradientBrush(new Rectangle(mark.X, mark.Y, 64, 22), Color.FromArgb(30, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
				{
					g.FillRectangle(hb, new Rectangle(mark.X, mark.Y, 64, 22));
				}
				g.Restore(gs);
			}
			UiTheme.DrawCheck(g, new RectangleF(mark.X + 17, mark.Y + 17, 31, 31), Color.FromArgb(210, 216, 226), 3.2f);
			// 标题（48px）
			Txt(g, "部署完成", FTitleDone, UiTheme.TextMain, new RectangleF(leftX, 341, 500, 58), StringAlignment.Near, StringAlignment.Near);
			// 描述
			string pkgText = _pkgLabel.Length > 0 ? _pkgLabel : "RyanOS";
			Txt(g, pkgText + " 已完成配置。保存当前工作后重启电脑，首次初始化可能需要数分钟，期间请勿断电。", FDesc, UiTheme.TextDim, new RectangleF(leftX, 410, 540, 48), StringAlignment.Near, StringAlignment.Near);
			// 小提示
			Txt(g, "如需进阶调试精进提升，可点击右侧作者头像联系。", FTip, Color.FromArgb(117, 124, 134), new RectangleF(leftX, 460, 520, 22), StringAlignment.Near, StringAlignment.Near);
			if (_restartScheduled)
			{
				double remain = (_restartAt - DateTime.Now).TotalSeconds;
				int sec = Math.Max(0, (int)Math.Ceiling(remain));
				Txt(g, "系统将在 " + sec + " 秒后自动重启", FTextAction, UiTheme.Ok, new RectangleF(leftX, 484, 320, 20), StringAlignment.Near, StringAlignment.Near);
			}
			// 按钮行（热区 = BtnReboot / BtnLater）
			bool hoverReboot = HotIdAtCurrent() == 20;
			UiTheme.PaintCta(g, BtnReboot, 999, hoverReboot, false, true);
			Txt(g, "立即重启", FBtn, Color.White, new RectangleF(BtnReboot.X, BtnReboot.Y, BtnReboot.Width, BtnReboot.Height), StringAlignment.Center, StringAlignment.Center);
			bool hoverLater = HotIdAtCurrent() == 21;
			Color laterColor = hoverLater ? Color.FromArgb(200, 228, 240) : Color.FromArgb(168, 186, 204);
			Txt(g, "稍后手动重启", FTextAction, laterColor, new RectangleF(BtnLater.X, BtnLater.Y, BtnLater.Width - 22, BtnLater.Height), StringAlignment.Near, StringAlignment.Center);
			UiTheme.DrawArrow(g, new RectangleF(BtnLater.X + 90, BtnLater.Y + 15, 16, 16), laterColor, 1.8f);
			// 右侧联系卡（350px 圆角 34）
			DrawContactCard(g, new Rectangle(796, 247, 350, 311));
		}

		private void DrawContactCard(Graphics g, Rectangle card)
		{
			UiTheme.PaintDeckGlass(g, card, 34, Color.FromArgb(30, 33, 39), Color.FromArgb(13, 15, 19), 143, 61, true, true);
			int x = card.X + 25;
			Txt(g, "重启后需要进阶优化？", FCardTitle2, UiTheme.TextMain, new RectangleF(x, card.Y + 25, 300, 22), StringAlignment.Near, StringAlignment.Near);
			Txt(g, "点击头像联系作者", FFlowFoot, UiTheme.TextDim, new RectangleF(x, card.Y + 54, 300, 18), StringAlignment.Near, StringAlignment.Near);
			// 两个头像卡（点击直达抖音主页）
			DrawAvatarCard(g, new Rectangle(863, 361, 84, 84), _av1Img, "作者小周", "", HotIdAtCurrent() == 40);
			DrawAvatarCard(g, new Rectangle(995, 361, 84, 84), _av2Img, "作者yanyan", "", HotIdAtCurrent() == 41);
		}

		private void DrawAvatarCard(Graphics g, Rectangle r, Image img, string name, string role, bool hover)
		{
			using (GraphicsPath ap = UiTheme.RoundRect(r, 24))
			{
				GraphicsState st = g.Save();
				g.SetClip(ap);
				if (img != null)
				{
					g.DrawImage(img, r);
				}
				else
				{
					using (SolidBrush fb = new SolidBrush(Color.FromArgb(31, 210, 215, 225)))
					{
						g.FillPath(fb, ap);
					}
				}
				if (hover)
				{
					using (SolidBrush hb = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
					{
						g.FillPath(hb, ap);
					}
				}
				g.Restore(st);
				using (Pen pen = new Pen(hover ? Color.FromArgb(210, 235, 239, 247) : Color.FromArgb(48, 210, 215, 225), 1.5f))
				{
					g.DrawPath(pen, ap);
				}
			}
			Txt(g, name, FPerson, hover ? Color.White : UiTheme.TextMain, new RectangleF(r.X - 10, r.Bottom + 9, r.Width + 20, 16), StringAlignment.Center, StringAlignment.Near);
			if (!string.IsNullOrEmpty(role))
			{
				Txt(g, role, FPersonSub, UiTheme.TextFaint, new RectangleF(r.X - 10, r.Bottom + 27, r.Width + 20, 13), StringAlignment.Center, StringAlignment.Near);
			}
		}

		private void OpenAuthorLink(int id)
		{
			string url = id == 40 ? "https://www.douyin.com/user/MS4wLjABAAAAzuSS0WX5aU_Z4hSc2jjp9i30AgLC-e7UnO0TN8zVIf6N09SAPa2QxqwQivLNxDcR?from_tab_name=main"
				: "https://www.douyin.com/user/MS4wLjABAAAArpFkPNrgcCoJt5L5jbN4JM_U0ldQNR6ZQHHiH-W0B2o-w7BAZ-Ob-fHvruTm516K?from_tab_name=main";
			foreach (string exe in new string[]
			{
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft\\Edge\\Application\\msedge.exe"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft\\Edge\\Application\\msedge.exe")
			})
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
		}

		// ==================== error（V4 Flow Deck） ====================
		private void DrawError(Graphics g)
		{
			int leftX = 64;
			// 红色 eyebrow：DEPLOYMENT INTERRUPTED
			UiTheme.FillHorizontalFade(g, new RectangleF(leftX, 204f, 30f, 1f), Color.FromArgb(204, 255, 129, 117));
			Txt(g, Ls("DEPLOYMENT INTERRUPTED"), FEyebrow, Color.FromArgb(191, 112, 105), new RectangleF(leftX + 39, 199, 600, 14), StringAlignment.Near, StringAlignment.Near);
			// 82px 红玻璃 ✕ 方块
			Rectangle xr = new Rectangle(leftX, 231, 82, 82);
			using (GraphicsPath xp = UiTheme.RoundRect(xr, 26))
			{
				using (SolidBrush xb = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
				{
					g.FillPath(xb, xp);
				}
				using (Pen xe = new Pen(Color.FromArgb(61, 220, 226, 236), 1f))
				{
					g.DrawPath(xe, xp);
				}
			}
			UiTheme.DrawCross(g, new RectangleF(xr.X + 22, xr.Y + 22, 38, 38), UiTheme.Err, 3f);
			// 红色标题
			Txt(g, _errTitle, FTitle, UiTheme.Err, new RectangleF(leftX, 339, 620, 38), StringAlignment.Near, StringAlignment.Near);
			// 提示（含退出码，不含密码/密钥/剧本路径/完整命令）
			Txt(g, _errHint, FDesc, UiTheme.TextDim, new RectangleF(leftX, 385, 620, 44), StringAlignment.Near, StringAlignment.Near);
			// CTA：返回并重新检测（热区 = BtnErrorClose）
			bool hoverClose = HotIdAtCurrent() == 30;
			UiTheme.PaintCta(g, BtnErrorClose, 999, hoverClose, false, true);
			Txt(g, "返回并重新检测", FBtn, Color.White, new RectangleF(BtnErrorClose.X, BtnErrorClose.Y, BtnErrorClose.Width, BtnErrorClose.Height), StringAlignment.Center, StringAlignment.Center);
		}

		// ==================== 部署须知玻璃弹窗 ====================
		private class GuideDialog : Form
		{
			private Point _drag;
			private bool _dragging;
			private bool _hoverBtn;
			private bool _downBtn;
			private readonly Rectangle _btn = new Rectangle(178, 238, 144, 46);
			private readonly float _k = 1f;

			private static readonly Font GTitle = UiTheme.Semi(14f);
			private static readonly Font GBody = UiTheme.Reg(9.5f);
			private static readonly Font GBtn = UiTheme.Semi(9.75f);

			public GuideDialog()
			{
				Text = "部署须知";
				try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
				FormBorderStyle = FormBorderStyle.None;
				StartPosition = FormStartPosition.CenterParent;
				float k = UiTheme.GetScale(this);
				_k = k;
				UiTheme.K = k;
				AutoScaleMode = AutoScaleMode.None;
				ClientSize = new Size(UiTheme.Sc(500), UiTheme.Sc(312));
				BackColor = UiTheme.Bg;
				ShowInTaskbar = false;
				KeyPreview = true;
				Font = UiTheme.Reg(9f);
				SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
				MouseDown += delegate(object s, MouseEventArgs e)
				{
					_dragging = true;
					_drag = e.Location;
					_downBtn = _btn.Contains(new Point((int)Math.Round(e.X / _k), (int)Math.Round(e.Y / _k)));
					Invalidate();
				};
				MouseMove += delegate(object s, MouseEventArgs e)
				{
					if (_dragging)
					{
						Location = new Point(Location.X + e.X - _drag.X, Location.Y + e.Y - _drag.Y);
					}
					bool h = _btn.Contains(new Point((int)Math.Round(e.X / _k), (int)Math.Round(e.Y / _k)));
					if (h != _hoverBtn)
					{
						_hoverBtn = h;
						Invalidate();
					}
					Cursor = h ? Cursors.Hand : Cursors.Default;
				};
				MouseUp += delegate(object s, MouseEventArgs e)
				{
					_dragging = false;
					bool hit = _btn.Contains(new Point((int)Math.Round(e.X / _k), (int)Math.Round(e.Y / _k)));
					_downBtn = false;
					Invalidate();
					if (hit)
					{
						Close();
					}
				};
				KeyDown += delegate(object s, KeyEventArgs e)
				{
					if (e.KeyCode == Keys.Escape)
					{
						Close();
					}
				};
				UiTheme.RoundForm(this, (int)Math.Round(24f * _k));
				Opacity = 1.0;
			}

			protected override void OnPaintBackground(PaintEventArgs e)
			{
				e.Graphics.ScaleTransform(_k, _k);
				UiTheme.DrawBackdropImage(e.Graphics, 500, 312);
			}

			protected override void OnPaint(PaintEventArgs e)
			{
				Graphics g = e.Graphics;
				g.SmoothingMode = SmoothingMode.AntiAlias;
				g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
				UiTheme.DrawBackdropImage(g, Width, Height);
				g.ScaleTransform(_k, _k);
				int W = 500;
				int H = 312;
				UiTheme.PaintDeckGlass(g, new Rectangle(24, 24, W - 48, H - 48), 20, Color.FromArgb(30, 33, 39), Color.FromArgb(13, 15, 19), 150, 60, false, false);
				using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near })
				using (SolidBrush tb = new SolidBrush(UiTheme.TextMain))
				{
					UiTheme.DrawText(g, "部署须知", GTitle, tb, new RectangleF(0, 46, W, 28), sf);
				}
				string[] lines = new string[3]
				{
					"· 接通电源并保持网络稳定，请勿在部署期间强制关机。",
					"· 部署前请备份重要数据，并退出所有安全软件。",
					"· 全自动固定流程，无需选择镜像、路径或手动输入参数。"
				};
				using (StringFormat sf2 = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near })
				using (SolidBrush lb = new SolidBrush(UiTheme.TextDim))
				{
					for (int i = 0; i < lines.Length; i++)
					{
						UiTheme.DrawText(g, lines[i], GBody, lb, new RectangleF(56, 88 + i * 32, W - 112, 26), sf2);
					}
				}
				UiTheme.PaintCta(g, _btn, 999, _hoverBtn, _downBtn, true);
				using (StringFormat sf3 = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
				using (SolidBrush wb = new SolidBrush(Color.White))
				{
					UiTheme.DrawText(g, "我知道了", GBtn, wb, new RectangleF(_btn.X, _btn.Y + 1, _btn.Width, _btn.Height), sf3);
				}
			}
		}
	}
}
