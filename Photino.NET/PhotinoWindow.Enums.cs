namespace Photino.NET;

/// <summary>
/// Identifies the edge or corner of a window that a resize operation acts on.
/// </summary>
/// <seealso cref="PhotinoWindow.BeginWindowResize(PhotinoWindowEdge)" />
public enum PhotinoWindowEdge
{
    /// <summary>
    /// The top edge.
    /// </summary>
    Top,

    /// <summary>
    /// The bottom edge.
    /// </summary>
    Bottom,

    /// <summary>
    /// The left edge.
    /// </summary>
    Left,

    /// <summary>
    /// The right edge.
    /// </summary>
    Right,

    /// <summary>
    /// The top-left corner.
    /// </summary>
    TopLeft,

    /// <summary>
    /// The top-right corner.
    /// </summary>
    TopRight,

    /// <summary>
    /// The bottom-left corner.
    /// </summary>
    BottomLeft,

    /// <summary>
    /// The bottom-right corner.
    /// </summary>
    BottomRight
}

/// <summary>
/// Specifies the native state of a <see cref="PhotinoWindow"/>.
/// </summary>
/// <seealso cref="PhotinoWindow.WindowState" />
/// <seealso cref="PhotinoWindow.StateChanged" />
public enum PhotinoWindowState
{
    /// <summary>
    /// The window is in its normal state.
    /// </summary>
    Normal,

    /// <summary>
    /// The window is minimized.
    /// </summary>
    Minimized,

    /// <summary>
    /// The window is maximized.
    /// </summary>
    Maximized,

    /// <summary>
    /// The window is in full-screen mode.
    /// </summary>
    FullScreen,
}

/// <summary>
/// Outcome of a native ExecuteScript operation; mirrors <c>PhotinoScriptStatus</c> in Photino.Callbacks.h
/// and must stay in sync with the native numeric values.
/// </summary>
internal enum PhotinoScriptStatus
{
    /// <summary>The script completed; the result JSON text is available.</summary>
    Ok = 0,

    /// <summary>The script threw; exception details are available.</summary>
    JavaScriptException = 1,

    /// <summary>The window closed or is closing; no result is available.</summary>
    Closed = 2,

    /// <summary>The engine cannot represent the result type or does not support script execution.</summary>
    NotSupported = 3,

    /// <summary>The web view or engine call is not available right now.</summary>
    NotAvailable = 4,

    /// <summary>The operation was rejected because an argument or callback was null.</summary>
    InvalidArgument = 5,

    /// <summary>The call was made outside the window's UI thread.</summary>
    WrongThread = 6,
}
