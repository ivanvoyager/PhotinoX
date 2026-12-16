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

    private readonly PhotinoApplication _application;
    private readonly PhotinoWindow _mainWindow;
    private readonly List<PhotinoWindow> _children = [];
    private readonly HashSet<PhotinoWindow> _readyWindows = [];
    private int _nextWindowId = 2;
    private bool _detailsVisible = true;
    private bool _helloEnabled = true;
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
        file.Items.Add(PhotinoMenuItem.Command(NewWindowId, "New Window", shortcut: new PhotinoMenuShortcut("N", primary)));
        file.Items.Add(PhotinoMenuItem.Command(NewWindowOwnMenuId, "New Window with Own Menu", shortcut: new PhotinoMenuShortcut("N", primary | PhotinoMenuShortcutModifiers.Shift)));
        file.Items.Add(PhotinoMenuItem.Separator());
        file.Items.Add(PhotinoMenuItem.Command(SayHelloId, _helloText, shortcut: new PhotinoMenuShortcut("H", primary | PhotinoMenuShortcutModifiers.Shift)));
        file.Items.Add(PhotinoMenuItem.Separator());
        file.Items.Add(PhotinoMenuItem.Command("quit", "Quit", PhotinoMenuItemRole.Quit));

        var edit = PhotinoMenuItem.Submenu("edit", "Edit");
        edit.Items.Add(PhotinoMenuItem.Command("edit-undo", RoleText("Undo", PhotinoMenuItemRole.Undo), PhotinoMenuItemRole.Undo));
        edit.Items.Add(PhotinoMenuItem.Command("edit-redo", RoleText("Redo", PhotinoMenuItemRole.Redo), PhotinoMenuItemRole.Redo));
        edit.Items.Add(PhotinoMenuItem.Separator());
        edit.Items.Add(PhotinoMenuItem.Command("edit-cut", RoleText("Cut", PhotinoMenuItemRole.Cut), PhotinoMenuItemRole.Cut));
        edit.Items.Add(PhotinoMenuItem.Command("edit-copy", RoleText("Copy", PhotinoMenuItemRole.Copy), PhotinoMenuItemRole.Copy));
        edit.Items.Add(PhotinoMenuItem.Command("edit-paste", RoleText("Paste", PhotinoMenuItemRole.Paste), PhotinoMenuItemRole.Paste));
        edit.Items.Add(PhotinoMenuItem.Command("edit-delete", RoleText("Delete", PhotinoMenuItemRole.Delete), PhotinoMenuItemRole.Delete));
        edit.Items.Add(PhotinoMenuItem.Command("edit-select-all", RoleText("Select All", PhotinoMenuItemRole.SelectAll), PhotinoMenuItemRole.SelectAll));

        var view = PhotinoMenuItem.Submenu("view", "View");
        view.Items.Add(PhotinoMenuItem.Command("reload", "Reload", PhotinoMenuItemRole.Reload));
        view.Items.Add(PhotinoMenuItem.Command("dev-tools", RoleText("Open DevTools", PhotinoMenuItemRole.OpenDevTools), PhotinoMenuItemRole.OpenDevTools));
        view.Items.Add(PhotinoMenuItem.Separator());
        view.Items.Add(PhotinoMenuItem.Command("zoom-in", "Zoom In", PhotinoMenuItemRole.ZoomIn));
        view.Items.Add(PhotinoMenuItem.Command("zoom-out", "Zoom Out", PhotinoMenuItemRole.ZoomOut));
        view.Items.Add(PhotinoMenuItem.Command("reset-zoom", "Reset Zoom", PhotinoMenuItemRole.ResetZoom));
        view.Items.Add(PhotinoMenuItem.Separator());
        view.Items.Add(PhotinoMenuItem.Command("toggle-fullscreen", "Toggle Full Screen", PhotinoMenuItemRole.ToggleFullScreen));
        view.Items.Add(PhotinoMenuItem.Separator());

        var details = PhotinoMenuItem.Command(DetailsPanelId, "Details Panel");
        details.Checked = _detailsVisible;
        view.Items.Add(details);

        var window = PhotinoMenuItem.Submenu("window-menu", "Window", PhotinoMenuItemRole.WindowMenu);
        var closeChild = PhotinoMenuItem.Command(CloseChildId, "Close Child Window");
        closeChild.Enabled = false;
        window.Items.Add(closeChild);
        window.Items.Add(PhotinoMenuItem.Separator());
        window.Items.Add(PhotinoMenuItem.Command("window-minimize", "Minimize Window", PhotinoMenuItemRole.MinimizeWindow));
        window.Items.Add(PhotinoMenuItem.Command("window-maximize", "Maximize Window", PhotinoMenuItemRole.MaximizeWindow));
        window.Items.Add(PhotinoMenuItem.Command("window-close", "Close Window", PhotinoMenuItemRole.CloseWindow));

        var help = PhotinoMenuItem.Submenu("help-menu", "Help", PhotinoMenuItemRole.HelpMenu);
        help.Items.Add(PhotinoMenuItem.Command("about", "About PhotinoX Menu Demo", PhotinoMenuItemRole.About));
        help.Items.Add(PhotinoMenuItem.Command(DemoInfoId, "Demo Info"));

        return new PhotinoMenu()
            .AddSubmenu(file)
            .AddSubmenu(edit)
            .AddSubmenu(view)
            .AddSubmenu(window)
            .AddSubmenu(help);
    }

    private static PhotinoMenu BuildOwnMenu()
    {
        var section = PhotinoMenuItem.Submenu("this-window", "This Window", PhotinoMenuItemRole.WindowMenu);
        section.Items.Add(PhotinoMenuItem.Command(OwnSayHelloId, "Say Hello (own menu)"));
        section.Items.Add(PhotinoMenuItem.Separator());
        section.Items.Add(PhotinoMenuItem.Command("own-close", "Close Window", PhotinoMenuItemRole.CloseWindow));
        section.Items.Add(PhotinoMenuItem.Command("own-reset-zoom", "Reset Zoom", PhotinoMenuItemRole.ResetZoom));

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
        SetMenuItem(DetailsPanelId, item => item.Checked = _detailsVisible);
        BroadcastState();
        BroadcastLog($"Details panel {(_detailsVisible ? "shown" : "hidden")}.");
    }

    private void ToggleHelloEnabled()
    {
        _helloEnabled = !_helloEnabled;
        SetMenuItem(SayHelloId, item => item.Enabled = _helloEnabled);
        BroadcastState();
        BroadcastLog($"Say hello {(_helloEnabled ? "enabled" : "disabled")}.");
    }

    private void ToggleHelloText()
    {
        _helloText = _helloText == "Say hello" ? "Say hello (renamed)" : "Say hello";
        SetMenuItem(SayHelloId, item => item.Text = _helloText);
        BroadcastState();
        BroadcastLog($"Say hello text changed to '{_helloText}'.");
    }

    private static string RoleText(string text, PhotinoMenuItemRole role)
        => role.IsSupported ? text : $"{text} (Unsupported)";

    private void UpdateMenuState()
    {
        var hasChildren = _children.Any(child => !child.IsClosed);
        SetMenuItem(CloseChildId, item => item.Enabled = hasChildren);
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
