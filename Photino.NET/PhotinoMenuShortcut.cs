namespace Photino.NET;

/// <summary>
/// A keyboard shortcut of a menu item.
/// </summary>
/// <param name="Key">
/// The key: one printable character that needs no Shift on the US layout (<c>a</c>–<c>z</c>, <c>0</c>–<c>9</c>,
/// the backtick, <c>-</c>, <c>=</c>, <c>[</c>, <c>]</c>, <c>\</c>, <c>;</c>, <c>'</c>, <c>,</c>, <c>.</c> or <c>/</c>),
/// or a case-insensitive named key: <c>Enter</c>, <c>Tab</c>, <c>Escape</c>, <c>Space</c>, <c>Backspace</c>,
/// <c>Delete</c>, <c>Insert</c>, <c>Left</c>, <c>Right</c>, <c>Up</c>, <c>Down</c>, <c>Home</c>, <c>End</c>,
/// <c>PageUp</c>, <c>PageDown</c>, <c>Plus</c>, <c>Minus</c>, or <c>F1</c>–<c>F24</c>.
/// </param>
/// <param name="Modifiers">The modifier keys.</param>
/// <remarks>
/// <see cref="PhotinoMenuShortcutModifiers.Primary"/> is Command on macOS and Control on Windows
/// and Linux. <see cref="PhotinoMenuShortcutModifiers.Meta"/> is the physical OS key — Command on macOS,
/// the Windows key on Windows, and Super on Linux — and is not a synonym for <c>Primary</c>.
/// Roles with a conventional shortcut keep it when no shortcut is set. On macOS, shortcuts
/// may conflict with standard application menu commands such as Command+H (Hide) and Command+Q
/// (Quit); avoid assigning these combinations to custom commands. The zoom roles
/// <see cref="PhotinoMenuItemRole.ZoomIn"/>, <see cref="PhotinoMenuItemRole.ZoomOut"/> and
/// <see cref="PhotinoMenuItemRole.ResetZoom"/> have no default shortcut and need an explicit one.
/// </remarks>
public readonly record struct PhotinoMenuShortcut(string Key, PhotinoMenuShortcutModifiers Modifiers = PhotinoMenuShortcutModifiers.None);
