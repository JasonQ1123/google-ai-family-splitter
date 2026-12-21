$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$CscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $CscPath)) {
    Write-Error "未找到 .NET Framework 4.x 编译器: $CscPath"
    exit 1
}

$DistDir = Join-Path $RootDir "dist"
$TestBinDir = Join-Path $RootDir "tests\bin"
$IconScript = Join-Path $RootDir "tools\GenerateIcon.ps1"
$IconPath = Join-Path $RootDir "assets\app.ico"

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null
New-Item -ItemType Directory -Force -Path $TestBinDir | Out-Null

if (Test-Path $IconScript) {
    Write-Host "[0/3] 正在生成多分辨率应用图标..."
    & $IconScript
}
if (-not (Test-Path $IconPath)) {
    Write-Error "未找到应用图标文件: $IconPath"
    exit 1
}

$ExeOut = Join-Path $DistDir "GoogleAI拼车分账计算器.exe"
$TestExeOut = Join-Path $TestBinDir "CalculatorTests.exe"
$ManifestPath = Join-Path $RootDir "app.manifest"

$CoreSources = @(
    (Join-Path $RootDir "src\Models.cs"),
    (Join-Path $RootDir "src\Calculator.cs"),
    (Join-Path $RootDir "src\ExchangeRateService.cs"),
    (Join-Path $RootDir "src\ExportService.cs"),
    (Join-Path $RootDir "src\DocsContent.cs"),
    (Join-Path $RootDir "src\ConfigStore.cs"),
    (Join-Path $RootDir "src\UsageScanner.cs")
)

$AppSources = $CoreSources + @(
    (Join-Path $RootDir "src\UiControls.cs"),
    (Join-Path $RootDir "src\UsageScanDialog.cs"),
    (Join-Path $RootDir "src\MainForm.cs"),
    (Join-Path $RootDir "src\Program.cs"),
    (Join-Path $RootDir "src\AssemblyInfo.cs")
)

$TestSources = $CoreSources + @(
    (Join-Path $RootDir "tests\CalculatorTests.cs")
)

$References = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll"
)

Write-Host "[1/3] 正在编译主程序 -> $ExeOut ..."
$AppArgs = @(
    "/nologo",
    "/target:winexe",
    "/codepage:65001",
    "/utf8output",
    "/optimize+",
    "/win32manifest:$ManifestPath",
    "/win32icon:$IconPath",
    "/out:$ExeOut"
) + $References + $AppSources

& $CscPath @AppArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "主程序编译失败 (退出码 $LASTEXITCODE)"
    exit $LASTEXITCODE
}

Write-Host "[2/3] 正在编译单元测试 -> $TestExeOut ..."
$TestArgs = @(
    "/nologo",
    "/target:exe",
    "/codepage:65001",
    "/utf8output",
    "/out:$TestExeOut"
) + $References + $TestSources

& $CscPath @TestArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "单元测试编译失败 (退出码 $LASTEXITCODE)"
    exit $LASTEXITCODE
}

Write-Host "[3/3] 正在运行单元测试..."
& $TestExeOut
if ($LASTEXITCODE -ne 0) {
    Write-Error "单元测试存在失败项 (退出码 $LASTEXITCODE)"
    exit $LASTEXITCODE
}

$FileInfo = Get-Item $ExeOut
Write-Host ""
Write-Host "构建与全部测试成功！"
Write-Host ("产物路径: {0} ({1:N1} KB)" -f $FileInfo.FullName, ($FileInfo.Length / 1KB))

# 主动通知 Windows Shell 刷新图标缓存
try {
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class ShellIconRefresher {
    [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
"@ -ErrorAction SilentlyContinue
    [ShellIconRefresher]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
    Write-Host "已通知 Windows Shell 刷新图标缓存。"
} catch {
    # 忽略刷新失败
}
