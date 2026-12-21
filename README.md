<div align="center">
  <img src="docs/images/icon.png" width="96" height="96" alt="Google AI Family Splitter Logo" />
  <h1>Google AI 家庭组拼车分账计算器</h1>
  <p>基于 Google 官方定价锚定、付款日历史汇率自动查询与内置本机 agy 日志只读扫描（免 CC Switch）的零依赖 Windows 桌面分账工具</p>
</div>

---

## ✨ 核心特性

- **🔍 内置本机 `agy` 日志只读扫描（免 CC Switch）**：纯离线只读解析 `transcript.jsonl`，零网络上报、零封号风险；支持自定义日志目录、结算日期筛选、会话明细逐项勾选扣除（防本机多账号切号混算），并支持一键填入所选成员或复制个人用量对账单发群（同时继续兼容 CC Switch）。
- **🎯 官方定价锚定分账**：支持 **Google AI Pro ($19.99/月)**、**Ultra 5x ($99.99/月)** 与 **Ultra 20x ($199.99/月)**，按官方规则将固定底费（Pro 档锚定 Plus $4.99，Ultra 档锚定 Pro $19.99）与 `agy` 算力浮动池科学拆分，并支持 `1 ~ 6` 人动态拼车。
- **💱 付款日历史汇率自动查询**：内置免 Key 双公共接口兜底（`jsDelivr` CDN + `Frankfurter` 欧洲央行），选择付款日期即可一键拉取当日 `USD → CNY` 汇率；离线时支持手动输入。
- **💴 按实付人民币总价拆平**：若账单包含州税或使用礼品卡折扣，可勾选「按实付人民币总价结算」，程序按官方比例精确缩放并自动抹平分位尾差，确保合计 100% 守恒。
- **⚖️ 贴心条款与边界处理**：
  - 支持可选 **“车头免除固定底费”** 与 **“成员向车头支付管理补贴”**（净收支严格守恒）；
  - 当月全员 `agy` 估算成本均为 `0` 时，自动将算力浮动池转为全员均摊并给出提示。
- **📤 多格式对账导出**：
  - **一键复制群账单**：排版整洁的微信/QQ 群发文本（含公式依据）；
  - **一键复制 PNG 账单图**：直接写入剪贴板，微信/QQ 群 `Ctrl+V` 即可粘贴发送；
  - **保存高清 PNG 账单长图**：GDI+ 抗锯齿渲染现代卡片式月度账单图，方便存档与转发；
  - **导出 CSV（Excel 兼容）**：带 UTF-8 BOM 编码，Excel 双击打开中文无乱码。
- **📖 内置官方规则与安全红线**：独立文档卡片页完整收录官方依据、免 CC Switch 对账与多账号防混算建议、Google One 网盘上限及防“杀全家”连坐安全提醒，支持一键复制群规公告。
- **🪶 绿色单文件零依赖**：纯原生 C# WinForms（.NET Framework 4.x 系统内置编译器）构建，支持 Windows 10/11 PerMonitorV2 高分屏，含 `v1.1.0` 版本元数据与全局/剪贴板异常兜底，成品 `.exe` 仅约 **164 KB**，双击即用。

---

## 📐 分账依据与计算公式

