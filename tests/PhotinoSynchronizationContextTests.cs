using System.Runtime.CompilerServices;

using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoSynchronizationContextTests
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public void Constructor_NullDispatcher_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => _ = new PhotinoSynchronizationContext(null!, 1));
    }

    [TestMethod]
    public void Constructor_ZeroGeneration_ThrowsArgumentOutOfRangeException()
    {
        var dispatcher = new PhotinoDispatcher();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _ = new PhotinoSynchronizationContext(dispatcher, 0));
    }

    [TestMethod]
    public void PostAndSend_NullCallback_ThrowArgumentNullException()
    {
        var dispatcher = new PhotinoDispatcher();
        var context = new PhotinoSynchronizationContext(dispatcher, 1);

        Assert.ThrowsExactly<ArgumentNullException>(() => context.Post(null!, null));
        Assert.ThrowsExactly<ArgumentNullException>(() => context.Send(null!, null));
    }

    [TestMethod]
    public void Post_WithoutPreparedRun_ThrowsInvalidOperationException()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var context = new PhotinoSynchronizationContext(dispatcher, ulong.MaxValue);
        var flag = new StrongBox<bool>();

        Assert.ThrowsExactly<InvalidOperationException>(() => context.Post(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.IsFalse(flag.Value);
    }

    [TestMethod]
    public void Send_OnBoundThread_WithoutPreparedRun_ThrowsInvalidOperationException()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var context = new PhotinoSynchronizationContext(dispatcher, ulong.MaxValue);
        var flag = new StrongBox<bool>();

        Assert.ThrowsExactly<InvalidOperationException>(() => context.Send(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.IsFalse(flag.Value);
    }

    [TestMethod]
    public void Post_DuringPreparedRun_QueuesWithoutExecuting_AndAbortDiscardsCallback()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        using var run = PreparedRun.Begin();
        var context = new PhotinoSynchronizationContext(dispatcher, run.Generation);
        int baselinePosts = dispatcher.PendingPostCount;
        int baselineDiscarded = dispatcher.DiscardedInvocationCount;
        var flag = new StrongBox<bool>();

        context.Post(static state => ((StrongBox<bool>)state!).Value = true, flag);

        Assert.AreEqual(baselinePosts + 1, dispatcher.PendingPostCount);
        Assert.IsFalse(flag.Value);

        Assert.IsTrue(run.TryAbort());

        Assert.AreEqual(baselinePosts, dispatcher.PendingPostCount);
        Assert.AreEqual(baselineDiscarded + 1, dispatcher.DiscardedInvocationCount);
        Assert.IsFalse(flag.Value);
        Assert.ThrowsExactly<InvalidOperationException>(() => context.Post(static _ => { }, null));
        Assert.IsFalse(flag.Value);
    }

    [TestMethod]
    public void Send_OnBoundThread_DuringPreparedRun_ExecutesInline()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        using var run = PreparedRun.Begin();
        var context = new PhotinoSynchronizationContext(dispatcher, run.Generation);
        int callbackThreadId = 0;
        object? observedState = null;
        var executed = false;

        context.Send(state =>
        {
            executed = true;
            callbackThreadId = Environment.CurrentManagedThreadId;
            observedState = state;
        }, "state");

        Assert.IsTrue(executed);
        Assert.AreEqual(Environment.CurrentManagedThreadId, callbackThreadId);
        Assert.AreEqual("state", observedState);
    }

    [TestMethod]
    public void Send_OnBoundThread_DuringPreparedRun_PropagatesCallbackException()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        using var run = PreparedRun.Begin();
        var context = new PhotinoSynchronizationContext(dispatcher, run.Generation);
        var expected = new InvalidOperationException("Expected Send failure.");

        var actual = Assert.ThrowsExactly<InvalidOperationException>(() => context.Send(_ => throw expected, null));

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public void Send_AfterPreparedRunAbort_ThrowsInvalidOperationException()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var run = PreparedRun.Begin();
        var context = new PhotinoSynchronizationContext(dispatcher, run.Generation);

        Assert.IsTrue(run.TryAbort());

        var flag = new StrongBox<bool>();
        Assert.ThrowsExactly<InvalidOperationException>(() => context.Send(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.IsFalse(flag.Value);
    }

    [TestMethod]
    public void CreateCopy_TargetsSamePreparedRun_AndIsRejectedAfterAbort()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        using var run = PreparedRun.Begin();
        var context = new PhotinoSynchronizationContext(dispatcher, run.Generation);
        var copy = (PhotinoSynchronizationContext)context.CreateCopy();
        int baselinePosts = dispatcher.PendingPostCount;
        var flag = new StrongBox<bool>();

        Assert.AreNotSame(context, copy);

        copy.Post(static state => ((StrongBox<bool>)state!).Value = true, flag);
        Assert.AreEqual(baselinePosts + 1, dispatcher.PendingPostCount);
        Assert.IsFalse(flag.Value);

        Assert.IsTrue(run.TryAbort());

        Assert.AreEqual(baselinePosts, dispatcher.PendingPostCount);
        Assert.IsFalse(flag.Value);
        Assert.ThrowsExactly<InvalidOperationException>(() => copy.Post(static _ => { }, null));
        Assert.ThrowsExactly<InvalidOperationException>(() => copy.Send(static _ => { }, null));
    }

    [TestMethod]
    public void StaleContext_IsRejected_DuringLaterPreparedRun()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        var firstRun = PreparedRun.Begin();
        var firstContext = new PhotinoSynchronizationContext(dispatcher, firstRun.Generation);

        Assert.IsTrue(firstRun.TryAbort());

        using var secondRun = PreparedRun.Begin();
        Assert.AreNotEqual(firstRun.Generation, secondRun.Generation);

        var flag = new StrongBox<bool>();

        Assert.ThrowsExactly<InvalidOperationException>(() => firstContext.Post(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.ThrowsExactly<InvalidOperationException>(() => firstContext.Send(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.ThrowsExactly<InvalidOperationException>(() => firstContext.CreateCopy().Post(static state => ((StrongBox<bool>)state!).Value = true, flag));
        Assert.IsFalse(flag.Value);

        var secondContext = new PhotinoSynchronizationContext(dispatcher, secondRun.Generation);
        secondContext.Send(static state => ((StrongBox<bool>)state!).Value = true, flag);
        Assert.IsTrue(flag.Value);
    }

    [TestMethod]
    public void Send_FromBackgroundThread_BlocksUntilPreparedRunAborts_ThenThrows()
    {
        var dispatcher = DispatcherTestHelpers.CreateBoundDispatcher();
        using var run = PreparedRun.Begin();
        var context = new PhotinoSynchronizationContext(dispatcher, run.Generation);
        int baselineInvokes = dispatcher.PendingInvokeCount;
        using var finished = new ManualResetEventSlim();
        var flag = new StrongBox<bool>();
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                context.Send(static state => ((StrongBox<bool>)state!).Value = true, flag);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                finished.Set();
            }
        })
        {
            IsBackground = true,
        };

        thread.Start();

        Assert.IsTrue(
            DispatcherTestHelpers.WaitForPendingInvokeCount(dispatcher, baselineInvokes + 1, s_timeout),
            "The background Send was not accepted by the dispatcher.");

        // Give the native call time to enter the queue wait before aborting the prepared run.
        Thread.Sleep(50);

        Assert.IsFalse(finished.IsSet, "Send must block while the prepared run is active.");

        Assert.IsTrue(run.TryAbort());
        Assert.IsTrue(finished.Wait(s_timeout), "Aborting the prepared run must release a waiting Send.");
        Assert.IsTrue(thread.Join(s_timeout));
        Assert.IsFalse(flag.Value);
        Assert.IsNotNull(failure);
        Assert.IsInstanceOfType<InvalidOperationException>(failure);
        Assert.AreEqual(baselineInvokes, dispatcher.PendingInvokeCount);
    }
}
