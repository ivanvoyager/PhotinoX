namespace Photino.NET;

/// <summary>
/// A node of a native menu tree.
/// </summary>
/// <remarks>
/// Use the static factory methods to create items: <see cref="Command"/>, <see cref="Submenu"/>
/// and <see cref="Separator"/>. A submenu owns its child items through <see cref="Items"/>.
/// </remarks>
public sealed class PhotinoMenuItem
{
    private PhotinoMenuItemCollection? _items;

    private PhotinoMenuItem(string id, string? text, PhotinoMenuItemType type, PhotinoMenuItemRole role, PhotinoMenuShortcut? shortcut)
    {
        Id = id;
        Text = text;
        Type = type;
        Role = role;
        Shortcut = shortcut;
    }

    /// <summary>
    /// Gets the unique identifier of the item. The value is reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the title of the item. Separators have no title.
    /// </summary>
    public string? Text { get; }

    /// <summary>
    /// Gets the kind of the item.
    /// </summary>
    public PhotinoMenuItemType Type { get; }

    /// <summary>
    /// Gets the role of the item. Roles are executed by the platform and do not raise events.
    /// </summary>
    public PhotinoMenuItemRole Role { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the item is enabled.
    /// </summary>
    /// <remarks>
    /// The platform owns the state of its own roles and may override this value.
    /// </remarks>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the item is checked.
    /// </summary>
    /// <remarks>
    /// The platform owns the state of its own roles and may override this value.
    /// </remarks>
    public bool Checked { get; set; }

    /// <summary>
    /// Gets or sets the keyboard shortcut of the item.
    /// </summary>
    /// <remarks>
    /// Only commands accept a shortcut. Roles keep their conventional shortcut when this value is <see langword="null"/>.
    /// </remarks>
    public PhotinoMenuShortcut? Shortcut { get; set; }

    /// <summary>
    /// Gets the child items of a submenu. The collection is created on first access, so a leaf that never
    /// gets children does not allocate one.
    /// </summary>
    public PhotinoMenuItemCollection Items => _items ??= new PhotinoMenuItemCollection(this);

    /// <summary>
    /// Gets a value indicating whether the item has child items.
    /// </summary>
    /// <remarks>
    /// Reading this property never allocates, so it is the cheap way to tell a leaf from a submenu.
    /// </remarks>
    public bool HasItems => _items is { Count: > 0 };

    /// <summary>
    /// Gets a value indicating whether the item already belongs to a parent collection.
    /// </summary>
    internal bool IsAttached { get; private set; }

    /// <summary>
    /// Marks the item as owned by a parent collection.
    /// </summary>
    /// <exception cref="InvalidOperationException">The item already belongs to a parent.</exception>
    internal void Attach()
    {
        if (IsAttached)
            throw new InvalidOperationException($"The menu item '{Id}' already belongs to a parent.");

        IsAttached = true;
    }

    /// <summary>
    /// Marks the item as free after it leaves a parent collection.
    /// </summary>
    internal void Detach() => IsAttached = false;

    /// <summary>
    /// Freezes the child collection of the item, if the item ever had one.
    /// </summary>
    internal void FreezeChildren() => _items?.Freeze();

    /// <summary>
    /// Creates a command item.
    /// </summary>
    /// <param name="id">The unique identifier reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.</param>
    /// <param name="text">The title of the item.</param>
    /// <param name="role">An optional role; roles are executed by the platform.</param>
    /// <param name="shortcut">An optional keyboard shortcut.</param>
    public static PhotinoMenuItem Command(string id, string text, PhotinoMenuItemRole role = PhotinoMenuItemRole.None, PhotinoMenuShortcut? shortcut = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return new PhotinoMenuItem(id, text, PhotinoMenuItemType.Command, role, shortcut);
    }

    /// <summary>
    /// Creates a submenu item.
    /// </summary>
    /// <param name="id">The unique identifier of the submenu.</param>
    /// <param name="text">The title of the submenu.</param>
    /// <param name="role">An optional container role that marks the submenu as the application, window or help menu.</param>
    public static PhotinoMenuItem Submenu(string id, string text, PhotinoMenuItemRole role = PhotinoMenuItemRole.None)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return new PhotinoMenuItem(id, text, PhotinoMenuItemType.Submenu, role, null);
    }

    /// <summary>
    /// Creates a separator.
    /// </summary>
    public static PhotinoMenuItem Separator() => new(string.Empty, null, PhotinoMenuItemType.Separator, PhotinoMenuItemRole.None, null);
}
