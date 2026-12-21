# 更新日志 (Changelog)

本项目所有重要变更均记录于此文件，格式参考 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

## [v1.1.0] - 2026-12-21

### 新增
- **内置本机 `agy` 只读日志扫描器（免 CC Switch）**：纯离线只读解析 `brain\*\.system_generated\logs\transcript.jsonl`，零网络上报、零封号风险；支持自定义扫描目录（记忆至 `config.json`）、起止日期筛选、会话明细逐项勾选扣除（防本机多账号切号混算）、一键回填所选成员及复制个人用量对账单发群。
- **一键复制 PNG 账单图**：底部操作栏新增「复制 PNG 账单图」按钮（原按钮调整为「保存 PNG 账单图」），点击后直接写入剪贴板，可在微信 / QQ 群中按 `Ctrl+V` 直接粘贴发送。
- **程序集版本元信息**：新增 `src/AssemblyInfo.cs`（`1.1.0.0`），并在主窗口标题显示当前版本号。
- **自动构建与发版流水线**：新增 `.github/workflows/release.yml`，自动执行编译、单元测试并生成 `SHA256SUMS.txt`；推送 `v*` 标签时自动发布 GitHub Release。

### 优化与修复
- 新增 `Application.ThreadException` 与 `AppDomain.CurrentDomain.UnhandledException` 全局未捕获异常友好提示，防止偶发异常静默闪退。
- 文本与图片剪贴板写入统一改为带重试（最多 3 次）和错误提示的安全方法，避免剪贴板被占用时抛错。
- 统一「扫描本机 agy 用量」弹窗与应用主窗体图标（修复弹窗标题栏显示 WinForms 默认图标的问题）。
- 更新内置规则说明与 README，补充多账号隔离防混算建议与免 CC Switch 扫描指引；新增 3 组单元测试（共 14 项全部通过）。

## [v1.0.0] - 2026-12-20

### 新增
- 支持 **Google AI Pro ($19.99/月)**、**Ultra 5x ($99.99/月)** 与 **Ultra 20x ($199.99/月)** 官方定价锚定分账（固定底费池 + `agy` 算力浮动池），支持 `1 ~ 6` 人动态拼车与分位尾差严格守恒。
- 支持付款日历史汇率自动查询（`jsDelivr` CDN + `Frankfurter` 双公共接口兜底）与手动输入。
- 支持按实付人民币总价等比例折算、全员 0 用量均摊兜底、车头免固定底费与管理补贴选项。
- 支持群发文本账单、UTF-8 BOM Excel 兼容 CSV 与 GDI+ 卡片式高清 PNG 账单长图导出。
- 现代圆角卡片式高 DPI 界面、内置官方规则与安全公约页、Gemini 风格多分辨率应用图标及本地 `config.json` 自动记忆。
