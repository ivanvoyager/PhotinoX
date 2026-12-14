namespace Photino.NET;

/// <summary>
/// A keyboard shortcut of a menu item.
/// </summary>
/// <param name="Key">The key, for example <c>q</c> or <c>F5</c>.</param>
/// <param name="Modifiers">The modifier keys.</param>
/// <remarks>
/// <see cref="PhotinoMenuShortcutModifiers.Primary"/> is Command on macOS and Control on Windows
/// and Linux. Roles keep their conventional shortcut when no shortcut is set. On macOS, shortcuts
/// may conflict with standard application menu commands such as Command+H (Hide) and Command+Q
/// (Quit); avoid assigning these combinations to custom commands.
/// </remarks>
public readonly record struct PhotinoMenuShortcut(string Key, PhotinoMenuShortcutModifiers Modifiers = PhotinoMenuShortcutModifiers.None);
