using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;

namespace GoogleAiSplitter.Tests
{
    class Program
    {
        private static int _passed = 0;
        private static int _failed = 0;

        static int Main(string[] args)
        {
            Console.WriteLine("开始运行 Google AI 分账计算器单元测试...");
            Console.WriteLine("================================================");

            RunTest("TestProStandardSixMembers", TestProStandardSixMembers);
            RunTest("TestProActualTotalAndLeaderOptions", TestProActualTotalAndLeaderOptions);
            RunTest("TestProExportsCsvAndPng", TestProExportsCsvAndPng);
            RunTest("TestUltra5xStandardSixMembers", TestUltra5xStandardSixMembers);
            RunTest("TestUltra20xFourMembers", TestUltra20xFourMembers);
            RunTest("TestZeroAgyFallback", TestZeroAgyFallback);
            RunTest("TestWaiveLeaderFixedFee", TestWaiveLeaderFixedFee);
            RunTest("TestLeaderSubsidyConservation", TestLeaderSubsidyConservation);
            RunTest("TestActualTotalCnyScaling", TestActualTotalCnyScaling);
            RunTest("TestExchangeRateJsonParsers", TestExchangeRateJsonParsers);
            RunTest("TestExportsCsvAndPng", TestExportsCsvAndPng);
            RunTest("TestUsageScannerParsingAndFiltering", TestUsageScannerParsingAndFiltering);
            RunTest("TestRenderBillBitmap", TestRenderBillBitmap);
            RunTest("TestConfigStoreParseAndFallback", TestConfigStoreParseAndFallback);

            Console.WriteLine("================================================");
            Console.WriteLine(string.Format("测试完成：通过 {0} 项，失败 {1} 项。", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void AssertTrue(bool cond, string message)
        {
            if (!cond)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEqual(decimal expected, decimal actual, string message)
        {
            if (expected != actual)
            {
                throw new Exception(string.Format("{0} (期望: {1}, 实际: {2})", message, expected, actual));
            }
        }

        private static void AssertEqualStr(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new Exception(string.Format("{0} (期望: {1}, 实际: {2})", message, expected, actual));
            }
        }

        private static void TestProStandardSixMembers()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Pro;
            req.ExchangeRate = 7.20m;
            req.Members = new List<MemberInput>
            {
                new MemberInput("车头", 50m),
                new MemberInput("成员2", 20m),
                new MemberInput("纯网页", 0m),
                new MemberInput("成员4", 10m),
                new MemberInput("成员5", 0m),
                new MemberInput("成员6", 20m)
            };

            CalculationResult res = Calculator.Calculate(req);
            AssertTrue(res.HasFloatPool, "Pro 档应包含 $15.00 agy 算力浮动池");
            AssertTrue(!res.IsZeroAgyFallback, "有 agy 消耗时不应触发 0 用量均摊");
            AssertEqualStr("Plus 档", res.FixedAnchorLabel, "Pro 档固定底费应锚定 Plus 档");
            AssertEqual(19.99m, res.OfficialTotalUsd, "Pro 档官价总计应为 $19.99");
            AssertEqual(4.99m, res.OfficialFixedPoolUsd, "Pro 档固定底费池应为 $4.99");
            AssertEqual(15.00m, res.OfficialFloatPoolUsd, "Pro 档 agy 浮动池应为 $15.00");
            AssertEqual(100.00m, res.TotalAgyCostUsd, "全车 agy 成本总和应为 $100.00");
            AssertEqual(19.99m, res.SumTotalUsd, "6 人 Pro 档 USD 合计必须等于 19.99");
            AssertEqual(Math.Round(19.99m * 7.20m, 2, MidpointRounding.AwayFromZero), res.SumTotalCny, "6 人 Pro 档 CNY 合计必须严格平账");

            MemberShareResult pureWeb = res.Items[2];
            AssertEqual(0.83m, pureWeb.FixedUsd, "纯网页成员 Plus 固定底费应为 $0.83");
            AssertEqual(0m, pureWeb.FloatUsd, "纯网页成员浮动费应为 $0.00");
            AssertEqual(0.83m, pureWeb.TotalUsd, "纯网页成员合计应为 $0.83");

            MemberShareResult leader = res.Items[0];
            AssertEqual(0.84m, leader.FixedUsd, "车头固定底费含尾差应为 $0.84");
            AssertEqual(7.50m, leader.FloatUsd, "车头占 50% 算力浮动池应为 $7.50");
            AssertEqual(8.34m, leader.TotalUsd, "车头合计应为 $8.34");
        }

        private static void TestProActualTotalAndLeaderOptions()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Pro;
            req.UseActualTotalCny = true;
            req.ActualTotalCny = 140.00m;
            req.WaiveLeaderFixedFee = true;
            req.EnableLeaderSubsidy = true;
            req.LeaderSubsidyPerMemberCny = 4.00m;
            for (int i = 0; i < 5; i++)
            {
                req.Members.Add(new MemberInput(i == 0 ? "车头" : "成员" + (i + 1), 0m));
            }

            CalculationResult res = Calculator.Calculate(req);
            AssertTrue(res.IsZeroAgyFallback, "Pro 档全员 0 用量应触发均摊兜底");
            AssertEqual(Math.Round(140.00m * (4.99m / 19.99m), 2, MidpointRounding.AwayFromZero), res.EffectiveFixedPoolCny, "Pro 档实付应按 4.99/19.99 拆分固定底费池");
            AssertEqual(19.99m, res.SumTotalUsd, "Pro 档车头免底费后 USD 合计仍须等于 19.99");
            AssertEqual(140.00m, res.SumTotalCny, "Pro 档实付 + 免底费 + 补贴后全车 CNY 合计必须严格守恒");
            AssertEqual(0m, res.Items[0].FixedCny, "车头固定底费 CNY 应为 0");
            AssertEqual(-16.00m, res.Items[0].SubsidyAdjustCny, "车头补贴调整应为 -4 * 4 = -16.00");
        }

        private static void TestProExportsCsvAndPng()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Pro;
            req.PaymentDate = new DateTime(2026, 12, 1);
            req.ExchangeRate = 7.2000m;
            req.RateSourceNote = "测试汇率";
            req.Members = new List<MemberInput>
            {
                new MemberInput("车头", 20m),
                new MemberInput("成员2", 10m),
                new MemberInput("成员3", 0m)
            };

            CalculationResult res = Calculator.Calculate(req);
            string groupText = ExportService.BuildGroupChatText(res);
            AssertTrue(groupText.Contains("Google AI Pro") && groupText.Contains("Plus 档 $4.99") && groupText.Contains("15.00"),
                "Pro 群发文本应包含 Plus 档 $4.99 基准与 $15.00 浮动池说明");

            string tempDir = Path.Combine(Path.GetTempPath(), "google_ai_splitter_pro_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string csvPath = Path.Combine(tempDir, "pro_bill.csv");
                ExportService.ExportCsv(res, csvPath);
                AssertTrue(File.Exists(csvPath), "Pro CSV 文件应生成");
                string csvText = Encoding.UTF8.GetString(File.ReadAllBytes(csvPath));
                AssertTrue(csvText.Contains("Google AI Pro") && csvText.Contains("agy占比"), "Pro CSV 应包含完整 12 列 agy 占比信息");

                string pngPath = Path.Combine(tempDir, "pro_bill.png");
                ExportService.ExportBillPng(res, pngPath);
                AssertTrue(File.Exists(pngPath), "Pro PNG 账单图应生成");
                using (Image img = Image.FromFile(pngPath))
                {
                    AssertTrue(img.Width == 980, "Pro PNG 宽度应为 980px");
                    AssertTrue(img.Height > 400, "Pro PNG 高度应大于 400px");
                }
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch
                {
                    // 忽略临时清理错误
                }
            }
        }

