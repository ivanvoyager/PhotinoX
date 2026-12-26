using System.Net;
using System.Net.Sockets;
using System.Text;
using Photino.NET;

namespace ContentLoadSmoke;

internal static class Program
{
    private static readonly object s_lock = new();
    private static readonly List<string> s_results = [];
    private static readonly List<string> s_events = [];
    private static readonly List<string> s_messages = [];
    private static readonly string s_logPath = Path.Combine(AppContext.BaseDirectory, "content-load-smoke.log");
    private static int s_failed;
    private static int s_cancelNext;

    [STAThread]
    private static int Main()
    {
        File.WriteAllText(s_logPath, string.Empty);

        using var server = new MiniServer();
        var okUrl = $"http://127.0.0.1:{server.Port}/ok";
        var goodUrl = $"http://127.0.0.1:{server.Port}/good";
        var good2Url = $"http://127.0.0.1:{server.Port}/good2";
        var slowUrl = $"http://127.0.0.1:{server.Port}/slow";
        var cancelledUrl = $"http://127.0.0.1:{server.Port}/cancelled";
        var failUrl = $"http://127.0.0.1:{GetUnusedPort()}/fail";
        var reentrantUrl = $"http://127.0.0.1:{GetUnusedPort()}/reentrant";
        var sameUrl = $"http://127.0.0.1:{GetUnusedPort()}/same";

        var window = new PhotinoWindow();
        window.SetTitle("PhotinoX content load smoke")
            .SetSize(900, 600)
            .Center()
            .Load(okUrl);
        window.LogVerbosity = 0;

        window.WebMessageReceived += (_, e) =>
        {
            lock (s_lock)
                s_messages.Add(e.Message);
        };

        window.NavigationStarting += (_, e) =>
        {
            if (Interlocked.Exchange(ref s_cancelNext, 0) == 1)
            {
                Log($"NavigationStarting cancelled: {e.Uri}");
                e.Cancel = true;
            }
        };

        window.InitialContentLoaded += (_, e) => AddEvent($"InitialContentLoaded uri={e.Uri}");
        window.ContentLoading += (_, e) => AddEvent($"ContentLoading uri={e.Uri}");
        window.ContentLoaded += (_, e) => AddEvent($"ContentLoaded uri={e.Uri}");
        window.ContentLoadFailed += (_, e) =>
        {
            AddEvent($"ContentLoadFailed uri={e.Uri?.ToString() ?? "<null>"} domain={e.ErrorDomain} code={e.ErrorCode} message={e.ErrorMessage ?? "<null>"}");

            if (e.Uri is not null && e.Uri.AbsolutePath == "/reentrant")
            {
                // Reentrant navigation straight from the native callback.
                window.Load(goodUrl);
            }
        };

        Log($"Started: {okUrl}");
        Log($"Log file: {s_logPath}");

        var runner = Task.Run(() => OrchestrateAsync(window, goodUrl, good2Url, slowUrl, cancelledUrl, failUrl, reentrantUrl, sameUrl));
        var exitCode = new PhotinoApplication().Run(window);
        runner.Wait(90000);

        lock (s_lock)
        {
            foreach (var line in s_results)
                Log(line);
        }

        var finalExit = s_failed == 0 ? exitCode : 1;
        Log($"Content load smoke: {(s_failed == 0 ? "PASS" : "FAIL")} (exit={finalExit})");
        return finalExit;
    }

