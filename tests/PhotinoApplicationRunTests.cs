using System.Globalization;

using Photino.NET;

namespace PhotinoX.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PhotinoApplicationRunTests
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan s_completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_InstallsRunBoundContext_FlowsAsyncState_AndRestoresPreviousContext()
    {
        var application = PhotinoApplication.Current;
        application.ShutdownMode = PhotinoShutdownMode.OnExplicitShutdown;

        var previousContext = new SynchronizationContext();
        var results = new RunResults();
        Exception? threadException = null;

        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);

            try
            {
                RunFirstScenario(application, previousContext, results);
                RunSecondScenario(application, previousContext, results);
            }
            catch (Exception ex)
            {
                threadException = ex;
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(null);
            }
        });

#pragma warning disable CA1416 // The test is gated to Windows.
        thread.SetApartmentState(ApartmentState.STA);
#pragma warning restore CA1416
        thread.IsBackground = true;
        thread.Start();

        Assert.IsTrue(thread.Join(s_timeout), "The native application runs did not complete within the timeout.");
        Assert.IsNull(threadException);
        Assert.AreEqual(0, results.Failures.Count, string.Join(Environment.NewLine, results.Failures));

        var firstContext = results.FirstContext;
        var secondContext = results.SecondContext;

        Assert.IsNotNull(firstContext);
        Assert.IsNotNull(secondContext);
        Assert.AreNotSame(firstContext, secondContext);
        Assert.IsTrue(DispatcherTestHelpers.ThrowsInvalidOperation(() => firstContext.Post(static _ => { }, null)));
        Assert.IsTrue(DispatcherTestHelpers.ThrowsInvalidOperation(() => firstContext.Send(static _ => { }, null)));
        Assert.IsTrue(DispatcherTestHelpers.ThrowsInvalidOperation(() => secondContext.Post(static _ => { }, null)));
        Assert.IsTrue(DispatcherTestHelpers.ThrowsInvalidOperation(() => secondContext.Send(static _ => { }, null)));
    }

    private static void RunFirstScenario(PhotinoApplication application, SynchronizationContext previousContext, RunResults results)
    {
        using var completion = new ManualResetEventSlim();
        var asyncLocal = new AsyncLocal<string?>();
        SynchronizationContext? startupContext = null;
        SynchronizationContext? afterYieldContext = null;
        SynchronizationContext? afterConfigureAwaitContext = null;
        int? startupThreadId = null;
        int? afterYieldThreadId = null;
        int? afterConfigureAwaitThreadId = null;
        var asyncLocalPreserved = false;
        var culturePreserved = false;
        var directPostWasAsynchronous = false;
        var directPostOnUiThread = false;
        var crossThreadSendOnUiThread = false;
        var crossThreadSendCallerDifferent = false;
        Exception? scenarioException = null;

        async Task RunAsync()
        {
            try
            {
                startupContext = SynchronizationContext.Current;
                startupThreadId = Environment.CurrentManagedThreadId;

                if (startupContext is not PhotinoSynchronizationContext)
                {
                    throw new InvalidOperationException(
                        $"Expected PhotinoSynchronizationContext in Startup, got {startupContext?.GetType().FullName ?? "<null>"}.");
                }

                asyncLocal.Value = "run-1";
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                CultureInfo.CurrentUICulture = new CultureInfo("de-DE");

                await Task.Yield();

                afterYieldThreadId = Environment.CurrentManagedThreadId;
                afterYieldContext = SynchronizationContext.Current;
                asyncLocalPreserved = asyncLocal.Value == "run-1";
                culturePreserved = CultureInfo.CurrentCulture.Name == "fr-FR" &&
                    CultureInfo.CurrentUICulture.Name == "de-DE";

                var directPostState = new DirectPostState(startupContext);
                startupContext!.Post(static state =>
                {
                    var post = (DirectPostState)state!;
                    post.Ran = true;
                    post.ThreadId = Environment.CurrentManagedThreadId;
                    post.OnUiThread = ReferenceEquals(SynchronizationContext.Current, post.ExpectedContext);
                    post.Completion.TrySetResult();
                }, directPostState);

                directPostWasAsynchronous = !directPostState.Completion.Task.IsCompleted;
                await directPostState.Completion.Task;
                directPostOnUiThread = directPostState.Ran &&
                    directPostState.OnUiThread &&
                    directPostState.ThreadId == startupThreadId;

                var crossThreadSendState = new CrossThreadSendState(startupContext);
                var sender = new Thread(() =>
                {
                    crossThreadSendState.CallerThreadId = Environment.CurrentManagedThreadId;

                    try
                    {
                        crossThreadSendState.ExpectedContext.Send(static state =>
                        {
                            var send = (CrossThreadSendState)state!;
                            send.Ran = true;
                            send.ThreadId = Environment.CurrentManagedThreadId;
                            send.OnUiThread = ReferenceEquals(SynchronizationContext.Current, send.ExpectedContext);
                            send.Completion.TrySetResult();
                        }, crossThreadSendState);
                    }
                    catch (Exception ex)
                    {
                        crossThreadSendState.Completion.TrySetException(ex);
                    }
                })
                {
                    IsBackground = true,
                };

                sender.Start();
                await crossThreadSendState.Completion.Task;
                sender.Join(s_completionTimeout);
                crossThreadSendOnUiThread = crossThreadSendState.Ran &&
                    crossThreadSendState.OnUiThread &&
                    crossThreadSendState.ThreadId == startupThreadId;
                crossThreadSendCallerDifferent = crossThreadSendState.CallerThreadId != startupThreadId;

                await Task.Delay(1).ConfigureAwait(false);

                afterConfigureAwaitThreadId = Environment.CurrentManagedThreadId;
                afterConfigureAwaitContext = SynchronizationContext.Current;
            }
            catch (Exception ex)
            {
                scenarioException = ex;
            }
            finally
            {
                application.Shutdown(scenarioException is null ? 0 : -1, force: true);
                completion.Set();
            }
        }

        void OnStartup(object? sender, EventArgs e)
        {
            if (SynchronizationContext.Current is not PhotinoSynchronizationContext)
            {
                scenarioException = new InvalidOperationException("SynchronizationContext.Current is not PhotinoSynchronizationContext in Startup.");
                application.Shutdown(-1, force: true);
                completion.Set();
                return;
            }

            _ = RunAsync();
        }

        application.Startup += OnStartup;
        using var watchdog = new Timer(
            static state => ((PhotinoApplication)state!).Shutdown(-2, force: true),
            application,
            s_timeout,
            Timeout.InfiniteTimeSpan);

        int exitCode = 0;
        try
        {
            exitCode = application.Run();
        }
        catch (Exception ex)
        {
            scenarioException ??= ex;
        }
        finally
        {
            application.Startup -= OnStartup;
        }

        if (!completion.Wait(s_completionTimeout))
            results.Failures.Add("First run async scenario did not complete.");

        results.FirstContext = startupContext;
        results.FirstStartupThreadId = startupThreadId ?? 0;
        results.FirstContextRestored = ReferenceEquals(SynchronizationContext.Current, previousContext);

        AddFailureIf(results, scenarioException is null, $"First run threw: {scenarioException}");
        AddFailureIf(results, exitCode == 0, $"First run returned exit code {exitCode}.");
        AddFailureIf(results, startupThreadId is not null, "First run did not execute a startup handler.");
        AddFailureIf(results, ReferenceEquals(startupContext, afterYieldContext), "SynchronizationContext.Current changed across await Task.Yield().");
        AddFailureIf(results, afterYieldThreadId == startupThreadId, $"await Task.Yield() moved the continuation from thread {startupThreadId} to {afterYieldThreadId}.");
        AddFailureIf(results, asyncLocalPreserved, "AsyncLocal<T> was not preserved across await Task.Yield().");
        AddFailureIf(results, culturePreserved, "CultureInfo.CurrentCulture/CurrentUICulture was not preserved across await Task.Yield().");
        AddFailureIf(results, directPostWasAsynchronous, "Post executed the callback synchronously.");
        AddFailureIf(results, directPostOnUiThread, "Post callback did not execute on the dispatcher thread with the run context.");
        AddFailureIf(results, crossThreadSendOnUiThread, "Background Send callback did not execute on the dispatcher thread with the run context.");
        AddFailureIf(results, crossThreadSendCallerDifferent, "Background Send did not originate from a different thread.");
        AddFailureIf(results, afterConfigureAwaitThreadId != startupThreadId, "ConfigureAwait(false) continuation unexpectedly stayed on the dispatcher thread.");
        AddFailureIf(results, !ReferenceEquals(afterConfigureAwaitContext, startupContext), "ConfigureAwait(false) continuation unexpectedly kept the Photino synchronization context.");
        AddFailureIf(results, results.FirstContextRestored, "The previous SynchronizationContext was not restored after the first Run().");
    }

    private static void RunSecondScenario(PhotinoApplication application, SynchronizationContext previousContext, RunResults results)
    {
        using var completion = new ManualResetEventSlim();
        var asyncLocal = new AsyncLocal<string?>();
        SynchronizationContext? secondContext = null;
        var stalePostRejected = false;
        var staleSendRejected = false;
        var staleCopyPostRejected = false;
        var secondContextWorked = false;
        var asyncLocalPreserved = false;
        Exception? scenarioException = null;

        async Task RunAsync()
        {
            try
            {
                secondContext = SynchronizationContext.Current;
                if (secondContext is not PhotinoSynchronizationContext)
                    throw new InvalidOperationException("The second run did not install PhotinoSynchronizationContext.");

                var firstContext = results.FirstContext;
                if (firstContext is null)
                    throw new InvalidOperationException("The first run context was not captured.");

                stalePostRejected = DispatcherTestHelpers.ThrowsInvalidOperation(() => firstContext.Post(static _ => { }, null));
                staleSendRejected = DispatcherTestHelpers.ThrowsInvalidOperation(() => firstContext.Send(static _ => { }, null));
                staleCopyPostRejected = DispatcherTestHelpers.ThrowsInvalidOperation(() => firstContext.CreateCopy().Post(static _ => { }, null));

                asyncLocal.Value = "run-2";
                await Task.Yield();

                secondContextWorked = ReferenceEquals(SynchronizationContext.Current, secondContext) &&
                    Environment.CurrentManagedThreadId == results.FirstStartupThreadId;
                asyncLocalPreserved = asyncLocal.Value == "run-2";
            }
            catch (Exception ex)
            {
                scenarioException = ex;
            }
            finally
            {
                application.Shutdown(scenarioException is null ? 0 : -1, force: true);
                completion.Set();
            }
        }

        void OnStartup(object? sender, EventArgs e) => _ = RunAsync();

        application.Startup += OnStartup;
        using var watchdog = new Timer(
            static state => ((PhotinoApplication)state!).Shutdown(-2, force: true),
            application,
            s_timeout,
            Timeout.InfiniteTimeSpan);

        int exitCode = 0;
        try
        {
            exitCode = application.Run();
        }
        catch (Exception ex)
        {
            scenarioException ??= ex;
        }
        finally
        {
            application.Startup -= OnStartup;
        }

        if (!completion.Wait(s_completionTimeout))
            results.Failures.Add("Second run async scenario did not complete.");

        results.SecondContext = secondContext;
        results.SecondContextRestored = ReferenceEquals(SynchronizationContext.Current, previousContext);

        AddFailureIf(results, scenarioException is null, $"Second run threw: {scenarioException}");
        AddFailureIf(results, exitCode == 0, $"Second run returned exit code {exitCode}.");
        AddFailureIf(results, !ReferenceEquals(results.FirstContext, results.SecondContext), "Repeated Run() reused the previous synchronization context.");
        AddFailureIf(results, stalePostRejected, "A stale context Post() was accepted during the second run.");
        AddFailureIf(results, staleSendRejected, "A stale context Send() was accepted during the second run.");
        AddFailureIf(results, staleCopyPostRejected, "A copy of a stale context was accepted during the second run.");
        AddFailureIf(results, secondContextWorked, "The second run lost UI-thread affinity after await Task.Yield().");
        AddFailureIf(results, asyncLocalPreserved, "AsyncLocal<T> was not preserved in the second run.");
        AddFailureIf(results, results.SecondContextRestored, "The previous SynchronizationContext was not restored after the second Run().");
    }

    private static void AddFailureIf(RunResults results, bool condition, string message)
    {
        if (!condition)
            results.Failures.Add(message);
    }

    private sealed class DirectPostState(SynchronizationContext expectedContext)
    {
        internal SynchronizationContext ExpectedContext => expectedContext;

        internal TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal bool Ran { get; set; }

        internal bool OnUiThread { get; set; }

        internal int ThreadId { get; set; }
    }

    private sealed class CrossThreadSendState(SynchronizationContext expectedContext)
    {
        internal SynchronizationContext ExpectedContext => expectedContext;

        internal TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal int CallerThreadId { get; set; }

        internal bool Ran { get; set; }

        internal bool OnUiThread { get; set; }

        internal int ThreadId { get; set; }
    }

    private sealed class RunResults
    {
        internal SynchronizationContext? FirstContext { get; set; }

        internal SynchronizationContext? SecondContext { get; set; }

        internal int FirstStartupThreadId { get; set; }

        internal bool FirstContextRestored { get; set; }

        internal bool SecondContextRestored { get; set; }

        internal List<string> Failures { get; } = [];
    }
}