        private static void TestUltra5xStandardSixMembers()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra5x;
            req.ExchangeRate = 7.20m;
            req.Members = new List<MemberInput>
            {
                new MemberInput("车头", 40m),
                new MemberInput("成员2", 20m),
                new MemberInput("成员3", 20m),
                new MemberInput("成员4", 10m),
                new MemberInput("成员5", 10m),
                new MemberInput("纯网页", 0m)
            };

            CalculationResult res = Calculator.Calculate(req);
            AssertTrue(!res.IsZeroAgyFallback, "不应触发 0 用量均摊");
            AssertEqual(99.99m, res.SumTotalUsd, "全车 USD 合计必须等于 99.99");
            AssertEqual(Math.Round(99.99m * 7.20m, 2, MidpointRounding.AwayFromZero), res.SumTotalCny, "全车 CNY 合计必须严格平账");

            MemberShareResult pureWeb = res.Items[5];
            AssertEqual(3.33m, pureWeb.FixedUsd, "纯网页成员固定底费应为 $3.33");
            AssertEqual(0m, pureWeb.FloatUsd, "纯网页成员浮动费应为 $0.00");
            AssertEqual(3.33m, pureWeb.TotalUsd, "纯网页成员合计应为 $3.33");
        }

        private static void TestUltra20xFourMembers()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra20x;
            req.ExchangeRate = 7.30m;
            req.Members = new List<MemberInput>
            {
                new MemberInput("A", 100m),
                new MemberInput("B", 50m),
                new MemberInput("C", 30m),
                new MemberInput("D", 20m)
            };

