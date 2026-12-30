# 把 LiquidGlass.fx 编译成 LiquidGlass.ps（WPF 的 PixelShader 只认编译后的字节码）。
# 用 Windows 自带的 d3dcompiler_47.dll，不需要装 Windows SDK。
# 用法：powershell -ExecutionPolicy Bypass -File PF.UI.Controls\Shaders\build-shader.ps1
$ErrorActionPreference = 'Stop'

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class HlslCompiler
{
    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ID3DBlob
    {
        [PreserveSig] IntPtr GetBufferPointer();
        [PreserveSig] IntPtr GetBufferSize();
    }

    [DllImport("d3dcompiler_47.dll")]
    private static extern int D3DCompile(byte[] source, IntPtr length, [MarshalAs(UnmanagedType.LPStr)] string name,
        IntPtr defines, IntPtr include, [MarshalAs(UnmanagedType.LPStr)] string entry,
        [MarshalAs(UnmanagedType.LPStr)] string target, uint flags1, uint flags2, out ID3DBlob code, out ID3DBlob errors);

    private static byte[] Read(ID3DBlob blob)
    {
        byte[] bytes = new byte[blob.GetBufferSize().ToInt64()];
        Marshal.Copy(blob.GetBufferPointer(), bytes, 0, bytes.Length);
        return bytes;
    }

    public static byte[] Compile(byte[] source, string name, string target)
    {
        const uint OptimizationLevel3 = 1 << 15;
        ID3DBlob code, errors;
        int hr = D3DCompile(source, new IntPtr(source.Length), name, IntPtr.Zero, IntPtr.Zero, "main", target,
            OptimizationLevel3, 0, out code, out errors);
        if (hr < 0)
            throw new InvalidOperationException(errors == null ? "0x" + hr.ToString("X8") : Encoding.UTF8.GetString(Read(errors)));
        return Read(code);
    }
}
'@

$source = Join-Path $PSScriptRoot 'LiquidGlass.fx'
$target = Join-Path $PSScriptRoot 'LiquidGlass.ps'
$code = [HlslCompiler]::Compile([IO.File]::ReadAllBytes($source), 'LiquidGlass.fx', 'ps_3_0')
[IO.File]::WriteAllBytes($target, $code)
Write-Host "已生成 $target（$($code.Length) 字节）"
