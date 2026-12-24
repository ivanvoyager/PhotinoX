using System.Text.Json;

using Photino.NET;

namespace MenuDemo;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var application = new PhotinoApplication
        {
            Name = "PhotinoX Menu Demo",
            ShutdownMode = PhotinoShutdownMode.OnMainWindowClose
        };

        var mainWindow = new PhotinoWindow();
        var demo = new MenuDemoController(application, mainWindow);
        demo.Initialize();

        return application.Run(mainWindow);
    }
}

internal sealed class MenuDemoController
{
    private const string NewWindowId = "new-window";
    private const string NewWindowOwnMenuId = "new-window-own-menu";
    private const string CloseChildId = "close-child-window";
    private const string DetailsPanelId = "details-panel";
    private const string SayHelloId = "say-hello";
    private const string DemoInfoId = "demo-info";
    private const string OwnSayHelloId = "own-say-hello";
    private const string SetZoom75Id = "set-zoom-75";
    private const string SetZoom150Id = "set-zoom-150";
    private const string ZoomEnabledId = "zoom-enabled";

    private readonly PhotinoApplication _application;
    private readonly PhotinoWindow _mainWindow;
    private readonly List<PhotinoWindow> _children = [];
    private readonly HashSet<PhotinoWindow> _readyWindows = [];
    private int _nextWindowId = 2;
    private bool _detailsVisible = true;
    private bool _helloEnabled = true;
    private bool _zoomEnabled = true;
    private int _zoom = 100;
    private string _helloText = "Say hello";

    public MenuDemoController(PhotinoApplication application, PhotinoWindow mainWindow)
    {
        _application = application;
        _mainWindow = mainWindow;
    }

    public void Initialize()
    {
        _application.MainMenu = BuildApplicationMenu();
        _application.MenuItemInvoked += OnMenuItemInvoked;

        ConfigureWindow(_mainWindow, "PhotinoX Menu Demo — Main", 1, isMain: true, hasOwnMenu: false);
    }

