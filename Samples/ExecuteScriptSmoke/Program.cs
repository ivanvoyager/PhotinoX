using System.Diagnostics;
using System.Text.Json;
using Photino.NET;

namespace ExecuteScriptSmoke;

internal static class Program
{
    private const string Html = """
        <!doctype html>
        <html>
          <body style="font-family: sans-serif">
            <h1>PhotinoX execute script smoke</h1>
          </body>
        </html>
        """;

    private static readonly object s_lock = new();
    private static readonly List<string> s_results = [];
    private static readonly string s_logPath = Path.Combine(AppContext.BaseDirectory, "execute-script-smoke.log");
    private static int s_failed;

    [STAThread]
    private static int Main()
    {
        File.WriteAllText(s_logPath, string.Empty);

        var window = new PhotinoWindow();
        window.SetTitle("PhotinoX execute script smoke")
            .SetSize(800, 500)
            .Center()
            .LoadString(Html);
        window.LogVerbosity = 0;

        Log($"Started: platform={(Platform.IsWindows ? "windows" : Platform.IsMacOS ? "macos" : "linux")}");
        Log($"Log file: {s_logPath}");

        var runner = Task.Run(() => RunChecksAsync(window));
        var exitCode = new PhotinoApplication().Run(window);
        runner.Wait(90000);

        lock (s_lock)
        {
            foreach (var line in s_results)
                Log(line);
        }

        var finalExit = s_failed == 0 ? exitCode : 1;
        Log($"Execute script smoke: {(s_failed == 0 ? "PASS" : "FAIL")} (exit={finalExit})");
        return finalExit;
    }

