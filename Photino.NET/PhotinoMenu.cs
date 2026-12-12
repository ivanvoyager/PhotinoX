namespace Photino.NET;

/// <summary>
/// A native menu tree.
/// </summary>
/// <remarks>
/// The same tree can be assigned to <see cref="PhotinoApplication.MainMenu"/> and to
/// <see cref="PhotinoWindow.Menu"/>. Item identifiers must be unique within one tree and are
/// reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.
/// </remarks>
public sealed class PhotinoMenu
{
    private readonly PhotinoMenuItemCollection _items = new(null);

    /// <summary>
    /// Maps the numeric command identifier assigned by the serializer back to the item, for the tree as it was last
    /// applied; <see langword="null"/> until the menu is applied.
    /// </summary>
    private Dictionary<int, PhotinoMenuItem>? _commandIds;

    /// <summary>
    /// Gets the top-level items of the menu.
    /// </summary>
    public PhotinoMenuItemCollection Items => _items;

    /// <summary>
    /// Throws when the tree is structurally invalid; native memory is not touched.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The tree violates the menu contract, for example a duplicated identifier or a shortcut on a submenu.
    /// </exception>
    public void Validate() => PhotinoMenuSerializer.Validate(this);

    /// <summary>
    /// Records the command map produced by the last successful application of this tree.
    /// </summary>
    /// <param name="commandIds">Map to keep, or <see langword="null"/> when the menu was removed.</param>
    internal void SetCommandMap(Dictionary<int, PhotinoMenuItem>? commandIds) => _commandIds = commandIds;

    /// <summary>
    /// Resolves the command identifier reported by the native side to the item of the applied tree.
    /// </summary>
    /// <param name="commandId">Identifier reported when the command was invoked.</param>
    /// <param name="item">Item that carried the identifier, or <see langword="null"/> when it is unknown.</param>
    /// <returns><see langword="true"/> when the identifier belongs to the last applied tree.</returns>
    internal bool TryGetMenuItem(int commandId, out PhotinoMenuItem? item)
    {
        if (_commandIds is not null && _commandIds.TryGetValue(commandId, out var found))
        {
            item = found;
            return true;
        }

        item = null;
        return false;
    }

    /// <summary>
    /// Adds a command item to the menu.
    /// </summary>
    public PhotinoMenu AddCommand(string id, string text, PhotinoMenuItemRole role = PhotinoMenuItemRole.None, PhotinoMenuShortcut? shortcut = null)
    {
        _items.Add(PhotinoMenuItem.Command(id, text, role, shortcut));
        return this;
    }

    /// <summary>
    /// Adds a submenu to the menu.
    /// </summary>
    public PhotinoMenu AddSubmenu(PhotinoMenuItem submenu)
    {
        ArgumentNullException.ThrowIfNull(submenu);

        if (submenu.Type != PhotinoMenuItemType.Submenu)
            throw new ArgumentException("Only submenu items can be added as a submenu.", nameof(submenu));

        _items.Add(submenu);
        return this;
    }

    /// <summary>
    /// Adds a separator to the menu.
    /// </summary>
    public PhotinoMenu AddSeparator()
    {
        _items.Add(PhotinoMenuItem.Separator());
        return this;
    }
}
