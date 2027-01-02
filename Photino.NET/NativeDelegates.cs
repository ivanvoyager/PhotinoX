using System.Collections.Specialized;
using System.Runtime.InteropServices;

namespace Photino.NET;

internal static class NativeDelegates
{
    private const CallingConvention CC = CallingConvention.Cdecl;

    [UnmanagedFunctionPointer(CC)] internal delegate void InvokeStateCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void ReleaseStateCallback(IntPtr state);

    //Window callbacks
    [UnmanagedFunctionPointer(CC)] internal delegate void CreatedCallback(IntPtr instance, [MarshalAs(UnmanagedType.I1)] bool registered, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate byte ClosingCallback(IntPtr state); //C++ uses 1 byte for bool, C# uses 4 bytes
    [UnmanagedFunctionPointer(CC)] internal delegate void ClosedCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void FocusInCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void FocusOutCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void ResizedCallback(int width, int height, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void MovedCallback(int x, int y, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void MaximizedCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void RestoredCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void MinimizedCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void FullScreenChangedCallback([MarshalAs(UnmanagedType.I1)] bool value, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void StateChangedCallback([MarshalAs(UnmanagedType.I4)] PhotinoWindowState oldState, [MarshalAs(UnmanagedType.I4)] PhotinoWindowState newState, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void WebMessageReceivedCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string message, [MarshalAs(UnmanagedType.LPUTF8Str)] string uri, [MarshalAs(UnmanagedType.LPUTF8Str)] string? origin, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate IntPtr CustomSchemeCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string url, out int outNumBytes, out IntPtr outContentType, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate byte NavigationStartingCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string uri, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate byte NewWindowRequestedCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string uri, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void ContentLoadingCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string uri, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void ContentLoadedCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string uri, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void ContentLoadFailedCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string? uri, [MarshalAs(UnmanagedType.LPUTF8Str)] string? errorDomain, long errorCode, [MarshalAs(UnmanagedType.LPUTF8Str)] string? errorMessage, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void WebViewAttachFailedCallback(int errorCode, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void ZoomChangedCallback(int zoom, IntPtr state);

    [UnmanagedFunctionPointer(CC)] internal delegate byte GetAllMonitorsCallback(in NativeMonitor monitor, IntPtr state);

    //Application callbacks
    [UnmanagedFunctionPointer(CC)] internal delegate void StartupCallback(IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate byte ShutdownRequestedCallback([MarshalAs(UnmanagedType.I4)] PhotinoShutdownRequestReason reason, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate int ExitCallback(int exitCode, IntPtr state);

    [UnmanagedFunctionPointer(CC)] internal delegate void WindowCollectionChangedCallback([MarshalAs(UnmanagedType.I4)] NotifyCollectionChangedAction action,
        IntPtr newItems, int newItemsCount, IntPtr oldItems, int oldItemsCount, IntPtr state);

    [UnmanagedFunctionPointer(CC)] internal delegate void NotificationActivatedCallback(int notificationId, IntPtr notificationState, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void NotificationActionActivatedCallback(int notificationId, int actionIndex, IntPtr notificationState, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void NotificationInputActivatedCallback(int notificationId, [MarshalAs(UnmanagedType.LPUTF8Str)] string response, IntPtr notificationState, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void NotificationDismissedCallback(int notificationId, [MarshalAs(UnmanagedType.I4)] NotificationDismissalReason reason, IntPtr notificationState, IntPtr state);
    [UnmanagedFunctionPointer(CC)] internal delegate void NotificationFailedCallback(int notificationId, IntPtr notificationState, IntPtr state);

    /// <summary>
    /// Reports an invoked command item of the application or window menu.
    /// </summary>
    /// <param name="commandId">Identifier of the invoked command item.</param>
    /// <param name="windowState">Window that reported the command, or <c>IntPtr.Zero</c> for the application menu.</param>
    /// <param name="state">
    /// Owner context registered with <see cref="NativeMethods.Photino_SetMenuItemInvokedCallback"/> and returned unchanged.
    /// </param>
    [UnmanagedFunctionPointer(CC)] internal delegate void MenuItemInvokedCallback(int commandId, IntPtr windowState, IntPtr state);

    // ExecuteScript terminal callback (ABI 13). Runs exactly once for an accepted operation,
    // possibly before the native call returns. resultJson is set for Ok, exceptionJson for
    // JavaScriptException and the NotSupported diagnostic; the callback owns state and frees it
    // before returning.
    [UnmanagedFunctionPointer(CC)]
    internal delegate void ScriptCompletedCallback(
        [MarshalAs(UnmanagedType.I4)] PhotinoScriptStatus status,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? resultJson,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? exceptionJson,
        IntPtr state);
}
