using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Photino.NET;

namespace NavigationHistorySmoke;

internal static class Program
{
    private static readonly object s_lock = new();
    private static readonly string s_logPath = Path.Combine(AppContext.BaseDirectory, "navigation-history-smoke.log");
    private static int s_failed;

    [STAThread]
    private static int Main()
    {
        File.WriteAllText(s_logPath, string.Empty);

        using var server = new MiniServer();
        var page1Url = $"http://127.0.0.1:{server.Port}/page1";

        var window = new PhotinoWindow();
        window.SetTitle("PhotinoX navigation history smoke")
            .SetSize(960, 640)
            .Center()
            .SetMenu(BuildMenu())
            .Load(page1Url)
            .RegisterWebMessageReceivedHandler((_, e) => OnMessage(window, e.Message));
        window.LogVerbosity = 0;

        Log($"Started: {page1Url}");
        Log("Click links to build history, then use the on-page GoBack/GoForward buttons, the mouse Back/Forward buttons, or the Navigate menu (Back, Forward, Reload).");
        Log($"Log file: {s_logPath}");

        Check("before init: CanGoBack false", !window.CanGoBack);
        Check("before init: CanGoForward false", !window.CanGoForward);
        Check("before init: CurrentUrl null", window.CurrentUrl is null);
        Check("before init: GoBack no-op", RunNoThrow(window.GoBack));
        Check("before init: GoForward no-op", RunNoThrow(window.GoForward));

        using var cts = new CancellationTokenSource();
        _ = Task.Run(() => PollStateAsync(window, cts.Token));

        var exitCode = new PhotinoApplication().Run(window);
        cts.Cancel();

        Check("after close: CanGoBack false", !window.CanGoBack);
        Check("after close: CanGoForward false", !window.CanGoForward);
        Check("after close: CurrentUrl null", window.CurrentUrl is null);
        Check("after close: GoBack throws InvalidOperationException", RunNoThrow(window.GoBack, expectThrow: true));
        Check("after close: GoForward throws InvalidOperationException", RunNoThrow(window.GoForward, expectThrow: true));

        var finalExit = s_failed == 0 ? exitCode : 1;
        Log($"Navigation history smoke: {(s_failed == 0 ? "PASS" : "FAIL")} (exit={finalExit})");
        return finalExit;
    }

    private static PhotinoMenu BuildMenu()
    {
        var primary = PhotinoMenuShortcutModifiers.Primary;

        var navigate = PhotinoMenuItem.Submenu("navigate", "Navigate");
        navigate.Items
            .AddCommand("go-back", "Back", PhotinoMenuItemRole.GoBack, new PhotinoMenuShortcut("[", primary))
            .AddCommand("go-forward", "Forward", PhotinoMenuItemRole.GoForward, new PhotinoMenuShortcut("]", primary))
            .AddSeparator()
            .AddCommand("reload", "Reload", PhotinoMenuItemRole.Reload);

        return new PhotinoMenu().AddSubmenu(navigate);
    }

    private static async Task PollStateAsync(PhotinoWindow window, CancellationToken cancellationToken)
    {
        string? lastUrl = null;
        bool? lastCanBack = null;
        bool? lastCanForward = null;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (window.IsClosed)
                    break;

                var url = window.CurrentUrl;
                var canBack = window.CanGoBack;
                var canForward = window.CanGoForward;

                if (url != lastUrl || canBack != lastCanBack || canForward != lastCanForward)
                {
                    Log($"STATE url={url ?? "<null>"} canBack={canBack} canForward={canForward}");
                    lastUrl = url;
                    lastCanBack = canBack;
                    lastCanForward = canForward;
                }
            }
            catch (Exception ex)
            {
                Log($"STATE error: {ex.Message}");
                break;
            }