    private PhotinoMenu BuildApplicationMenu()
    {
        var primary = PhotinoMenuShortcutModifiers.Primary;

        var file = PhotinoMenuItem.Submenu("file", "File");
        file.Items
            .AddCommand(NewWindowId, "New Window", shortcut: new PhotinoMenuShortcut("N", primary))
            .AddCommand(NewWindowOwnMenuId, "New Window with Own Menu", shortcut: new PhotinoMenuShortcut("N", primary | PhotinoMenuShortcutModifiers.Shift))
            .AddSeparator()
            .AddCommand(SayHelloId, _helloText, shortcut: new PhotinoMenuShortcut("H", primary | PhotinoMenuShortcutModifiers.Shift))
            .AddSeparator()
            .AddCommand("quit", "Quit", PhotinoMenuItemRole.Quit);

        var edit = PhotinoMenuItem.Submenu("edit", "Edit");
        edit.Items
            .AddCommand("edit-undo", RoleText("Undo", PhotinoMenuItemRole.Undo), PhotinoMenuItemRole.Undo)
            .AddCommand("edit-redo", RoleText("Redo", PhotinoMenuItemRole.Redo), PhotinoMenuItemRole.Redo)
            .AddSeparator()
            .AddCommand("edit-cut", RoleText("Cut", PhotinoMenuItemRole.Cut), PhotinoMenuItemRole.Cut)
            .AddCommand("edit-copy", RoleText("Copy", PhotinoMenuItemRole.Copy), PhotinoMenuItemRole.Copy)
            .AddCommand("edit-paste", RoleText("Paste", PhotinoMenuItemRole.Paste), PhotinoMenuItemRole.Paste)
            .AddCommand("edit-delete", RoleText("Delete", PhotinoMenuItemRole.Delete), PhotinoMenuItemRole.Delete)
            .AddCommand("edit-select-all", RoleText("Select All", PhotinoMenuItemRole.SelectAll), PhotinoMenuItemRole.SelectAll);

        var view = PhotinoMenuItem.Submenu("view", "View");
        view.Items
            .AddCommand("reload", "Reload", PhotinoMenuItemRole.Reload)
            .AddCommand("dev-tools", RoleText("Open DevTools", PhotinoMenuItemRole.OpenDevTools), PhotinoMenuItemRole.OpenDevTools)
            .AddSeparator()
            .AddCommand("zoom-in", "Zoom In", PhotinoMenuItemRole.ZoomIn, new PhotinoMenuShortcut("=", primary))
            .AddCommand("zoom-out", "Zoom Out", PhotinoMenuItemRole.ZoomOut, new PhotinoMenuShortcut("-", primary))
            .AddCommand("reset-zoom", "Reset Zoom", PhotinoMenuItemRole.ResetZoom, new PhotinoMenuShortcut("0", primary))
            .AddSeparator()
            .AddCommand(SetZoom75Id, "Set Zoom 75%")
            .AddCommand(SetZoom150Id, "Set Zoom 150%")
            .AddItem(PhotinoMenuItem.Command(ZoomEnabledId, "Zoom Enabled").SetChecked(_zoomEnabled))
            .AddSeparator()
            .AddCommand("toggle-fullscreen", "Toggle Full Screen", PhotinoMenuItemRole.ToggleFullScreen)
            .AddSeparator()
            .AddItem(PhotinoMenuItem.Command(DetailsPanelId, "Details Panel").SetChecked(_detailsVisible));

        var window = PhotinoMenuItem.Submenu("window-menu", "Window", PhotinoMenuItemRole.WindowMenu);
        window.Items
            .AddItem(PhotinoMenuItem.Command(CloseChildId, "Close Child Window").SetEnabled(false))
            .AddSeparator()
            .AddCommand("window-minimize", "Minimize Window", PhotinoMenuItemRole.MinimizeWindow)
            .AddCommand("window-maximize", "Maximize Window", PhotinoMenuItemRole.MaximizeWindow)
            .AddCommand("window-close", "Close Window", PhotinoMenuItemRole.CloseWindow);

        var help = PhotinoMenuItem.Submenu("help-menu", "Help", PhotinoMenuItemRole.HelpMenu);
        help.Items
            .AddCommand("about", "About PhotinoX Menu Demo", PhotinoMenuItemRole.About)
            .AddCommand(DemoInfoId, "Demo Info");

        return new PhotinoMenu()
            .AddSubmenu(file)
            .AddSubmenu(edit)
            .AddSubmenu(view)
            .AddSubmenu(window)
            .AddSubmenu(help);
    }

    private static PhotinoMenu BuildOwnMenu()
    {
        var primary = PhotinoMenuShortcutModifiers.Primary;

        var section = PhotinoMenuItem.Submenu("this-window", "This Window", PhotinoMenuItemRole.WindowMenu);
        section.Items
            .AddCommand(OwnSayHelloId, "Say Hello (own menu)")
            .AddSeparator()
            .AddCommand("own-close", "Close Window", PhotinoMenuItemRole.CloseWindow)
            .AddCommand("own-reset-zoom", "Reset Zoom", PhotinoMenuItemRole.ResetZoom, new PhotinoMenuShortcut("0", primary));

        return new PhotinoMenu().AddSubmenu(section);
    }

    private void ConfigureWindow(PhotinoWindow window, string title, int windowId, bool isMain, bool hasOwnMenu)
    {
        window
            .SetTitle(title)
            .SetSize(isMain ? 980 : 800, isMain ? 720 : 620)
            .Center()
            .Load("wwwroot/index.html")
            .RegisterContentLoadedHandler((sender, _) =>
            {
                if (sender is PhotinoWindow loadedWindow)
                {
                    _readyWindows.Add(loadedWindow);
                    SendInit(loadedWindow, windowId, isMain, hasOwnMenu, title);
                }
            })
            .RegisterWebMessageReceivedHandler((sender, eventArgs) =>
            {
                if (sender is PhotinoWindow sourceWindow)
                    HandleWebMessage(sourceWindow, eventArgs.Message);
            })
            .RegisterZoomChangedHandler((sender, eventArgs) =>
            {
                _zoom = eventArgs.Zoom;
                var zoomedWindow = sender as PhotinoWindow;
                BroadcastLog($"ZoomChanged: {eventArgs.Zoom}% on '{zoomedWindow?.Title ?? "window"}'.");
                BroadcastState();
            });

        if (!isMain)
        {
            window.RegisterClosedHandler((sender, _) =>
            {
                if (sender is PhotinoWindow closedWindow)
                {
                    _readyWindows.Remove(closedWindow);
                    OnChildClosed(closedWindow, windowId);
                }
            });
        }
    }

