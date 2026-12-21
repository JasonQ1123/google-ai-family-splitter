using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 模型单价配置（USD / 1M tokens）。
    /// </summary>
    public class ModelPricing
    {
        public string Pattern { get; set; }
        public string DisplayName { get; set; }
        public decimal InputPerMillionUsd { get; set; }
        public decimal OutputPerMillionUsd { get; set; }
        public decimal CacheReadPerMillionUsd { get; set; }

        public ModelPricing(string pattern, string displayName, decimal inputUsd, decimal outputUsd, decimal cacheReadUsd)
        {
            Pattern = pattern;
            DisplayName = displayName;
            InputPerMillionUsd = inputUsd;
            OutputPerMillionUsd = outputUsd;
            CacheReadPerMillionUsd = cacheReadUsd;
        }
    }

    /// <summary>
    /// 单个会话的用量汇总。
    /// </summary>
    public class ConversationUsageSummary
    {
        public string ConversationId { get; set; }
        public string ShortId { get; set; }
        public DateTime FirstUsedLocal { get; set; }
        public DateTime LastUsedLocal { get; set; }
        public int RequestCount { get; set; }
        public string PrimaryModel { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public long CacheReadTokens { get; set; }
        public decimal EstimatedCostUsd { get; set; }
        public bool Selected { get; set; }

        public ConversationUsageSummary()
        {
            ConversationId = "";
            ShortId = "";
            PrimaryModel = "";
            Selected = true;
        }
    }

    /// <summary>
    /// 单个模型的用量汇总。
    /// </summary>
    public class ModelUsageSummary
    {
        public string ModelName { get; set; }
        public int RequestCount { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public long CacheReadTokens { get; set; }
        public decimal EstimatedCostUsd { get; set; }

        public ModelUsageSummary()
        {
            ModelName = "";
        }
    }

    /// <summary>
    /// 本机 agy 日志只读扫描结果。
    /// </summary>
    public class UsageScanResult
    {
        public string ScannedDirectory { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int ScannedFileCount { get; set; }
        public int SkippedLineCount { get; set; }
        public List<ConversationUsageSummary> Conversations { get; set; }
        public List<ModelUsageSummary> Models { get; set; }
        public long TotalInputTokens { get; set; }
        public long TotalOutputTokens { get; set; }
        public long TotalCacheReadTokens { get; set; }
        public decimal TotalCostUsd { get; set; }

        public UsageScanResult()
        {
            ScannedDirectory = "";
            Conversations = new List<ConversationUsageSummary>();
            Models = new List<ModelUsageSummary>();
        }
    }

    /// <summary>
    /// 本机 Antigravity (agy) 只读日志扫描引擎（零网络请求、零外部依赖、不碰任何凭据文件）。
    /// </summary>
    public static class UsageScanner
    {
        private static readonly ModelPricing PricingOpus = new ModelPricing("opus", "Opus 估算价", 5.00m, 25.00m, 0.50m);
        private static readonly ModelPricing PricingSonnet = new ModelPricing("sonnet", "Sonnet 估算价", 3.00m, 15.00m, 0.30m);
        private static readonly ModelPricing PricingHaiku = new ModelPricing("haiku", "Haiku 估算价", 1.00m, 5.00m, 0.10m);
        private static readonly ModelPricing PricingFlashLite = new ModelPricing("flash-lite", "Flash-Lite 估算价", 0.10m, 0.40m, 0.025m);
        private static readonly ModelPricing PricingFlash = new ModelPricing("flash", "Flash/Carbon 估算价", 0.30m, 2.50m, 0.075m);
        private static readonly ModelPricing PricingGeminiPro = new ModelPricing("gemini", "Gemini Pro 级估算价", 1.25m, 10.00m, 0.3125m);
        private static readonly ModelPricing PricingDefault = new ModelPricing("default", "默认估算价", 1.25m, 10.00m, 0.3125m);

        public static string GetDefaultBrainDirectory()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(userProfile))
            {
                return "";
            }
            return Path.Combine(userProfile, ".gemini", "antigravity", "brain");
        }

        public static ModelPricing ResolvePricing(string modelName)
        {
            if (string.IsNullOrEmpty(modelName))
            {
                return PricingDefault;
            }

            string lower = modelName.ToLowerInvariant();
            if (lower.Contains("opus"))
            {
                return PricingOpus;
            }
            if (lower.Contains("sonnet"))
            {
                return PricingSonnet;
            }
            if (lower.Contains("haiku"))
            {
                return PricingHaiku;
            }
            if (lower.Contains("flash-lite") || lower.Contains("flash_lite"))
            {
                return PricingFlashLite;
            }
            if (lower.Contains("flash") || lower.Contains("carbon"))
            {
                return PricingFlash;
            }
            if (lower.Contains("neon") || lower.Contains("hydrogen") || lower.Contains("helium") ||
                lower.Contains("pro") || lower.Contains("gemini"))
            {
                return PricingGeminiPro;
            }
            return PricingDefault;
        }

        public static decimal CalculateRecordCostUsd(string modelName, long inputTokens, long outputTokens, long cacheReadTokens)
        {
            ModelPricing pricing = ResolvePricing(modelName);
            long safeIn = inputTokens > 0 ? inputTokens : 0;
            long safeOut = outputTokens > 0 ? outputTokens : 0;
            long safeCache = cacheReadTokens > 0 ? cacheReadTokens : 0;

            decimal cost =
                (safeIn / 1000000m) * pricing.InputPerMillionUsd +
                (safeOut / 1000000m) * pricing.OutputPerMillionUsd +
                (safeCache / 1000000m) * pricing.CacheReadPerMillionUsd;
            return cost;
        }

        public static UsageScanResult ScanDirectory(string brainDir, DateTime startDate, DateTime endDate)
        {
            DateTime rangeStart = startDate.Date;
            DateTime rangeEnd = endDate.Date;
            if (rangeEnd < rangeStart)
            {
                DateTime tmp = rangeStart;
                rangeStart = rangeEnd;
                rangeEnd = tmp;
            }

            UsageScanResult result = new UsageScanResult();
            result.ScannedDirectory = brainDir ?? "";
            result.StartDate = rangeStart;
            result.EndDate = rangeEnd;

            if (string.IsNullOrWhiteSpace(brainDir) || !Directory.Exists(brainDir))
            {
                return result;
            }

            List<KeyValuePair<string, string>> targets = CollectTranscriptFiles(brainDir);
            Dictionary<string, ModelUsageSummary> modelTotals = new Dictionary<string, ModelUsageSummary>(StringComparer.OrdinalIgnoreCase);

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;

            for (int i = 0; i < targets.Count; i++)
            {
                string convId = targets[i].Key;
                string filePath = targets[i].Value;
                result.ScannedFileCount++;

                ConversationUsageSummary conv = ScanSingleFile(
                    convId,
                    filePath,
                    rangeStart,
                    rangeEnd,
                    serializer,
                    modelTotals,
                    result);

                if (conv != null && conv.RequestCount > 0)
                {
                    conv.EstimatedCostUsd = Math.Round(conv.EstimatedCostUsd, 6, MidpointRounding.AwayFromZero);
                    result.Conversations.Add(conv);
                    result.TotalInputTokens += conv.InputTokens;
                    result.TotalOutputTokens += conv.OutputTokens;
                    result.TotalCacheReadTokens += conv.CacheReadTokens;
                    result.TotalCostUsd += conv.EstimatedCostUsd;
                }
            }

            result.TotalCostUsd = Math.Round(result.TotalCostUsd, 4, MidpointRounding.AwayFromZero);

            result.Conversations.Sort(delegate(ConversationUsageSummary a, ConversationUsageSummary b)
            {
                int cmp = b.LastUsedLocal.CompareTo(a.LastUsedLocal);
                if (cmp != 0)
                {
                    return cmp;
                }
                return string.Compare(a.ConversationId, b.ConversationId, StringComparison.OrdinalIgnoreCase);
            });

            foreach (KeyValuePair<string, ModelUsageSummary> kv in modelTotals)
            {
                kv.Value.EstimatedCostUsd = Math.Round(kv.Value.EstimatedCostUsd, 6, MidpointRounding.AwayFromZero);
                result.Models.Add(kv.Value);
            }
            result.Models.Sort(delegate(ModelUsageSummary a, ModelUsageSummary b)
            {
                int cmp = b.EstimatedCostUsd.CompareTo(a.EstimatedCostUsd);
                if (cmp != 0)
                {
                    return cmp;
                }
                return string.Compare(a.ModelName, b.ModelName, StringComparison.OrdinalIgnoreCase);
            });

            return result;
        }

        private static List<KeyValuePair<string, string>> CollectTranscriptFiles(string brainDir)
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            try
            {
                string directFile = Path.Combine(brainDir, ".system_generated", "logs", "transcript.jsonl");
                if (File.Exists(directFile))
                {
                    string id = new DirectoryInfo(brainDir).Name;
                    list.Add(new KeyValuePair<string, string>(id, directFile));
                    return list;
                }

                string[] subDirs = Directory.GetDirectories(brainDir);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    string transcriptPath = Path.Combine(subDirs[i], ".system_generated", "logs", "transcript.jsonl");
                    if (File.Exists(transcriptPath))
                    {
                        string id = Path.GetFileName(subDirs[i]);
                        list.Add(new KeyValuePair<string, string>(id, transcriptPath));
                    }
                }
            }
            catch
            {
                // 忽略无权限枚举的子目录
            }
            return list;
        }

        private static ConversationUsageSummary ScanSingleFile(
            string convId,
            string filePath,
            DateTime rangeStart,
            DateTime rangeEnd,
            JavaScriptSerializer serializer,
            Dictionary<string, ModelUsageSummary> modelTotals,
            UsageScanResult result)
        {
            ConversationUsageSummary conv = new ConversationUsageSummary();
            conv.ConversationId = convId ?? "";
            conv.ShortId = conv.ConversationId.Length > 8 ? conv.ConversationId.Substring(0, 8) : conv.ConversationId;
            conv.Selected = true;

            Dictionary<string, decimal> convModelCosts = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader reader = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line))
                        {
                            continue;
                        }
                        if (line.IndexOf("\"input_tokens\"", StringComparison.Ordinal) < 0 &&
                            line.IndexOf("\"output_tokens\"", StringComparison.Ordinal) < 0)
                        {
                            continue;
                        }

                        Dictionary<string, object> obj;
                        try
                        {
                            obj = serializer.DeserializeObject(line) as Dictionary<string, object>;
                        }
                        catch
                        {
                            result.SkippedLineCount++;
                            continue;
                        }

                        if (obj == null)
                        {
                            result.SkippedLineCount++;
                            continue;
                        }

                        DateTime localTime;
                        if (!TryGetLocalTimestamp(obj, out localTime))
                        {
                            continue;
                        }

                        if (localTime.Date < rangeStart || localTime.Date > rangeEnd)
                        {
                            continue;
                        }

                        long inputTokens = GetLongField(obj, "input_tokens");
                        long outputTokens = GetLongField(obj, "output_tokens");
                        long cacheReadTokens = GetLongField(obj, "cache_read_tokens");
                        if (inputTokens == 0 && outputTokens == 0 && cacheReadTokens == 0)
                        {
                            continue;
                        }

                        string modelName = GetStringField(obj, "model");
                        if (string.IsNullOrWhiteSpace(modelName))
                        {
                            modelName = "unknown";
                        }

                        decimal cost = CalculateRecordCostUsd(modelName, inputTokens, outputTokens, cacheReadTokens);

                        if (conv.RequestCount == 0)
                        {
                            conv.FirstUsedLocal = localTime;
                            conv.LastUsedLocal = localTime;
                        }
                        else
                        {
                            if (localTime < conv.FirstUsedLocal) conv.FirstUsedLocal = localTime;
                            if (localTime > conv.LastUsedLocal) conv.LastUsedLocal = localTime;
                        }

                        conv.RequestCount++;
                        conv.InputTokens += inputTokens;
                        conv.OutputTokens += outputTokens;
                        conv.CacheReadTokens += cacheReadTokens;
                        conv.EstimatedCostUsd += cost;

                        decimal prevModelCost;
                        if (convModelCosts.TryGetValue(modelName, out prevModelCost))
                        {
                            convModelCosts[modelName] = prevModelCost + cost;
                        }
                        else
                        {
                            convModelCosts[modelName] = cost;
                        }

                        ModelUsageSummary ms;
                        if (!modelTotals.TryGetValue(modelName, out ms))
                        {
                            ms = new ModelUsageSummary();
                            ms.ModelName = modelName;
                            modelTotals[modelName] = ms;
                        }
                        ms.RequestCount++;
                        ms.InputTokens += inputTokens;
                        ms.OutputTokens += outputTokens;
                        ms.CacheReadTokens += cacheReadTokens;
                        ms.EstimatedCostUsd += cost;
                    }
                }
            }
            catch
            {
                // 若文件正在被删除或无权限读取，直接跳过
                return null;
            }

            if (conv.RequestCount > 0)
            {
                string bestModel = "unknown";
                decimal bestCost = -1m;
                foreach (KeyValuePair<string, decimal> kv in convModelCosts)
                {
                    if (kv.Value > bestCost)
                    {
                        bestCost = kv.Value;
                        bestModel = kv.Key;
                    }
                }
                conv.PrimaryModel = bestModel;
            }

            return conv;
        }

        private static bool TryGetLocalTimestamp(Dictionary<string, object> obj, out DateTime localTime)
        {
            localTime = DateTime.MinValue;
            object raw;
            if (!obj.TryGetValue("created_at", out raw) || raw == null)
            {
                return false;
            }

            string text = Convert.ToString(raw, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            DateTime utcTime;
            if (DateTime.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out utcTime))
            {
                localTime = utcTime.ToLocalTime();
                return true;
            }
            return false;
        }

        private static long GetLongField(Dictionary<string, object> obj, string key)
        {
            object raw;
            if (!obj.TryGetValue(key, out raw) || raw == null)
            {
                return 0;
            }
            try
            {
                long val = Convert.ToInt64(raw, CultureInfo.InvariantCulture);
                return val > 0 ? val : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static string GetStringField(Dictionary<string, object> obj, string key)
        {
            object raw;
            if (!obj.TryGetValue(key, out raw) || raw == null)
            {
                return "";
            }
            return Convert.ToString(raw, CultureInfo.InvariantCulture).Trim();
        }

        public static string BuildPersonalUsageReport(
            string memberName,
            DateTime startDate,
            DateTime endDate,
            IList<ConversationUsageSummary> selectedConversations)
        {
            string name = string.IsNullOrWhiteSpace(memberName) ? "成员" : memberName.Trim();
            int convCount = 0;
            int reqCount = 0;
            long inputTotal = 0;
            long cacheTotal = 0;
            long outputTotal = 0;
            decimal costTotal = 0m;

            if (selectedConversations != null)
            {
                for (int i = 0; i < selectedConversations.Count; i++)
                {
                    ConversationUsageSummary c = selectedConversations[i];
                    if (c == null)
                    {
                        continue;
                    }
                    convCount++;
                    reqCount += c.RequestCount;
                    inputTotal += c.InputTokens;
                    cacheTotal += c.CacheReadTokens;
                    outputTotal += c.OutputTokens;
                    costTotal += c.EstimatedCostUsd;
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("【个人 agy 用量对账单】");
            sb.AppendLine(string.Format("成员名称：{0}", name));
            sb.AppendLine(string.Format("统计区间：{0:yyyy-MM-dd} ~ {1:yyyy-MM-dd}", startDate.Date, endDate.Date));
            sb.AppendLine(string.Format("已选会话：{0} 个（共 {1} 次模型调用）", convCount, reqCount));
            sb.AppendLine(string.Format("Token 明细：输入 {0:N0} | 缓存读取 {1:N0} | 输出 {2:N0}", inputTotal, cacheTotal, outputTotal));
            sb.AppendLine(string.Format("估算成本（Cost）：${0:F2}", Math.Round(costTotal, 2, MidpointRounding.AwayFromZero)));
            sb.AppendLine("数据来源：Google AI 家庭组拼车分账计算器（纯本地只读扫描 transcript.jsonl 生成，无网络上报）");
            return sb.ToString();
        }
    }
}
