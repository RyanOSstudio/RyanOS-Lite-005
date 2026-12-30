using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RyanOS.Engine
{
    /// <summary>
    /// 品牌与部署包配置。优先读取 exe 同目录下的 ryan.ini，缺失则使用内置默认值。
    /// </summary>
    public class RyanConfig
    {
        public string Title = "RyanOS";
        public string Version = "0.0.5";
        public string Extension = ".ryan";
        public string Password = RySeal.LegacyPw();
        public bool KeepTemp;

        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static RyanConfig Load()
        {
            var cfg = new RyanConfig();
            try
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                if (string.IsNullOrEmpty(dir)) dir = Directory.GetCurrentDirectory();
                string ini = Path.Combine(dir, "ryan.ini");
                if (File.Exists(ini))
                {
                    Values.Clear();
                    string section = "";
                    foreach (var raw in File.ReadAllLines(ini, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                        if (line.StartsWith("[") && line.EndsWith("]"))
                        {
                            section = line.Substring(1, line.Length - 2).Trim();
                            continue;
                        }
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        Values[section + "." + key] = val;
                    }

                    cfg.Title = Get("brand.Title", cfg.Title);
                    cfg.Version = Get("brand.Version", cfg.Version);
                    cfg.Extension = Get("package.Extension", cfg.Extension);
                    cfg.Password = Get("package.Password", cfg.Password);
                    cfg.KeepTemp = Get("package.KeepTemp", "0") == "1";
                }
            }
            catch
            {
                // 配置读取失败时静默回退到默认值，保证部署不中断
            }

            if (!cfg.Extension.StartsWith(".")) cfg.Extension = "." + cfg.Extension;
            return cfg;
        }

        private static string Get(string key, string fallback)
        {
            string v;
            return Values.TryGetValue(key, out v) && !string.IsNullOrEmpty(v) ? v : fallback;
        }
    }
}
