using System.Runtime.InteropServices;

using static Photino.NET.NativeDelegates;

namespace Photino.NET;

[StructLayout(LayoutKind.Sequential)]
internal struct PhotinoNativeApplicationCallbackParameters
{
    internal StartupCallback? StartupHandler; //1
    internal ShutdownRequestedCallback? ShutdownRequestedHandler; //2
    internal ExitCallback? ExitHandler; //3
    internal WindowCollectionChangedCallback? WindowCollectionChangedHandler; //4
    internal IntPtr CallbackState; //#5
}

[StructLayout(LayoutKind.Sequential)]
internal struct PhotinoNativeApplicationOptions
{
    [MarshalAs(UnmanagedType.LPUTF8Str)] internal string? ApplicationName;//#1
    [MarshalAs(UnmanagedType.LPUTF8Str)] internal string? ApplicationIconPath; //#2
    [MarshalAs(UnmanagedType.LPUTF8Str)] internal string? NotificationRegistrationId;//#3

    [MarshalAs(UnmanagedType.I1)] internal bool NotificationsEnabled; //#4
}

[StructLayout(LayoutKind.Sequential)]
internal struct PhotinoNativeNotificationCallbackParameters
{
    internal NotificationActivatedCallback? NotificationActivatedHandler; //#1
    internal NotificationActionActivatedCallback? NotificationActionActivatedHandler; //#2
    internal NotificationInputActivatedCallback? NotificationInputActivatedHandler; //#3
    internal NotificationDismissedCallback? NotificationDismissedHandler; //#4
    internal NotificationFailedCallback? NotificationFailedHandler; //#5
}

[StructLayout(LayoutKind.Sequential)]
internal struct PhotinoApplicationNativeParameters
{
    static PhotinoApplicationNativeParameters()
    {
        if (Marshal.OffsetOf<PhotinoApplicationNativeParameters>(nameof(Callbacks)).ToInt32() != 8 ||
            Marshal.OffsetOf<PhotinoApplicationNativeParameters>(nameof(Options)).ToInt32() != 48 ||
            Marshal.OffsetOf<PhotinoApplicationNativeParameters>(nameof(NotificationCallbacks)).ToInt32() != 80 ||
            Marshal.SizeOf<PhotinoApplicationNativeParameters>() != 120)
        {
            throw new TypeLoadException($"{typeof(PhotinoApplicationNativeParameters).FullName} has an invalid native layout.");
        }
    }

    internal const int NativeAbiVersion = 3;

    [MarshalAs(UnmanagedType.I4)] internal int Size; //#1
    [MarshalAs(UnmanagedType.I4)] internal int AbiVersion; // #2

    internal PhotinoNativeApplicationCallbackParameters Callbacks; //#3
    internal PhotinoNativeApplicationOptions Options; //#4
    internal PhotinoNativeNotificationCallbackParameters NotificationCallbacks; //#5
}

[StructLayout(LayoutKind.Sequential)]
internal struct PhotinoNotificationShowNativeParameters
{
    internal const int NativeAbiVersion = 1;

    [MarshalAs(UnmanagedType.I4)] internal int Size; //#1
    [MarshalAs(UnmanagedType.I4)] internal int AbiVersion; //#2

    [MarshalAs(UnmanagedType.I4)] internal int NotificationId; //#3

    [MarshalAs(UnmanagedType.LPUTF8Str)] internal string? Title; //#4
    [MarshalAs(UnmanagedType.LPUTF8Str)] internal string? Body; //#5
    [MarshalAs(UnmanagedType.LPUTF8Str)] internal string? IconPath; //#6

    internal IntPtr CallbackState; //#7
}