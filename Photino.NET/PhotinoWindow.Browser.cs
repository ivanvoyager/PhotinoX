using System.Runtime.InteropServices;

using static Photino.NET.NativeMethods;

namespace Photino.NET;

partial class PhotinoWindow
{
    /// <summary>
    /// Gets or sets an HTML string that the browser control will render when initialized.
    /// Default is <c>null</c>.
    /// </summary>
    /// <remarks>
    /// Either StartString or StartUrl must be specified.
    /// </remarks>
    /// <seealso cref="StartUrl" />
    /// <exception cref="InvalidOperationException">
    /// Thrown if trying to set value after native window is initialized.
    /// </exception>
    public string? StartString
    {
        get
        {
            return _startupParameters.Browser.StartString;
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.StartString = value;
        }
    }

    /// <summary>
    /// Gets or sets an URL that the browser control will navigate to when initialized.
    /// Default is none.
    /// </summary>
    /// <remarks>
    /// Either StartString or StartUrl must be specified.
    /// </remarks>
    /// <seealso cref="StartString" />
    /// <exception cref="InvalidOperationException">
    /// Thrown if trying to set value after native window is initialized.
    /// </exception>
    public string? StartUrl
    {
        get
        {
            return _startupParameters.Browser.StartUrl;
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.StartUrl = value;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the browser control can navigate to the previous history entry.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="false"/> before the native window is initialized, after it is closed,
    /// or when the browser control has no previous entry. The value is a snapshot of the engine's
    /// history state at the time of the call.
    /// </remarks>
    public bool CanGoBack
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return false;

            return Dispatcher.Invoke(static nativeInstance => Photino_CanGoBack(nativeInstance), _nativeInstance);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the browser control can navigate to the next history entry.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="false"/> before the native window is initialized, after it is closed,
    /// or when the browser control has no next entry. The value is a snapshot of the engine's
    /// history state at the time of the call.
    /// </remarks>
    public bool CanGoForward
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return false;

            return Dispatcher.Invoke(static nativeInstance => Photino_CanGoForward(nativeInstance), _nativeInstance);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the browser control can safely reload the current document.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="false"/> before the native window is initialized, after it is closed,
    /// when there is no document URL to reload (for example after loading content from a string on
    /// Linux and macOS), or when the WebView2 controller is not attached on Windows. The value is a
    /// snapshot at the time of the call; on Linux a reload requested while a failed navigation is
    /// still completing is deferred until that failure cycle ends, so this property does not
    /// guarantee that a reload starts immediately.
    /// </remarks>
    public bool CanReload
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return false;

            return Dispatcher.Invoke(static nativeInstance => Photino_CanReload(nativeInstance), _nativeInstance);
        }
    }

    /// <summary>
    /// Gets the actual current top-level URL of the browser control.
    /// </summary>
    /// <remarks>
    /// Returns <see langword="null"/> before the native window is initialized, after it is closed,
    /// or when the browser engine reports no URL. Otherwise returns the engine's actual current
    /// top-level URL, including <c>about:blank</c> when the engine reports it (for example after
    /// loading content from a string on some platforms). The value is updated after navigations and
    /// same-document history changes such as <c>history.pushState</c>/<c>replaceState</c>.
    /// <see cref="GoBack"/>/<see cref="GoForward"/> are asynchronous, so reading this property
    /// immediately after calling them may still return the pre-navigation URL until the engine
    /// commits the navigation.
    /// </remarks>
    public string? CurrentUrl
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return null;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                var ptr = Photino_GetCurrentUrl(nativeInstance);
                if (ptr == IntPtr.Zero)
                    return null;

