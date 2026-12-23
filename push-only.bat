@echo off
chcp 65001 >nul
set "_SELF=%~f0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$m='__PS__';$c=[IO.File]::ReadAllText($env:_SELF);& ([ScriptBlock]::Create($c.Substring($c.LastIndexOf($m)+$m.Length)))"
exit /b %errorlevel%

__PS__
[Console]::OutputEncoding = [Text.Encoding]::UTF8

# --- API Key 只从环境变量读取，不要写进本文件（仓库是公开的）---
#   设置一次即可（设完重新打开窗口）：
#   setx PF_NUGET_API_KEY  "私服 Key"
#   setx NUGET_ORG_API_KEY "nuget.org Key"      不设则跳过 nuget.org
$API_KEY    = $env:PF_NUGET_API_KEY
$PUSH_URL   = "https://nuget.powerfocus.com.cn/api/v2/package"

# --- nuget.org（公开源，额外新增，PowerFocus 私服推送保持不变）---
$NUGET_ORG_API_KEY  = $env:NUGET_ORG_API_KEY
$NUGET_ORG_PUSH_URL = "https://www.nuget.org/api/v2/package"

if ([string]::IsNullOrWhiteSpace($API_KEY)) {
    Write-Host "[错误] 未设置环境变量 PF_NUGET_API_KEY，无法推送到 PowerFocus 私服。" -ForegroundColor Red
    Write-Host "       请运行 setx PF_NUGET_API_KEY ""你的 Key""，然后重新打开窗口再试。" -ForegroundColor Red
    Read-Host "按回车键退出"; exit 1
}

$SCRIPT_DIR = Split-Path $env:_SELF
$NUPKG_DIR  = Join-Path $SCRIPT_DIR "nupkg"

# --- 缺失时自动生成 nuget.config ---
$nugetConfig = Join-Path $SCRIPT_DIR "nuget.config"
if (-not (Test-Path $nugetConfig)) {
    $xml = @'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="PowerFocus_NuGet" value="https://nuget.powerfocus.com.cn/v3/index.json" />
  </packageSources>
  <packageRestore>
    <add key="enabled" value="True" />
    <add key="automatic" value="False" />
  </packageRestore>
</configuration>
'@
    [IO.File]::WriteAllText($nugetConfig, $xml, [Text.Encoding]::UTF8)
    Write-Host "[配置] 已自动生成 nuget.config：$nugetConfig" -ForegroundColor Yellow
} else {
    Write-Host "[配置] nuget.config 已存在" -ForegroundColor DarkGray
}

function Format-Size($b) {
    if ($b -ge 1MB) { return "{0:F2} MB  ({1:F0} KB)" -f ($b/1MB),($b/1KB) }
    return "{0:F1} KB" -f ($b/1KB)
}
function Format-Speed($bps) {
    if ($bps -ge 1MB) { return "{0:F2} MB/s  ({1:F0} KB/s)" -f ($bps/1MB),($bps/1KB) }
    return "{0:F0} KB/s" -f ($bps/1KB)
}

Write-Host "========================================================"
Write-Host "  PF.AutoFramework NuGet 包推送工具  (PowerFocus + NuGet.org)"
Write-Host "========================================================"
Write-Host ""

$vpnOk = [bool](Test-Connection -ComputerName "10.0.0.1" -Count 1 -Quiet -ErrorAction SilentlyContinue)
$resolveArg = if ($vpnOk) { '--resolve "nuget.powerfocus.com.cn:443:10.0.0.1"' } else { "" }
if ($vpnOk) {
    Write-Host "[VPN]  WireGuard 已连接 —— 通过内网隧道推送" -ForegroundColor Green
} else {
    Write-Host "[直连] 未检测到 VPN —— 通过公网线路推送" -ForegroundColor Yellow
}

$packages = @(Get-ChildItem -Path $NUPKG_DIR -Filter "*.nupkg" -ErrorAction SilentlyContinue | Sort-Object Name)
if ($packages.Count -eq 0) {
    Write-Host "[错误] 目录下没有找到任何 .nupkg 包：$NUPKG_DIR" -ForegroundColor Red
    Write-Host "       请先运行 publish-only.bat 完成编译打包。" -ForegroundColor Red
    Read-Host "按回车键退出"; exit 1
}

# --- 推送目标列表：PowerFocus 私服始终启用；nuget.org 仅当 Key 已配置时启用 ---
$targets = @(
    [pscustomobject]@{ Name = "PowerFocus"; Url = $PUSH_URL; ApiKey = $API_KEY; ResolveArg = $resolveArg }
)
if ([string]::IsNullOrWhiteSpace($NUGET_ORG_API_KEY)) {
    Write-Host "[跳过] 未设置环境变量 NUGET_ORG_API_KEY —— 跳过 nuget.org 推送" -ForegroundColor Yellow
} else {
    $targets += [pscustomobject]@{ Name = "NuGet.org"; Url = $NUGET_ORG_PUSH_URL; ApiKey = $NUGET_ORG_API_KEY; ResolveArg = "" }
}

