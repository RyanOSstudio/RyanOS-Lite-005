using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using RyanUI;

namespace RyanOSDeployer;

public static class Program
{
	// 内置运行组件（引擎/依赖）的解压目录；null 表示未初始化（测试环境回退 exe 同目录）
	public static string PayloadDir;

	[STAThread]
	public static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		UiTheme.InstallLineClickFilter();
		// 2026-12-28：全局异常记录（写日志 + 友好提示），防止“无法处理的异常”黑盒
		try
		{
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs te) { ReportUnexpected(te.Exception); };
			AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs ue) { ReportUnexpected(ue.ExceptionObject as Exception); };
		}
		catch
		{
		}
		if (args != null && args.Length > 0 && string.Equals(args[0], "--thanks", StringComparison.OrdinalIgnoreCase))
		{
			Application.Run(new ThanksForm());
			return;
		}
		if (!IsAdmin())
		{
			try
			{
				string[] commandLineArgs = Environment.GetCommandLineArgs();
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 1; i < commandLineArgs.Length; i++)
				{
					stringBuilder.Append("\"").Append(commandLineArgs[i]).Append("\" ");
				}
				ProcessStartInfo processStartInfo = new ProcessStartInfo();
				processStartInfo.FileName = Application.ExecutablePath;
				processStartInfo.Arguments = stringBuilder.ToString();
				processStartInfo.UseShellExecute = true;
				processStartInfo.Verb = "runas";
				ProcessStartInfo startInfo = processStartInfo;
				Process.Start(startInfo);
				return;
			}
			catch
			{
				MessageBox.Show("本程序需要管理员权限运行。", "RyanOS Deployer", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
		}

		// 释放内置运行组件（引擎、依赖 dll）。按 exe 同目录 → AppData → 临时目录 依次尝试。
		Splash splash = null;
		if (!RuntimeReady())
		{
			splash = new Splash();
			splash.Show();
			Application.DoEvents();
			if (!EnsureRuntime())
			{
				if (splash != null) { try { splash.Hide(); } catch { } }
				MessageBox.Show("初始化失败：无法释放内置运行组件。\r\n请把本程序放到可写的文件夹（如桌面/文档/普通磁盘目录）后重试。", "RyanOS Deployer", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
		}
		if (splash != null) { try { splash.Close(); } catch { } }

		string initial = null;
		string[] commandLineArgs2 = Environment.GetCommandLineArgs();
		if (commandLineArgs2.Length > 1 && File.Exists(commandLineArgs2[1]))
		{
			initial = commandLineArgs2[1];
		}
		DeployerForm form = new DeployerForm();
		if (initial != null)
		{
			string init = initial;
			form.Shown += delegate
			{
				form.LoadInitial(init);
			};
		}
		Application.Run(form);
	}

	public static void ReportUnexpected(Exception ex)
	{
		try
		{
			string log = Path.Combine(Path.GetTempPath(), "RyanOS-deployer-error.log");
			File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + (ex != null ? ex.ToString() : "(null)") + "\r\n\r\n");
			try { System.Windows.Forms.MessageBox.Show("发生了一个意外问题，已记录日志：\r\n" + log + "\r\n\r\n" + (ex != null ? ex.Message : ""), "RyanOS Deployer", MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { }
		}
		catch
		{
		}
	}

	// 已解压过（引擎存在）则直接复用
	private static bool RuntimeReady()
	{
		if (!string.IsNullOrEmpty(PayloadDir) && File.Exists(Path.Combine(PayloadDir, "RyanOS 引擎.exe"))) return true;
		try
		{
			string exeDir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
			string ver = Ver();
			string[] roots = new string[]
			{
				Path.Combine(exeDir, ".RyanOS_Runtime"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RyanOSDeployer"),
				Path.Combine(Path.GetTempPath(), "RyanOSDeployer"),
			};
			foreach (string root in roots)
			{
				string dir = Path.Combine(root, "v" + ver);
				if (File.Exists(Path.Combine(dir, "RyanOS 引擎.exe")))
				{
					PayloadDir = dir;
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	public static bool EnsureRuntime()
	{
		string exeDir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
		string ver = Ver();
		string[] roots = new string[]
		{
			Path.Combine(exeDir, ".RyanOS_Runtime"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RyanOSDeployer"),
			Path.Combine(Path.GetTempPath(), "RyanOSDeployer"),
		};
		foreach (string root in roots)
		{
			try
			{
				string dir = Path.Combine(root, "v" + ver);
				if (File.Exists(Path.Combine(dir, "RyanOS 引擎.exe")))
				{
					PayloadDir = dir;
					return true;
				}
				try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
				Directory.CreateDirectory(dir);
				// 写探针：确认该位置可写
				string probe = Path.Combine(dir, ".probe");
				File.WriteAllText(probe, "1");
				File.Delete(probe);
				// 解压内置组件（临时文件也放在目标目录内，避免外部临时目录不可写）
				string tmp = Path.Combine(dir, ".payload.tmp");
				try
				{
					using (Stream s = typeof(Program).Assembly.GetManifestResourceStream("payload.bin"))
					{
						if (s == null) continue;
						using (FileStream fs = File.Create(tmp))
						{
							s.CopyTo(fs);
						}
					}
					RySeal.ExtractTo(tmp, dir);
				}
				finally
				{
					try { File.Delete(tmp); } catch { }
				}
				if (File.Exists(Path.Combine(dir, "RyanOS 引擎.exe")))
				{
					try
					{
						new DirectoryInfo(root).Attributes |= FileAttributes.Hidden;
						// 清理旧版本目录（每次双击只保留当前版本，不留残留）
						foreach (string old in Directory.GetDirectories(root))
						{
							if (!string.Equals(old, dir, StringComparison.OrdinalIgnoreCase))
							{
								try { Directory.Delete(old, true); } catch { }
							}
						}
					}
					catch
					{
					}
					PayloadDir = dir;
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	private static string Ver()
	{
		try
		{
			return File.GetLastWriteTime(Application.ExecutablePath).ToString("yyyyMMddHHmmss");
		}
		catch
		{
			return "1";
		}
	}

	private static bool IsAdmin()
	{
		try
		{
			WindowsIdentity current = WindowsIdentity.GetCurrent();
			WindowsPrincipal windowsPrincipal = new WindowsPrincipal(current);
			return windowsPrincipal.IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}
}

// 首次解压时的闪屏（进度条扫描动画）
public class Splash : Form
{
	private Panel _bar;
	private int _dir = 1;

	public Splash()
	{
		// DPI：420×180 逻辑 → 物理；控件布局/字体同步放大
		float k = UiTheme.GetScale(this);
		UiTheme.K = k;
		AutoScaleMode = AutoScaleMode.None;
		int S(float v)
		{
			return (int)Math.Round(v * k);
		}
		FormBorderStyle = FormBorderStyle.None;
		StartPosition = FormStartPosition.CenterScreen;
		Size = new Size(S(420), S(180));
		try { base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
		BackColor = Color.FromArgb(5, 4, 9);
		ShowInTaskbar = true;
		Paint += delegate(object sender, PaintEventArgs e2)
		{
			e2.Graphics.ScaleTransform(k, k);
			UiTheme.DrawLogoMark(e2.Graphics, new Rectangle(34, 28, 48, 48));
		};

		Label s = new Label();
		s.Text = "正在准备，请稍候…";
		s.Font = UiTheme.Reg(9.95f * k);
		s.ForeColor = Color.FromArgb(233, 239, 248);
		s.AutoSize = true;
		s.Location = new Point(S(38), S(92));
		s.BackColor = Color.Transparent;
		Controls.Add(s);

		Panel b = new Panel();
		b.BackColor = Color.FromArgb(38, 42, 48);
		b.Location = new Point(S(38), S(128));
		b.Size = new Size(S(344), S(3));
		Controls.Add(b);

		_bar = new Panel();
		_bar.BackColor = Color.FromArgb(76, 123, 191);
		_bar.Location = new Point(S(38), S(128));
		_bar.Size = new Size(S(80), S(3));
		Controls.Add(_bar);

		Timer timer = new Timer { Interval = 16 };
		timer.Tick += delegate
		{
			int x = _bar.Left + _dir * S(6);
			if (x <= S(38)) { x = S(38); _dir = 1; }
			if (x + _bar.Width >= S(38 + 344)) { x = S(38 + 344) - _bar.Width; _dir = -1; }
			_bar.Left = x;
		};
		timer.Start();
		UiTheme.RoundForm(this, 15);
	}

		protected override void OnShown(EventArgs e)
		{
			// 先居中再 base.OnShown（避免加载弹窗先在别处露一下）
			try
			{
				Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
				Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
			}
			catch
			{
			}
			base.OnShown(e);
		}

	protected override void OnPaintBackground(PaintEventArgs e)
	{
		UiTheme.PaintBackdrop(e.Graphics, Width, Height, false);
	}
}
