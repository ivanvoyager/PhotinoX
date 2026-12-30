using System.Diagnostics;
using System.Text.Json;

using Photino.NET;

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

var application = new PhotinoApplication
{
    ShutdownMode = PhotinoShutdownMode.OnMainWindowClose,
};

var window = new PhotinoWindow()
    .SetLogVerbosity(2)
    .SetTitle("PhotinoX ExecuteScript Demo")
    .SetSize(960, 800)
    .Center()
    .Load("wwwroot/index.html");

window.RegisterWebMessageReceivedHandler((_, args) => HandleMessage(args.Message));

return application.Run(window);

void HandleMessage(string message)
{
    string? requestId = null;

    try
    {
        using var document = JsonDocument.Parse(message);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
            return;

        var messageType = ReadString(root, "type");
        requestId = ReadString(root, "requestId");

        switch (messageType)
        {
            case "execute":
            {
                var script = ReadString(root, "script") ?? string.Empty;
                _ = RunOperationAsync(requestId, () => ExecuteAndSendAsync(requestId, "execute", script));
                break;
            }

            case "background":
            {
                _ = Task.Run(() => RunOperationAsync(requestId, () => RunBackgroundAsync(requestId)));
                break;
            }

            case "parallel":
            {
                _ = RunOperationAsync(requestId, () => RunParallelAsync(requestId));
                break;
            }

            case "cancel":
            {
                _ = RunOperationAsync(requestId, () => RunCancellationAsync(requestId));
                break;
            }
        }
    }
    catch (Exception exception)
    {
        SendMessage(new
        {
            type = "error",
            requestId,
            message = exception.Message
        });
    }
}

async Task RunOperationAsync(string? requestId, Func<Task> operation)
{
    try
    {
        await operation();
    }
    catch (Exception exception)
    {
        SendMessage(new
        {
            type = "error",
            requestId,
            message = exception.Message
        });
    }
}

async Task ExecuteAndSendAsync(string? requestId, string operation, string script)
{
    var result = await RunScriptAsync(script, CancellationToken.None);
    SendScriptResult(requestId, operation, result);
}

async Task RunBackgroundAsync(string? requestId)
{
    var result = await RunScriptAsync(
        "({ title: document.title, note: 'executed from a background thread' })",
        CancellationToken.None);
    SendScriptResult(requestId, "background", result);
}

async Task RunParallelAsync(string? requestId)
{
    var scripts = new[]
    {
        "1 + 1",
        "(() => { const end = Date.now() + 400; while (Date.now() < end) {} return 'slow'; })()",
        "[1, 2, 3].map(x => x * 2)",
        "({ title: document.title, note: 'parallel call' })"
    };

    var stopwatch = Stopwatch.StartNew();
    var tasks = new Task<ScriptResult>[scripts.Length];

    for (var i = 0; i < scripts.Length; i++)
        tasks[i] = RunScriptAsync(scripts[i], CancellationToken.None);

    var results = await Task.WhenAll(tasks);
    stopwatch.Stop();

    SendMessage(new
    {
        type = "result",
        requestId,
        operation = "parallel",
        elapsedMs = stopwatch.ElapsedMilliseconds,
        items = results
    });
}

async Task RunCancellationAsync(string? requestId)
{
    const string script = "(() => { const end = Date.now() + 2000; while (Date.now() < end) {} return 'finished'; })()";

    using var cancellation = new CancellationTokenSource();
    var resultTask = RunScriptAsync(script, cancellation.Token);
    await Task.Delay(250);
    cancellation.Cancel();

    var result = await resultTask;
    SendScriptResult(requestId, "cancel", result);
}

async Task<ScriptResult> RunScriptAsync(string script, CancellationToken cancellationToken)
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        var resultJson = await window.ExecuteScriptAsync(script, cancellationToken);
        stopwatch.Stop();
        return new ScriptResult(script, "result", resultJson, stopwatch.ElapsedMilliseconds, null);
    }
    catch (PhotinoScriptException exception)
    {
        stopwatch.Stop();
        return new ScriptResult(
            script,
            "javascriptException",
            null,
            stopwatch.ElapsedMilliseconds,
            new ScriptError(
                nameof(PhotinoScriptException),
                exception.Message,
                exception.Name,
                exception.LineNumber,
                exception.ColumnNumber,
                exception.DetailJson));
    }
    catch (NotSupportedException exception)
    {
        stopwatch.Stop();
        return new ScriptResult(
            script,
            "notSupported",
            null,
            stopwatch.ElapsedMilliseconds,
            new ScriptError(nameof(NotSupportedException), exception.Message, null, null, null, null));
    }
    catch (OperationCanceledException)
    {
        stopwatch.Stop();
        return new ScriptResult(
            script,
            "cancelled",
            null,
            stopwatch.ElapsedMilliseconds,
            new ScriptError(
                nameof(OperationCanceledException),
                "Cancellation stops waiting for the result, not JavaScript execution. The script is still running in the page.",
                null,
                null,
                null,
                null));
    }
    catch (Exception exception)
    {
        stopwatch.Stop();
        return new ScriptResult(
            script,
            "error",
            null,
            stopwatch.ElapsedMilliseconds,
            new ScriptError(exception.GetType().Name, exception.Message, null, null, null, null));
    }
}

void SendScriptResult(string? requestId, string operation, ScriptResult result)
{
    SendMessage(new
    {
        type = "result",
        requestId,
        operation,
        outcome = result.Outcome,
        resultJson = result.ResultJson,
        elapsedMs = result.ElapsedMs,
        error = result.Error
    });
}

void SendMessage(object message)
{
    if (window.IsClosed)
        return;

    try
    {
        window.SendWebMessage(JsonSerializer.Serialize(message, jsonOptions));
    }
    catch (Exception)
    {
        // The window closed or the dispatcher is gone while the result was on its way to the
        // page; the demo has no other channel to report a send failure.
    }
}

static string? ReadString(JsonElement root, string name)
{
    return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString()
        : null;
}

internal sealed record ScriptResult(
    string Script,
    string Outcome,
    string? ResultJson,
    long ElapsedMs,
    ScriptError? Error);

internal sealed record ScriptError(
    string Type,
    string Message,
    string? Name,
    int? Line,
    int? Column,
    string? Detail);