            try
            {
                await Task.Delay(250, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private static void OnMessage(PhotinoWindow window, string message)
    {
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;
            var type = root.TryGetProperty("type", out var typeProperty) ? typeProperty.GetString() : null;
            var page = root.TryGetProperty("page", out var pageProperty) ? pageProperty.GetString() : null;
            var href = root.TryGetProperty("href", out var hrefProperty) ? hrefProperty.GetString() : null;

            if (type == "dom")
            {
                var domEvent = root.GetProperty("event").GetString();
                var button = root.GetProperty("button").GetInt32();
                var buttons = root.GetProperty("buttons").GetInt32();
                Log($"DOM page={page} event={domEvent} button={button} buttons={buttons} href={href}");
                return;
            }

            Log($"MSG type={type} page={page} href={href}");

            if (type == "command")
            {
                var command = root.TryGetProperty("command", out var commandProperty) ? commandProperty.GetString() : null;
                try
                {
                    if (command == "back")
                        window.GoBack();
                    else if (command == "forward")
                        window.GoForward();
                }
                catch (Exception ex)
                {
                    Interlocked.Exchange(ref s_failed, 1);
                    Log($"COMMAND {command} error: {ex}");
                }
            }

            try
            {
                Log($"API url={window.CurrentUrl ?? "<null>"} canBack={window.CanGoBack} canForward={window.CanGoForward}");
            }
            catch (Exception ex)
            {
                Log($"API error: {ex.Message}");
            }
        }
        catch (JsonException ex)
        {
            Log($"MSG parse error: {ex.Message}: {message}");
        }
    }

    private static bool RunNoThrow(Action action, bool expectThrow = false)
    {
        try
        {
            action();
            return !expectThrow;
        }
        catch (InvalidOperationException) when (expectThrow)
        {
            return true;
        }
        catch (Exception ex)
        {
            Log($"Unexpected exception: {ex}");
            return false;
        }
    }

    private static void Check(string name, bool condition)
    {
        if (!condition)
            Interlocked.Exchange(ref s_failed, 1);

        Log($"{(condition ? "PASS" : "FAIL")} {name}");
    }

    private static void Log(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        lock (s_lock)
        {
            Console.WriteLine(line);
            try
            {
                File.AppendAllText(s_logPath, line + Environment.NewLine);
            }
            catch
            {
                // Ignore log file errors.
            }
        }
    }

    private sealed class MiniServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _cts = new();
        private readonly Task _loop;

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public MiniServer()
        {
            _listener.Start();
            _loop = Task.Run(AcceptLoopAsync);
        }

        private async Task AcceptLoopAsync()
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync(_cts.Token);
                }
                catch
                {
                    return;
                }

