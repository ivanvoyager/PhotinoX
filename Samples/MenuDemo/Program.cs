using Photino.NET;

namespace MenuDemo;

// Native menu demo.
//
// Default scenario: the window is created and SHOWN manually before the application
// exists, then application.Run(window) starts the app.
// With "--app-first" the application is created first and the window is shown by
// application.Run(window) — the natural order for a real app.
// With "--window-menu" this window also gets a menu of its own (Window: Close this
// window, Reset zoom), next to the application menu.
//
// On macOS watch the console for "PhotinoX:menu:" lines coming from the native
// layer (menu creation timing, whether NSApp existed) and check the menu bar:
// Edit (Cut/Copy/Paste/Select All), Window, Quit "PhotinoX Menu demo".
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var applicationFirst = args.Any(argument => string.Equals(argument, "--app-first", StringComparison.OrdinalIgnoreCase));
        var windowMenuRequested = args.Any(argument => string.Equals(argument, "--window-menu", StringComparison.OrdinalIgnoreCase));

        var scenarioName = applicationFirst ? "application first" : "window first";

        if (windowMenuRequested)
            scenarioName += " + window menu";

        Console.WriteLine($"[menu-demo] scenario: {scenarioName}");

        PhotinoApplication? application = null;

        var window = new PhotinoWindow();

        window
            .SetTitle($"PhotinoX Menu demo — {scenarioName}")
            .SetSize(820, 560)
            .Center()
            .LoadString("""
            <!DOCTYPE html>
            <html>
                <head>
                    <meta charset="utf-8">
                    <title>PhotinoX Menu demo</title>
                    <style>
                        body { font-family: system-ui, sans-serif; margin: 24px; line-height: 1.5; }
                        h1 { margin-top: 0; }
                        input, textarea, button { font: inherit; padding: 6px 8px; }
                        textarea { width: 100%; height: 120px; box-sizing: border-box; }
                        ul { padding-left: 20px; }
                        code { background: #f2f2f2; padding: 1px 4px; border-radius: 3px; }
                    </style>
                </head>
                <body>
                    <h1>PhotinoX native menu demo</h1>
                    <p>What to check:</p>
                    <ul>
                        <li>The menu bar has <b>File</b> (Say hello, Quit), <b>View</b> (Reload, Open DevTools) and <b>Help</b> (About, Open documentation).</li>
                        <li><b>About</b> is a role item: macOS opens the standard About panel, Windows shows the system ShellAbout dialog, and no <code>MenuItemInvoked</code> event is raised.</li>
                        <li><b>Say hello</b> and <b>Open documentation</b> are commands: the console prints <code>[menu-demo] invoked '...'</code>.</li>
                        <li>With <code>--window-menu</code> this window also has its own <b>Window</b> menu (Close this window, Reset zoom): on Windows it replaces this window's menu bar, on macOS its items join the application menu bar, on Linux the menu belongs to this window.</li>
                    </ul>
                    <p><label>Copy me: <input id="source" value="PhotinoX menu demo text"></label></p>
                    <p><label>Paste here: <input id="target"></label></p>
                    <p><textarea id="notes" placeholder="Paste here with Cmd+V / Ctrl+V"></textarea></p>
                    <p><button id="send">Send message to .NET</button></p>
                    <script>
                        document.getElementById("send").addEventListener("click", () => {
                            window.external.sendMessage("menu-demo ping");
                        });
                    </script>
                </body>
            </html>
            """)
            .RegisterCreatedHandler((_, _) =>
            {
                Console.WriteLine($"[menu-demo] window created; window.IsInitialized = {window.IsInitialized}; application = {(application is null ? "null" : "set")}");
            })
            .RegisterWebMessageReceivedHandler((_, eventArgs) =>
            {
                Console.WriteLine($"[menu-demo] web message: {eventArgs.Message}");
            })
            .RegisterClosedHandler((_, _) =>
            {
                Console.WriteLine("[menu-demo] window closed");
            });

        try
        {
            if (applicationFirst)
            {
                application = new PhotinoApplication();
                Console.WriteLine("[menu-demo] 2. PhotinoApplication created");
                Console.WriteLine("[menu-demo] 3. the window is shown by application.Run(window), not by Show()");
            }
            else
            {
                Console.WriteLine("[menu-demo] 2. calling window.Show() (no PhotinoApplication yet)");
                window.Show();
                Console.WriteLine($"[menu-demo] 3. window.Show() returned; IsInitialized = {window.IsInitialized}");

                // Showing a window touches PhotinoApplication.Current, so the
                // application is created as a side effect of window creation.
                // A second explicit instance is not allowed.
                application = PhotinoApplication.Current;
                Console.WriteLine("[menu-demo] 4. PhotinoApplication.Current reused (auto-created while showing the window)");
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine("[menu-demo] failed to create window/application:");
            Console.WriteLine(exception);
            return 1;
        }

        application
            .SetName("PhotinoX Menu demo")
            .SetShutdownMode(PhotinoShutdownMode.OnMainWindowClose)
            .RegisterStartupHandler((_, _) =>
            {
                Console.WriteLine($"[menu-demo] 5. startup, application.Windows.Count = {application.Windows.Count}");
            })
            .RegisterExitHandler((_, eventArgs) =>
            {
                Console.WriteLine($"[menu-demo] 6. exit, code = {eventArgs.ApplicationExitCode}");
            });

        var fileMenu = PhotinoMenuItem.Submenu("file", "File");
        // Shift is required: a bare Command+H belongs to the Hide item that macOS puts into the
        // application menu, and AppKit clears the duplicate on our item.
        fileMenu.Items.Add(PhotinoMenuItem.Command(
            "say-hello",
            "Say hello",
            shortcut: new PhotinoMenuShortcut("H", PhotinoMenuShortcutModifiers.Primary | PhotinoMenuShortcutModifiers.Shift)));
        fileMenu.Items.Add(PhotinoMenuItem.Separator());
        fileMenu.Items.Add(PhotinoMenuItem.Command("quit", "Quit", PhotinoMenuItemRole.Quit));

        var viewMenu = PhotinoMenuItem.Submenu("view", "View");
        viewMenu.Items.Add(PhotinoMenuItem.Command("reload", "Reload", PhotinoMenuItemRole.Reload));
        viewMenu.Items.Add(PhotinoMenuItem.Command("dev-tools", "Open DevTools", PhotinoMenuItemRole.OpenDevTools));

        var helpMenu = PhotinoMenuItem.Submenu("help", "Help", PhotinoMenuItemRole.HelpMenu);
        helpMenu.Items.Add(PhotinoMenuItem.Command("about", "About PhotinoX Menu demo", PhotinoMenuItemRole.About));
        helpMenu.Items.Add(PhotinoMenuItem.Command("docs", "Open documentation"));

        var menu = new PhotinoMenu();
        menu.AddSubmenu(fileMenu);
        menu.AddSubmenu(viewMenu);
        menu.AddSubmenu(helpMenu);

        int counter = 0;

        application.MenuItemInvoked += (_, eventArgs) =>
            Console.WriteLine(
                $"[menu-demo #{counter++}] invoked '{eventArgs.ItemId}' from {(eventArgs.Window is null ? "the application menu" : "a window menu")}");

        application.MainMenu = menu;
        Console.WriteLine("[menu-demo] application menu assigned: File, View, Help (About is a role item)");

        if (windowMenuRequested)
        {
            // A window menu belongs to one window: the same tree can be shared by several windows or
            // stay with a single one. Windows replaces that window's menu bar with it, macOS adds the
            // items to the application menu bar, Linux attaches it to this window.
            var windowSection = PhotinoMenuItem.Submenu("window-section", "Window");
            windowSection.Items.Add(PhotinoMenuItem.Command("window-close", "Close this window", PhotinoMenuItemRole.CloseWindow));
            windowSection.Items.Add(PhotinoMenuItem.Command("window-zoom-reset", "Reset zoom", PhotinoMenuItemRole.ResetZoom));

            window.Menu = new PhotinoMenu().AddSubmenu(windowSection);
            Console.WriteLine("[menu-demo] window menu assigned: Window (Close this window, Reset zoom)");
        }

        Console.WriteLine("[menu-demo] calling application.Run(window)");

        return application.Run(window);
    }
}
