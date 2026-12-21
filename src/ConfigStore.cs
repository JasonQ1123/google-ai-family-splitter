using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 本地配置读写（自动记住上次成员名单与偏好设置）。
    /// </summary>
    public static class ConfigStore
    {
        public static string GetConfigFilePath()
        {
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            if (IsDirectoryWritable(AppDomain.CurrentDomain.BaseDirectory))
            {
                return localPath;
            }
            string appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GoogleAiSplitter");
            return Path.Combine(appDataDir, "config.json");
        }

        private static bool IsDirectoryWritable(string dirPath)
        {
            try
            {
                if (!Directory.Exists(dirPath))
                {
                    return false;
                }
                string probe = Path.Combine(dirPath, ".write_test_" + Guid.NewGuid().ToString("N"));
                using (FileStream fs = File.Create(probe, 1, FileOptions.DeleteOnClose))
                {
                    // 测试是否可写
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static AppConfig CreateDefault()
        {
            AppConfig cfg = new AppConfig();
            cfg.Tier = "Ultra5x";
            cfg.MemberCount = 6;
            cfg.PaymentDate = DateTime.Today.ToString("yyyy-MM-dd");
            cfg.ExchangeRate = 7.25m;
            cfg.RateSourceNote = "默认汇率";
            cfg.UseActualTotalCny = false;
            cfg.ActualTotalCny = 0m;
            cfg.WaiveLeaderFixedFee = false;
            cfg.EnableLeaderSubsidy = false;
            cfg.LeaderSubsidyPerMemberCny = 5.00m;
            cfg.AgyBrainDir = "";
            cfg.Members = new List<MemberInput>();
            for (int i = 0; i < 6; i++)
            {
                string name = i == 0 ? "车头" : string.Format("成员{0}", i + 1);
                cfg.Members.Add(new MemberInput(name, 0m));
            }
            return cfg;
        }

        public static AppConfig ParseConfigJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return CreateDefault();
            }

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                AppConfig cfg = serializer.Deserialize<AppConfig>(json);
                if (cfg == null)
                {
                    return CreateDefault();
                }

                if (cfg.MemberCount < 1 || cfg.MemberCount > 6)
                {
                    cfg.MemberCount = 6;
                }
                if (cfg.ExchangeRate <= 0m)
                {
                    cfg.ExchangeRate = 7.25m;
                }
                if (cfg.AgyBrainDir == null)
                {
                    cfg.AgyBrainDir = "";
                }
                if (cfg.Members == null)
                {
                    cfg.Members = new List<MemberInput>();
                }
                while (cfg.Members.Count < 6)
                {
                    int idx = cfg.Members.Count;
                    cfg.Members.Add(new MemberInput(idx == 0 ? "车头" : string.Format("成员{0}", idx + 1), 0m));
                }
                return cfg;
            }
            catch
            {
                return CreateDefault();
            }
        }

        public static AppConfig Load()
        {
            try
            {
                string path = GetConfigFilePath();
                if (!File.Exists(path))
                {
                    return CreateDefault();
                }

                string json = File.ReadAllText(path, Encoding.UTF8);
                return ParseConfigJson(json);
            }
            catch
            {
                return CreateDefault();
            }
        }

        public static void Save(AppConfig config)
        {
            if (config == null)
            {
                return;
            }

            try
            {
                string path = GetConfigFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(config);
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch
            {
                // 静默忽略保存失败，避免干扰退出
            }
        }
    }
}
