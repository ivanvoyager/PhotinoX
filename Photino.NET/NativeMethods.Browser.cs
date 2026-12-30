using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using static Photino.NET.NativeDelegates;

namespace Photino.NET;

internal static partial class NativeMethods
{
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_ClearBrowserAutoFill(IntPtr instance);

    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_NavigateToString(IntPtr instance, string? content);

    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_NavigateToUrl(IntPtr instance, string url);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_CanGoBack(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_CanGoForward(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GoBack(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GoForward(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_CanReload(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_Reload(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial IntPtr Photino_GetCurrentUrl(IntPtr instance);

    /// <summary>
    /// Sends a UTF-8 string to the page bridge; the page receives it through <c>window.external.receiveMessage</c>.
    /// Must be called on the UI thread and does nothing before the web view is attached.
    /// </summary>
    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SendWebMessage(IntPtr instance, string message);

    /// <summary>
    /// Runs JavaScript and reports the result through the per-call terminal callback. Added in ABI 13.
    /// </summary>
    /// <returns>
    /// <see cref="PhotinoScriptStatus.Ok"/> when the operation is accepted: <paramref name="onCompleted"/>
    /// runs exactly once regardless of the outcome, possibly before this method returns, and after it
    /// returns Native never touches <paramref name="state"/> again. Any other value is an immediate
    /// rejection: no callback is invoked and the caller keeps ownership of <paramref name="state"/>.
    /// </returns>
    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial PhotinoScriptStatus Photino_ExecuteScript(IntPtr instance, string script,
        ScriptCompletedCallback onCompleted, IntPtr state);

    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_AddCustomSchemeName(IntPtr instance, string scheme);

    // TransparentEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetTransparentEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetTransparentEnabled(IntPtr instance, byte enabled);

    //ContextMenuEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetContextMenuEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetContextMenuEnabled(IntPtr instance, byte enabled);

    //ZoomEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetZoomEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetZoomEnabled(IntPtr instance, byte enabled);

    // StatusBarEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetStatusBarEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetStatusBarEnabled(IntPtr instance, byte enabled);

    // Zoom

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetZoom(IntPtr instance, out int zoom);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetZoom(IntPtr instance, int zoom);

    // DevToolsEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetDevToolsEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetDevToolsEnabled(IntPtr instance, byte enabled);

    // BrowserAcceleratorKeysEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetBrowserAcceleratorKeysEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetBrowserAcceleratorKeysEnabled(IntPtr instance, byte enabled);

    // GeneralAutofillEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetGeneralAutofillEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetGeneralAutofillEnabled(IntPtr instance, byte enabled);

    // PasswordAutosaveEnabled

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetPasswordAutosaveEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetPasswordAutosaveEnabled(IntPtr instance, byte enabled);

    // ReputationCheckingRequired

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetReputationCheckingRequired(IntPtr instance, out byte required);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetReputationCheckingRequired(IntPtr instance, byte required);

    // Browser read-only settings

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetGrantBrowserPermissions(IntPtr instance, out byte grant);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial IntPtr Photino_GetUserAgent(IntPtr instance);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetMediaAutoplayEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetFileSystemAccessEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetWebSecurityEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetJavascriptClipboardAccessEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetMediaStreamEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetSmoothScrollingEnabled(IntPtr instance, out byte enabled);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_GetIgnoreCertificateErrorsEnabled(IntPtr instance, out byte enabled);

    // WebView2 Runtime Management

    [LibraryImport(DLL_NAME, StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_SetWebView2RuntimePath(string? webView2RuntimePath);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void Photino_SetWebView2RuntimeInstallAllowed(byte allowed);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_IsWebView2RuntimeAvailable();

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool Photino_EnsureWebView2RuntimeAvailable();

    // WebView2 attach diagnostics

    /// <summary>
    /// First failure of the WebView2 attach sequence: 0 while everything is fine, otherwise the
    /// HRESULT. Other platforms have no WebView2 attach, so they always report 0.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial int Photino_GetWebViewAttachErrorCode(IntPtr instance);
}
