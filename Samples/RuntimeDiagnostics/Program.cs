using System.Diagnostics;
using System.Text.Json;
using Photino.NET;

var app = new PhotinoApplication() { NotificationsEnabled = false };

var window = new PhotinoWindow()
    .SetTitle("PhotinoX Runtime Diagnostics")
    .SetSize(960, 640)
    .Center()
    .Load(Path.Combine(AppContext.BaseDirectory, "wwwroot", "index.html"));

Task? shutdownProbe = null;
var checksRunning = 0;

window.WebMessageReceived += (_, args) =>
{
    if (string.Equals(args.Message, "getRuntimeInfo", StringComparison.Ordinal))
    {
        var runtimeInfo = app.GetRuntimeInfo();

        var json = JsonSerializer.Serialize(runtimeInfo, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        window.SendWebMessage(json);
        return;
    }

    if (string.Equals(args.Message, "dispatchChecks", StringComparison.Ordinal))
    {
        if (Interlocked.Exchange(ref checksRunning, 1) == 1)
            return;

        _ = Task.Run(() =>
        {
            var checks = RunDispatchChecks(window.Dispatcher);

            PrintChecks("Dispatcher checks (worker thread):", checks);

            try
            {
                window.Dispatcher.Invoke(() => window.SendWebMessage(CreateChecksMessage(checks)));
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Unable to report dispatch checks: {exception.Message}");
            }

            Interlocked.Exchange(ref checksRunning, 0);
        });

        return;
    }

    if (string.Equals(args.Message, "dispatchShutdown", StringComparison.Ordinal))
    {
        if (shutdownProbe is not null)
            return;

        shutdownProbe = Task.Run(async () =>
        {
            await Task.Delay(500).ConfigureAwait(false);

            var checks = RunShutdownChecks(window.Dispatcher);

            PrintChecks("Dispatcher checks after shutdown:", checks);

            File.AppendAllText(
                Path.Combine(AppContext.BaseDirectory, "dispatch-shutdown.log"),
                CreateChecksMessage(checks) + Environment.NewLine);
        });

        window.Close();
    }
};

var exitCode = app.Run(window);

shutdownProbe?.Wait();

return exitCode;

static string CreateChecksMessage(IReadOnlyList<DispatchCheck> checks)
{
    return JsonSerializer.Serialize(new { DispatcherChecks = checks }, new JsonSerializerOptions
    {
        WriteIndented = true
    });
}

static void PrintChecks(string title, IReadOnlyList<DispatchCheck> checks)
{
    Console.WriteLine(title);

    foreach (var check in checks)
        Console.WriteLine($"  {(check.Passed ? "PASS" : "FAIL")}  {check.Name} - {check.Detail}");
}

static List<DispatchCheck> RunDispatchChecks(PhotinoDispatcher dispatcher)
{
    var checks = new List<DispatchCheck>();

    var executed = false;
    var onDispatcher = false;

    var stopwatch = Stopwatch.StartNew();

    dispatcher.Invoke(() =>
    {
        executed = true;
        onDispatcher = dispatcher.CheckAccess();
    });

    stopwatch.Stop();

    checks.Add(new DispatchCheck(
        "Invoke executes the callback on the dispatcher thread",
        executed && onDispatcher,
        onDispatcher ? "CheckAccess() == true inside callback" : "CheckAccess() == false inside callback"));

    checks.Add(new DispatchCheck(
        "Invoke returns after the callback completed",
        executed,
        $"{stopwatch.Elapsed.TotalMicroseconds:F0} us round trip"));

    var tryExecuted = false;
    var tryAccepted = dispatcher.TryInvoke(() => tryExecuted = true);

    checks.Add(new DispatchCheck(
        "TryInvoke accepts and executes the callback",
        tryAccepted && tryExecuted,
        tryAccepted ? "accepted" : "rejected"));

    var nestedExecuted = false;
    var nestedInline = false;

    dispatcher.Invoke(() =>
    {
        dispatcher.Invoke(() =>
        {
            nestedExecuted = true;
            nestedInline = dispatcher.CheckAccess();
        });
    });

    checks.Add(new DispatchCheck(
        "Nested Invoke from the dispatcher thread runs inline",
        nestedExecuted && nestedInline,
        nestedExecuted ? "no deadlock" : "callback not executed"));

    var order = new List<char>();

    var firstQueued = dispatcher.BeginInvoke(() => order.Add('A'));
    var secondQueued = dispatcher.BeginInvoke(() => order.Add('B'));

    dispatcher.Invoke(() => order.Add('C'));

    var orderText = new string(order.ToArray());

    checks.Add(new DispatchCheck(
        "Queued work keeps FIFO order (A, B, C)",
        firstQueued && secondQueued && string.Equals(orderText, "ABC", StringComparison.Ordinal),
        orderText.Length == 0 ? "no callbacks executed" : orderText));

    return checks;
}

static List<DispatchCheck> RunShutdownChecks(PhotinoDispatcher dispatcher)
{
    var checks = new List<DispatchCheck>();

    var tryInvokeSucceeded = true;
    var tryInvokeDetail = "returned true (invoke was still accepted)";

    try
    {
        tryInvokeSucceeded = dispatcher.TryInvoke(static () => { });

        if (!tryInvokeSucceeded)
            tryInvokeDetail = "returned false as expected";
    }
    catch (Exception exception)
    {
        tryInvokeSucceeded = true;
        tryInvokeDetail = $"threw: {exception.Message}";
    }

    checks.Add(new DispatchCheck(
        "TryInvoke after shutdown returns false",
        !tryInvokeSucceeded,
        tryInvokeDetail));

    var invokeThrew = false;
    var invokeDetail = "returned without executing the callback";

    try
    {
        dispatcher.Invoke(static () => { });
    }
    catch (Exception exception)
    {
        invokeThrew = true;
        invokeDetail = $"{exception.GetType().Name}: {exception.Message}";
    }

    checks.Add(new DispatchCheck(
        "Invoke after shutdown throws instead of blocking",
        invokeThrew,
        invokeDetail));

    return checks;
}

internal sealed record DispatchCheck(string Name, bool Passed, string Detail);
