using System;
using System.Security;

namespace PF.UI.Shared.Tools.Interop;

public sealed class IconHandle : WpfSafeHandle
{
    [SecurityCritical]
    private IconHandle() : base(true, CommonHandles.Icon)
    {
    }

    [SecurityCritical]
    protected override bool ReleaseHandle()
    {
        return InteropMethods.DestroyIcon(handle);
    }

    [SecurityCritical, SecuritySafeCritical]
    public static IconHandle GetInvalidIcon()
    {
        return new();
    }

    [SecurityCritical]
    public IntPtr CriticalGetHandle()
    {
        return handle;
    }
}
