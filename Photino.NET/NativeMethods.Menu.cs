using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using static Photino.NET.NativeDelegates;

namespace Photino.NET;

internal static partial class NativeMethods
{
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_SetMenu(IntPtr window, IntPtr items, int count);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_SetMenuItemEnabled(IntPtr window, int commandId, [MarshalAs(UnmanagedType.I1)] bool enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_SetMenuItemChecked(IntPtr window, int commandId, [MarshalAs(UnmanagedType.I1)] bool checkedState);

    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_SetMenuItemText(IntPtr window, int commandId, string text);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_IsMenuItemRoleSupported(PhotinoMenuItemRole role);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static unsafe partial bool Photino_GetMenuItemRoleFlags(
        PhotinoMenuItemRole* roles, int roleCount, PhotinoMenuItemRoleFlags* flags);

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
    internal static partial void Photino_SetMenuItemInvokedCallback(MenuItemInvokedCallback? callback, IntPtr state);

    /// <summary>
    /// Serializes the menu, installs it on the host and updates the menu bookkeeping after the native layer accepts it.
    /// </summary>
    internal static void SetMenu<T>(T owner, IntPtr host, PhotinoMenu? oldMenu, PhotinoMenu? newMenu, Action<T, PhotinoMenu?> setter, Action throwMenuRejected)
    {
        ArgumentNullException.ThrowIfNull(setter);
        ArgumentNullException.ThrowIfNull(throwMenuRejected);

        using var serialized = PhotinoMenuSerializer.Serialize(newMenu);

        if (!Photino_SetMenu(host, serialized.Items, serialized.Count))
            throwMenuRejected();

        oldMenu?.RemoveHost(host);

        setter(owner, newMenu);
        newMenu?.AddHost(host);
        newMenu?.MarkApplied(serialized.CommandIds);
    }
}
