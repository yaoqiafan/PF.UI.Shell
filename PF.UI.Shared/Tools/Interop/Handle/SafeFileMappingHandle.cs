using System;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32.SafeHandles;

namespace PF.UI.Shared.Tools.Interop;

public sealed class SafeFileMappingHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    [SecurityCritical]
    public SafeFileMappingHandle(IntPtr handle) : base(false)
    {
        SetHandle(handle);
    }

    [SecurityCritical, SecuritySafeCritical]
    public SafeFileMappingHandle() : base(true)
    {
    }

    public override bool IsInvalid
    {
        [SecurityCritical, SecuritySafeCritical]
        get => handle == IntPtr.Zero;
    }

    [SecurityCritical, SecuritySafeCritical]
    protected override bool ReleaseHandle()
    {
        return CloseHandleNoThrow(new HandleRef(null, handle));
    }

    [SecurityCritical]
    public static bool CloseHandleNoThrow(HandleRef handle)
    {
        HandleCollector.Remove((IntPtr) handle, CommonHandles.Kernel);
        var result = InteropMethods.IntCloseHandle(handle);
        return result;
    }
}