    private static async Task RunChecksAsync(PhotinoWindow window)
    {
        try
        {
            var ready = await WaitForReadyAsync(window, 10000);
            Check("document ready", ready, ready ? "readyState=complete" : "timeout");

            Check("number result", await window.ExecuteScriptAsync("1 + 1") == "2", "1 + 1");
            Check("string result", await window.ExecuteScriptAsync("\"abc\"") == "\"abc\"", "\"abc\"");
            Check("true result", await window.ExecuteScriptAsync("true") == "true", "true");
            Check("null and undefined are null",
                await window.ExecuteScriptAsync("null") == "null" && await window.ExecuteScriptAsync("undefined") == "null",
                "null/undefined");

            var objectResult = await window.ExecuteScriptAsync("({a: 1, b: [1, 2]})");
            Check("object result", IsJsonObjectWithAAndB(objectResult), objectResult);

            Check("array result", await window.ExecuteScriptAsync("[1, 2, 3]") == "[1,2,3]", "[1,2,3]");

            var cycleResult = await window.ExecuteScriptAsync("(() => { const o = {}; o.self = o; return o; })()");
            Check("cycle is null", cycleResult == "null", cycleResult);

            await CheckUnsupportedAsync(window, "document.body", "dom node");
            await CheckUnsupportedAsync(window, "Promise.resolve(42)", "promise");

            if (Platform.IsWindows)
            {
                Check("dom node is {} on Windows", await window.ExecuteScriptAsync("document.body") == "{}", "document.body");
                Check("promise is {} on Windows", await window.ExecuteScriptAsync("Promise.resolve(42)") == "{}", "Promise");
            }

            try
            {
                await window.ExecuteScriptAsync("(() => { throw new Error(\"boom\"); })()");
                Check("js error throws", false, "no exception");
            }
            catch (PhotinoScriptException ex)
            {
                var nameOk = Platform.IsWindows ? ex.Name == "Error" : ex.Name is null;
                Check("js error throws PhotinoScriptException",
                    ex.Message.Contains("boom", StringComparison.Ordinal) && nameOk,
                    $"name={ex.Name ?? "<null>"} message={ex.Message}");
            }

            try
            {
                await window.ExecuteScriptAsync("(() => { throw \"str\"; })()");
                Check("thrown string throws", false, "no exception");
            }
            catch (PhotinoScriptException ex)
            {
                Check("thrown string throws PhotinoScriptException", !string.IsNullOrEmpty(ex.Message),
                    $"name={ex.Name ?? "<null>"} message={ex.Message}");
            }

            try
            {
                await window.ExecuteScriptAsync("){");
                Check("syntax error throws", false, "no exception");
            }
            catch (PhotinoScriptException ex)
            {
                Check("syntax error throws PhotinoScriptException",
                    ex.Message.Contains("SyntaxError", StringComparison.Ordinal),
                    $"name={ex.Name ?? "<null>"} message={ex.Message}");
            }

            var parallelWatch = Stopwatch.StartNew();
            var parallel = new[]
            {
                window.ExecuteScriptAsync("1 + 1"),
                window.ExecuteScriptAsync("(() => { const t = Date.now(); while (Date.now() - t < 500) {} return 'slow'; })()"),
                window.ExecuteScriptAsync("3 + 3"),
                window.ExecuteScriptAsync("\"four\""),
                window.ExecuteScriptAsync("({five: 5})"),
            };
            await Task.WhenAll(parallel);
            parallelWatch.Stop();
            Check("parallel calls return correct results",
                parallel[0].Result == "2" && parallel[1].Result == "\"slow\"" && parallel[2].Result == "6" &&
                parallel[3].Result == "\"four\"" && parallel[4].Result == "{\"five\":5}",
                $"results={string.Join(",", parallel.Select(t => t.Result))} elapsedMs={parallelWatch.ElapsedMilliseconds}");

            var large = await window.ExecuteScriptAsync("'x'.repeat(1024 * 1024)");
            Check("large result 1 MiB", large.Length == 1024 * 1024 + 2 && large[0] == '"' && large[^1] == '"',
                $"length={large.Length}");

            using (var cts = new CancellationTokenSource())
            {
                var slowTask = window.ExecuteScriptAsync(
                    "(() => { const t = Date.now(); while (Date.now() - t < 1000) {} return 'done'; })()", cts.Token);
                cts.CancelAfter(100);

                try
                {
                    await slowTask;
                    Check("cancellation cancels the wait", false, "no cancellation");
                }
                catch (OperationCanceledException)
                {
                    Check("cancellation cancels the wait", true, "OperationCanceledException");
                }
            }

            await Task.Delay(1200);
            var afterCancel = await window.ExecuteScriptAsync("1 + 1");
            Check("call after cancellation works", afterCancel == "2", afterCancel);

            var uiThreadCall = await PhotinoApplication.Current.Dispatcher
                .InvokeAsync<PhotinoWindow, string>(static (w, _) => new ValueTask<string>(w.ExecuteScriptAsync("1 + 2")), window);
            Check("call from UI thread works", uiThreadCall == "3", uiThreadCall);

            var pendingWatch = Stopwatch.StartNew();
            var pending = window.ExecuteScriptAsync(
                "(() => { const t = Date.now(); while (Date.now() - t < 5000) {} return 'late'; })()");
            await Task.Delay(150);
            window.Close();

            try
            {
                await pending;
                Check("pending task faults at close", false, "completed with a result");
            }
            catch (ObjectDisposedException)
            {
                pendingWatch.Stop();
                Check("pending task faults at close", pendingWatch.ElapsedMilliseconds < 2000,
                    $"elapsedMs={pendingWatch.ElapsedMilliseconds}");
            }
            catch (Exception ex)
            {
                Check("pending task faults at close", false, $"unexpected {ex.GetType().Name}: {ex.Message}");
            }

            var closeWatch = Stopwatch.StartNew();
            while (!window.IsClosed && closeWatch.ElapsedMilliseconds < 2000)
                await Task.Delay(10);

            Check("window reports closed", window.IsClosed, $"elapsedMs={closeWatch.ElapsedMilliseconds}");

            if (window.IsClosed)
            {
                try
                {
                    var closedTask = window.ExecuteScriptAsync("1 + 1");
                    Check("call after close throws", false, closedTask.IsFaulted ? "faulted task" : "no exception");
                }
                catch (InvalidOperationException ex)
                {
                    Check("call after close throws", ex.Message.Contains(nameof(PhotinoWindow.ExecuteScriptAsync)),
                        $"InvalidOperationException: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Check("call after close throws", false, $"unexpected {ex.GetType().Name}: {ex.Message}");
                }
            }
        }
        catch (Exception exception)
        {
            Check("unexpected exception", false, exception.ToString());
            window.Close();
        }
    }

    private static async Task CheckUnsupportedAsync(PhotinoWindow window, string script, string name)
    {
        try
        {
            var result = await window.ExecuteScriptAsync(script);
            // WebView2 serializes these values as {}; the other engines reject the result type.
            Check($"{name} unsupported", Platform.IsWindows && result == "{}", $"result={result}");
        }
        catch (NotSupportedException ex)
        {
            Check($"{name} unsupported", !Platform.IsWindows, $"NotSupportedException: {ex.Message}");
        }
        catch (Exception ex)
        {
            Check($"{name} unsupported", false, $"unexpected {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static bool IsJsonObjectWithAAndB(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object &&
                   root.TryGetProperty("a", out var a) && a.GetInt32() == 1 &&
                   root.TryGetProperty("b", out var b) && b.GetRawText() == "[1,2]";
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static async Task<bool> WaitForReadyAsync(PhotinoWindow window, int timeoutMs)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (Environment.TickCount64 < deadline)
        {
            try
            {
                if (await window.ExecuteScriptAsync("document.readyState") == "\"complete\"")
                    return true;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                // Window not initialized yet.
            }

            await Task.Delay(50);
        }

        return false;
    }

    private static void Check(string name, bool condition, string detail)
    {
        var line = $"{(condition ? "PASS" : "FAIL")} {name} ({detail})";
        lock (s_lock)
            s_results.Add(line);
        if (!condition)
            s_failed++;
    }

    private static void Log(string line)
    {
        File.AppendAllText(s_logPath, line + Environment.NewLine);
        Console.WriteLine(line);
    }
}
