using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 账单导出服务：群发文本、UTF-8 BOM CSV、GDI+ 高清 PNG 长图。
    /// </summary>
    public static class ExportService
    {
        /// <summary>
        /// 生成适合直接复制到微信/QQ 群的纯文本账单。
        /// </summary>
        public static string BuildGroupChatText(CalculationResult res)
        {
            if (res == null)
            {
                return "";
            }

            StringBuilder sb = new StringBuilder();
            bool isPro = (res.Request.Tier == PlanTier.Pro);
            sb.AppendLine(isPro ? "【Google AI Pro 家庭组拼车月度账单】" : "【Google AI Ultra 家庭组拼车月度账单】");
            sb.AppendLine(string.Format("订阅档位：{0} | 拼车人数：{1} 人", res.PlanLabel, res.Items.Count));
            sb.AppendLine(string.Format("付款日期：{0:yyyy-MM-dd}", res.Request.PaymentDate));

            if (res.Request.UseActualTotalCny)
            {
                sb.AppendLine(string.Format(
                    "计价方式：按实付人民币总价 ¥{0:F2} 折算（等效汇率 {1:F4}）",
                    res.EffectiveTotalCny,
                    res.ImpliedExchangeRate));
            }
            else
            {
                sb.AppendLine(string.Format(
                    "计价汇率：1 USD = {0:F4} CNY（{1}），折合总价 ¥{2:F2}",
                    res.Request.ExchangeRate,
                    string.IsNullOrEmpty(res.Request.RateSourceNote) ? "手动" : res.Request.RateSourceNote,
                    res.EffectiveTotalCny));
            }

            sb.AppendLine(string.Format(
                "费用拆分：固定底费池 ${0:F2} (¥{1:F2}) + agy 算力浮动池 ${2:F2} (¥{3:F2})",
                res.OfficialFixedPoolUsd,
                res.EffectiveFixedPoolCny,
                res.OfficialFloatPoolUsd,
                res.EffectiveFloatPoolCny));

            if (res.IsZeroAgyFallback)
            {
                sb.AppendLine("※ 提示：本月全员 agy 用量为 0，浮动算力池已自动转为全员均摊。");
            }
            if (res.Request.WaiveLeaderFixedFee && res.Items.Count > 1)
            {
                sb.AppendLine("※ 特殊条款：已开启「车头免除固定底费」（由其余成员均摊）。");
            }
            if (res.Request.EnableLeaderSubsidy && res.Request.LeaderSubsidyPerMemberCny > 0m && res.Items.Count > 1)
            {
                sb.AppendLine(string.Format("※ 特殊条款：已开启「车头管理补贴」，每位成员补贴车头 ¥{0:F2}。", res.Request.LeaderSubsidyPerMemberCny));
            }

            sb.AppendLine("------------------------------");
            for (int i = 0; i < res.Items.Count; i++)
            {
                MemberShareResult m = res.Items[i];
                string roleTag = m.IsLeader ? "[车头] " : "";
                string subsidyText = m.SubsidyAdjustCny == 0m
                    ? ""
                    : string.Format("，补贴{0}{1:F2}", m.SubsidyAdjustCny > 0m ? "+" : "", m.SubsidyAdjustCny);

                sb.AppendLine(string.Format(
                    "{0}.{1}{2}：应付 ¥{3:F2}（${4:F2}） | agy成本 ${5:F2} ({6:P1}) | 固定¥{7:F2}+浮动¥{8:F2}{9}",
                    m.Index,
                    roleTag,
                    m.Name,
                    m.TotalCny,
                    m.TotalUsd,
                    m.AgyCostUsd,
                    m.AgyShareRatio,
                    m.FixedCny,
                    m.FloatCny,
                    subsidyText));
            }
            sb.AppendLine("------------------------------");
            sb.AppendLine(string.Format("合计校验：¥{0:F2}（${1:F2}） | 全车 agy 总成本：${2:F2}", res.SumTotalCny, res.SumTotalUsd, res.TotalAgyCostUsd));
            if (isPro)
            {
                sb.AppendLine("依据说明：依据 Google 官方限额说明 (support.google.com/gemini/answer/16275805)，以 Plus 档 $4.99 锚定为网页端固定底费，Pro 档增量算力 ($15.00) 按 agy 估算成本 (Cost) 分摊（支持本机日志扫描或 CC Switch）。");
            }
            else
            {
                sb.AppendLine("依据说明：依据 Google 官方限额说明 (support.google.com/gemini/answer/16275805)，以 Pro 档 $19.99 锚定为网页端固定底费，Ultra 增量算力按 agy 估算成本 (Cost) 分摊（支持本机日志扫描或 CC Switch）。");
            }
            return sb.ToString();
        }

        /// <summary>
        /// 导出带 UTF-8 BOM 的 Excel 兼容 CSV 文件。
        /// </summary>
        public static void ExportCsv(CalculationResult res, string filePath)
        {
            if (res == null)
            {
                throw new ArgumentNullException("res");
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Google AI 家庭组拼车账单");
            sb.AppendLine(string.Format("订阅档位,{0}", EscapeCsv(res.PlanLabel)));
            sb.AppendLine(string.Format("付款日期,{0:yyyy-MM-dd}", res.Request.PaymentDate));
            sb.AppendLine(string.Format("计价方式,{0}", EscapeCsv(res.Request.UseActualTotalCny
                ? string.Format("实付人民币总价 ¥{0:F2} (等效汇率 {1:F4})", res.EffectiveTotalCny, res.ImpliedExchangeRate)
                : string.Format("汇率 {0:F4} ({1})", res.Request.ExchangeRate, res.Request.RateSourceNote))));
            sb.AppendLine(string.Format("固定底费池(USD/CNY),{0:F2} / {1:F2}", res.OfficialFixedPoolUsd, res.EffectiveFixedPoolCny));
            sb.AppendLine(string.Format("浮动算力池(USD/CNY),{0:F2} / {1:F2}", res.OfficialFloatPoolUsd, res.EffectiveFloatPoolCny));
            if (!string.IsNullOrEmpty(res.NoticeMessage))
            {
                sb.AppendLine(string.Format("说明提示,{0}", EscapeCsv(res.NoticeMessage)));
            }
            sb.AppendLine("");
            sb.AppendLine("序号,成员昵称,角色,agy估算成本(USD),agy占比,固定底费(USD),浮动算力(USD),应付合计(USD),固定底费(CNY),浮动算力(CNY),车头补贴调整(CNY),应付合计(CNY)");

            for (int i = 0; i < res.Items.Count; i++)
            {
                MemberShareResult m = res.Items[i];
                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3:F4},{4:P2},{5:F2},{6:F2},{7:F2},{8:F2},{9:F2},{10:F2},{11:F2}",
                    m.Index,
                    EscapeCsv(m.Name),
                    m.IsLeader ? "车头" : "成员",
                    m.AgyCostUsd,
                    m.AgyShareRatio,
                    m.FixedUsd,
                    m.FloatUsd,
                    m.TotalUsd,
                    m.FixedCny,
                    m.FloatCny,
                    m.SubsidyAdjustCny,
                    m.TotalCny));
            }

            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                ",合计,,{0:F4},100.00%,{1:F2},{2:F2},{3:F2},{4:F2},{5:F2},0.00,{6:F2}",
                res.TotalAgyCostUsd,
                res.OfficialFixedPoolUsd,
                res.OfficialFloatPoolUsd,
                res.SumTotalUsd,
                res.EffectiveFixedPoolCny,
                res.EffectiveFloatPoolCny,
                res.SumTotalCny));

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        private static string EscapeCsv(string field)
        {
            if (field == null)
            {
                return "";
            }
            if (field.IndexOf(',') >= 0 || field.IndexOf('"') >= 0 || field.IndexOf('\n') >= 0 || field.IndexOf('\r') >= 0)
            {
                return "\"" + field.Replace("\"", "\"\"") + "\"";
            }
            return field;
        }

        /// <summary>
        /// 使用 GDI+ 渲染卡片式高清 PNG 账单长图（宽 980px），并返回位图对象（调用方负责 Dispose）。
        /// </summary>
        public static Bitmap RenderBillBitmap(CalculationResult res)
        {
            if (res == null)
            {
                throw new ArgumentNullException("res");
            }

            const int width = 980;
            const int margin = 32;
            const int headerHeight = 112;
            const int kpiHeight = 90;
            const int rowHeight = 44;
            const int tableHeaderHeight = 44;

            List<string> notes = new List<string>();
            if (res.IsZeroAgyFallback)
            {
                notes.Add("• 本月全员 agy 估算成本均为 $0.00，算力浮动池已自动转为全员均摊。");
            }
            if (res.Request.WaiveLeaderFixedFee && res.Items.Count > 1)
            {
                notes.Add("• 已开启「车头免除固定底费」：固定底费池由其余成员均摊。");
            }
            if (res.Request.EnableLeaderSubsidy && res.Request.LeaderSubsidyPerMemberCny > 0m && res.Items.Count > 1)
            {
                notes.Add(string.Format("• 已开启「车头管理补贴」：每位成员补贴车头 ¥{0:F2}（已在总额内自动抵扣）。", res.Request.LeaderSubsidyPerMemberCny));
            }

            int noticeBlockHeight = notes.Count > 0 ? (26 + notes.Count * 24 + 14) : 0;
            int tableHeight = tableHeaderHeight + (res.Items.Count + 1) * rowHeight;
            int footerHeight = 116;
            int totalHeight = headerHeight + 22 + kpiHeight + 22 + tableHeight + (noticeBlockHeight > 0 ? 16 + noticeBlockHeight : 0) + 20 + footerHeight + 24;

            Bitmap bmp = new Bitmap(width, totalHeight);
            try
            {
                bmp.SetResolution(96f, 96f);
                using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.FromArgb(243, 246, 251));

                using (Font fontTitle = new Font("Microsoft YaHei", 18f, FontStyle.Bold))
                using (Font fontSubTitle = new Font("Microsoft YaHei", 10f, FontStyle.Regular))
                using (Font fontKpiLabel = new Font("Microsoft YaHei", 9.5f, FontStyle.Regular))
                using (Font fontKpiVal = new Font("Microsoft YaHei", 14f, FontStyle.Bold))
                using (Font fontTblHead = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold))
                using (Font fontCell = new Font("Microsoft YaHei", 9.5f, FontStyle.Regular))
                using (Font fontCellBold = new Font("Microsoft YaHei", 10f, FontStyle.Bold))
                using (Font fontNote = new Font("Microsoft YaHei", 9f, FontStyle.Regular))
                using (Font fontFoot = new Font("Microsoft YaHei", 8.5f, FontStyle.Regular))
                {
                    // 1. 顶部深靛蓝标题栏
                    using (LinearGradientBrush headerBrush = new LinearGradientBrush(
                        new Rectangle(0, 0, width, headerHeight),
                        Color.FromArgb(30, 58, 138),
                        Color.FromArgb(37, 99, 235),
                        LinearGradientMode.Horizontal))
                    {
                        g.FillRectangle(headerBrush, 0, 0, width, headerHeight);
                    }

                    bool isPro = (res.Request.Tier == PlanTier.Pro);
                    g.DrawString(
                        isPro ? "Google AI Pro 家庭组拼车月度账单" : "Google AI Ultra 家庭组拼车月度账单",
                        fontTitle, Brushes.White, margin, 22);
                    string subInfo = res.Request.UseActualTotalCny
                        ? string.Format("{0}   |   人数：{1} 人   |   付款日：{2:yyyy-MM-dd}   |   按实付总价折算 (等效汇率 {3:F4})",
                            res.PlanLabel, res.Items.Count, res.Request.PaymentDate, res.ImpliedExchangeRate)
                        : string.Format("{0}   |   人数：{1} 人   |   付款日：{2:yyyy-MM-dd}   |   汇率：{3:F4} ({4})",
                            res.PlanLabel, res.Items.Count, res.Request.PaymentDate, res.Request.ExchangeRate, res.Request.RateSourceNote);

                    using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(219, 234, 254)))
                    {
                        g.DrawString(subInfo, fontSubTitle, subBrush, margin, 64);
                    }

                    int y = headerHeight + 22;

                    // 2. 三个 KPI 卡片
                    int gap = 16;
                    int cardWidth = (width - margin * 2 - gap * 2) / 3;
                    DrawKpiCard(g, margin, y, cardWidth, kpiHeight,
                        "本月账单总计",
                        string.Format("¥{0:F2}", res.EffectiveTotalCny),
                        string.Format("官方基准 ${0:F2}", res.OfficialTotalUsd),
                        Color.FromArgb(30, 64, 175),
                        fontKpiLabel, fontKpiVal, fontNote);

                    DrawKpiCard(g, margin + cardWidth + gap, y, cardWidth, kpiHeight,
                        "固定底费池 (网页端+网盘)",
                        string.Format("¥{0:F2}", res.EffectiveFixedPoolCny),
                        string.Format("锚定 {0} ${1:F2} 均摊", res.FixedAnchorLabel, res.OfficialFixedPoolUsd),
                        Color.FromArgb(5, 150, 105),
                        fontKpiLabel, fontKpiVal, fontNote);

                    DrawKpiCard(g, margin + (cardWidth + gap) * 2, y, cardWidth, kpiHeight,
                        "agy 算力浮动池 (CC Switch)",
                        string.Format("¥{0:F2}", res.EffectiveFloatPoolCny),
                        string.Format("溢价池 ${0:F2} | 全车消耗 ${1:F2}", res.OfficialFloatPoolUsd, res.TotalAgyCostUsd),
                        Color.FromArgb(124, 58, 237),
                        fontKpiLabel, fontKpiVal, fontNote);

                    y += kpiHeight + 22;

                    // 3. 明细表容器
                    int tableWidth = width - margin * 2;
                    Rectangle tableRect = new Rectangle(margin, y, tableWidth, tableHeight);
                    using (SolidBrush whiteBrush = new SolidBrush(Color.White))
                    using (Pen borderPen = new Pen(Color.FromArgb(203, 213, 225), 1f))
                    {
                        g.FillRectangle(whiteBrush, tableRect);
                        g.DrawRectangle(borderPen, tableRect);
                    }

                    int[] colWidths = new int[] { 155, 105, 80, 110, 110, 95, 115, 146 };
                    string[] headers = new string[] { "成员", "agy成本($)", "占比", "固定费(¥)", "浮动费(¥)", "补贴调整(¥)", "应付美元($)", "应付人民币(¥)" };

                    using (SolidBrush thBrush = new SolidBrush(Color.FromArgb(241, 245, 249)))
                    using (SolidBrush thTextBrush = new SolidBrush(Color.FromArgb(51, 65, 85)))
                    using (Pen linePen = new Pen(Color.FromArgb(226, 232, 240), 1f))
                    {
                        g.FillRectangle(thBrush, margin + 1, y + 1, tableWidth - 2, tableHeaderHeight - 1);
                        g.DrawLine(linePen, margin, y + tableHeaderHeight, margin + tableWidth, y + tableHeaderHeight);

                        int cx = margin;
                        for (int c = 0; c < headers.Length; c++)
                        {
                            StringFormat sf = new StringFormat();
                            sf.LineAlignment = StringAlignment.Center;
                            sf.Alignment = (c == 0) ? StringAlignment.Near : StringAlignment.Far;
                            Rectangle cellRect = new Rectangle(cx + 10, y, colWidths[c] - 20, tableHeaderHeight);
                            g.DrawString(headers[c], fontTblHead, thTextBrush, cellRect, sf);
                            cx += colWidths[c];
                        }
                    }

                    int ry = y + tableHeaderHeight;
                    using (SolidBrush altBrush = new SolidBrush(Color.FromArgb(248, 250, 252)))
                    using (SolidBrush sumBgBrush = new SolidBrush(Color.FromArgb(239, 246, 255)))
                    using (SolidBrush darkText = new SolidBrush(Color.FromArgb(30, 41, 59)))
                    using (SolidBrush accentText = new SolidBrush(Color.FromArgb(29, 78, 216)))
                    using (SolidBrush mutedText = new SolidBrush(Color.FromArgb(100, 116, 139)))
                    using (Pen rowPen = new Pen(Color.FromArgb(226, 232, 240), 1f))
                    {
                        for (int i = 0; i < res.Items.Count; i++)
                        {
                            MemberShareResult m = res.Items[i];
                            if (i % 2 == 1)
                            {
                                g.FillRectangle(altBrush, margin + 1, ry, tableWidth - 2, rowHeight);
                            }

                            string nameLabel = (m.IsLeader && m.Name.IndexOf("车头") < 0)
                                ? string.Format("{0} (车头)", m.Name)
                                : m.Name;
                            string subsidyStr = m.SubsidyAdjustCny == 0m
                                ? "-"
                                : string.Format("{0}{1:F2}", m.SubsidyAdjustCny > 0m ? "+" : "", m.SubsidyAdjustCny);

                            string[] cells = new string[]
                            {
                                nameLabel,
                                string.Format("${0:F2}", m.AgyCostUsd),
                                string.Format("{0:P1}", m.AgyShareRatio),
                                string.Format("¥{0:F2}", m.FixedCny),
                                string.Format("¥{0:F2}", m.FloatCny),
                                subsidyStr,
                                string.Format("${0:F2}", m.TotalUsd),
                                string.Format("¥{0:F2}", m.TotalCny)
                            };

                            int cx = margin;
                            for (int c = 0; c < cells.Length; c++)
                            {
                                StringFormat sf = new StringFormat();
                                sf.LineAlignment = StringAlignment.Center;
                                sf.Alignment = (c == 0) ? StringAlignment.Near : StringAlignment.Far;
                                sf.Trimming = StringTrimming.EllipsisCharacter;
                                Rectangle cellRect = new Rectangle(cx + 10, ry, colWidths[c] - 20, rowHeight);

                                Font useFont = (c == 7 || c == 0) ? fontCellBold : fontCell;
                                Brush useBrush = (c == 7) ? accentText : (c == 2 || c == 5 ? mutedText : darkText);
                                g.DrawString(cells[c], useFont, useBrush, cellRect, sf);
                                cx += colWidths[c];
                            }

                            ry += rowHeight;
                            g.DrawLine(rowPen, margin, ry, margin + tableWidth, ry);
                        }

                        // 合计行
                        g.FillRectangle(sumBgBrush, margin + 1, ry, tableWidth - 2, rowHeight - 1);
                        string[] sumCells = new string[]
                        {
                            "全车校验合计",
                            string.Format("${0:F2}", res.TotalAgyCostUsd),
                            "100.0%",
                            string.Format("¥{0:F2}", res.EffectiveFixedPoolCny),
                            string.Format("¥{0:F2}", res.EffectiveFloatPoolCny),
                            "¥0.00",
                            string.Format("${0:F2}", res.SumTotalUsd),
                            string.Format("¥{0:F2}", res.SumTotalCny)
                        };

                        int sx = margin;
                        for (int c = 0; c < sumCells.Length; c++)
                        {
                            StringFormat sf = new StringFormat();
                            sf.LineAlignment = StringAlignment.Center;
                            sf.Alignment = (c == 0) ? StringAlignment.Near : StringAlignment.Far;
                            Rectangle cellRect = new Rectangle(sx + 10, ry, colWidths[c] - 20, rowHeight);
                            g.DrawString(sumCells[c], fontCellBold, (c == 7) ? accentText : darkText, cellRect, sf);
                            sx += colWidths[c];
                        }
                    }

                    y += tableHeight;

                    // 4. 特殊条款与提示框
                    if (noticeBlockHeight > 0)
                    {
                        y += 16;
                        Rectangle noteRect = new Rectangle(margin, y, tableWidth, noticeBlockHeight);
                        using (SolidBrush noteBg = new SolidBrush(Color.FromArgb(255, 251, 235)))
                        using (Pen noteBorder = new Pen(Color.FromArgb(252, 211, 77), 1f))
                        using (SolidBrush noteText = new SolidBrush(Color.FromArgb(146, 64, 14)))
                        {
                            g.FillRectangle(noteBg, noteRect);
                            g.DrawRectangle(noteBorder, noteRect);
                            int ny = y + 14;
                            for (int i = 0; i < notes.Count; i++)
                            {
                                g.DrawString(notes[i], fontNote, noteText, margin + 14, ny);
                                ny += 24;
                            }
                        }
                        y += noticeBlockHeight;
                    }

                    // 5. 底部依据与安全提示
                    y += 20;
                    Rectangle footRect = new Rectangle(margin, y, tableWidth, footerHeight);
                    using (SolidBrush footBg = new SolidBrush(Color.FromArgb(248, 250, 252)))
                    using (Pen footBorder = new Pen(Color.FromArgb(226, 232, 240), 1f))
                    using (SolidBrush footText = new SolidBrush(Color.FromArgb(71, 85, 105)))
                    {
                        g.FillRectangle(footBg, footRect);
                        g.DrawRectangle(footBorder, footRect);
                        string footerContent = isPro
                            ? "分账依据与注意事项：\r\n" +
                              "1. 官方依据：依据 Google 帮助文档 (support.google.com/gemini/answer/16275805)，以 Plus 档 $4.99 锚定为网页端固定底费，Pro 增量算力 ($15.00) 按 agy 估算成本 (Cost) 分摊（支持本机日志扫描或 CC Switch）。\r\n" +
                              "2. 对账提醒：以本机日志扫描或 CC Switch 统计的 Antigravity 估算成本 (Cost) 为准，不按总 Token 数算；2TB 共享网盘建议每人不超过 260GB。\r\n" +
                              "3. 安全红线：务必使用小号/备用号上车，严禁非法反代或高频恶意脚本，避免触发 Google 家庭组连坐封号；换组有 12 个月冷却期。"
                            : "分账依据与注意事项：\r\n" +
                              "1. 官方依据：依据 Google 帮助文档 (support.google.com/gemini/answer/16275805)，以 Pro 档 $19.99 锚定为网页端固定底费，Ultra 增量算力按 agy 估算成本 (Cost) 分摊（支持本机日志扫描或 CC Switch）。\r\n" +
                              "2. 对账提醒：以本机日志扫描或 CC Switch 统计的 Antigravity 估算成本 (Cost) 为准，不按总 Token 数算；共享网盘建议每人不超过 650GB。\r\n" +
                              "3. 安全红线：务必使用小号/备用号上车，严禁非法反代或高频恶意脚本，避免触发 Google 家庭组连坐封号；换组有 12 个月冷却期。";
                        RectangleF textBounds = new RectangleF(margin + 14, y + 12, tableWidth - 28, footerHeight - 20);
                        g.DrawString(footerContent, fontFoot, footText, textBounds);
                    }
                }

                return bmp;
                }
            }
            catch
            {
                bmp.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 使用 GDI+ 渲染并保存卡片式高清 PNG 账单长图（宽 980px）。
        /// </summary>
        public static void ExportBillPng(CalculationResult res, string filePath)
        {
            using (Bitmap bmp = RenderBillBitmap(res))
            {
                bmp.Save(filePath, ImageFormat.Png);
            }
        }

        private static void DrawKpiCard(
            Graphics g,
            int x,
            int y,
            int width,
            int height,
            string title,
            string mainVal,
            string subVal,
            Color accentColor,
            Font fontLabel,
            Font fontVal,
            Font fontSub)
        {
            Rectangle rect = new Rectangle(x, y, width, height);
            using (SolidBrush bg = new SolidBrush(Color.White))
            using (Pen border = new Pen(Color.FromArgb(203, 213, 225), 1f))
            using (SolidBrush bar = new SolidBrush(accentColor))
            using (SolidBrush labelBrush = new SolidBrush(Color.FromArgb(100, 116, 139)))
            using (SolidBrush valBrush = new SolidBrush(accentColor))
            {
                g.FillRectangle(bg, rect);
                g.DrawRectangle(border, rect);
                g.FillRectangle(bar, x, y, 5, height);
                g.DrawString(title, fontLabel, labelBrush, x + 16, y + 12);
                g.DrawString(mainVal, fontVal, valBrush, x + 16, y + 34);
                g.DrawString(subVal, fontSub, labelBrush, x + 16, y + 63);
            }
        }
    }
}
