# 把 PackIconDataFactory.cs（MaterialDesignInXaml 图标生成器的输出格式）转成按需读取的二进制 PackIconData.bin。
# 更新图标时：换掉本目录的 PackIconDataFactory.cs 和 PF.UI.Controls\Controls\Other\PackIconKind.cs，然后运行本脚本。
# 本目录的 PackIconDataFactory.cs 只作为数据源，不参与编译。
#
# 文件格式（小端）：
#   int32  条目数 N
#   int32  偏移 × (N + 1)    相对数据区开头；第 i 项 = [偏移[i], 偏移[i+1])，长度 0 表示没有数据
#   byte[] 数据区            各图标的路径字符串，ASCII
# 第 i 项对应枚举值为 i 的 PackIconKind。
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$enumFile = Join-Path $root 'PF.UI.Controls\Controls\Other\PackIconKind.cs'
$outFile = Join-Path $root 'PF.UI.Controls\Resources\PackIconData.bin'

# 1. 枚举名 -> 值（按 C# 规则：不写等号就是上一个 + 1，写了就等于被引用的成员）
$body = [IO.File]::ReadAllText($enumFile)
$body = $body.Substring($body.IndexOf('enum PackIconKind'))
$body = $body.Substring($body.IndexOf('{') + 1)
$body = $body.Substring(0, $body.IndexOf('}'))
$values = New-Object 'System.Collections.Generic.Dictionary[string,int]' ([StringComparer]::Ordinal)
$last = -1; $max = -1
foreach ($m in [regex]::Matches($body, '(?m)^\s*(\w+)\s*(?:=\s*(\w+))?\s*,?\s*$')) {
    if ($m.Groups[2].Success) {
        $ref = $m.Groups[2].Value
        $last = if ($ref -match '^\d+$') { [int]$ref } else { $values[$ref] }
    }
    else { $last++ }
    $values[$m.Groups[1].Value] = $last
    if ($last -gt $max) { $max = $last }
}

# 2. 图标数据
$data = New-Object 'string[]' ($max + 1)
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'PackIconDataFactory.cs'))
$count = 0
foreach ($m in [regex]::Matches($source, '\{PackIconKind\.(\w+),\s*"([^"]*)"\}')) {
    $i = $values[$m.Groups[1].Value]
    if ($null -ne $data[$i]) { throw "重复的图标：$($m.Groups[1].Value)" }
    $data[$i] = $m.Groups[2].Value
    $count++
}

# 3. 写文件
New-Item -ItemType Directory -Force (Split-Path $outFile) | Out-Null
$ascii = [Text.Encoding]::GetEncoding('us-ascii', (New-Object Text.EncoderExceptionFallback), (New-Object Text.DecoderExceptionFallback))
$stream = [IO.File]::Create($outFile)
$writer = New-Object IO.BinaryWriter $stream
try {
    $writer.Write([int]$data.Length)
    $offset = 0
    $writer.Write([int]0)
    foreach ($d in $data) { if ($d) { $offset += $d.Length }; $writer.Write([int]$offset) }
    foreach ($d in $data) { if ($d) { $writer.Write($ascii.GetBytes($d)) } }
}
finally { $writer.Dispose() }
"枚举值 $($data.Length) 个，图标 $count 个，$((Get-Item $outFile).Length) 字节 -> $outFile"