    private void CreateChildWindow(bool ownMenu)
    {
        var windowId = _nextWindowId++;
        var title = $"PhotinoX Menu Demo — Child #{windowId}";
        var window = new PhotinoWindow(_mainWindow);

        if (ownMenu)
            window.Menu = BuildOwnMenu();

        ConfigureWindow(window, title, windowId, isMain: false, hasOwnMenu: ownMenu);
        _children.Add(window);

        UpdateMenuState();
        window.Show();
        BroadcastState();
        BroadcastLog($"Child window #{windowId} opened ({(ownMenu ? "own" : "shared")} menu).");
    }

    private void OnChildClosed(PhotinoWindow window, int windowId)
    {
        if (!_children.Remove(window))
            return;

        if (_application.IsShuttingDown)
            return;

        UpdateMenuState();
        BroadcastState();
        BroadcastLog($"Child window #{windowId} closed.");
    }

    private void OnMenuItemInvoked(object? sender, PhotinoMenuItemInvokedEventArgs eventArgs)
    {
        var source = eventArgs.Window;
        var sourceLabel = source is null ? "application menu" : $"window '{source.Title}'";

        BroadcastLog($"Menu '{eventArgs.ItemId}' invoked from {sourceLabel}.");

        switch (eventArgs.ItemId)
        {
            case NewWindowId:
                CreateChildWindow(ownMenu: false);
                break;

            case NewWindowOwnMenuId:
                CreateChildWindow(ownMenu: true);
                break;

            case CloseChildId:
                CloseChildWindow(source);
                break;

            case DetailsPanelId:
                ToggleDetailsPanel();
                break;

            case SayHelloId:
                BroadcastLog("Say hello!");
                break;

            case DemoInfoId:
                BroadcastLog("Application menus are shared by every window without its own menu; a window menu overrides it.");
                break;

            case SetZoom75Id:
                SetZoomOnWindow(source, 75);
                break;

            case SetZoom150Id:
                SetZoomOnWindow(source, 150);
                break;

            case ZoomEnabledId:
                ToggleZoomEnabled();
                break;

            case OwnSayHelloId:
                BroadcastLog("Say hello from a window-specific menu.");
                break;

            default:
                BroadcastLog($"No demo action for '{eventArgs.ItemId}'.");
                break;
        }
    }

    private void HandleWebMessage(PhotinoWindow sourceWindow, string message)
    {
        switch (message)
        {
            case "new-window":
                CreateChildWindow(ownMenu: false);
                break;

            case "new-window-own-menu":
                CreateChildWindow(ownMenu: true);
                break;

            case "close-child":
                CloseChildWindow(sourceWindow);
                break;

            case "toggle-details":
                ToggleDetailsPanel();
                break;

            case "toggle-hello-enabled":
                ToggleHelloEnabled();
                break;

            case "rename-hello":
                ToggleHelloText();
                break;

            case "say-hello":
                BroadcastLog("Say hello!");
                break;

            default:
                BroadcastLog($"Unknown web command '{message}'.");
                break;
        }
    }

    private void CloseChildWindow(PhotinoWindow? sourceWindow)
    {
        var target = sourceWindow is not null && _children.Contains(sourceWindow)
            ? sourceWindow
            : _children.LastOrDefault(child => !child.IsClosed);

        if (target is null)
        {
            BroadcastLog("No child windows to close.");
            return;
        }

        target.Close();
    }

    private void ToggleDetailsPanel()
    {
        _detailsVisible = !_detailsVisible;
        SetMenuItem(DetailsPanelId, item => item.SetChecked(_detailsVisible));
        BroadcastState();
        BroadcastLog($"Details panel {(_detailsVisible ? "shown" : "hidden")}.");
    }