                _ = Task.Run(() => HandleAsync(client));
            }
        }

        private async Task HandleAsync(TcpClient client)
        {
            using (client)
            {
                try
                {
                    using var stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true);
                    var requestLine = await reader.ReadLineAsync();
                    while (true)
                    {
                        var line = await reader.ReadLineAsync();
                        if (string.IsNullOrEmpty(line))
                            break;
                    }

                    if (string.IsNullOrEmpty(requestLine))
                        return;

                    var parts = requestLine.Split(' ');
                    var path = parts.Length > 1 ? parts[1] : "/";
                    var pathOnly = path.Split('?')[0];
                    var isFavicon = pathOnly == "/favicon.ico";
                    var body = isFavicon ? string.Empty : GetPageHtml(pathOnly);
                    var status = isFavicon ? "404 Not Found" : "200 OK";
                    var bytes = Encoding.UTF8.GetBytes(body);
                    var header = $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
                    var headerBytes = Encoding.ASCII.GetBytes(header);
                    await stream.WriteAsync(headerBytes);
                    await stream.WriteAsync(bytes);
                    await stream.FlushAsync();
                }
                catch
                {
                    // Ignore test server errors.
                }
            }
        }

        private static string PageHtml(string page) => $$"""
            <!DOCTYPE html>
            <html><head><meta charset="utf-8"><title>Navigation history smoke - {{page}}</title>
            <style>
                body { font-family: Segoe UI, sans-serif; margin: 32px; }
                h1 { margin: 0 0 16px; }
                nav, .controls { display: flex; gap: 16px; flex-wrap: wrap; margin-bottom: 20px; }
                a, button { display: inline-block; padding: 16px 24px; color: white; text-decoration: none; border: 0; border-radius: 8px; font-size: 20px; cursor: pointer; }
                a { background: #0b5cad; }
                a.current { background: #666; }
                button { background: #444; }
                .hint { font-size: 16px; line-height: 1.5; }
                .location { font-family: Consolas, monospace; font-size: 16px; background: #eef; padding: 12px; border-radius: 8px; margin-bottom: 20px; word-break: break-all; }
            </style>
            </head><body>
            <h1>{{page}}</h1>
            <p id="location" class="location"></p>
            <nav>
                <a href="/page1" class="{{(page == "page1" ? "current" : "")}}">page1</a>
                <a href="/page2" class="{{(page == "page2" ? "current" : "")}}">page2</a>
                <a href="/page3" class="{{(page == "page3" ? "current" : "")}}">page3</a>
            </nav>
            <div class="controls">
                <button id="back">GoBack()</button>
                <button id="forward">GoForward()</button>
                <button id="push">pushState /spa/one</button>
                <button id="replace">replaceState /spa/two</button>
            </div>
            <p class="hint">Click page links to build history, then use the on-page GoBack/GoForward buttons, the mouse Back/Forward buttons, or the Navigate menu (Back, Forward, Reload). Watch the console window or navigation-history-smoke.log for DOM events and CurrentUrl/CanGoBack/CanGoForward changes.</p>
            <script>
                const page = '{{page}}';
                const send = (type, extra = {}) => window.external.sendMessage(JSON.stringify(Object.assign({
                    type, page, href: location.href, historyLength: history.length
                }, extra)));

                const sendDom = e => window.external.sendMessage(JSON.stringify({
                    type: 'dom', page, href: location.href,
                    event: e.type, button: e.button, buttons: e.buttons
                }));

                const interesting = e => e.type === 'auxclick' || e.button !== 0 || (e.buttons & 24) !== 0;
                for (const name of ['pointerdown', 'mousedown', 'pointerup', 'mouseup', 'auxclick', 'click']) {
                    window.addEventListener(name, e => { if (interesting(e)) sendDom(e); }, true);
                }

                document.getElementById('back').addEventListener('click', () => send('command', { command: 'back' }));
                document.getElementById('forward').addEventListener('click', () => send('command', { command: 'forward' }));
                document.getElementById('push').addEventListener('click', () => {
                    history.pushState({ spa: 1 }, '', '/spa/one');
                    updateLocation();
                    send('spa-pushed');
                });
                document.getElementById('replace').addEventListener('click', () => {
                    history.replaceState({ spa: 2 }, '', '/spa/two');
                    updateLocation();
                    send('spa-replaced');
                });

                const locationElement = document.getElementById('location');
                const updateLocation = () => {
                    locationElement.textContent = location.href + ' (history.length=' + history.length + ')';
                };
                window.addEventListener('pageshow', () => { updateLocation(); send('pageshow'); });
                window.addEventListener('popstate', () => { updateLocation(); send('popstate'); });
                updateLocation();
                send('ready');
            </script>
            </body></html>
            """;

        private static string GetPageHtml(string path) => path switch
        {
            "/page1" or "/" => PageHtml("page1"),
            "/page2" => PageHtml("page2"),
            "/page3" or "/spa/one" or "/spa/two" => PageHtml("page3"),
            _ => "<!DOCTYPE html><html><body>Not found</body></html>"
        };

        public void Dispose()
        {
            _cts.Cancel();
            _listener.Stop();
            try { _loop.Wait(1000); } catch { }
            _cts.Dispose();
        }
    }
}
