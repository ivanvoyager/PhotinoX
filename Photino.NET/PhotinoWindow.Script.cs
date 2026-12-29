using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

using static Photino.NET.NativeDelegates;
using static Photino.NET.NativeMethods;

namespace Photino.NET;

partial class PhotinoWindow
{
    private const string ScriptNotAvailableMessage = "The script operation cannot run because the web view or engine call is not available right now.";
    private const string ScriptNotSupportedImmediateWindowsMessage = "The installed WebView2 Runtime does not provide ICoreWebView2_21 (ExecuteScriptWithResult).";
    private const string ScriptNotSupportedImmediateMessage = "The script operation is not supported by the web engine.";
    private const string ScriptInvalidArgumentMessage = "The script operation was rejected by the native layer.";
    private const string ScriptWrongThreadMessage = "The script operation must be called on the UI thread.";
    private const string ScriptFallbackExceptionMessage = "JavaScript exception";

    // The delegate is kept reachable for the lifetime of the process: native stores the function
    // pointer per operation and may call it after the originating managed call returned.
    private static readonly ScriptCompletedCallback s_scriptCompletedCallback = OnScriptCompleted;

    /// <summary>
    /// Executes JavaScript in the web view and returns its result as JSON text.
    /// </summary>
    /// <remarks>
    /// <para>The script runs in the document the web engine selects at execution time. The result is the engine's JSON
    /// text and is not deserialized: <c>null</c> and <c>undefined</c> are reported as <c>"null"</c>, and a cyclic object
    /// is reported as <c>"null"</c> as well (WebView2 serializes a DOM node, a function or a promise as <c>"{}"</c>,
    /// while WebKit and WebKitGTK report <see cref="NotSupportedException"/> for them). Promises are not awaited.</para>
    /// <para>Parallel calls are accepted independently and may complete in a different order; execution ordering is
    /// determined by the underlying web engine.</para>
    /// <para>Calls are queued on the UI thread, so the method may be called from any thread. The returned task completes
    /// asynchronously. A call made before the content loaded is allowed and runs against the current document.</para>
    /// <para><paramref name="cancellationToken"/> cancels the pending .NET operation; it does not stop JavaScript that
    /// is already running.</para>
    /// <para>Calling the method before the window is initialized or after it has been closed throws
    /// <see cref="InvalidOperationException"/>. When the window closes while a script is pending, the task fails with
    /// <see cref="ObjectDisposedException"/>. A JavaScript exception fails the task with
    /// <see cref="PhotinoScriptException"/>; an unsupported result type fails it with
    /// <see cref="NotSupportedException"/>.</para>
    /// </remarks>
    /// <param name="script">The JavaScript source to execute.</param>
    /// <param name="cancellationToken">A token to cancel waiting for the result.</param>
    /// <returns>A task that completes with the JSON text of the script's result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="script"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the window has not been initialized or has already been closed.</exception>
    public Task<string> ExecuteScriptAsync(string script, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);

        if (LogVerbosity > 2)
            Log($".{nameof(ExecuteScriptAsync)}({script})");
        else if (LogVerbosity == 2)
            Log($".{nameof(ExecuteScriptAsync)}({script.Length} chars)");

        ThrowIfClosedOrNotInitialized();

        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<string>(cancellationToken);

        var state = new ScriptOperationState(this, cancellationToken)
        {
            Script = script,
        };

        try
        {
            Dispatcher.Invoke(static value => StartScriptOperation(value), state);
        }
        catch (Exception ex)
        {
            // A window that closed between the initial IsClosed check and the dispatch refuses
            // work with a dispatcher error; report the close instead of the scheduling failure.
            state.Fail(IsClosed ? new ObjectDisposedException(nameof(PhotinoWindow)) : ex);
        }