    private static async Task OrchestrateAsync(
        PhotinoWindow window,
        string goodUrl,
        string good2Url,
        string slowUrl,
        string cancelledUrl,
        string failUrl,
        string reentrantUrl,
        string sameUrl)
    {
        try
        {
            // 1. A successful load raises ContentLoading, ContentLoaded and InitialContentLoaded,
            //    and never ContentLoadFailed.
            var mark = Mark();
            await WaitUntilAsync(() => HasMessage("loaded:ok"), 15000, "initial ok page loaded");
            await Task.Delay(300);
            Check("success: no ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 0, FormatEvents(mark));
            Check("success: ContentLoading ok", CountEvents(mark, "ContentLoading") >= 1, FormatEvents(mark));
            Check("success: ContentLoaded ok", CountEvents(mark, "ContentLoaded") >= 1, FormatEvents(mark));
            Check("success: InitialContentLoaded once", CountEvents(mark, "InitialContentLoaded") == 1, FormatEvents(mark));

            // 2. Connection failure raises ContentLoadFailed and no content events for the internal error page.
            mark = Mark();
            window.Load(failUrl);
            await WaitForFailuresAsync(mark, 1, 8000, "failUrl failed");
            await Task.Delay(1200);
            Check("fail: one ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 1, FormatEvents(mark));
            Check("fail: error domain reported", !string.IsNullOrEmpty(FailedField(mark, "domain")), $"domain={FailedField(mark, "domain")}");
            Check("fail: URI is failing URL", FailedField(mark, "uri") == failUrl, $"uri={FailedField(mark, "uri")}");
            Check("fail: no ContentLoading for error page", CountEvents(mark, "ContentLoading") == 0, FormatEvents(mark));
            Check("fail: no ContentLoaded for error page", CountEvents(mark, "ContentLoaded") == 0, FormatEvents(mark));

            // 3. Navigating to a good URL after the failure raises the normal content events.
            mark = Mark();
            window.Load(goodUrl);
            await WaitUntilAsync(() => CountMessages("loaded:good") >= 1, 8000, "good page loaded after failure");
            await Task.Delay(300);
            Check("recover: ContentLoading good", CountEvents(mark, "ContentLoading") >= 1, FormatEvents(mark));
            Check("recover: ContentLoaded good", CountEvents(mark, "ContentLoaded") >= 1, FormatEvents(mark));
            Check("recover: no ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 0, FormatEvents(mark));

            // 4. Cancelling a navigation in NavigationStarting is not a load failure.
            mark = Mark();
            Interlocked.Exchange(ref s_cancelNext, 1);
            window.Load(cancelledUrl);
            await Task.Delay(1200);
            Check("cancel: no ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 0, FormatEvents(mark));
            Check("cancel: no ContentLoading", CountEvents(mark, "ContentLoading") == 0, FormatEvents(mark));
            Check("cancel: no ContentLoaded", CountEvents(mark, "ContentLoaded") == 0, FormatEvents(mark));
            Check("cancel: no page message", CountMessages("loaded:cancelled") == 0);

            // 5. Superseding a slow navigation with a new one is not a load failure.
            mark = Mark();
            window.Load(slowUrl);
            await Task.Delay(500);
            window.Load(good2Url);
            await WaitUntilAsync(() => HasMessage("loaded:good2"), 8000, "good2 page loaded after supersede");
            await Task.Delay(500);
            Check("supersede: no ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 0, FormatEvents(mark));
            Check("supersede: good2 ContentLoaded", EventsContain(mark, "ContentLoaded", "/good2"), FormatEvents(mark));
            Check("supersede: no ContentLoaded for slow page", CountEventsContaining(mark, "ContentLoaded", "/slow") == 0, FormatEvents(mark));

            // 6. Reentrant navigation from the ContentLoadFailed handler works and reports one failure.
            mark = Mark();
            window.Load(reentrantUrl);
            await WaitUntilAsync(() => CountMessages("loaded:good") >= 2, 8000, "reentrant good page loaded");
            await Task.Delay(500);
            Check("reentrant: one ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 1, FormatEvents(mark));
            Check("reentrant: good page ContentLoaded", EventsContain(mark, "ContentLoaded", "/good"), FormatEvents(mark));
            Check("reentrant: no second ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 1, FormatEvents(mark));

            // 7. Navigating to the same failing URL twice reports a failure each time.
            mark = Mark();
            window.Load(sameUrl);
            await WaitForFailuresAsync(mark, 1, 8000, "sameUrl first failure");
            await Task.Delay(800);
            window.Load(sameUrl);
            await WaitForFailuresAsync(mark, 2, 8000, "sameUrl second failure");
            await Task.Delay(800);
            Check("same URL: two ContentLoadFailed", CountEvents(mark, "ContentLoadFailed") == 2, FormatEvents(mark));
            Check("same URL: no ContentLoading", CountEvents(mark, "ContentLoading") == 0, FormatEvents(mark));
            Check("same URL: no ContentLoaded", CountEvents(mark, "ContentLoaded") == 0, FormatEvents(mark));
        }
        catch (Exception ex)
        {
            Check("orchestrator", false, ex.ToString());
        }
        finally
        {
            await Task.Delay(200);
            try
            {
                window.Dispatcher.Invoke(window.Close);
            }
            catch (Exception ex)
            {
                Check("close", false, ex.Message);
            }
        }
    }

    private static void AddEvent(string line)
    {
        Log($"event: {line}");
        lock (s_lock)
            s_events.Add(line);
    }

    private static int Mark()
    {
        lock (s_lock)
            return s_events.Count;
    }

    private static int CountEvents(int mark, string prefix)
    {
        lock (s_lock)
            return s_events.Skip(mark).Count(e => e.StartsWith(prefix + " ", StringComparison.Ordinal));
    }

    private static int CountEventsContaining(int mark, string prefix, string value)
    {
        lock (s_lock)
            return s_events.Skip(mark).Count(e => e.StartsWith(prefix + " ", StringComparison.Ordinal) && e.Contains(value, StringComparison.Ordinal));
    }

    private static string? FailedField(int mark, string field)
    {
        lock (s_lock)
        {
            var failed = s_events.Skip(mark).LastOrDefault(e => e.StartsWith("ContentLoadFailed ", StringComparison.Ordinal));
            if (failed is null)
                return null;

            var token = failed.Split(' ').Skip(1).FirstOrDefault(p => p.StartsWith(field + "=", StringComparison.Ordinal));
            if (token is null)
                return null;

            return token[(token.IndexOf('=') + 1)..];
        }
    }

    private static string FormatEvents(int mark)
    {
        lock (s_lock)
            return string.Join(" | ", s_events.Skip(mark));
    }

    private static bool HasMessage(string message)
    {
        lock (s_lock)
            return s_messages.Contains(message);
    }

    private static int CountMessages(string message)
    {
        lock (s_lock)
            return s_messages.Count(m => m == message);
    }

    private static bool EventsContain(int mark, string prefix, string value)
    {
        lock (s_lock)
            return s_events.Skip(mark).Any(e => e.StartsWith(prefix + " ", StringComparison.Ordinal) && e.Contains(value, StringComparison.Ordinal));
    }

    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs, string name)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 >= deadline)
                throw new TimeoutException($"Timed out waiting for {name}");

            await Task.Delay(100);
        }
    }

    private static Task WaitForFailuresAsync(int mark, int count, int timeoutMs, string name) =>
        WaitUntilAsync(() => CountEvents(mark, "ContentLoadFailed") >= count, timeoutMs, name);

    private static int GetUnusedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static void Check(string name, bool condition, string details = "")
    {
        if (!condition)
            Interlocked.Increment(ref s_failed);

        lock (s_lock)
            s_results.Add($"{(condition ? "PASS" : "FAIL")} {name}{(details.Length > 0 ? " [" + details + "]" : "")}");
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
                    var path = parts.Length > 1 ? parts[1].Split('?')[0] : "/";
                    if (path == "/favicon.ico")
                    {
                        var notFoundHeader = "HTTP/1.1 404 Not Found\r\nContent-Type: text/plain\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
                        await stream.WriteAsync(Encoding.ASCII.GetBytes(notFoundHeader));
                        await stream.FlushAsync();
                        return;
                    }

                    if (path == "/slow")
                        await Task.Delay(3000, _cts.Token);

                    var page = path.Trim('/');
                    if (page.Length == 0)
                        page = "ok";

                    var body = PageHtml(page);
                    var bytes = Encoding.UTF8.GetBytes(body);
                    var header = $"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(header));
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
            <html><head><meta charset="utf-8"><title>Content load smoke - {{page}}</title>
            <style>
                body { font-family: Segoe UI, sans-serif; margin: 32px; }
                h1 { margin: 0 0 16px; }
                .hint { font-size: 16px; line-height: 1.5; }
            </style>
            </head><body>
            <h1>{{page}}</h1>
            <p class="hint">The sample runs automated checks and closes the window when the smoke finishes.</p>
            <script>
                window.external.sendMessage('loaded:{{page}}');
            </script>
            </body></html>
            """;

        public void Dispose()
        {
            _cts.Cancel();
            _listener.Stop();
            try { _loop.Wait(1000); } catch { }
            _cts.Dispose();
        }
    }
}
