using System.Diagnostics;
using static Photino.NET.NativeDelegates;
using static Photino.NET.NativeMethods;

namespace Photino.NET;

public sealed partial class PhotinoApplication
{
    /// <summary>
    /// Native entry point for menu commands. Kept in a static field so the function pointer handed to the native
    /// side stays valid for the lifetime of the process.
    /// </summary>
    private static readonly MenuItemInvokedCallback s_menuItemInvokedCallback = OnMenuItemInvoked;

    /// <summary>
    /// Menu assigned to the application; <see langword="null"/> when the application has no menu.
    /// </summary>
    private PhotinoMenu? _mainMenu;

    /// <summary>
    /// Gets or sets the application menu.
    /// </summary>
    /// <remarks>
    /// The menu is applied to every window that does not have its own menu. Native menus are supported
    /// on Windows, macOS and Linux.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// Thrown when the tree is invalid, for example when an item identifier is missing or duplicated.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the native layer rejects the menu.
    /// </exception>
    public PhotinoMenu? MainMenu
    {
        get => _mainMenu;
        set
        {
            ThrowIfShuttingDown();
            PhotinoMenuSerializer.Validate(value);

            if (!IsRunning)
            {
                _mainMenu = value;
                return;
            }

            Dispatcher.Invoke(static state => state.Application.ApplyMainMenuCore(state.Menu), (Application: this, Menu: value));
        }
    }

    /// <summary>
    /// Applies the menu that was assigned before the application started.
    /// </summary>
    internal void ApplyMainMenu()
    {
        if (_mainMenu is not null)
            ApplyMainMenuCore(_mainMenu);
    }

    /// <summary>
    /// Serializes the menu and hands it to the native layer on the dispatcher thread.
    /// </summary>
    /// <param name="menu">Menu to install; <see langword="null"/> removes the application menu.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the native layer rejects the menu.
    /// </exception>
    private void ApplyMainMenuCore(PhotinoMenu? menu)
    {
        using var serialized = PhotinoMenuSerializer.Serialize(menu);

        if (!PhotinoApplication_SetMainMenu(serialized.Items, serialized.Count))
            ThrowApplicationMenuRejected();

        _mainMenu = menu;
        menu?.SetCommandMap(serialized.CommandIds);
    }

    /// <summary>
    /// Resolves the invoked command to a menu item and raises <see cref="MenuItemInvoked"/>.
    /// </summary>
    /// <param name="windowState">Handle of the window that reported the command, or <see cref="IntPtr.Zero"/> for the application menu.</param>
    /// <param name="commandId">Identifier of the invoked command item.</param>
    private void HandleMenuItemInvoked(IntPtr windowState, int commandId)
    {
        PhotinoWindow? window = null;
        PhotinoMenu? menu = _mainMenu;

        // The native layer reports the window for every command raised from it, including the application menu it
        // installed because the window has no menu of its own. A window menu therefore wins, and the application
        // menu stays the fallback for windows without one.
        if (windowState != IntPtr.Zero)
        {
            window = PhotinoWindow.GetWindowFromHandle(windowState);
            menu = window?.Menu ?? _mainMenu;
        }

        PhotinoMenuItem? item = null;

        if (menu is not null)
            menu.TryGetMenuItem(commandId, out item);

        if (item is null && !ReferenceEquals(menu, _mainMenu))
            _mainMenu?.TryGetMenuItem(commandId, out item);

        if (item is null)
        {
            // The command can outlive the menu it came from: the native queue may still deliver it after the menu was replaced.
            Trace.WriteLine($"Menu command {commandId} does not belong to the menu applied to window 0x{windowState:X} or to the application.");
            return;
        }

        OnMenuItemInvoked(item, window);
    }

    /// <summary>
    /// Native entry point for menu commands: forwards the call to the current application and never throws into native code.
    /// </summary>
    /// <param name="commandId">Identifier of the invoked command item.</param>
    /// <param name="windowState">Handle of the window that reported the command, or <see cref="IntPtr.Zero"/> for the application menu.</param>
    /// <param name="state">Application handle registered with <see cref="NativeMethods.PhotinoApplication_SetMenuItemInvokedCallback"/>; the application is resolved from it.</param>
    private static void OnMenuItemInvoked(int commandId, IntPtr windowState, IntPtr state)
    {
        if (state == IntPtr.Zero)
            return;

        var application = GetApplicationFromHandle(state);

        try
        {
            application.HandleMenuItemInvoked(windowState, commandId);
        }
        catch (Exception ex)
        {
            application.HandleAsynchronousCallbackException(ex, nameof(OnMenuItemInvoked));
        }
    }
}
