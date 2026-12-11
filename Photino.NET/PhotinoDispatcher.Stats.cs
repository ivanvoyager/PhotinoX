namespace Photino.NET;

partial class PhotinoDispatcher
{
    /// <summary>
    /// Gets the number of synchronous invocations waiting for the dispatcher thread right now.
    /// </summary>
    public int PendingInvokeCount => NativeMethods.PendingInvokeCount;

    /// <summary>
    /// Gets the number of asynchronous invocations queued or running right now.
    /// </summary>
    public int PendingPostCount => NativeMethods.PendingPostCount;

    /// <summary>
    /// Gets the number of invocations the dispatcher accepted since startup.
    /// </summary>
    public int TotalInvocationCount => NativeMethods.TotalInvocationCount;

    /// <summary>
    /// Gets the number of invocations the dispatcher refused because it could not accept them.
    /// </summary>
    public int RejectedInvocationCount => NativeMethods.RejectedInvocationCount;

    /// <summary>
    /// Gets the number of accepted invocations dropped when the application stopped.
    /// </summary>
    public int DiscardedInvocationCount => NativeMethods.DiscardedInvocationCount;
}