根据 [Google 官方 Gemini 应用限额说明](https://support.google.com/gemini/answer/16275805?hl=zh-Hans) 及官方各档位定价：

1. **Google AI Pro ($19.99/月)**：以 **Google AI Plus ($4.99/月)** 锚定网页端与日常基础体验的固定底费池，溢价 **$15.00** 作为 `agy` 算力浮动池；
2. **Google AI Ultra 5x ($99.99/月)** 与 **Ultra 20x ($199.99/月)**：以 **Google AI Pro ($19.99/月)** 锚定 1M 上下文与网页端完整体验的固定底费池，核心溢价（**$80.00** 或 **$180.00**）买的是高倍率算力，同样作为 `agy` 算力浮动池。

全档位统一采用 **“固定底费 + 按量浮动”** 混合分账模型：

$$\text{个人本月应付} = \frac{\text{基准固定底费}}{\text{拼车人数 } N} + \text{算力浮动池} \times \left( \frac{\text{个人 } agy \text{ 估算成本 (Cost)}}{\text{全车 } agy \text{ 估算成本总和}} \right)$$

- **Pro 档 ($19.99)**：基准固定底费 = **$4.99**（Plus 档），算力浮动池 = **$15.00**
- **Ultra 5x ($99.99)**：基准固定底费 = **$19.99**（Pro 档），算力浮动池 = **$80.00**
- **Ultra 20x ($199.99)**：基准固定底费 = **$19.99**（Pro 档），算力浮动池 = **$180.00**

> **提示**：月底对账可直接点击成员卡片右上角 **「扫描本机 agy 用量」**（或继续在 **CC Switch → 用量统计（Usage）**）查看 Antigravity 的 **估算成本（Cost，美元）**，切勿直接按总 Token 数分摊（因长上下文 Cached Token 占比高但单价极低）。本机若混用多个 Google 账号，建议为拼车号使用独立目录/系统用户隔离，或在扫描明细中取消勾选非拼车会话。

---

## 🖼️ 界面与导出效果预览

### 1. 主界面（分账计算器）
![主界面预览](docs/images/ui_calc.png)

### 2. 规则说明与安全公约页
![规则说明预览](docs/images/ui_docs.png)

### 3. 导出的 PNG 月度账单长图
![示例账单长图](docs/images/sample_bill.png)

---

## 🚀 快速使用与构建

### 方式一：直接下载（推荐）
前往本仓库的 **GitHub Releases** 页面，下载最新版本的 `GoogleAI拼车分账计算器.exe`（附带 `SHA256SUMS.txt` 校验文件），双击即可运行，**无需安装运行库或自行编译**。

### 方式二：本地一键编译
Windows 10 / 11 系统内置 `.NET Framework 4.x` 编译器（`csc.exe`），**无需安装 Visual Studio 或额外 SDK** 即可直接编译：

```powershell
# 在项目根目录执行一键编译与全部单元测试
powershell -ExecutionPolicy Bypass -File build.ps1
```

编译成功后：
- 可执行文件将生成至：`dist\GoogleAI拼车分账计算器.exe`
- 运行程序后，成员名单与偏好设置会自动保存至同目录的 `config.json`，下月打开免重填。

---

## 📁 目录结构

```text
google-ai-family-splitter/
├── .github/
│   └── workflows/
│       └── release.yml          # GitHub Actions 自动编译测试与 Release 发版
├── assets/
│   └── app.ico                  # 多分辨率应用图标 (16/32/48/64/256px)
├── docs/
│   └── images/                  # README 预览截图与图标
├── src/
│   ├── AssemblyInfo.cs          # 程序集版本与产品元信息 (v1.1.0.0)
│   ├── Models.cs                # 档位枚举、请求/响应与配置数据模型
│   ├── Calculator.cs            # 核心分账引擎（含尾差平账、0用量均摊、补贴守恒）
│   ├── ExchangeRateService.cs   # 付款日历史汇率异步查询（jsDelivr + Frankfurter）
│   ├── UsageScanner.cs          # 本机 agy 日志纯离线只读扫描与成本折算引擎
│   ├── UsageScanDialog.cs       # 扫描弹窗界面（目录/日期筛选、勾选扣除、回填/复制）
│   ├── ExportService.cs         # 群发文本、UTF-8 BOM CSV 与 GDI+ PNG 长图渲染/复制
│   ├── DocsContent.cs           # 内置官方分账依据、网盘与安全公约文本
│   ├── ConfigStore.cs           # 本地 config.json 自动记忆存储
│   ├── UiControls.cs            # 自定义双缓冲圆角卡片、按钮与渐变顶栏控件
│   ├── MainForm.cs              # WinForms 高分屏双页主界面
│   └── Program.cs               # 程序入口（全局异常兜底、DPI 与 TLS 1.2 初始化）
├── tests/
│   └── CalculatorTests.cs       # 离线自动化单元测试（14 项核心用例）
├── tools/
│   └── GenerateIcon.ps1         # GDI+ 矢量生成多分辨率 ICO 脚本
├── app.manifest                 # Windows PerMonitorV2 高分屏清单
├── build.ps1                    # 一键生成图标、编译主程序与运行测试脚本
├── LICENSE                      # MIT + NO CLAUDE License (MITNC-1.0)
└── README.md                    # 项目说明文档
```

---

## 📄 开源协议

[![License: MITNC-1.0](https://img.shields.io/badge/License-MITNC--1.0-red.svg)](LICENSE)

本项目基于 [MIT + NO CLAUDE License (MITNC-1.0)](LICENSE)（`LicenseRef-MITNC-1.0`）发布。
