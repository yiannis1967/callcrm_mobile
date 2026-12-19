using SipPhones.Interop;
using System;
using System.Reflection;
using System.Runtime.InteropServices;

public static class NativeDllLoader
{
    public static void Initialize()
    {
        NativeLibrary.SetDllImportResolver(typeof(PjNative).Assembly, ResolveDll);
    }

    private static IntPtr ResolveDll(
        string libraryName,
        Assembly assembly,
        DllImportSearchPath? searchPath)
    {
        if (libraryName.Equals("pjwrapper", StringComparison.OrdinalIgnoreCase) ||
            libraryName.Equals("pjwrapper.dll", StringComparison.OrdinalIgnoreCase))
        {
            return NativeLibrary.Load(@"D:\CallerIDApp\NativeDLLs\pjwrapper.dll");
        }

        return IntPtr.Zero;
    }
}