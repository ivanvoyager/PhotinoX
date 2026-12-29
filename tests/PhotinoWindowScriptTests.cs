using System.Runtime.CompilerServices;

using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoWindowScriptTests
{
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_nativeInstance")]
    private static extern ref IntPtr NativeInstanceField(PhotinoWindow window);

    private static PhotinoWindow.ScriptOperationState CreateState(CancellationToken cancellationToken = default)
        => new(new PhotinoWindow(), cancellationToken);

    [TestMethod]
    public void ExecuteScriptAsync_WithNullScript_ThrowsArgumentNullException()
    {
        var window = new PhotinoWindow();

        Assert.ThrowsExactly<ArgumentNullException>(() =>
        {
            _ = window.ExecuteScriptAsync(null!);
        });
    }

    [TestMethod]
    public async Task ExecuteScriptAsync_WithCanceledToken_ReturnsCanceledTask()
    {
        var window = new PhotinoWindow();
        NativeInstanceField(window) = new IntPtr(1);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var task = window.ExecuteScriptAsync("1 + 1", cts.Token);

        Assert.IsTrue(task.IsCanceled);
        await Assert.ThrowsAsync<OperationCanceledException>(() => task);
    }

    [TestMethod]
    public void ExecuteScriptAsync_BeforeInitialize_ThrowsInvalidOperation()
    {
        var window = new PhotinoWindow();

        var exception = Assert.ThrowsExactly<InvalidOperationException>(() =>
        {
            _ = window.ExecuteScriptAsync("1 + 1");
        });

        StringAssert.Contains(exception.Message, nameof(PhotinoWindow.ExecuteScriptAsync));
    }

    [TestMethod]
    public async Task Complete_Ok_ReturnsResultJson()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.Ok, "42", null);

        Assert.AreEqual("42", await state.Completion.Task);
    }

    [TestMethod]
    public async Task Complete_OkWithoutResultJson_ReturnsNullJson()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.Ok, null, null);

        Assert.AreEqual("null", await state.Completion.Task);
    }

    [TestMethod]
    public async Task Complete_JavaScriptException_MapsAllProvidedFields()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.JavaScriptException, null,
            "{\"name\":\"Error\",\"message\":\"Error: boom\",\"line\":3,\"column\":24,\"detail\":\"{\\\"exception\\\":true}\"}");

        var exception = await Assert.ThrowsAsync<PhotinoScriptException>(() => state.Completion.Task);
        Assert.AreEqual("Error: boom", exception.Message);
        Assert.AreEqual("Error", exception.Name);
        Assert.AreEqual(3, exception.LineNumber);
        Assert.AreEqual(24, exception.ColumnNumber);
        Assert.AreEqual("{\"exception\":true}", exception.DetailJson);
    }

    [TestMethod]
    public async Task Complete_JavaScriptException_WithMessageOnly_LeavesOptionalFieldsNull()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.JavaScriptException, null, "{\"message\":\"str\"}");

        var exception = await Assert.ThrowsAsync<PhotinoScriptException>(() => state.Completion.Task);
        Assert.AreEqual("str", exception.Message);
        Assert.IsNull(exception.Name);
        Assert.IsNull(exception.LineNumber);
        Assert.IsNull(exception.ColumnNumber);
        Assert.IsNull(exception.DetailJson);
    }

    [TestMethod]
    public async Task Complete_JavaScriptException_WithUnreadableJson_UsesRawTextAsMessage()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.JavaScriptException, null, "not json");

        var exception = await Assert.ThrowsAsync<PhotinoScriptException>(() => state.Completion.Task);
        Assert.AreEqual("not json", exception.Message);
    }

    [TestMethod]
    public async Task Complete_NotSupported_UsesDiagnosticMessage()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.NotSupported, null,
            "{\"message\":\"the engine cannot represent this JavaScript result type\"}");

        var exception = await Assert.ThrowsAsync<NotSupportedException>(() => state.Completion.Task);
        Assert.AreEqual("the engine cannot represent this JavaScript result type", exception.Message);
    }

    [TestMethod]
    public async Task Complete_NotSupported_WithoutDiagnostic_UsesFallback()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.NotSupported, null, null);

        var exception = await Assert.ThrowsAsync<NotSupportedException>(() => state.Completion.Task);
        Assert.IsFalse(string.IsNullOrWhiteSpace(exception.Message));
    }

    [TestMethod]
    public async Task FailWithStatus_NotSupported_ReportsMissingEngineApi()
    {
        var state = CreateState();

        state.FailWithStatus(PhotinoScriptStatus.NotSupported);

        var exception = await Assert.ThrowsAsync<NotSupportedException>(() => state.Completion.Task);
        Assert.IsFalse(string.IsNullOrWhiteSpace(exception.Message));
    }

    [TestMethod]
    public async Task FailWithStatus_Closed_MapsToObjectDisposed()
    {
        var state = CreateState();

        state.FailWithStatus(PhotinoScriptStatus.Closed);

        var exception = await Assert.ThrowsAsync<ObjectDisposedException>(() => state.Completion.Task);
        Assert.AreEqual(nameof(PhotinoWindow), exception.ObjectName);
    }

    [TestMethod]
    public async Task Complete_NotAvailable_MapsToInvalidOperation()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.NotAvailable, null, null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => state.Completion.Task);
        Assert.IsFalse(string.IsNullOrWhiteSpace(exception.Message));
    }

    [TestMethod]
    public async Task Complete_InvalidArgument_MapsToArgumentException()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.InvalidArgument, null, null);

        await Assert.ThrowsAsync<ArgumentException>(() => state.Completion.Task);
    }

    [TestMethod]
    public async Task Complete_WrongThread_MapsToInvalidOperation()
    {
        var state = CreateState();

        state.Complete(PhotinoScriptStatus.WrongThread, null, null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => state.Completion.Task);
        Assert.IsFalse(string.IsNullOrWhiteSpace(exception.Message));
    }

    [TestMethod]
    public async Task Cancel_ThenCompleteAndRelease_KeepsCanceledTaskAndDoesNotThrow()
    {
        using var cts = new CancellationTokenSource();
        var state = CreateState(cts.Token);
        cts.Cancel();

        Assert.IsTrue(state.Completion.Task.IsCanceled);

        state.Complete(PhotinoScriptStatus.Ok, "42", null);
        state.Release();
        state.Release();

        Assert.IsTrue(state.Completion.Task.IsCanceled);
        await Assert.ThrowsAsync<OperationCanceledException>(() => state.Completion.Task);
    }

    [TestMethod]
    public void AllocateHandle_ReturnsPointer_AndReleaseIsIdempotent()
    {
        var state = CreateState();

        var statePointer = state.AllocateHandle();

        Assert.AreNotEqual(IntPtr.Zero, statePointer);

        state.Complete(PhotinoScriptStatus.Ok, "1", null);
        state.Release();
        state.Release();
    }

    [TestMethod]
    public void Release_WithoutHandle_IsIdempotent()
    {
        var state = CreateState();

        state.Release();
        state.Release();
    }
}
