using System.Text.Json;

using Photino.NET;

namespace ChromelessMenuDemo;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var application = new PhotinoApplication
        {
            Name = "PhotinoX Chromeless Menu Demo",
            ShutdownMode = PhotinoShutdownMode.OnMainWindowClose
        };

        var window = new PhotinoWindow()
            .SetTitle("PhotinoX Chromeless Menu Demo")
            .SetChromeless(true)
            .SetLinuxChromelessDragRegion(36, 110)
            .SetSize(660, 500)
            .SetMinSize(380, 300)
            .Center()
            .Load("wwwroot/index.html");

        var controller = new ChromelessMenuController(application, window);
        controller.Initialize();

        return application.Run(window);
    }
}

internal sealed class ChromelessMenuController
{
    private const string ShowStatusId = "show-status";
    private const string SayHelloId = "say-hello";

    private readonly PhotinoApplication _application;
    private readonly PhotinoWindow _window;
    private bool _showStatus = true;
    private bool _clientReady;

    public ChromelessMenuController(PhotinoApplication application, PhotinoWindow window)
    {
        _application = application;
        _window = window;
    }

    public void Initialize()
    {
        _window.Menu = BuildMenu();
        _application.MenuItemInvoked += OnMenuItemInvoked;

        _window
            .RegisterContentLoadedHandler((_, _) =>
            {
                _clientReady = true;
                SendState();
            })
            .RegisterWebMessageReceivedHandler((_, eventArgs) => HandleWebMessage(eventArgs.Message));
    }

    private PhotinoMenu BuildMenu()
    {
        var file = PhotinoMenuItem.Submenu("file", "File");
        file.Items.Add(PhotinoMenuItem.Command(
            SayHelloId,
            "Say Hello",
            shortcut: new PhotinoMenuShortcut("H", PhotinoMenuShortcutModifiers.Primary | PhotinoMenuShortcutModifiers.Shift)));
        file.Items.Add(PhotinoMenuItem.Separator());
        file.Items.Add(PhotinoMenuItem.Command("quit", "Quit", PhotinoMenuItemRole.Quit));

        var view = PhotinoMenuItem.Submenu("view", "View");
        view.Items.Add(PhotinoMenuItem.Command("reload", "Reload", PhotinoMenuItemRole.Reload));
        view.Items.Add(PhotinoMenuItem.Command("dev-tools", "Open DevTools", PhotinoMenuItemRole.OpenDevTools));
        view.Items.Add(PhotinoMenuItem.Separator());
        view.Items.Add(PhotinoMenuItem.Command("zoom-in", "Zoom In", PhotinoMenuItemRole.ZoomIn));
        view.Items.Add(PhotinoMenuItem.Command("zoom-out", "Zoom Out", PhotinoMenuItemRole.ZoomOut));
        view.Items.Add(PhotinoMenuItem.Command("reset-zoom", "Reset Zoom", PhotinoMenuItemRole.ResetZoom));
        view.Items.Add(PhotinoMenuItem.Separator());

        var showStatus = PhotinoMenuItem.Command(ShowStatusId, "Show Status");
        showStatus.Checked = _showStatus;
        view.Items.Add(showStatus);

        var help = PhotinoMenuItem.Submenu("help-menu", "Help", PhotinoMenuItemRole.HelpMenu);
        help.Items.Add(PhotinoMenuItem.Command("about", "About PhotinoX Chromeless Menu Demo", PhotinoMenuItemRole.About));

        return new PhotinoMenu()
            .AddSubmenu(file)
            .AddSubmenu(view)
            .AddSubmenu(help);
    }

    private void OnMenuItemInvoked(object? sender, PhotinoMenuItemInvokedEventArgs eventArgs)
    {
        var sourceLabel = eventArgs.Window is null ? "application menu" : $"window '{eventArgs.Window.Title}'";
        Log($"Menu '{eventArgs.ItemId}' invoked from {sourceLabel}.");

        switch (eventArgs.ItemId)
        {
            case ShowStatusId:
                ToggleShowStatus();
                break;

            case SayHelloId:
                Log("Say hello!");
                break;
        }
    }

    private void HandleWebMessage(string message)
    {
        if (message == "begindrag")
        {
            _window.BeginWindowDrag();
            return;
        }

        const string resizePrefix = "beginresize-";
        if (message.StartsWith(resizePrefix, StringComparison.OrdinalIgnoreCase))
        {
            if (Enum.TryParse<PhotinoWindowEdge>(message[resizePrefix.Length..], ignoreCase: true, out var edge))
                _window.BeginWindowResize(edge);
            return;
        }

        switch (message)
        {
            case "minimize":
                _window.Minimize();
                break;

            case "maximize":
                if (_window.WindowState == PhotinoWindowState.Maximized)
                    _window.Restore();
                else
                    _window.Maximize();
                break;

            case "close":
                _window.Close();
                break;

            case "toggle-status":
                ToggleShowStatus();
                break;

            case "say-hello":
                Log("Say hello!");
                break;

            default:
                Log($"Unknown web command '{message}'.");
                break;
        }
    }

    private void ToggleShowStatus()
    {
        _showStatus = !_showStatus;

        if (_window.Menu is { } menu && menu.TryGetMenuItem(ShowStatusId, out var item))
            item.Checked = _showStatus;

        SendState();
        Log($"Status panel {(_showStatus ? "shown" : "hidden")}.");
    }

    private void SendState()
    {
        Send(JsonSerializer.Serialize(new { type = "state", showStatus = _showStatus }));
    }

    private void Log(string message)
    {
        Console.WriteLine($"[chromeless-menu-demo] {message}");
        Send(JsonSerializer.Serialize(new { type = "log", message }));
    }

    private void Send(string payload)
    {
        if (_window.IsClosed || !_window.IsInitialized || !_clientReady)
            return;

        try
        {
            _window.SendWebMessage(payload);
        }
        catch (Exception exception)
        {
            Console.WriteLine($"[chromeless-menu-demo] failed to send a message: {exception.Message}");
        }
    }
}
