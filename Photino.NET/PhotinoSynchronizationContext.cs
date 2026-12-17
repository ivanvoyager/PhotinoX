namespace Photino.NET;

/// <summary>
/// Provides a synchronization context that dispatches callbacks to the Photino application dispatcher thread.
/// </summary>
/// <remarks>
/// A context instance is bound to one native application run generation. Callbacks posted or sent
/// after that run has ended are rejected. The context is installed by <see cref="PhotinoApplication.Run(PhotinoWindow?)"/>
/// for the lifetime of the message loop and restores the previous context when the loop exits.
/// </remarks>
public sealed class PhotinoSynchronizationContext : SynchronizationContext
{
    /// <summary>
    /// The dispatcher used to execute callbacks on the UI thread.
    /// </summary>
    private readonly PhotinoDispatcher _dispatcher;

    /// <summary>
    /// Identifies the prepared application run this context belongs to.
    /// </summary>
    /// <remarks>
    /// <see cref="Post"/> forwards this value to the native prepared-dispatch entry, while
    /// <see cref="Send"/> validates it before inline execution or queues a generation-bound
    /// synchronous operation. Both accept work only while the matching run is preparing or active
    /// and not shutting down. This prevents continuations and sends captured during one
    /// <see cref="PhotinoApplication.Run(PhotinoWindow?)"/> from entering a later run, and lets
    /// the native layer release callbacks and unblock waiting sends when the run is aborted or
    /// shut down. <see cref="CreateCopy"/> preserves the same generation so a copied context also
    /// targets that original run instead of whichever run happens to be active later.
    /// <see cref="PhotinoApplication.RunCore"/> passes the nonzero generation returned by the
    /// native prepared-run call.
    /// </remarks>
    private readonly ulong _runGeneration;

    /// <summary>
    /// Initializes a synchronization context bound to the specified dispatcher and native run generation.
    /// </summary>
    /// <param name="dispatcher">The dispatcher used to execute callbacks on the UI thread.</param>
    /// <param name="runGeneration">
    /// The nonzero run generation returned by the native prepared-run entry for the run this context serves.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="dispatcher"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="runGeneration"/> is zero.
    /// </exception>
    /// <remarks>
    /// The generation is kept unchanged for the lifetime of the context and is reused by
    /// <see cref="CreateCopy"/>. <see cref="Post"/> and <see cref="Send"/> use it to bind
    /// asynchronous continuations and synchronous sends to one specific application run rather
    /// than to the dispatcher globally.
    /// </remarks>
    internal PhotinoSynchronizationContext(PhotinoDispatcher dispatcher, ulong runGeneration)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentOutOfRangeException.ThrowIfZero(runGeneration);

        _dispatcher = dispatcher;
        _runGeneration = runGeneration;
    }

    /// <summary>
    /// Asynchronously dispatches the callback to the application dispatcher thread for the current run.
    /// </summary>
    /// <param name="d">The callback to invoke.</param>
    /// <param name="state">The state passed to the callback.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="d"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the current run is shutting down or the context belongs to an ended run.
    /// </exception>
    public override void Post(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);

        if (!_dispatcher.PostPrepared(_runGeneration, d, state))
            throw PhotinoDispatcher.CreatePreparedFailedException();
    }

    /// <summary>
    /// Synchronously dispatches the callback to the application dispatcher thread for the current run.
    /// </summary>
    /// <param name="d">The callback to invoke.</param>
    /// <param name="state">The state passed to the callback.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="d"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the run generation is stale, shutdown is in progress, or the callback cannot be scheduled on the dispatcher thread.
    /// </exception>
    public override void Send(SendOrPostCallback d, object? state)
    {
        ArgumentNullException.ThrowIfNull(d);

        _dispatcher.SendPrepared(_runGeneration, d, state);
    }

    /// <summary>
    /// Creates a copy of the synchronization context bound to the same application run.
    /// </summary>
    /// <returns>A copy of the current synchronization context.</returns>
    public override SynchronizationContext CreateCopy()
    {
        return new PhotinoSynchronizationContext(_dispatcher, _runGeneration);
    }
}
