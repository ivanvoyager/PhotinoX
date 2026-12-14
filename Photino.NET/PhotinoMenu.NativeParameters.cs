using System.Runtime.InteropServices;

namespace Photino.NET;

[StructLayout(LayoutKind.Sequential)]
internal struct PhotinoMenuItemNativeParameters
{
    static PhotinoMenuItemNativeParameters()
    {
        if (Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(CommandId)).ToInt32() != 8 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(ParentIndex)).ToInt32() != 12 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(Id)).ToInt32() != 16 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(Text)).ToInt32() != 24 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(ShortcutKey)).ToInt32() != 32 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(ShortcutModifiers)).ToInt32() != 40 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(Type)).ToInt32() != 44 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(Role)).ToInt32() != 48 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(Enabled)).ToInt32() != 52 ||
            Marshal.OffsetOf<PhotinoMenuItemNativeParameters>(nameof(Checked)).ToInt32() != 53 ||
            Marshal.SizeOf<PhotinoMenuItemNativeParameters>() != 56)
        {
            throw new TypeLoadException($"{typeof(PhotinoMenuItemNativeParameters).FullName} has an invalid native layout.");
        }
    }

    internal const int NativeAbiVersion = 1;

    [MarshalAs(UnmanagedType.I4)] internal int Size; //#1
    [MarshalAs(UnmanagedType.I4)] internal int AbiVersion; //#2
    [MarshalAs(UnmanagedType.I4)] internal int CommandId; //#3
    [MarshalAs(UnmanagedType.I4)] internal int ParentIndex; //#4
    internal IntPtr Id; //#5
    internal IntPtr Text; //#6
    internal IntPtr ShortcutKey; //#7
    [MarshalAs(UnmanagedType.I4)] internal PhotinoMenuShortcutModifiers ShortcutModifiers; //#8
    [MarshalAs(UnmanagedType.I4)] internal PhotinoMenuItemType Type; //#9
    [MarshalAs(UnmanagedType.I4)] internal PhotinoMenuItemRole Role; //#10
    internal byte Enabled; //#11
    internal byte Checked; //#12
}
