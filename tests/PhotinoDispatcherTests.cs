using System.Runtime.CompilerServices;

using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoDispatcherTests
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public void VerifyAccessToCreateWindow_BindsCurrentThread_AndRejectsAnotherThread()
    {
        var dispatcher = new PhotinoDispatcher();
        dispatcher.VerifyAccessToCreateWindow();

        Assert.IsTrue(dispatcher.CheckAccess());

        var failure = RunOnAnotherThread(dispatcher.VerifyAccessToCreateWindow);
        Assert.IsNotNull(failure);
        Assert.IsInstanceOfType<InvalidOperationException>(failure);
    }

    [TestMethod]
    public void CheckAccess_OnAnotherThread_ReturnsFalse()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        bool? access = null;

        var failure = RunOnAnotherThread(() => access = dispatcher.CheckAccess());

        Assert.IsNull(failure);
        Assert.IsFalse(access);
    }

    [TestMethod]
    public void VerifyAccess_OnAnotherThread_ThrowsInvalidOperationException()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();

        var failure = RunOnAnotherThread(dispatcher.VerifyAccess);

        Assert.IsNotNull(failure);
        Assert.IsInstanceOfType<InvalidOperationException>(failure);
    }

    [TestMethod]
    public void Invoke_OnBoundThread_ExecutesSynchronouslyAndPropagatesExceptions()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var flag = new StrongBox<bool>();
        int callbackThreadId = 0;

        dispatcher.Invoke(() =>
        {
            flag.Value = true;
            callbackThreadId = Environment.CurrentManagedThreadId;
        });

        Assert.IsTrue(flag.Value);
        Assert.AreEqual(Environment.CurrentManagedThreadId, callbackThreadId);

        var expected = new InvalidOperationException("Expected Invoke failure.");
        var actual = Assert.ThrowsExactly<InvalidOperationException>(() => dispatcher.Invoke((Action)(() => throw expected)));

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public void InvokeWithState_OnBoundThread_ReturnsResult()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var flag = new StrongBox<bool>();

        var result = dispatcher.Invoke(static state => state * 2, 21);

        Assert.AreEqual(42, result);
        Assert.IsTrue(dispatcher.TryInvoke(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.IsTrue(flag.Value);
    }

    [TestMethod]
    public void SendAndTrySend_OnBoundThread_ExecuteInline()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var flag = new StrongBox<bool>();
        var tryFlag = new StrongBox<bool>();

        dispatcher.Send(static state => ((StrongBox<bool>)state!).Value = true, flag);

        Assert.IsTrue(flag.Value);
        Assert.IsTrue(dispatcher.TrySend(static state => ((StrongBox<bool>)state!).Value = true, tryFlag));
        Assert.IsTrue(tryFlag.Value);

        var expected = new InvalidOperationException("Expected Send failure.");
        var actual = Assert.ThrowsExactly<InvalidOperationException>(() => dispatcher.Send(_ => throw expected, null));

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public void BeginInvokeAndPost_BeforeRun_ReturnFalse()
    {
        var dispatcher = new PhotinoDispatcher();
        var beginFlag = new StrongBox<bool>();
        var postFlag = new StrongBox<bool>();

        Assert.IsFalse(dispatcher.BeginInvoke(() => beginFlag.Value = true));
        Assert.IsFalse(dispatcher.Post(static state => ((StrongBox<bool>)state!).Value = true, postFlag));
        Assert.IsFalse(beginFlag.Value);
        Assert.IsFalse(postFlag.Value);
    }

    [TestMethod]
    public void InvokeAndSend_BeforeRun_Fail()
    {
        var dispatcher = new PhotinoDispatcher();

        Assert.ThrowsExactly<InvalidOperationException>(() => dispatcher.Invoke(static () => { }));
        Assert.IsFalse(dispatcher.TryInvoke(static () => { }));
        Assert.ThrowsExactly<InvalidOperationException>(() => dispatcher.Send(static _ => { }, null));
        Assert.IsFalse(dispatcher.TrySend(static _ => { }, null));
    }

    [TestMethod]
    public async Task InvokeAsyncAndPostAsync_BeforeRun_ReturnFaultedTasks()
    {
        var dispatcher = new PhotinoDispatcher();
        var invokeFlag = new StrongBox<bool>();
        var postFlag = new StrongBox<bool>();

        var invokeTask = dispatcher.InvokeAsync(() => invokeFlag.Value = true);
        var postTask = dispatcher.PostAsync(static state => ((StrongBox<bool>)state!).Value = true, postFlag);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await invokeTask.WaitAsync(s_timeout));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await postTask.WaitAsync(s_timeout));

        Assert.IsTrue(invokeTask.IsFaulted);
        Assert.IsTrue(postTask.IsFaulted);
        Assert.IsFalse(invokeFlag.Value);
        Assert.IsFalse(postFlag.Value);
    }

    [TestMethod]
    public void InvokeAsyncAndPostAsync_PreCanceledToken_ReturnCanceledTasks()
    {
        var dispatcher = new PhotinoDispatcher();
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var token = cancellationTokenSource.Token;
        var invokeFlag = new StrongBox<bool>();
        var postFlag = new StrongBox<bool>();

        var invokeTask = dispatcher.InvokeAsync(() => invokeFlag.Value = true, token);
        var postTask = dispatcher.PostAsync(static state => ((StrongBox<bool>)state!).Value = true, postFlag, token);

        Assert.IsTrue(invokeTask.IsCanceled);
        Assert.IsTrue(postTask.IsCanceled);
        Assert.IsFalse(invokeFlag.Value);
        Assert.IsFalse(postFlag.Value);
    }

    [TestMethod]
    public void Api_NullCallback_ThrowsArgumentNullException()
    {
        var dispatcher = new PhotinoDispatcher();

        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.BeginInvoke(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.Post(null!, null));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.Invoke((Action)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.TryInvoke((Action)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.Send(null!, null));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.TrySend(null!, null));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.InvokeAsync((Action)null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => dispatcher.PostAsync(null!, null));
    }

    private static Exception? RunOnAnotherThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = DispatcherTestHelpers.CaptureException(action))
        {
            IsBackground = true,
        };

        thread.Start();
        Assert.IsTrue(thread.Join(s_timeout));
        return failure;
    }
}