        return state.Completion.Task;
    }

    /// <summary>
    /// Starts the native script operation on the UI thread: handles cancellation and closed state,
    /// allocates the per-call state handle and maps an immediate rejection to the task.
    /// </summary>
    /// <param name="operation">The operation state to start.</param>
    private static void StartScriptOperation(ScriptOperationState operation)
    {
        // Cancellation before the native call means the operation never started: no handle was
        // allocated and no callback will arrive, but the cancellation registration still has to
        // be disposed.
        if (operation.IsCanceled)
        {
            operation.Release();
            return;
        }

        // The native instance is read on the UI thread at the moment of the call: a window that
        // closed while the work was queued has already cleared it, and calling the destroyed
        // native window would be a use-after-free.
        var window = operation.Window;
        var nativeInstance = window._nativeInstance;
        if (window.IsClosed || nativeInstance == IntPtr.Zero)
        {
            operation.FailWithStatus(PhotinoScriptStatus.Closed);
            return;
        }

        // The state handle is handed to native exactly once. On Ok the callback owns it, and it
        // may already have run synchronously inside the call (WebView2 delivers completions
        // reentrantly): this method must not touch or release the handle after an Ok result.
        var statePointer = operation.AllocateHandle();
        var status = Photino_ExecuteScript(nativeInstance, operation.Script!,
            s_scriptCompletedCallback, statePointer);

        if (status == PhotinoScriptStatus.Ok)
            return;

        // Immediate rejection: native invoked no callback and will never touch the handle.
        operation.FailWithStatus(status);
    }

    /// <summary>
    /// Native terminal callback: resolves the operation state and maps its status and result or
    /// exception payload to the task, then frees the per-call state and cancellation registration.
    /// After this callback returns native never touches the state pointer again.
    /// </summary>
    /// <param name="status">The native script status.</param>
    /// <param name="resultJson">The JSON result text for <see cref="PhotinoScriptStatus.Ok"/>.</param>
    /// <param name="exceptionJson">The exception or diagnostic payload for failure statuses.</param>
    /// <param name="state">The native state pointer.</param>
    private static void OnScriptCompleted(PhotinoScriptStatus status, string? resultJson, string? exceptionJson, IntPtr state)
    {
        Debug.Assert(state != IntPtr.Zero);
        if (state == IntPtr.Zero)
            return;

        if (GCHandle.FromIntPtr(state).Target is not ScriptOperationState operation)
            return;

        try
        {
            operation.Complete(status, resultJson, exceptionJson);
        }
        catch (Exception ex)
        {
            operation.HandleCallbackException(ex);
        }
        finally
        {
            operation.Release();
        }
    }

    /// <summary>
    /// Creates a <see cref="PhotinoScriptException"/> from the native JavaScript exception payload,
    /// falling back to the default message when the payload is missing or unreadable.
    /// </summary>
    /// <param name="exceptionJson">The native exception payload.</param>
    /// <returns>The created script exception.</returns>
    private static PhotinoScriptException CreateScriptException(string? exceptionJson)
    {
        string? name = null;
        var message = ScriptFallbackExceptionMessage;
        int? line = null;
        int? column = null;
        string? detail = null;

        if (!string.IsNullOrEmpty(exceptionJson))
        {
            try
            {
                using var document = JsonDocument.Parse(exceptionJson);
                var root = document.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (TryGetString(root, "message", out var parsedMessage) && !string.IsNullOrEmpty(parsedMessage))
                        message = parsedMessage;
                    if (TryGetString(root, "name", out var parsedName))
                        name = parsedName;
                    if (TryGetInt32(root, "line", out var parsedLine))
                        line = parsedLine;
                    if (TryGetInt32(root, "column", out var parsedColumn))
                        column = parsedColumn;
                    if (TryGetString(root, "detail", out var parsedDetail))
                        detail = parsedDetail;
                }
            }
            catch (JsonException)
            {
                // Native owns the payload shape; an unreadable payload still carries a message.
                message = exceptionJson;
            }
        }

        return new PhotinoScriptException(message, name, line, column, detail);
    }

    /// <summary>
    /// Reads the diagnostic message from a native <see cref="PhotinoScriptStatus.NotSupported"/> payload,
    /// returning the fallback message when the payload is missing or unreadable.
    /// </summary>
    /// <param name="exceptionJson">The native diagnostic payload.</param>
    /// <returns>The diagnostic message.</returns>
    private static string ReadDiagnosticMessage(string? exceptionJson)
    {
        if (string.IsNullOrEmpty(exceptionJson))
            return ScriptNotSupportedImmediateMessage;

        try
        {
            using var document = JsonDocument.Parse(exceptionJson);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object && TryGetString(root, "message", out var message) && !string.IsNullOrEmpty(message)
                ? message
                : ScriptNotSupportedImmediateMessage;
        }
        catch (JsonException)
        {
            return ScriptNotSupportedImmediateMessage;
        }
    }

    private static bool TryGetString(JsonElement root, string name, out string? value)
    {
        value = null;
        if (!root.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String)
            return false;

        value = element.GetString();
        return true;
    }

    private static bool TryGetInt32(JsonElement root, string name, out int value)
    {
        value = 0;
        return root.TryGetProperty(name, out var element) && element.TryGetInt32(out value);
    }

    /// <summary>
    /// Holds the managed state of one <see cref="PhotinoWindow.ExecuteScriptAsync"/> operation: the task
    /// completion source, cancellation registration and the per-call handle passed to native code.
    /// Internal so the test assembly can exercise status mapping and release rules without a native window.
    /// </summary>
    internal sealed class ScriptOperationState
    {
        private readonly CancellationTokenRegistration _cancellationRegistration;
        private GCHandle _handle;
        private int _released;

        public ScriptOperationState(PhotinoWindow window, CancellationToken cancellationToken)
        {
            Window = window;
            Completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((ScriptOperationState)value!).Cancel(token), this);
        }

        public PhotinoWindow Window { get; }
        public TaskCompletionSource<string> Completion { get; }
        public string? Script { get; set; }
        public bool IsCanceled => Completion.Task.IsCanceled;

        public IntPtr AllocateHandle()
        {
            _handle = GCHandle.Alloc(this);
            return GCHandle.ToIntPtr(_handle);
        }

        public void Cancel(CancellationToken cancellationToken)
        {
            Completion.TrySetCanceled(cancellationToken);
        }

        public void Complete(PhotinoScriptStatus status, string? resultJson, string? exceptionJson)
        {
            switch (status)
            {
                case PhotinoScriptStatus.Ok:
                    // Native guarantees JSON text for Ok ("null" for null/undefined/cycles).
                    Completion.TrySetResult(resultJson ?? "null");
                    break;
                case PhotinoScriptStatus.JavaScriptException:
                    Completion.TrySetException(CreateScriptException(exceptionJson));
                    break;
                case PhotinoScriptStatus.Closed:
                    Completion.TrySetException(new ObjectDisposedException(nameof(PhotinoWindow)));
                    break;
                case PhotinoScriptStatus.NotSupported:
                    Completion.TrySetException(new NotSupportedException(ReadDiagnosticMessage(exceptionJson)));
                    break;
                case PhotinoScriptStatus.NotAvailable:
                    Completion.TrySetException(new InvalidOperationException(ScriptNotAvailableMessage));
                    break;
                case PhotinoScriptStatus.InvalidArgument:
                    Completion.TrySetException(new ArgumentException(ScriptInvalidArgumentMessage));
                    break;
                case PhotinoScriptStatus.WrongThread:
                    Completion.TrySetException(new InvalidOperationException(ScriptWrongThreadMessage));
                    break;
                default:
                    Completion.TrySetException(new InvalidOperationException($"Unknown script status: {(int)status}."));
                    break;
            }
        }

        public void Fail(Exception exception)
        {
            Completion.TrySetException(exception);
            Release();
        }

        public void FailWithStatus(PhotinoScriptStatus status)
        {
            if (status == PhotinoScriptStatus.NotSupported)
            {
                // The callback path carries the engine's diagnostic; a synchronous rejection has
                // none, so the message names the missing engine API instead.
                var message = Platform.IsWindows ? ScriptNotSupportedImmediateWindowsMessage : ScriptNotSupportedImmediateMessage;
                Completion.TrySetException(new NotSupportedException(message));
            }
            else
            {
                Complete(status, null, null);
            }

            // Immediate rejection paths never reach the native callback, so the state is released here.
            Release();
        }

        public void Release()
        {
            if (Interlocked.Exchange(ref _released, 1) != 0)
                return;

            _cancellationRegistration.Dispose();

            if (_handle.IsAllocated)
                _handle.Free();
        }

        public void HandleCallbackException(Exception exception)
        {
            Window.HandleNativeCallbackException(exception);
        }
    }
}