    private void ToggleHelloEnabled()
    {
        _helloEnabled = !_helloEnabled;
        SetMenuItem(SayHelloId, item => item.SetEnabled(_helloEnabled));
        BroadcastState();
        BroadcastLog($"Say hello {(_helloEnabled ? "enabled" : "disabled")}.");
    }

    private void ToggleHelloText()
    {
        _helloText = _helloText == "Say hello" ? "Say hello (renamed)" : "Say hello";
        SetMenuItem(SayHelloId, item => item.SetText(_helloText));
        BroadcastState();
        BroadcastLog($"Say hello text changed to '{_helloText}'.");
    }

    private void SetZoomOnWindow(PhotinoWindow? source, int zoom)
    {
        var target = source ?? _mainWindow;
        if (target.IsClosed)
            return;

        target.Zoom = zoom;
        BroadcastLog($"Requested zoom {zoom}% on '{target.Title}'.");
    }

    private void ToggleZoomEnabled()
    {
        _zoomEnabled = !_zoomEnabled;
        SetMenuItem(ZoomEnabledId, item => item.SetChecked(_zoomEnabled));
        BroadcastState();
        BroadcastLog($"User zoom {(_zoomEnabled ? "enabled" : "disabled")}.");

        foreach (var window in OpenWindows())
            window.ZoomEnabled = _zoomEnabled;
    }

    private static string RoleText(string text, PhotinoMenuItemRole role)
        => role.IsSupported ? text : $"{text} (Unsupported)";

    private void UpdateMenuState()
    {
        var hasChildren = _children.Any(child => !child.IsClosed);
        SetMenuItem(CloseChildId, item => item.SetEnabled(hasChildren));
    }

    private void SetMenuItem(string id, Action<PhotinoMenuItem> update)
    {
        if (_application.MainMenu is { } menu && menu.TryGetMenuItem(id, out var item))
            update(item);
    }

    private void SendInit(PhotinoWindow window, int windowId, bool isMain, bool hasOwnMenu, string title)
    {
        Send(window, JsonSerializer.Serialize(new
        {
            type = "init",
            windowId,
            isMain,
            hasOwnMenu,
            title
        }));

        SendStateTo(window);
    }

    private void BroadcastState()
    {
        var payload = JsonSerializer.Serialize(new
        {
            type = "state",
            detailsVisible = _detailsVisible,
            helloEnabled = _helloEnabled,
            helloText = _helloText,
            zoom = _zoom,
            zoomEnabled = _zoomEnabled,
            closeChildEnabled = _children.Any(child => !child.IsClosed),
            windowCount = 1 + _children.Count(child => !child.IsClosed),
            childCount = _children.Count(child => !child.IsClosed)
        });

        foreach (var window in OpenWindows())
            Send(window, payload);
    }

    private void SendStateTo(PhotinoWindow window)
    {
        Send(window, JsonSerializer.Serialize(new
        {
            type = "state",
            detailsVisible = _detailsVisible,
            helloEnabled = _helloEnabled,
            helloText = _helloText,
            zoom = _zoom,
            zoomEnabled = _zoomEnabled,
            closeChildEnabled = _children.Any(child => !child.IsClosed),
            windowCount = 1 + _children.Count(child => !child.IsClosed),
            childCount = _children.Count(child => !child.IsClosed)
        }));
    }

    private void BroadcastLog(string message)
    {
        Console.WriteLine($"[menu-demo] {message}");

        var payload = JsonSerializer.Serialize(new { type = "log", message });

        foreach (var window in OpenWindows())
            Send(window, payload);
    }

    private IEnumerable<PhotinoWindow> OpenWindows()
    {
        if (!_mainWindow.IsClosed)
            yield return _mainWindow;

        foreach (var child in _children)
        {
            if (!child.IsClosed)
                yield return child;
        }
    }

    private void Send(PhotinoWindow window, string payload)
    {
        if (window.IsClosed || !window.IsInitialized || !_readyWindows.Contains(window))
            return;

        try
        {
            window.SendWebMessage(payload);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[menu-demo] failed to send a message: {exception.Message}");
        }
    }
}
