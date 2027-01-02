using System.ComponentModel;
using System.Drawing;

namespace Photino.NET;

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.StateChanged"/> event.
/// </summary>
/// <param name="OldState">The previous native window state.</param>
/// <param name="NewState">The new native window state.</param>
public readonly record struct StateChangedEventArgs(PhotinoWindowState OldState, PhotinoWindowState NewState);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.LocationChanged"/> event.
/// </summary>
/// <param name="Location">The new native window location in pixels.</param>
public readonly record struct LocationChangedEventArgs(Point Location)
{
    /// <summary>
    /// Gets the new native window position from the left in pixels.
    /// </summary>
    public int Left => Location.X;

    /// <summary>
    /// Gets the new native window position from the top in pixels.
    /// </summary>
    public int Top => Location.Y;
}

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.SizeChanged"/> event.
/// </summary>
/// <param name="Size">The new native window size in pixels.</param>
public readonly record struct SizeChangedEventArgs(Size Size)
{
    /// <summary>
    /// Gets the new native window width in pixels.
    /// </summary>
    public int Width => Size.Width;

    /// <summary>
    /// Gets the new native window height in pixels.
    /// </summary>
    public int Height => Size.Height;
}

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.ZoomChanged"/> event.
/// </summary>
/// <param name="Zoom">
/// The current browser zoom in percent (25..500), rounded the same way as <see cref="PhotinoWindow.Zoom"/>.
/// </param>
public readonly record struct ZoomChangedEventArgs(int Zoom);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.WebMessageReceived"/> event.
/// </summary>
/// <remarks>
/// The web message channel supports string payloads only. JavaScript sends a string with
/// <c>window.external.sendMessage(message)</c>; non-string JavaScript values (objects, arrays, numbers,
/// booleans and null) are not delivered to the managed event on any platform. Serialize structured
/// data to a string (for example with <c>JSON.stringify</c>) before sending it.
/// </remarks>
/// <param name="Message">The string message sent by the WebView content. Non-string JavaScript values are not delivered.</param>
/// <param name="Uri">The URL of the document or frame that sent the web message, as reported by the WebView engine on every platform. A frame without a URL of its own reports its frame-local value, such as <c>about:blank</c> or <c>about:srcdoc</c>. This is a document URL and not a validated security origin, so do not use it for security-sensitive origin validation; use <paramref name="Origin"/> instead.</param>
/// <param name="Origin">The serialized security origin of the document that sent the message, as reported by the WebView engine, or <see langword="null"/> when a trustworthy origin is not available. A concrete origin is serialized as <c>scheme://host[:port]</c> with the scheme's default port omitted, for example <c>https://example.com</c>. The literal value <c>"null"</c> means the engine confirmed an opaque origin (a sandboxed iframe or a <c>data:</c> document). <see langword="null"/> means the origin is unknown; on Windows it is currently always <see langword="null"/> because WebView2 does not expose the sending frame's security origin to the web message callback. The origin is never derived from <paramref name="Uri"/>: a sandboxed frame can report an <c>https://</c> document URL while its origin is <c>"null"</c>.</param>
public readonly record struct WebMessageReceivedEventArgs(string Message, Uri Uri, string? Origin);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.NavigationStarting"/> event.
/// </summary>
/// <remarks>
/// Set <see cref="CancelEventArgs.Cancel"/> to <see langword="true"/> to cancel the navigation.
/// </remarks>
public sealed class NavigationStartingEventArgs : CancelEventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NavigationStartingEventArgs"/> class.
    /// </summary>
    /// <param name="uri">The URI that the WebView is about to navigate to.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="uri"/> is <see langword="null"/>.
    /// </exception>
    public NavigationStartingEventArgs(Uri uri)
    {
        Uri = uri ?? throw new ArgumentNullException(nameof(uri));
    }

    /// <summary>
    /// Gets the URI that the WebView is about to navigate to.
    /// </summary>
    public Uri Uri { get; }
}

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.NewWindowRequested"/> event.
/// </summary>
/// <param name="Uri">The URI requested for the new window.</param>
public readonly record struct NewWindowRequestedEventArgs(Uri Uri);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.ContentLoading"/> event.
/// </summary>
/// <remarks>
/// This event data describes a top-level WebView content load that has started after navigation has committed.
/// It does not indicate that the document, JavaScript framework, SPA route, Blazor component tree,
/// or asynchronous page work has finished loading or rendering.
/// </remarks>
/// <param name="Uri">
/// The URI of the top-level WebView content that started loading.
/// </param>
public readonly record struct ContentLoadingEventArgs(Uri Uri);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.ContentLoaded"/> and
/// <see cref="PhotinoWindow.InitialContentLoaded"/> events.
/// </summary>
/// <remarks>
/// This event data describes a completed top-level WebView content load.
/// It does not indicate that a JavaScript framework, SPA route, Blazor component tree,
/// or all asynchronous page work has finished rendering.
/// </remarks>
/// <param name="Uri">
/// The URI of the top-level WebView content that finished loading.
/// </param>
public readonly record struct ContentLoadedEventArgs(Uri Uri);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.ContentLoadFailed"/> event.
/// </summary>
/// <remarks>
/// The event reports top-level navigation failures that leave the WebView without the requested document.
/// Navigations cancelled by the user or superseded by another navigation are not reported. A platform service
/// worker or network session ending an idle navigation on its own may still surface as a failure on Windows.
/// </remarks>
/// <param name="Uri">
/// The URI associated with the failed navigation, typically the final URI after redirects, when available.
/// </param>
/// <param name="ErrorDomain">
/// The error domain reported by the backend, such as <c>CoreWebView2.WebErrorStatus</c> on Windows, an NSError domain on macOS, or a GLib GError domain on Linux. The value is only meaningful together with <paramref name="ErrorCode"/>.
/// </param>
/// <param name="ErrorCode">
/// The backend-specific error code within <paramref name="ErrorDomain"/>. Treat it as an opaque value for logging and diagnostics unless the domain is known to the application.
/// </param>
/// <param name="ErrorMessage">
/// The error message reported by the backend when it provides one; otherwise <see langword="null"/>. The text is not localized by PhotinoX and should not be parsed.
/// </param>
public readonly record struct ContentLoadFailedEventArgs(Uri? Uri, string ErrorDomain, long ErrorCode, string? ErrorMessage);

/// <summary>
/// Provides data for the <see cref="PhotinoWindow.WebViewAttachFailed"/> event.
/// </summary>
/// <param name="ErrorCode">
/// The failure code reported by the backend; an HRESULT on Windows. Pass it to
/// <code>Marshal.GetExceptionForHR(int)</code> when a readable message is needed.
/// </param>
public readonly record struct WebViewAttachFailedEventArgs(int ErrorCode);