Write-Host "推送目标: $($targets.Name -join ', ')"
Write-Host "待推送包: $($packages.Count) 个"
Write-Host "模式    : 并行推送（共 $($packages.Count * $targets.Count) 次上传）"
Write-Host "--------------------------------------------------------"

$totalSize = ($packages | Measure-Object -Property Length -Sum).Sum * $targets.Count

$jobs = foreach ($target in $targets) {
    foreach ($pkg in $packages) {
        $startTime = [datetime]::UtcNow

        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName               = "curl.exe"
        $psi.Arguments              = "$($target.ResolveArg) -s -S -X PUT `"$($target.Url)`" -H `"X-NuGet-ApiKey: $($target.ApiKey)`" -H `"X-NuGet-Client-Version: 4.1.0`" -F `"package=@$($pkg.FullName)`" -w `"\n%{http_code}`""
        $psi.UseShellExecute        = $false
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError  = $true

        Write-Host "[开始] [$($target.Name)] $($pkg.Name)  [$(Format-Size $pkg.Length)]" -ForegroundColor Cyan
        $proc = [System.Diagnostics.Process]::Start($psi)

        [pscustomobject]@{
            Target    = $target.Name
            Name      = $pkg.Name
            Length    = $pkg.Length
            Process   = $proc
            StartTime = $startTime
        }
    }
}

$spinner = '|','/','-','\'
$i = 0
while ($jobs | Where-Object { -not $_.Process.HasExited }) {
    $done    = ($jobs | Where-Object { $_.Process.HasExited }).Count
    $running = $jobs.Count - $done
    Write-Host "`r$($spinner[$i % 4])  正在上传... (已完成 $done/$($jobs.Count)，进行中 $running)   " -NoNewline
    $i++
    Start-Sleep -Milliseconds 200
}
Write-Host "`r  全部上传完成。                                          "
Write-Host ""

$successCnt = 0
$totalTime  = 0.0

foreach ($j in $jobs) {
    $stdout  = $j.Process.StandardOutput.ReadToEnd()
    $elapsed = ([datetime]::UtcNow - $j.StartTime).TotalSeconds
    $lines   = $stdout.Trim().Split("`n")
    $status  = $lines[-1].Trim()
    $ok      = [bool]($status -match "^2")
    $col = "Red"
    $statusDesc = "失败"
    if ($ok) {
        $col = "Green"; $statusDesc = "成功"
    } elseif ($status -eq "409") {
        $col = "Yellow"; $statusDesc = "版本冲突（服务器上已存在同名同版本包）"
    } elseif (-not $status) {
        $statusDesc = "无响应（网络或服务器异常）"
    }

    Write-Host "  [$($j.Target)] $($j.Name)" -ForegroundColor Cyan
    Write-Host "    状态 : $status $statusDesc" -ForegroundColor $col
    Write-Host "    大小 : $(Format-Size $j.Length)"
    Write-Host "    速度 : $(Format-Speed ($j.Length / [Math]::Max($elapsed, 0.001)))"
    Write-Host "    耗时 : $("{0:F2}" -f $elapsed) 秒"
    Write-Host ""

    $j | Add-Member -NotePropertyName Success -NotePropertyValue $ok
    if ($ok) { $successCnt++ }
    $totalTime = [Math]::Max($totalTime, $elapsed)
}

$wallSpeed = if ($totalTime -gt 0) { $totalSize / $totalTime } else { 0 }
Write-Host "========================================================"
Write-Host "  推送结果汇总"
foreach ($target in $targets) {
    $tJobs    = @($jobs | Where-Object { $_.Target -eq $target.Name })
    $tSuccess = @($tJobs | Where-Object { $_.Success }).Count
    Write-Host ("  [{0,-10}] {1} / {2} 个包成功" -f $target.Name, $tSuccess, $tJobs.Count)
}
Write-Host "--------------------------------------------------------"
Write-Host ("  总计     : {0} / {1} 次上传（包 x 目标）" -f $successCnt, $jobs.Count)
Write-Host "  总大小   : $(Format-Size $totalSize)"
Write-Host "  总耗时   : $("{0:F2}" -f $totalTime) 秒"
Write-Host "  平均速度 : $(Format-Speed $wallSpeed)  （所有上传合计）"
Write-Host "========================================================"
Read-Host "按回车键退出"