            CalculationResult res = Calculator.Calculate(req);
            AssertEqual(180.00m, res.OfficialFloatPoolUsd, "Ultra 20x 浮动池应为 $180.00");
            AssertEqual(199.99m, res.SumTotalUsd, "4 人 Ultra 20x USD 合计必须等于 199.99");
            AssertEqual(Math.Round(199.99m * 7.30m, 2, MidpointRounding.AwayFromZero), res.SumTotalCny, "4 人 Ultra 20x CNY 合计必须严格平账");
            AssertEqual(90.00m, res.Items[0].FloatUsd, "A 占比 50% 浮动应为 $90.00");
        }

        private static void TestZeroAgyFallback()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra5x;
            req.ExchangeRate = 7.25m;
            for (int i = 0; i < 6; i++)
            {
                req.Members.Add(new MemberInput("用户" + (i + 1), 0m));
            }

            CalculationResult res = Calculator.Calculate(req);
            AssertTrue(res.IsZeroAgyFallback, "全员 0 用量应触发均摊标志");
            AssertTrue(!string.IsNullOrEmpty(res.NoticeMessage), "应生成 0 用量提示信息");
            AssertEqual(99.99m, res.SumTotalUsd, "0 用量均摊后 USD 合计必须等于 99.99");
            AssertEqual(Math.Round(99.99m * 7.25m, 2, MidpointRounding.AwayFromZero), res.SumTotalCny, "0 用量均摊后 CNY 合计必须严格平账");
        }

        private static void TestWaiveLeaderFixedFee()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra5x;
            req.ExchangeRate = 7.25m;
            req.WaiveLeaderFixedFee = true;
            req.Members = new List<MemberInput>
            {
                new MemberInput("车头", 10m),
                new MemberInput("成员2", 10m),
                new MemberInput("成员3", 10m),
                new MemberInput("成员4", 10m),
                new MemberInput("成员5", 10m),
                new MemberInput("成员6", 10m)
            };

            CalculationResult res = Calculator.Calculate(req);
            AssertEqual(0m, res.Items[0].FixedUsd, "车头固定底费 USD 应为 0");
            AssertEqual(0m, res.Items[0].FixedCny, "车头固定底费 CNY 应为 0");
            AssertEqual(99.99m, res.SumTotalUsd, "车头免底费后全车 USD 合计必须仍等于 99.99");
            AssertEqual(Math.Round(99.99m * 7.25m, 2, MidpointRounding.AwayFromZero), res.SumTotalCny, "车头免底费后全车 CNY 合计必须守恒");
        }

        private static void TestLeaderSubsidyConservation()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra20x;
            req.ExchangeRate = 7.20m;
            req.EnableLeaderSubsidy = true;
            req.LeaderSubsidyPerMemberCny = 10.00m;
            for (int i = 0; i < 6; i++)
            {
                req.Members.Add(new MemberInput("成员" + (i + 1), (i + 1) * 10m));
            }

            CalculationResult res = Calculator.Calculate(req);
            AssertEqual(-50.00m, res.Items[0].SubsidyAdjustCny, "车头应抵扣 5 * 10 = -50 元");
            for (int i = 1; i < 6; i++)
            {
                AssertEqual(10.00m, res.Items[i].SubsidyAdjustCny, "每位成员补贴应为 +10 元");
            }
            AssertEqual(Math.Round(199.99m * 7.20m, 2, MidpointRounding.AwayFromZero), res.SumTotalCny, "加补贴后全车 CNY 总额必须严格守恒");
        }

        private static void TestActualTotalCnyScaling()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra5x;
            req.UseActualTotalCny = true;
            req.ActualTotalCny = 650.00m;
            req.Members = new List<MemberInput>
            {
                new MemberInput("车头", 17.3m),
                new MemberInput("成员2", 29.7m),
                new MemberInput("成员3", 11.1m),
                new MemberInput("成员4", 41.9m),
                new MemberInput("成员5", 0m),
                new MemberInput("成员6", 3.3m)
            };

            CalculationResult res = Calculator.Calculate(req);
            AssertEqual(650.00m, res.SumTotalCny, "实付总价模式下，全员应付人民币合计必须精确等于 650.00");
        }

        private static void TestExchangeRateJsonParsers()
        {
            string jsDelivrSample = "{\"date\":\"2026-12-01\",\"usd\":{\"eur\":0.94,\"cny\":7.24567}}";
            ExchangeRateResult r1 = ExchangeRateService.ParseJsDelivrJson(jsDelivrSample);
            AssertTrue(r1.Success, "jsDelivr JSON 应解析成功");
            AssertEqual(7.2457m, r1.Rate, "jsDelivr 汇率应四舍五入至 4 位小数");
            AssertEqualStr("2026-12-01", r1.EffectiveDate, "jsDelivr 日期应匹配");

            string frankfurterSample = "{\"amount\":1.0,\"base\":\"USD\",\"date\":\"2026-11-28\",\"rates\":{\"CNY\":7.2315}}";
            ExchangeRateResult r2 = ExchangeRateService.ParseFrankfurterJson(frankfurterSample);
            AssertTrue(r2.Success, "Frankfurter JSON 应解析成功");
            AssertEqual(7.2315m, r2.Rate, "Frankfurter 汇率应精确解析");
            AssertEqualStr("2026-11-28", r2.EffectiveDate, "Frankfurter 日期应匹配");

            ExchangeRateResult bad = ExchangeRateService.ParseJsDelivrJson("{invalid}");
            AssertTrue(!bad.Success, "非法 JSON 应返回 Success=false");
        }

        private static void TestExportsCsvAndPng()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Ultra5x;
            req.PaymentDate = new DateTime(2026, 12, 1);
            req.ExchangeRate = 7.2450m;
            req.RateSourceNote = "jsDelivr 测试";
            req.Members = new List<MemberInput>
            {
                new MemberInput("张三", 25.5m),
                new MemberInput("李四", 14.5m),
                new MemberInput("王五", 0m)
            };

            CalculationResult res = Calculator.Calculate(req);
            string groupText = ExportService.BuildGroupChatText(res);
            AssertTrue(groupText.Contains("张三") && groupText.Contains("16275805"), "群发文本应包含成员名与官方依据链接");

            string tempDir = Path.Combine(Path.GetTempPath(), "google_ai_splitter_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                string csvPath = Path.Combine(tempDir, "bill.csv");
                ExportService.ExportCsv(res, csvPath);
                AssertTrue(File.Exists(csvPath), "CSV 文件应生成");
                byte[] bytes = File.ReadAllBytes(csvPath);
                AssertTrue(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "CSV 必须带 UTF-8 BOM");
                string csvText = Encoding.UTF8.GetString(bytes);
                AssertTrue(csvText.Contains("张三") && csvText.Contains("合计"), "CSV 内容应包含成员名与合计行");

                string pngPath = Path.Combine(tempDir, "bill.png");
                ExportService.ExportBillPng(res, pngPath);
                AssertTrue(File.Exists(pngPath), "PNG 账单图应生成");
                using (Image img = Image.FromFile(pngPath))
                {
                    AssertTrue(img.Width == 980, "PNG 宽度应为 980px");
                    AssertTrue(img.Height > 400, "PNG 高度应大于 400px");
                }
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch
                {
                    // 忽略临时清理错误
                }
            }
        }

        private static void TestUsageScannerParsingAndFiltering()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "google_ai_splitter_scan_" + Guid.NewGuid().ToString("N"));
            string conv1Dir = Path.Combine(tempDir, "11111111-aaaa-bbbb-cccc-000000000001", ".system_generated", "logs");
            string conv2Dir = Path.Combine(tempDir, "22222222-aaaa-bbbb-cccc-000000000002", ".system_generated", "logs");
            Directory.CreateDirectory(conv1Dir);
            Directory.CreateDirectory(conv2Dir);

            try
            {
                // 会话 1：包含 2 条范围内有效记录 + 1 条范围外记录 + 1 条无 token 行 + 1 条损坏 JSON 行
                string[] lines1 = new string[]
                {
                    "{\"type\":\"USER_INPUT\",\"created_at\":\"2026-12-10T04:00:00Z\",\"content\":\"hi\"}",
                    "{\"type\":\"PLANNER_RESPONSE\",\"input_tokens\":123, broken",
                    "{\"type\":\"PLANNER_RESPONSE\",\"created_at\":\"2026-12-10T04:01:00Z\",\"model\":\"claude-sonnet-5-5-medium\",\"input_tokens\":1000000,\"output_tokens\":100000,\"cache_read_tokens\":0}",
                    "{\"type\":\"PLANNER_RESPONSE\",\"created_at\":\"2026-12-12T04:02:00Z\",\"model\":\"gemini-4-carbon-medium\",\"input_tokens\":1000000,\"output_tokens\":0,\"cache_read_tokens\":1000000}",
                    "{\"type\":\"PLANNER_RESPONSE\",\"created_at\":\"2026-11-15T04:00:00Z\",\"model\":\"claude-opus-4\",\"input_tokens\":500000,\"output_tokens\":500000,\"cache_read_tokens\":0}"
                };
                File.WriteAllLines(Path.Combine(conv1Dir, "transcript.jsonl"), lines1, new UTF8Encoding(false));

                // 会话 2：只有范围外记录，不应出现在结果中
                string[] lines2 = new string[]
                {
                    "{\"type\":\"PLANNER_RESPONSE\",\"created_at\":\"2026-10-01T04:00:00Z\",\"model\":\"gemini-4-neon-high\",\"input_tokens\":200000,\"output_tokens\":10000,\"cache_read_tokens\":0}"
                };
                File.WriteAllLines(Path.Combine(conv2Dir, "transcript.jsonl"), lines2, new UTF8Encoding(false));

                UsageScanResult scan = UsageScanner.ScanDirectory(tempDir, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31));
                AssertTrue(scan.ScannedFileCount == 2, "应扫描 2 个 transcript.jsonl 文件");
                AssertTrue(scan.Conversations.Count == 1, "日期过滤后应仅剩 1 个活跃会话");
                AssertTrue(scan.SkippedLineCount == 1, "应容错跳过 1 条损坏 JSON 行");

                ConversationUsageSummary c1 = scan.Conversations[0];
                AssertTrue(c1.RequestCount == 2, "会话1范围内应有 2 条有效调用");
                AssertTrue(c1.InputTokens == 2000000L, "输入 Token 累加应为 2,000,000");
                AssertTrue(c1.OutputTokens == 100000L, "输出 Token 累加应为 100,000");
                AssertTrue(c1.CacheReadTokens == 1000000L, "缓存 Token 累加应为 1,000,000");
                AssertEqualStr("claude-sonnet-5-5-medium", c1.PrimaryModel, "主要模型应为成本最高的模型");

                // Sonnet: 1M*3.00 + 0.1M*15.00 = 4.50; Carbon(Flash): 1M*0.30 + 1M*0.075 = 0.375; 合计 = 4.875
                AssertEqual(4.8750m, scan.TotalCostUsd, "总估算成本应精确匹配单价表计算");

                string report = UsageScanner.BuildPersonalUsageReport("张三", new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), scan.Conversations);
                AssertTrue(report.Contains("张三") && report.Contains("$4.88") && report.Contains("纯本地只读扫描"), "个人对账单应包含成员名、成本与扫描来源说明");
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch
                {
                    // 忽略临时清理错误
                }
            }
        }

        private static void TestRenderBillBitmap()
        {
            CalculationRequest req = new CalculationRequest();
            req.Tier = PlanTier.Pro;
            req.PaymentDate = new DateTime(2026, 12, 15);
            req.ExchangeRate = 7.20m;
            req.Members = new List<MemberInput>
            {
                new MemberInput("车头", 10m),
                new MemberInput("成员2", 5m)
            };

            CalculationResult res = Calculator.Calculate(req);
            using (Bitmap bmp = ExportService.RenderBillBitmap(res))
            {
                AssertTrue(bmp != null, "RenderBillBitmap 不应返回 null");
                AssertTrue(bmp.Width == 980, "账单位图宽度应为 980px");
                AssertTrue(bmp.Height > 400, "账单位图高度应大于 400px");
            }
        }

        private static void TestConfigStoreParseAndFallback()
        {
            AppConfig valid = ConfigStore.ParseConfigJson(
                "{\"Tier\":\"Pro\",\"MemberCount\":4,\"ExchangeRate\":7.18,\"AgyBrainDir\":\"D:\\\\brain\",\"Members\":[{\"Name\":\"A\",\"AgyCostUsd\":12.5}]}");
            AssertEqualStr("Pro", valid.Tier, "应正确解析档位");
            AssertTrue(valid.MemberCount == 4, "应正确解析人数");
            AssertEqual(7.18m, valid.ExchangeRate, "应正确解析汇率");
            AssertEqualStr("D:\\brain", valid.AgyBrainDir, "应正确解析自定义日志目录");
            AssertTrue(valid.Members.Count == 6, "成员列表应自动补齐至 6 项");

            AppConfig outOfRange = ConfigStore.ParseConfigJson("{\"MemberCount\":99,\"ExchangeRate\":-1}");
            AssertTrue(outOfRange.MemberCount == 6, "越界人数应自动修正为 6");
            AssertEqual(7.25m, outOfRange.ExchangeRate, "非正汇率应自动修正为 7.25");

            AppConfig corrupted = ConfigStore.ParseConfigJson("{not-valid-json");
            AssertTrue(corrupted.MemberCount == 6, "损坏 JSON 应安全回退默认配置");
            AssertEqualStr("", corrupted.AgyBrainDir, "默认日志目录应为空字符串");
        }
    }
}
