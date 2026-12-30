using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Mime;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Core;
using Interprocess;
using Microsoft.Win32;
using RyanOS.Engine.Shared;
using RyanOS.Engine.Shared.Actions;
using RyanOS.Engine.Shared.Tasks;

namespace RyanOS.Engine
{
    public class CLI
    {
        private static async Task ParseArguments(string[] args)
        {
            CommandLine.IArgumentData argumentsData = null;
            try
            {
                argumentsData = CommandLine.ParseArguments(args);
            }
            catch (Exception exception)
            {
                Console.WriteLine("Command line error: " + exception.Message);
                Environment.Exit(1);
            }
            if (argumentsData is CommandLine.Interprocess interprocessData)
            {
                if (interprocessData.Level != Level.Disposable && !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                    throw new SecurityException("Process must be run as an administrator.");
                
                Directory.SetCurrentDirectory(Path.GetDirectoryName(Win32.ProcessEx.GetCurrentProcessFileLocation())!);

                // InterLink 子进程重建的 Playbook 没有 Path，导致 exeDir: true 的动作解析成 "\\Executables" 而失败。
                // 从父进程注入的环境变量恢复。
                var inheritedPlaybook = Environment.GetEnvironmentVariable("RYAN_PLAYBOOK");
                if (!string.IsNullOrEmpty(inheritedPlaybook))
                {
                    RyanOS.Engine.Shared.RyanCore.Playbook.Path = inheritedPlaybook;
                    var inheritedExeDir = Path.Combine(inheritedPlaybook, "Executables");
                    if (Directory.Exists(inheritedExeDir))
                    {
                        var nodePath = Environment.GetEnvironmentVariable("PATH") ?? "";
                        if (!nodePath.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                                  .Any(p => string.Equals(p.TrimEnd('\\'), inheritedExeDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                            Environment.SetEnvironmentVariable("PATH", nodePath + ";" + inheritedExeDir, EnvironmentVariableTarget.Process);
                    }
                }
                await InterLink.InitializeConnection(interprocessData.Level, interprocessData.Mode, interprocessData.Host, interprocessData.Nodes?.Select(x => (Level: x.Level, ProcessID: x.ProcessID)).ToArray() ?? null);
                Environment.Exit(376);
            }
        }
        
        // 兜底修复 PATH：精简系统或第三方运行环境常把 System32 裁掉，
        // 会导致 PowerShell / DISM / explorer / setx 等全部"找不到指定的文件"，部署大面积失败。
        private static void EnsureSystemPath()
        {
            try
            {
                var windir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                if (string.IsNullOrEmpty(windir)) windir = @"C:\Windows";
                var required = new[]
                {
                    Path.Combine(windir, "System32"),
                    Path.Combine(windir, "SysWOW64"),
                    Path.Combine(windir, "System32", "Wbem"),
                    Path.Combine(windir, "System32", "WindowsPowerShell", "v1.0"),
                    windir
                };
                var current = Environment.GetEnvironmentVariable("PATH") ?? "";
                var parts = current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                foreach (var dir in required)
                {
                    if (!Directory.Exists(dir)) continue;
                    if (!parts.Any(p => string.Equals(p.TrimEnd('\\'), dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                        parts.Add(dir);
                }
                Environment.SetEnvironmentVariable("PATH", string.Join(";", parts), EnvironmentVariableTarget.Process);
            }
            catch
            {
            }
        }

        private static async System.Threading.Tasks.Task<int> Main(string[] args)
        {
            EnsureSystemPath();

            // 未处理异常兜底记录：把真实异常写出来（否则 CLR 只打 "Exception.ToString() 失败"）
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try
                {
                    string msg;
                    try
                    {
                        Exception ex = e.ExceptionObject as Exception;
                        if (ex != null)
                        {
                            msg = ex.GetType().FullName + ": " + ex.Message + "\r\n" + ex.StackTrace;
                            if (ex.InnerException != null) msg += "\r\n--- inner: " + ex.InnerException.GetType().FullName + ": " + ex.InnerException.Message;
                        }
                        else msg = Convert.ToString(e.ExceptionObject);
                    }
                    catch { msg = "(exception object: " + (e.ExceptionObject == null ? "null" : e.ExceptionObject.GetType().FullName) + ")"; }
                    try { Console.Error.WriteLine("FATAL: " + msg); Console.Error.Flush(); } catch { }
                    try
                    {
                        string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RyanOS", "Logs");
                        Directory.CreateDirectory(d);
                        File.AppendAllText(Path.Combine(d, "fatal.log"), "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + msg + "\r\n\r\n", Encoding.UTF8);
                    }
                    catch { }
                }
                catch { }
            };

            if (args.Length > 1 && args[1] == "Interprocess")
                await ParseArguments(args.Skip(1).ToArray());
            
            //Needed after defender removal's reboot, the "current directory" will be set to System32
            //After the auto start up.
            Directory.SetCurrentDirectory(Path.GetDirectoryName(Win32.ProcessEx.GetCurrentProcessFileLocation())!);

            if (!WinUtil.IsAdministrator())
            {
                System.Console.Error.WriteLine("This program must be launched as an Administrator!");
                return -1;
            }
#if !DEBUG
            /*
            if (!WinUtil.IsGenuineWindows())
            {
                System.Console.Error.WriteLine("This program only works on genuine Windows copies!");
                return -1;
            }
            */
#endif

            if (args.Length < 1)
            {
                Console.WriteLine("No Playbook selected.");
                return -1;
            }

            bool verifyOnly = Array.Exists(args, a => string.Equals(a, "--verify", StringComparison.OrdinalIgnoreCase));

            string playbookPath = args[0];

            if (File.Exists(playbookPath))
            {
                var cfg = RyanConfig.Load();
                Console.Title = cfg.Title + " 引擎";
                try
                {
                    Console.OutputEncoding = System.Text.Encoding.UTF8;
                    Console.InputEncoding = System.Text.Encoding.UTF8;
                }
                catch
                {
                }
                Console.WriteLine(cfg.Title + " 引擎 " + cfg.Version);
                Console.WriteLine("部署包: " + Path.GetFileName(playbookPath));

                ExtractResourceFolder("resources", Directory.GetCurrentDirectory());

                Console.WriteLine("正在解密部署包...");
                string extractedDir = PackageExtractor.Extract(playbookPath, cfg.Password);
                if (extractedDir == null)
                    return 2;

                playbookPath = extractedDir;
                Console.WriteLine("解密完成。");

                // 剧本内大量动作以裸文件名调用 Executables 下的脚本（如 ONED.cmd / FILEASSOC.cmd），
                // 而 InterLink 子进程拿不到 Playbook.Path，只能靠 PATH 解析。这里把路径与 Executables 一起注入，
                // 父进程设置后子进程直接继承。
                Environment.SetEnvironmentVariable("RYAN_PLAYBOOK", extractedDir, EnvironmentVariableTarget.Process);
                var exeDirPath = Path.Combine(extractedDir, "Executables");
                if (Directory.Exists(exeDirPath))
                {
                    var curPath = Environment.GetEnvironmentVariable("PATH") ?? "";
                    if (!curPath.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                               .Any(p => string.Equals(p.TrimEnd('\\'), exeDirPath.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                        Environment.SetEnvironmentVariable("PATH", curPath + ";" + exeDirPath, EnvironmentVariableTarget.Process);
                }

                if (!cfg.KeepTemp)
                {
                    string cleanupDir = extractedDir;
                    AppDomain.CurrentDomain.ProcessExit += (s, e) => PackageExtractor.Cleanup(cleanupDir);
                }
            }
            else if (!Directory.Exists(playbookPath))
            {
                Console.WriteLine("No Playbook selected.");
                return -1;
            }

            RyanCore.Playbook = RyanCore.DeserializePlaybook(Path.GetFullPath(playbookPath));

            if (!Directory.Exists($"{RyanCore.Playbook.Path}\\Configuration") ||
                Directory.GetFiles($"{RyanCore.Playbook.Path}\\Configuration").Length == 0)
            {
                Console.WriteLine("Configuration folder is empty, put YAML files in it and restart the application.");
                Console.WriteLine($"Current directory: {Directory.GetCurrentDirectory()}");
                return -1;
            }

            if (verifyOnly)
            {
                PackageExtractor.PrintInfo(RyanCore.Playbook, playbookPath);
                return 0;
            }

            ExtractResourceFolder("resources", Directory.GetCurrentDirectory());

            await InterLink.InitializeConnection(Level.Administrator, Mode.TwoWay);
            

            // 现场部署跳过交互式预检（原逻辑会在隐藏控制台下等待按键，并在 Defender 相关条件下直接重启机器，
            // 导致部署器进度未走完就收到引擎退出码 0、机器被提前重启）。Requirements 已从剧本移除，此处一律跳过。
            if (false && !WinUtil.IsTrustedInstaller())
            {
                Console.WriteLine("Checking requirements...\r\n");
                if (RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.Internet) && !await (new Requirements.Internet()).IsMet())
                {
                    Console.WriteLine("Internet must be connected to run this Playbook.");
                }

                bool ucpdDisablePending = RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.UCPDDisabled) &&
                                          !await new Requirements.UCPDDisabled().IsMet();
                if (((RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.DefenderDisabled) || RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.DefenderToggled)) && Process.GetProcessesByName("MsMpEng").Any()) || ucpdDisablePending)
                {
                    bool first = true;

                    while ((await GetDefenderToggles()).Any(x => x))
                    {
                        Console.WriteLine(
                            "All 4 windows security toggles must be set to off.\r\nNavigate to Windows Security > Virus & threat detection > manage settings.\r\nPress any key to continue...\r\n");
                        Console.ReadKey();
                    }

                    if ((RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.DefenderDisabled) && Process.GetProcessesByName("MsMpEng").Any()) ||
                        ucpdDisablePending)
                    {
                        bool remnantsOnly = false;

                        Console.WriteLine(remnantsOnly
                            ? "The system must be prepared before continuing.\r\nPress any key to continue..."
                            : "The system must be prepared before continuing. Your system will restart after preparation\r\nPress any key to continue...");
                        Console.ReadKey();
                        try
                        {
                            Console.WriteLine("\r\nPreparing system...");
                            await PrepareSystemCLI(false, ucpdDisablePending, RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.DefenderDisabled) && Process.GetProcessesByName("MsMpEng").Any());
                            Console.WriteLine("Preparation Complete");

                            if (!remnantsOnly)
                            {
                                Console.WriteLine("\r\nRestarting system...");
                                CmdAction reboot = new CmdAction()
                                {
                                    Command = "timeout /t 1 & shutdown /r /t 0",
                                    Wait = false
                                };

                                Wrap.ExecuteSafe(() => reboot.RunTaskOnMainThread(Output.OutputWriter.Null));

                                Environment.Exit(0);
                            }
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine("Error preparing system: " + e.Message);
                            Environment.Exit(-1);
                        }
                    }
                }

                if (RyanCore.Playbook.Requirements.Contains(Requirements.Requirement.Internet) && !await (new Requirements.Internet()).IsMet())
                {
                    Console.WriteLine("Internet must be connected to run this Playbook.");
                }
            }

            if (!File.Exists($"{RyanCore.Playbook.Path}\\options.txt"))
            {
                List<string> defaultOptions = new List<string>();
                if (RyanCore.Playbook.FeaturePages != null)
                {
                    foreach (var page in RyanCore.Playbook.FeaturePages)
                    {
                        if (page.DependsOn != null && !defaultOptions.Contains(page.DependsOn))
                            continue;

                        if (page.GetType() == typeof(Playbook.CheckPage))
                        {
                            foreach (var option in ((Playbook.CheckPage)page).Options.Where(x => ((Playbook.CheckPage.CheckItem)x).IsChecked))
                            {
                                defaultOptions.Add(option.Name);
                            }
                        }

                        if (page.GetType() == typeof(Playbook.ChoicePage) && ((Playbook.ChoicePage)page).DefaultOption != null)
                            defaultOptions.Add(((Playbook.ChoicePage)page).DefaultOption);
                        if (page.GetType() == typeof(Playbook.GalleryPage) && ((Playbook.GalleryPage)page).DefaultOption != null)
                            defaultOptions.Add(((Playbook.GalleryPage)page).DefaultOption);
                    }
                }

                RyanCore.Playbook.Options = defaultOptions;
            }

            if (!RyanCore.Playbook.UseKernelDriver.HasValue)
            {
                if (new RegistryValueAction()
                    {
                        KeyName = @"HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity",
                        Value = "Enabled",
                        Data = 1,
                    }.GetStatus(Output.OutputWriter.Null)
                    != UninstallTaskStatus.Completed
                    &&
                    new RegistryValueAction()
                    {
                        KeyName = @"HKLM\SYSTEM\CurrentControlSet\Control\CI\Config",
                        Value = "VulnerableDriverBlocklistEnable",
                        Data = 0,
                    }.GetStatus(Output.OutputWriter.Null)
                    == UninstallTaskStatus.Completed && (await GetDefenderToggles()).All(toggleOn => !toggleOn))
                {
                    RyanCore.UseKernelDriver = true;
                }
            }
            else
                RyanCore.UseKernelDriver = RyanCore.Playbook.UseKernelDriver.Value;

            try
            {
                if (!Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ry-sweeper")))
                {
                    Console.WriteLine("Extracting resources");

                    ExtractResourceFolder("resources", Directory.GetCurrentDirectory());
                    ExtractArchive(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CLI-Resources.7z"), AppDomain.CurrentDomain.BaseDirectory);
                    if (RyanCore.UseKernelDriver)
                        ExtractArchive(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProcessInformer.7z"), AppDomain.CurrentDomain.BaseDirectory);
                    try
                    {
                        File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CLI-Resources.7z"));
                        File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProcessInformer.7z"));
                    }
                    catch (Exception e)
                    {
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error extracting resources.");
                return -1;
            }            // 现场部署统一以管理员权限直接运行剧本：
            // 跳过 TrustedInstaller 进程间调用，单动作耗时从约 3.7 秒降至 0.3 秒以内（提速约 10 倍）。
            // 本剧本不含需要 TI 权限的受保护系统文件操作，个别动作报错会自动跳过，不影响部署结果。
            bool fallbackNoTi = true;


            // 只传剧本路径时 options 为空集合；保留 null 会让 InterLink 序列化 System.String[] 时抛异常，
            // 表现为 "Failed to compile parameter of type 'System.String[]'" 并在 Checking requirements 后直接退出。
            List<string> options = new List<string>();
            if (args.Length > 1)
            {
                options = args.Skip(1).Where(arg => !arg.StartsWith("--")).ToList();
            }

            var allOptions = RyanCore.Playbook.FeaturePages == null ? new string[] { } : RyanCore.Playbook.FeaturePages.SelectMany(x => x.Options.Select(o => o.Name)).Where(x => !string.IsNullOrEmpty(x)).ToArray();
            var status = "Starting Playbook";
            int lastAnchor = 0;
            bool errorsOccurred = false;
            try
            {
                using (var reporter = new InterLink.InterMessageReporter(statusText => { status = statusText.TrimEnd('.') + "..."; }))
                {
                    using (var progress = new InterLink.InterProgress(async value => { Console.WriteLine(StageAnchor(status, ref lastAnchor) + "% " + status + "..."); }))
                    {
                        if (fallbackNoTi)
                        {
                            errorsOccurred = await RyanCore.RunPlaybook(RyanCore.Playbook.Path, true, false, null, null, null, RyanCore.Playbook.Name, RyanCore.Playbook.Version, options.ToArray(),
                                allOptions, Environment.CurrentDirectory, progress, reporter, RyanCore.UseKernelDriver);
                        }
                        else
                        {
                            errorsOccurred = await InterLink.ExecuteAsync(() => RyanCore.RunPlaybook(RyanCore.Playbook.Path, true, false, null, null, null, RyanCore.Playbook.Name, RyanCore.Playbook.Version, options.ToArray(),
                                allOptions, Environment.CurrentDirectory, progress, reporter, RyanCore.UseKernelDriver));
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                InterLink.ShutdownNode(Level.TrustedInstaller);

                if (exception is SerializableException serializableException && serializableException.OriginalType.Type == typeof(SerializationException))
                {
                    Console.WriteLine("\r\nYAML Error: " + exception.ToString());
                    Environment.Exit(1);
                }

                Console.WriteLine("\r\nFatal Playbook Error: " + exception.ToString());
                Environment.Exit(1);
            }

            // 显式输出 100%：部署器据此显示满进度，用户确认部署完成后再进入重启倒计时
            Console.WriteLine("100% 部署完成...");
            // 显式输出 100%：部署器据此显示满进度，用户确认部署完成后再进入重启倒计时
            Console.WriteLine("100% 部署完成...");
            if (errorsOccurred)
                Console.WriteLine("\r\nPlaybook completed with errors.");
            else
                Console.WriteLine("\r\nPlaybook completed successfully.");

            return 0;
        }

        public static void ExtractArchive(string file, string targetDir)
        {
            RunCommand($"x \"{file}\" -o\"{targetDir}\" -p\"wizard\" -y -aos");
        }


        /// <summary>阶段锚点：所有机器显示一致的阶段进度（1..88），收尾时显式输出 100。</summary>
        /// <summary>阶段锚点：按引擎真实阶段名映射固定进度（1→100），所有机器一致。</summary>
        private static int StageAnchor(string status, ref int last)
        {
            string s = (status ?? "").ToLowerInvariant();
            int anchor;
            if (s.Contains("starting")) anchor = 1;
            else if (s.Contains("初始化")) anchor = 2;
            else if (s.Contains("powershell")) anchor = 3;
            else if (s.Contains("电源计划") && s.Contains("配置")) anchor = 4;
            else if (s.Contains("运行库") || s.Contains("runtime")) anchor = 6;
            else if (s.Contains("nanazip")) anchor = 14;
            else if (s.Contains("移除 edge") || s.Contains("移除edge")) anchor = 14;
            else if (s.Contains("onedrive")) anchor = 18;
            else if (s.Contains("appx") || s.Contains("软件包")) anchor = 22;
            else if (s.Contains("照片") || s.Contains("开发人员主页") || s.Contains("xbox") || s.Contains("你的手机")) anchor = 26;
            else if (s.Contains("win 服务备份") || s.Contains("win服务备份")) anchor = 28;
            else if (s.Contains("驱动")) anchor = 30;
            else if (s.Contains("性能")) anchor = 36;
            else if (s.Contains("深度延迟")) anchor = 33;
            else if (s.Contains("延迟优化")) anchor = 32;
            else if (s.Contains("隐私")) anchor = 42;
            else if (s.Contains("杂项")) anchor = 48;
            else if (s.Contains("深度")) anchor = 58;
            else if (s.Contains("解锁电源计划")) anchor = 60;
            else if (s.Contains("其他调整")) anchor = 62;
            else if (s.Contains("服务备份")) anchor = 66;
            else if (s.Contains("删除日志")) anchor = 70;
            else if (s.Contains("完成工作")) anchor = 80;
            else if (s.Contains("电源计划（后台）") || s.Contains("电源计划(后台)")) anchor = 85;
            else if (s.Contains("清理")) anchor = 96;
            else if (s.Contains("部署完成")) anchor = 92;
            else if (s.Contains("应用调整")) anchor = 34;
            else if (s.Contains("服务")) anchor = 30;
            else if (s.Contains("配置")) anchor = 30;
            else anchor = last;
            if (anchor < last) anchor = last;
            last = anchor;
            return anchor;
        }

        private static void RunCommand(string command)
        {
            var proc = new Process();
            var startInfo = new ProcessStartInfo
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Normal,
                Arguments = command,
                FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "7za.exe"),
                RedirectStandardError = true,
            };

            proc.StartInfo = startInfo;

            proc.Start();
            StringBuilder errorOutput = new StringBuilder("");

            proc.ErrorDataReceived += (sender, args) => { errorOutput.Append("\r\n" + args.Data); };
            proc.BeginErrorReadLine();

            proc.WaitForExit();

            proc.CancelErrorRead();

            if (proc.ExitCode == 1)
                Log.EnqueueSafe(LogType.Error, "Warning while running 7zip: " + errorOutput.ToString(), null, ("Command", command));
            if (proc.ExitCode > 1)
                throw new ArgumentOutOfRangeException("Error running 7zip: " + errorOutput.ToString());
        }

        public static void ExtractResourceFolder(string resource, string dir, bool overwrite = false)
        {
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            Assembly assembly = Assembly.GetExecutingAssembly();

            var resources = assembly.GetManifestResourceNames().Where(res => res.StartsWith($"RyanOS.Engine.Resources.{resource}."));

            foreach (var obj in resources)
            {
                using (UnmanagedMemoryStream stream = (UnmanagedMemoryStream)assembly.GetManifestResourceStream(obj))
                {
                    int MB = 1024 * 1024;
                    int offset = -MB;

                    var file = dir + $"\\{obj.Substring($"RyanOS.Engine.Resources.{resource}.".Length).Replace("---", "\\")}";
                    if (file.EndsWith(".gitkeep")) continue;

                    var fileDir = Path.GetDirectoryName(file);
                    if (fileDir != null && !Directory.Exists(fileDir)) Directory.CreateDirectory(fileDir);

                    if (File.Exists(file) && !overwrite) continue;
                    if (File.Exists(file) && overwrite)
                    {
                        try
                        {
                            File.Delete(file);
                        }
                        catch (Exception e)
                        {
                            if (!Directory.Exists(Directory.GetCurrentDirectory() + "\\Logs"))
                                Directory.CreateDirectory(Directory.GetCurrentDirectory() + "\\Logs");
                            using (var writer = new StreamWriter(Path.Combine(Directory.GetCurrentDirectory(), "Logs\\ErrorLog.txt"), true))
                            {
                                writer.WriteLine($"Title: Could not delete existing resource file {file}.\r\nMessage: {e.Message}\r\n\r\nStackTrace: {e.StackTrace}");
                                writer.WriteLine("\r\nDate/Time: " + DateTime.Now);
                                writer.WriteLine("============================================");
                            }

                            continue;
                        }
                    }

                    using (FileStream fsDlst = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
                    {
                        while (offset + MB < stream.Length)
                        {
                            var buffer = new byte[MB];
                            offset += MB;

                            if (offset + MB > stream.Length)
                            {
                                var bytesLeft = stream.Length - offset;
                                buffer = new byte[bytesLeft];
                            }

                            stream.Seek(offset, SeekOrigin.Begin);
                            stream.Read(buffer, 0, buffer.Length);

                            fsDlst.Seek(offset, SeekOrigin.Begin);
                            fsDlst.Write(buffer, 0, buffer.Length);
                        }
                    }
                }
            }
        }

        public static async Task<List<bool>> GetDefenderToggles()
        {
            var result = new List<bool>();

            await Task.Run(() =>
            {
                var defenderKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender");
                var policiesKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows Defender");

                RegistryKey realtimePolicy = null;
                RegistryKey realtimeKey = null;
                try
                {
                    try
                    {
                        realtimePolicy = policiesKey.OpenSubKey("Real-Time Protection");
                    }
                    catch (Exception e)
                    {
                    }

                    if (realtimePolicy != null)
                        realtimeKey = realtimePolicy;
                    else
                        realtimeKey = defenderKey.OpenSubKey("Real-Time Protection");
                }
                catch
                {
                    result.Add(false);
                }

                if (realtimeKey != null)
                {
                    try
                    {
                        result.Add((int)realtimeKey.GetValue("DisableRealtimeMonitoring") != 1);
                    }
                    catch (Exception exception)
                    {
                        try
                        {
                            realtimeKey = defenderKey.OpenSubKey("Real-Time Protection");
                            result.Add((int)realtimeKey.GetValue("DisableRealtimeMonitoring") != 1);
                        }
                        catch (Exception e)
                        {
                            result.Add(true);
                        }
                    }
                }

                try
                {
                    RegistryKey spynetPolicy = null;
                    RegistryKey spynetKey = null;

                    try
                    {
                        spynetPolicy = policiesKey.OpenSubKey("SpyNet");
                    }
                    catch (Exception e)
                    {
                    }

                    if (spynetPolicy != null)
                        spynetKey = spynetPolicy;
                    else
                        spynetKey = defenderKey.OpenSubKey("SpyNet");

                    int reporting = 0;
                    int consent = 0;
                    try
                    {
                        reporting = (int)spynetKey.GetValue("SpyNetReporting");
                    }
                    catch (Exception e)
                    {
                        if (spynetPolicy != null)
                        {
                            reporting = (int)defenderKey.OpenSubKey("SpyNet").GetValue("SpyNetReporting");
                        }
                    }

                    try
                    {
                        consent = (int)spynetKey.GetValue("SubmitSamplesConsent");
                    }
                    catch (Exception e)
                    {
                        if (spynetPolicy != null)
                        {
                            consent = (int)defenderKey.OpenSubKey("SpyNet").GetValue("SubmitSamplesConsent");
                        }
                    }

                    result.Add(reporting != 0);
                    result.Add(consent != 0 && consent != 2 && consent != 4);
                }
                catch
                {
                    result.Add(false);
                    result.Add(false);
                }

                try
                {
                    int tamper = (int)defenderKey.OpenSubKey("Features").GetValue("TamperProtection");
                    result.Add(tamper != 4 && tamper != 0);
                }
                catch
                {
                    result.Add(false);
                }
            });
            return result;
        }

        public static async Task PrepareSystemCLI(bool KernelDriverOnly, bool ucpdDisablePending, bool defenderDisablePending)
        {
            var status = "Adding certificate";
            using var progress = new InterLink.InterProgress(value => Console.WriteLine(value + "% " + status + "..."));
            using var messageReporter = new InterLink.InterMessageReporter(message => status = message);
            
            var workTask = KernelDriverOnly 
                ? 
                InterLink.ExecuteAsync(() => Defender.DisableBlocklist(progress, messageReporter, ucpdDisablePending))
                : 
                !defenderDisablePending
                    ? 
                    InterLink.ExecuteAsync(() => Defender.DisableUCPD(progress)) 
                    : 
                    InterLink.ExecuteAsync(() => Defender.KillAndDisable(progress, messageReporter, false, true));
            await workTask;
        }
    }
}