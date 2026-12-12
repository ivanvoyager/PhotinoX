using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using static Photino.NET.NativeDelegates;

namespace Photino.NET;

internal static partial class NativeMethods
{
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_SetMainMenu(IntPtr items, int count);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoWindow_SetMenu(IntPtr window, IntPtr items, int count);

    /// <summary>
    /// Subscribes to menu command invocations; <see langword="null"/> removes the subscription.
    /// </summary>
    /// <param name="callback">Handler invoked for every command item of the application or window menu.</param>
    /// <param name="state">
    /// Owner context: the native side keeps it untouched and hands it back as the <c>state</c> argument of
    /// <see cref="MenuItemInvokedCallback"/>, so a subscription and its invocations always share one context.
    /// </param>
    /// <remarks>
    /// The native side stores the function pointer until the next call of this export, so the delegate must stay
    /// reachable for as long as the subscription exists.
    /// </remarks>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void PhotinoApplication_SetMenuItemInvokedCallback(MenuItemInvokedCallback? callback, IntPtr state);
}
