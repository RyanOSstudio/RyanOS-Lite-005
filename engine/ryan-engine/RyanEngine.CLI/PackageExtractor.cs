using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RyanOS.Engine
{
    /// <summary>
    /// 自定义后缀 / 自定义密码部署包的解包器。
    /// 部署包本体是 7z 加密容器，解密后得到标准剧本目录（playbook.conf + Configuration/）。
    /// </summary>
    public static class PackageExtractor
    {
        public static string Extract(string packageFile, string password)
        {
            // 固定解包到引擎目录下的 Playbook。
            // 不放在随机 TEMP 目录里，是因为执行动作的 TrustedInstaller 子进程拿不到父进程的
            // Playbook.Path 和环境变量，只能靠 exe 所在目录推算，随机的 TEMP 路径它无从得知。
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Playbook");
            if (Directory.Exists(dir))
            {
                ClearReadOnly(dir);
                try
                {
                    Directory.Delete(dir, true);
                }
                catch (Exception deleteEx)
                {
                    // 删除失败时改名为备份目录，避免新旧剧本文件混在一起部署
                    try
                    {
                        string backup = dir + ".old_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                        Directory.Move(dir, backup);
                        Console.Error.WriteLine("警告：旧 Playbook 目录被占用，已改名为 " + backup);
                    }
                    catch (Exception moveEx)
                    {
                        Console.Error.WriteLine("警告：清理旧 Playbook 目录失败，部署可能混入旧文件：" + moveEx.Message);
                    }
                }
            }
            Directory.CreateDirectory(dir);

            // 直接用托管解压库读取 7z 容器：密码错误时抛异常，不会出现外部 7z 停下来等人工输入密码而卡死。
            // 注意：必须逐文件提取。整包 ExtractArchive(dir) 在头加密（-mhe=on）的包上会静默只建目录树、
            // 一个文件都不写出来，剧本随后会因为找不到 Executables 下的脚本而全线失败。
            int written = 0;

            // 新格式（RySeal v2）：自研 AES-256-CBC + HMAC-SHA256 封装，7-Zip / 7za 打不开。
            if (RySeal.IsSealed(packageFile))
            {
                try
                {
                    written = RySeal.ExtractTo(packageFile, dir);
                }
                catch (Exception sealedEx)
                {
                    Console.Error.WriteLine("解密失败：" + sealedEx.Message);
                    Cleanup(dir);
                    return null;
                }

                if (written == 0)
                {
                    Console.Error.WriteLine("解密失败：部署包内没有可解出的文件。");
                    Cleanup(dir);
                    return null;
                }
                if (!File.Exists(Path.Combine(dir, "playbook.conf")))
                {
                    Console.Error.WriteLine("解密失败：部署包内缺少 playbook.conf。");
                    Cleanup(dir);
                    return null;
                }

                ClearReadOnly(dir);
                return dir;
            }

            // 旧格式（7z 加密容器）兼容分支
            try
            {
                using (var extractor = new SharpSevenZip.SharpSevenZipExtractor(packageFile, password))
                {
                    foreach (var entry in extractor.ArchiveFileData)
                    {
                        if (entry.IsDirectory) continue;

                        // 防路径穿越：解析出的绝对路径必须以解包目录为前缀，否则跳过该条目
                        string root = Path.GetFullPath(dir);
                        string targetPath = Path.GetFullPath(Path.Combine(dir, entry.FileName));
                        if (!targetPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        {
                            Console.Error.WriteLine("警告：已跳过越界文件条目：" + entry.FileName);
                            continue;
                        }

                        var targetDir = Path.GetDirectoryName(targetPath);
                        if (!string.IsNullOrEmpty(targetDir))
                            Directory.CreateDirectory(targetDir);

                        using (var fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write))
                            extractor.ExtractFile(entry.Index, fs);
                        written++;
                    }
                }
            }
            catch (Exception ex)
            {
                string message = ex.Message ?? string.Empty;
                if (message.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("data error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("CRC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("archive", StringComparison.OrdinalIgnoreCase) >= 0)
                    Console.Error.WriteLine("解密失败：密码错误或部署包已损坏。");
                else
                    Console.Error.WriteLine("解密失败：" + message);
                Cleanup(dir);
                return null;
            }

            if (written == 0)
            {
                Console.Error.WriteLine("解密失败：部署包内没有可解出的文件（密码错误或包已损坏）。");
                Cleanup(dir);
                return null;
            }

            if (!File.Exists(Path.Combine(dir, "playbook.conf")))
            {
                Console.Error.WriteLine("解密失败：部署包内缺少 playbook.conf。");
                Cleanup(dir);
                return null;
            }

            // 部署过程中剧本会改写 .pow / .yml 等文件，先清掉只读属性，否则后续部署会报拒绝访问。
            ClearReadOnly(dir);

            return dir;
        }

        public static void PrintInfo(Shared.Playbook playbook, string playbookDir)
        {
            Console.WriteLine();
            Console.WriteLine("========== 部署包信息 ==========");
            try
            {
                string conf = Path.Combine(playbookDir, "playbook.conf");
                if (File.Exists(conf))
                {
                    string text = File.ReadAllText(conf);
                    PrintTag(text, "Name");
                    PrintTag(text, "ShortDescription");
                    PrintTag(text, "Username");
                    PrintTag(text, "Version");
                    PrintTag(text, "SupportURL");
                }

                int files = Directory.GetFiles(playbookDir, "*", SearchOption.AllDirectories).Length;
                Console.WriteLine("文件数量: " + files);
                Console.WriteLine("剧本名称: " + playbook.Name);
            }
            catch (Exception ex)
            {
                Console.WriteLine("信息读取异常: " + ex.Message);
            }
            Console.WriteLine("================================");
        }

        private static void PrintTag(string text, string tag)
        {
            var m = Regex.Match(text, "<" + tag + ">(.*?)</" + tag + ">", RegexOptions.Singleline);
            if (m.Success) Console.WriteLine(tag + ": " + m.Groups[1].Value.Trim());
        }

        public static void ClearReadOnly(string dir)
        {
            try
            {
                foreach (var file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        var attrs = File.GetAttributes(file);
                        if ((attrs & FileAttributes.ReadOnly) != 0)
                            File.SetAttributes(file, attrs & ~FileAttributes.ReadOnly);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        public static void Cleanup(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                foreach (var file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        var attrs = File.GetAttributes(file);
                        if ((attrs & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, attrs & ~FileAttributes.ReadOnly);
                    }
                    catch
                    {
                    }
                }
                Directory.Delete(dir, true);
            }
            catch
            {
                // 忽略清理失败
            }
        }
    }
}
