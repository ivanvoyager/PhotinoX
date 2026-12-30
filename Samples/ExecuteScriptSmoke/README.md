# ExecuteScriptSmoke

A cross-platform check of `PhotinoWindow.ExecuteScriptAsync`: result types and JSON text, cycles, unsupported result types, JavaScript exceptions, parallel calls, a 1 MiB result, cancellation, dispatch from the UI thread and from a worker thread, and closing the window while a script is pending.

Run it with `dotnet run --project Samples/ExecuteScriptSmoke -c Release` (or `Debug`). The program prints `PASS`/`FAIL` per check, writes `execute-script-smoke.log` next to the binary and exits with a non-zero code when any check fails.

The platform differences intentionally covered by the checks:

- WebView2 serializes a DOM node, a function and a promise as `{}`; WebKit and WebKitGTK reject the result type, so the managed call throws `NotSupportedException`.
- WebView2 reports the JavaScript error name (`Error`, `SyntaxError`, ...); WebKit and WebKitGTK report only a message, so `PhotinoScriptException.Name` is `null` there.