                try
                {
                    var value = Marshal.PtrToStringUTF8(ptr);
                    return string.IsNullOrEmpty(value) ? null : value;
                }
                finally
                {
                    Photino_FreeString(ptr);
                }
            }, _nativeInstance);
        }
    }

    /// <summary>
    /// When true, the user can access the browser control's context menu.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    public bool ContextMenuEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.ContextMenuEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetContextMenuEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.ContextMenuEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetContextMenuEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// When true, the user can zoom the page with the keyboard, the mouse wheel and gestures
    /// supported by the platform.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// Windows: gates Ctrl+wheel, Ctrl+± and pinch; the setting applies from the next top-level
    /// navigation, so changing it reloads the page. macOS: gates trackpad pinch, which changes
    /// page zoom (layout reflow). Linux: stored only, WebKitGTK has no setting to disable user zoom.
    /// <see cref="Zoom"/> still works when this is false.
    /// </remarks>
    public bool ZoomEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.ZoomEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetZoomEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.ZoomEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetZoomEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets whether the embedded WebView status bar is enabled.
    /// </summary>
    /// <remarks>
    /// On Windows, this maps to WebView2 status bar visibility.
    /// On macOS and Linux, this option is currently stored but has no native effect.
    /// </remarks>
    public bool StatusBarEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.StatusBarEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetStatusBarEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.StatusBarEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetStatusBarEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// When true, the user can access the browser control's developer tools.
    /// By default, this is set to true.
    /// </summary>
    public bool DevToolsEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.DevToolsEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetDevToolsEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.DevToolsEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetDevToolsEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets whether browser-specific accelerator keys are enabled.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. When disabled, WebView2 browser shortcuts such as Ctrl+F, Ctrl+P, Ctrl+R, F5, and F12 are disabled.
    /// Standard text-editing shortcuts remain enabled. Changing this setting after initialization reloads the current page.
    /// </remarks>
    public bool BrowserAcceleratorKeysEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.BrowserAcceleratorKeysEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetBrowserAcceleratorKeysEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.BrowserAcceleratorKeysEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetBrowserAcceleratorKeysEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets whether general form autofill is enabled.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. This setting is shared by WebView2 instances that use the same browser profile. Changes take effect immediately.
    /// </remarks>
    public bool GeneralAutofillEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.GeneralAutofillEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetGeneralAutofillEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.GeneralAutofillEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetGeneralAutofillEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets whether password autosave is enabled.
    /// By default, this is set to false.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. This setting is independent of <see cref="GeneralAutofillEnabled"/> and
    /// is shared by WebView2 instances that use the same browser profile. Changes take effect immediately.
    /// </remarks>
    public bool PasswordAutosaveEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.PasswordAutosaveEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetPasswordAutosaveEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.PasswordAutosaveEnabled = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetPasswordAutosaveEnabled(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets whether Microsoft Defender SmartScreen reputation checking is required.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows. This setting affects WebView2 instances that use the same user data folder and
    /// may be overridden by system policy. Changing this setting after initialization reloads the current page.
    /// </remarks>
    public bool ReputationCheckingRequired
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.ReputationCheckingRequired;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetReputationCheckingRequired(nativeInstance, out byte required);
                return required != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.ReputationCheckingRequired = value;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetReputationCheckingRequired(state.NativeInstance, (byte)(state.Value ? 1 : 0));
            }, (NativeInstance: _nativeInstance, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets the native browser control <see cref="PhotinoWindow.Zoom"/>.
    /// Default is 100.
    /// </summary>
    /// <remarks>
    /// Values outside the 25..500 range are clamped. Changes made by the user are reported by
    /// <see cref="ZoomChanged"/>.
    /// </remarks>
    /// <example>100 = 100%, 50 = 50%</example>
    public int Zoom
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.Zoom;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetZoom(nativeInstance, out int zoom);
                return zoom;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosed();

            var zoom = Math.Clamp(value, 25, 500);

            if (_nativeInstance == IntPtr.Zero)
            {
                _startupParameters.Browser.Zoom = zoom;
                return;
            }

            Dispatcher.Invoke(static state =>
            {
                Photino_SetZoom(state.NativeInstance, state.Value);
            }, (NativeInstance: _nativeInstance, Value: zoom));
        }
    }

    /// <summary>
    /// Gets or sets the user agent used by the native browser control.
    /// Default is none.
    /// </summary>
    public string? UserAgent
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.UserAgent;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                var ptr = Photino_GetUserAgent(nativeInstance);
                try
                {
                    return ptr != IntPtr.Zero
                        ? Marshal.PtrToStringUTF8(ptr)
                        : null;
                }
                finally
                {
                    if (ptr != IntPtr.Zero)
                        Photino_FreeString(ptr);
                }
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.UserAgent = value;
        }
    }

    /// <summary>
    /// Gets or sets platform‑specific initialization parameters for the native browser control on startup.
    /// Default is none.
    /// </summary>
    /// <remarks>
    /// The value is passed to the native browser backend during initialization.
    /// Supported format and options are platform-specific.
    /// <para><b>Windows:</b> WebView2-specific argument string (space-separated).</para>
    /// <para>https://peter.sh/experiments/chromium-command-line-switches/</para>
    /// <para>https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2environmentoptions.additionalbrowserarguments</para>
    /// <para>https://www.chromium.org/developers/how-tos/run-chromium-with-flags/</para>
    ///
    /// <para><b>Linux:</b> WebKit2GTK JSON settings.</para>
    /// <para>Example: <c>{ "set_enable_encrypted_media": true }</c></para>
    /// <para>https://webkitgtk.org/reference/webkit2gtk/2.5.1/WebKitSettings.html</para>
    /// <para>https://lazka.github.io/pgi-docs/WebKit2-4.0/classes/Settings.html</para>
    ///
    /// <para><b>macOS:</b> WebKit (WKWebView) JSON settings.</para>
    /// <para>Example: <c>{ "minimumFontSize": 8 }</c></para>
    /// <para>https://developer.apple.com/documentation/webkit/wkwebviewconfiguration</para>
    /// <para>https://developer.apple.com/documentation/webkit/wkpreferences</para>
    /// </remarks>
    public string? BrowserControlInitParameters
    {
        get
        {
            return _startupParameters.Browser.ControlInitParameters;
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.ControlInitParameters = value;
        }
    }

    /// <summary>
    /// Gets or Sets whether the native browser control grants all requests for access to local resources
    /// such as the users camera and microphone. By default, this is set to true.
    /// </summary>
    public bool GrantBrowserPermissions
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.GrantBrowserPermissions;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetGrantBrowserPermissions(nativeInstance, out byte grant);
                return grant != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.GrantBrowserPermissions = value;
        }
    }

    /// <summary>
    /// Gets or sets whether media autoplay is enabled.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    public bool MediaAutoplayEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.MediaAutoplayEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetMediaAutoplayEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.MediaAutoplayEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets whether local file system access is enabled.
    /// By default, this is set to true.
    /// </summary>
    public bool FileSystemAccessEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.FileSystemAccessEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetFileSystemAccessEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.FileSystemAccessEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets whether browser web security restrictions are enabled.
    /// By default, this is set to true.
    /// </summary>
    public bool WebSecurityEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.WebSecurityEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetWebSecurityEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.WebSecurityEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets whether JavaScript clipboard access is enabled.
    /// By default, this is set to true.
    /// </summary>
    public bool JavascriptClipboardAccessEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.JavascriptClipboardAccessEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetJavascriptClipboardAccessEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.JavascriptClipboardAccessEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets whether web content can access media streams.
    /// By default, this is set to true.
    /// </summary>
    public bool MediaStreamEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.MediaStreamEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetMediaStreamEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.MediaStreamEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets whether browser certificate errors are ignored.
    /// By default, this is set to false.
    /// </summary>
    public bool IgnoreCertificateErrorsEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.IgnoreCertificateErrorsEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetIgnoreCertificateErrorsEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.IgnoreCertificateErrorsEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets whether smooth scrolling is enabled.
    /// By default, this is set to true.
    /// </summary>
    /// <remarks>
    /// This only works on Windows and Linux.
    /// </remarks>
    public bool SmoothScrollingEnabled
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _startupParameters.Browser.SmoothScrollingEnabled;

            return Dispatcher.Invoke(static nativeInstance =>
            {
                Photino_GetSmoothScrollingEnabled(nativeInstance, out byte enabled);
                return enabled != 0;
            }, _nativeInstance);
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.SmoothScrollingEnabled = value;
        }
    }

    /// <summary>
    /// Gets or sets the WebView user data folder used by the native browser control.
    /// </summary>
    /// <remarks>
    /// Windows only. The default value is the <c>%LOCALAPPDATA%\Photino</c> folder.
    /// Set the value to <see langword="null"/> to use the platform default WebView2 behavior.
    /// </remarks>
    public string? UserDataFolder
    {
        get
        {
            return _startupParameters.Browser.UserDataFolder;
        }
        set
        {
            ThrowIfClosedOrInitialized();

            _startupParameters.Browser.UserDataFolder = value;
        }
    }

    /// <summary>
    /// First failure of the web view attach sequence: 0 while everything is fine, otherwise the
    /// error reported by the backend. Always 0 on platforms whose backend does not report attach
    /// failures. Cancellation caused by closing the window is not reported.
    /// </summary>
    public int WebViewAttachErrorCode
    {
        get
        {
            if (_nativeInstance == IntPtr.Zero)
                return _webViewAttachErrorCode;

            return Dispatcher.Invoke(static nativeInstance => Photino_GetWebViewAttachErrorCode(nativeInstance), _nativeInstance);
        }
    }

    /// <summary>
    /// Navigates the browser control to the previous history entry.
    /// </summary>
    /// <remarks>
    /// Does nothing before the native window is initialized or when the browser control has no
    /// previous entry. The navigation is performed by the browser engine and is asynchronous; use
    /// <see cref="CurrentUrl"/> after the navigation completes (for example, after
    /// <see cref="PhotinoWindow.ContentLoaded"/>) to observe the resulting URL.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public void GoBack()
    {
        Log($".{nameof(GoBack)}()");

        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
            return;

        Dispatcher.Invoke(static nativeInstance => Photino_GoBack(nativeInstance), _nativeInstance);
    }

    /// <summary>
    /// Navigates the browser control to the next history entry.
    /// </summary>
    /// <remarks>
    /// Does nothing before the native window is initialized or when the browser control has no
    /// next entry. The navigation is performed by the browser engine and is asynchronous; use
    /// <see cref="CurrentUrl"/> after the navigation completes (for example, after
    /// <see cref="PhotinoWindow.ContentLoaded"/>) to observe the resulting URL.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public void GoForward()
    {
        Log($".{nameof(GoForward)}()");

        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
            return;

        Dispatcher.Invoke(static nativeInstance => Photino_GoForward(nativeInstance), _nativeInstance);
    }

    /// <summary>
    /// Reloads the current top-level document in the browser control.
    /// </summary>
    /// <remarks>
    /// Does nothing before the native window is initialized or when <see cref="CanReload"/> is
    /// <see langword="false"/>. The reload is performed by the browser engine and is asynchronous;
    /// observe <see cref="PhotinoWindow.ContentLoaded"/> or <see cref="PhotinoWindow.ContentLoadFailed"/>
    /// for the result. On Linux a reload requested while a failed navigation is still completing is
    /// deferred until that failure cycle ends.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window has already been closed.
    /// </exception>
    public void Reload()
    {
        Log($".{nameof(Reload)}()");

        ThrowIfClosed();

        if (_nativeInstance == IntPtr.Zero)
            return;

        Dispatcher.Invoke(static nativeInstance => Photino_Reload(nativeInstance), _nativeInstance);
    }

    /// <summary>
    /// Sends a message to the native browser control's JavaScript context.
    /// </summary>
    /// <remarks>
    /// In JavaScript, messages can be received via <code>window.external.receiveMessage(callback)</code>.
    /// The web message channel supports string payloads only: the message is delivered to JavaScript as a
    /// string. To send structured data, serialize it to a string (for example with <c>JSON.stringify</c>)
    /// and parse it in the page.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="message"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window is not initialized or has already been closed.
    /// </exception>
    /// <param name="message">The string message to send.</param>
    public void SendWebMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (LogVerbosity > 2)
            Log($".{nameof(SendWebMessage)}({message})");
        else if (LogVerbosity == 2)
            Log($".{nameof(SendWebMessage)}({message.Length} chars)");

        ThrowIfClosedOrNotInitialized();

        Dispatcher.Invoke(static state =>
        {
            Photino_SendWebMessage(state.NativeInstance, state.Message);
        }, (NativeInstance: _nativeInstance, Message: message));
    }

    /// <summary>
    /// Sends a message asynchronously to the native browser control's JavaScript context.
    /// </summary>
    /// <remarks>
    /// In JavaScript, messages can be received via <code>window.external.receiveMessage(callback)</code>.
    /// The web message channel supports string payloads only: the message is delivered to JavaScript as a
    /// string. To send structured data, serialize it to a string (for example with <c>JSON.stringify</c>)
    /// and parse it in the page.
    /// </remarks>
    /// <param name="message">
    /// The string message to send.
    /// </param>
    /// <param name="cancellationToken">
    /// A cancellation token to observe while waiting for the operation to complete.
    /// </param>
    /// <returns>
    /// A task that represents the asynchronous send operation.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="message"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the window is not initialized or has already been closed.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is canceled.
    /// </exception>
    public Task SendWebMessageAsync(string message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (LogVerbosity > 2)
            Log($".{nameof(SendWebMessageAsync)}({message})");
        else if (LogVerbosity == 2)
            Log($".{nameof(SendWebMessageAsync)}({message.Length} chars)");

        ThrowIfClosedOrNotInitialized();

        return Dispatcher.InvokeAsync(static state =>
        {
            Photino_SendWebMessage(state.NativeInstance, state.Message);
        }, (NativeInstance: _nativeInstance, Message: message), cancellationToken);
    }
}
