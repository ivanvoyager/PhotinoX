using static Photino.NET.NativeMethods;

namespace Photino.NET;

public partial class PhotinoWindow
{
    /// <summary>
    /// Menu assigned to the window; <see langword="null"/> when the window uses the application menu instead.
    /// </summary>
    private PhotinoMenu? _menu;

    /// <summary>
    /// Gets or sets the menu of this window.
    /// </summary>
    /// <remarks>
    /// The window menu takes precedence over <see cref="PhotinoApplication.MainMenu"/>. Native menus are
    /// supported on Windows, macOS and Linux. A menu assigned before the native window exists, including
    /// from the <see cref="Creating"/> and <see cref="Created"/> handlers, is stored and applied once when
    /// the native window is created.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// Thrown when the tree is invalid, for example when an item identifier is missing or duplicated.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the native layer rejects the menu.
    /// </exception>
    public PhotinoMenu? Menu
    {
        get => _menu;
        set
        {
            ThrowIfClosed();
            PhotinoMenuSerializer.Validate(value);

            if (_nativeInstance == IntPtr.Zero || _isInitializing)
            {
                _menu = value;
                return;
            }

            Dispatcher.Invoke(static state => state.Window.ApplyMenu(state.Menu), (Window: this, Menu: value));
        }
    }

    private void ApplyMenu(PhotinoMenu? menu)
    {
        using var serialized = PhotinoMenuSerializer.Serialize(menu);

        if (!PhotinoWindow_SetMenu(_nativeInstance, serialized.Items, serialized.Count))
            ThrowWindowMenuRejected();

        _menu = menu;
        menu?.SetCommandMap(serialized.CommandIds);
    }

    /// <summary>
    /// Applies a menu that was assigned before the native window existed.
    /// </summary>
    internal void ApplyMenuAfterInitialize()
    {
        if (_menu is not null)
            ApplyMenu(_menu);
    }
}
