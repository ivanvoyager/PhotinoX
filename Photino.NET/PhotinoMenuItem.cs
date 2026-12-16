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
    private PhotinoMenu? _menu;
    private string? _text;
    private bool _enabled = true;
    private bool _checked;
    private PhotinoMenuShortcut? _shortcut;

    private PhotinoMenuItem(string id, string? text, PhotinoMenuItemType type, PhotinoMenuItemRole role, PhotinoMenuShortcut? shortcut)
    {
        Id = id;
        _text = text;
        Type = type;
        Role = role;
        _shortcut = shortcut;
    }

    /// <summary>
    /// Gets the unique identifier of the item. The value is reported by <see cref="PhotinoApplication.MenuItemInvoked"/>.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets or sets the title of the item. Separators have no title.
    /// </summary>
    /// <remarks>
    /// Changing the title of an applied item updates the menu in place. A separator has no title, and an empty title
    /// is rejected.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The item is a container role.</exception>
    public string? Text
    {
        get => _text;
        set
        {
            if (Type == PhotinoMenuItemType.Separator)
                throw new InvalidOperationException("A separator has no title.");

            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A menu item requires a title.", nameof(value));

            if (_text == value)
                return;

            if (_menu is null)
            {
                _text = value;
                return;
            }

            if (Role.IsContainer)
                throw new InvalidOperationException($"The state of the container role '{Id}' cannot be changed.");

            var menu = _menu;
            menu.Dispatcher.Invoke(static state =>
            {
                state.Menu.ApplyText(state.Item, state.Value!);
                state.Item._text = state.Value;
            }, (Menu: menu, Item: this, Value: value));
        }
    }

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
    /// The platform owns the state of its own roles and may override this value. On macOS the enabled state of the
    /// standard application menu roles (Copy, Quit and so on) belongs to the responder chain, so changing it throws.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// The item is a container role, or on macOS its state belongs to the responder chain.
    /// </exception>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value)
                return;

            if (_menu is null)
            {
                _enabled = value;
                return;
            }

            if (Role.IsContainer)
                throw new InvalidOperationException($"The state of the container role '{Id}' cannot be changed.");

            if (Platform.IsMacOS && Role != PhotinoMenuItemRole.None && !Role.IsFramework)
                throw new InvalidOperationException($"The enabled state of the role '{Id}' belongs to the platform.");

            var menu = _menu;
            menu.Dispatcher.Invoke(static state =>
            {
                state.Menu.ApplyEnabled(state.Item, state.Value);
                state.Item._enabled = state.Value;
            }, (Menu: menu, Item: this, Value: value));
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the item is checked.
    /// </summary>
    /// <remarks>
    /// The platform owns the state of its own roles and may override this value.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The item is a container role.</exception>
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
                return;

            if (_menu is null)
            {
                _checked = value;
                return;
            }

            if (Role.IsContainer)
                throw new InvalidOperationException($"The state of the container role '{Id}' cannot be changed.");

            var menu = _menu;
            menu.Dispatcher.Invoke(static state =>
            {
                state.Menu.ApplyChecked(state.Item, state.Value);
                state.Item._checked = state.Value;
            }, (Menu: menu, Item: this, Value: value));
        }
    }

    /// <summary>
    /// Records the menu this item belongs to once the tree is applied; <see langword="null"/> while detached.
    /// </summary>
    internal PhotinoMenu? Menu => _menu;

    /// <summary>
    /// Command identifier assigned by the serializer during the last application of the tree.
    /// </summary>
    internal int CommandId { get; set; }

    /// <summary>
    /// Gets or sets the keyboard shortcut of the item.
    /// </summary>
    /// <remarks>
    /// Only commands accept a shortcut. Roles keep their conventional shortcut when this value is <see langword="null"/>.
    /// The shortcut belongs to the menu structure and is fixed at the first application: the native accelerator table
    /// is not updated at runtime, so changing this value afterward throws.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The item belongs to an applied menu.</exception>
    public PhotinoMenuShortcut? Shortcut
    {
        get => _shortcut;
        set
        {
            if (_menu is not null)
                throw new InvalidOperationException("The shortcut of an applied menu item cannot be changed.");

            _shortcut = value;
        }
    }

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
    /// Links the item to the applied tree it belongs to.
    /// </summary>
    internal void SetMenu(PhotinoMenu? menu) => _menu = menu;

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
    /// Marks the item as free after it leaves a parent collection and clears its applied-menu link.
    /// </summary>
    internal void Detach()
    {
        IsAttached = false;
        _menu = null;
    }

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
