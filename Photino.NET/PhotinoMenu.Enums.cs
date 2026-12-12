namespace Photino.NET;

/// <summary>
/// Describes what a menu item is.
/// </summary>
public enum PhotinoMenuItemType
{
    /// <summary>The framework sends <see cref="PhotinoApplication.MenuItemInvoked"/> for the item.</summary>
    Command = 0,

    /// <summary>A separator line.</summary>
    Separator = 1,

    /// <summary>A submenu that contains other items.</summary>
    Submenu = 2,
}

/// <summary>
/// Describes what a menu item does.
/// </summary>
/// <remarks>
/// Roles are executed by the platform and do not raise <see cref="PhotinoApplication.MenuItemInvoked"/>.
/// Container roles mark a top-level submenu as the application, window or help menu.
/// <see cref="OpenDevTools"/> opens the platform developer tools and never closes them: the Windows
/// backend has no API to close them, so the role does not promise a toggle. It is created disabled
/// on macOS, where the Web Inspector cannot be opened programmatically.
/// </remarks>
public enum PhotinoMenuItemRole
{
    None = 0,

    About = 1,
    Quit = 2,
    Hide = 3,
    HideOthers = 4,
    ShowAll = 5,
    BringAllToFront = 6,

    Undo = 7,
    Redo = 8,
    Cut = 9,
    Copy = 10,
    Paste = 11,
    Delete = 12,
    SelectAll = 13,
    MinimizeWindow = 14,
    CloseWindow = 15,
    ToggleFullScreen = 16,

    Reload = 17,
    OpenDevTools = 18,
    ZoomIn = 19,
    ZoomOut = 20,
    ResetZoom = 21,

    AppMenu = 100,
    WindowMenu = 101,
    HelpMenu = 102,
}

/// <summary>
/// Modifier keys of a menu shortcut.
/// </summary>
/// <remarks>
/// <see cref="Primary"/> is Command on macOS and Control on Windows and Linux.
/// </remarks>
[Flags]
public enum PhotinoMenuShortcutModifiers
{
    None = 0,
    Control = 1 << 0,
    Alt = 1 << 1,
    Shift = 1 << 2,
    Meta = 1 << 3,
    Primary = 1 << 4,
}
