using System;
using System.Collections.Generic;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 内置说明文档与拼车安全公约文本。
    /// </summary>
    public static class DocsContent
    {
        public const string OfficialHelpUrl = "https://support.google.com/gemini/answer/16275805?hl=zh-Hans";

        public class DocSection
        {
            public string Title { get; set; }
            public string Body { get; set; }

            public DocSection(string title, string body)
            {
                Title = title;
                Body = body;
            }
        }

        public static List<DocSection> GetSections()
        {
            List<DocSection> list = new List<DocSection>();

            list.Add(new DocSection(
                "一、为什么这样分账？（Google 官方规则依据）",
                "本分账方法严格依据 Google 官方帮助文档（" + OfficialHelpUrl + "）及各档位官方定价设计：\r\n" +
                "1. 官方档位对比：\r\n" +
                "   • Google AI Pro（$19.99/月）：提供 100 万（1M）Token 上下文窗口，已完整包含日常重度对话、Deep Research、图片/视频生成及家庭共享云盘。\r\n" +
                "   • Google AI Ultra 5x（$99.99/月）与 Ultra 20x（$199.99/月）：上下文窗口同样是 1M，网页端核心功能门槛与 Pro 一致；多出来的 $80 或 $180 溢价，核心买的是 Pro 档 5 倍 / 20 倍的高倍率算力配额。\r\n" +
                "2. 家庭组资源划分：\r\n" +
                "   • 网页端 Gemini（固定底费 $19.99）：家庭组内每位成员账号独立、额度互不干扰，因此直接锚定 Pro 档官价 $19.99 作为“完整网页端体验 + 网盘 + 车位门槛”的固定均摊基数。\r\n" +
                "   • Antigravity（agy 浮动算力池 $80 或 $180）：升级 Ultra 多出来的高倍率算力主要用于写代码与多 Agent 并行任务，月底按 CC Switch 统计的个人实际消耗占比分摊，避免轻度用户补贴重度用户。"
            ));

            list.Add(new DocSection(
                "二、分账公式与特殊条款说明",
                "1. 标准计算公式：\r\n" +
                "   个人本月应付 = (固定底费 ÷ 人数 N) + 浮动池 × (个人 agy 估算成本 ÷ 全车 agy 估算成本总和)\r\n" +
                "   • 按 Ultra 5x（$99.99）满员 6 人算：固定底费每人 $3.33/月，浮动池 $80 按用量比例分。\r\n" +
                "   • 按 Ultra 20x（$199.99）满员 6 人算：固定底费每人 $3.33/月，浮动池 $180 按用量比例分。\r\n" +
                "2. 实付人民币总价折算（可选）：\r\n" +
                "   • 若勾选“按实付人民币总价结算”（如包含州税或礼品卡折扣），程序会按官方占比（19.99/99.99 或 19.99/199.99）等比例缩放拆分实付金额，并自动抹平分位尾差，保证全员实付之和 100% 等于账单实付总价。\r\n" +
                "3. 全员 0 用量兜底：\r\n" +
                "   • 如果某个月全车所有人的 agy 估算成本都为 0，程序会自动将浮动算力池转为全员均摊，并在账单中标注提示。\r\n" +
                "4. 车头补贴选项（默认关闭，需全车协商开启）：\r\n" +
                "   • 车头承担海外绑卡、汇率波动、每月对账及最高的连坐封号风险，可按车队约定勾选“车头免固定底费”或“每人向车头支付固定管理补贴”。"
            ));

            list.Add(new DocSection(
                "三、CC Switch 对账操作规范",
                "1. 开启日志扫描：使用 agy 的成员需在电脑端打开 CC Switch，保持“自动扫描会话日志”开启。\r\n" +
                "2. 统一以「估算成本（Cost，美元）」对账：\r\n" +
                "   • 切勿直接拿总 Token 数分账！因为编程长上下文中 Cached Token（缓存命中）占比极高但单价极低，直接按总 Token 数算会严重失真；CC Switch 面板自动折算出的 Cost 才最贴近真实算力消耗。\r\n" +
                "3. 月底结算流程：\r\n" +
                "   • 每月固定结算日，使用 agy 的成员打开 CC Switch ->「用量统计（Usage）」，筛选本月 Antigravity 消耗并截图发群；由车头录入本工具一键生成对账图或群账单。"
            ));

            list.Add(new DocSection(
                "四、Google One 共享网盘空间约定",
                "1. 家庭组共享的总云端存储空间（如 5TB）由全员共用一个池子，各自文件、邮件、相册彼此完全隐私隔离、互不可见。\r\n" +
                "2. 为避免个别人把空间塞满导致全员 Gmail 无法收发邮件或 Drive 无法保存文件，建议提前约定：\r\n" +
                "   • 每人占用上限 ≤ (总容量 ÷ 人数 × 80%)，例如 5TB 满员 6 人时，每人建议不超过 650GB。"
            ));

            list.Add(new DocSection(
                "五、安全红线与防扯皮公约（上车必读）",
                "1. 【强烈建议用小号/备用号上车】：\r\n" +
                "   • Google 家庭组存在“连坐封号”风控机制：若组内任一成员触发高危红线或异常风控，可能导致家长及全组成员账号一并被封（连带 Gmail、Google Photos、Drive 全部锁死）。\r\n" +
                "   • 切勿使用绑定了重要工作邮件、多年个人照片或主力支付方式的大号参与陌生人拼车；进组前请确保账号地区与车头一致。\r\n" +
                "2. 【严禁高危违规操作】：\r\n" +
                "   • 严禁将车位账号用于第三方非法反代、脚本恶意高频刷接口，严禁在 Gemini（尤其是带摄像头/语音的 Gemini Live）中触碰色情、暴力及未成年人安全红线。\r\n" +
                "3. 【12 个月换组冷却期提醒】：\r\n" +
                "   • Google 规定每个账号 12 个月内仅可加入/切换一次家庭组，退组后一年内无法加入其他家庭组；上车与退车前请提前评估，并与车头协商好具体结算方式。"
            ));

            return list;
        }

        /// <summary>
        /// 生成适合直接复制到群公告的完整纯文本群规。
        /// </summary>
        public static string BuildPlainTextFullGuide()
        {
            List<DocSection> sections = GetSections();
            List<string> lines = new List<string>();
            lines.Add("【Google AI Ultra 家庭组拼车规则与安全公约】");
            lines.Add("");
            for (int i = 0; i < sections.Count; i++)
            {
                lines.Add(sections[i].Title);
                lines.Add(sections[i].Body);
                lines.Add("");
            }
            return string.Join("\r\n", lines.ToArray());
        }
    }
}
