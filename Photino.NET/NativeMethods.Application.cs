using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

using static Photino.NET.NativeDelegates;

namespace Photino.NET;

/// <summary>
/// Native application exports and dispatcher marshaling helpers.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>
    /// Managed state for an exceptions-preserving synchronous <see cref="Action"/> invocation.
    /// </summary>
    private sealed class InvokeState
    {
        public required Action Callback;
        public Exception? Exception;
    }

    /// <summary>
    /// Managed state for an exceptions-preserving synchronous <see cref="SendOrPostCallback"/> invocation.
    /// </summary>
    private sealed class SendInvokeState
    {
        public required SendOrPostCallback Callback;
        public object? State;
        public Exception? Exception;
    }

    /// <summary>
    /// Managed state for an asynchronously posted callback and its optional discard handler.
    /// </summary>
    private sealed class PostInvokeState
    {
        public required SendOrPostCallback Callback;
        public object? State;
        public Action<Exception>? OnDiscard;
    }

    private static readonly InvokeStateCallback s_invokeCallback = OnInvoke;
    private static readonly InvokeStateCallback s_invokeStateCallback = OnInvokeState;
    private static readonly InvokeStateCallback s_postCallback = OnPost;
    private static readonly InvokeStateCallback s_postStateCallback = OnPostState;
    private static readonly ReleaseStateCallback s_releaseCallback = OnRelease;

    private static int s_invokeCount;
    private static int s_postCount;
    private static int s_totalInvocationCount;
    private static int s_rejectedInvocationCount;
    private static int s_discardedInvocationCount;

    /// <summary>
    /// Synchronous invocations waiting for the dispatcher thread.
    /// </summary>
    internal static int PendingInvokeCount => Volatile.Read(ref s_invokeCount);

    /// <summary>
    /// Asynchronous invocations queued or currently running.
    /// </summary>
    internal static int PendingPostCount => Volatile.Read(ref s_postCount);

    /// <summary>
    /// Invocations accepted by the dispatcher since startup.
    /// </summary>
    internal static int TotalInvocationCount => Volatile.Read(ref s_totalInvocationCount);

    /// <summary>
    /// Invocations rejected because scheduling failed.
    /// </summary>
    internal static int RejectedInvocationCount => Volatile.Read(ref s_rejectedInvocationCount);

    /// <summary>
    /// Accepted invocations released without running.
    /// </summary>
    internal static int DiscardedInvocationCount => Volatile.Read(ref s_discardedInvocationCount);

#pragma warning disable SYSLIB1054
    /// <summary>
    /// Runs the native application message loop with the supplied ABI parameters.
    /// </summary>
    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int PhotinoApplication_Run(ref PhotinoApplicationNativeParameters parameters);
#pragma warning restore SYSLIB1054

    /// <summary>
    /// Requests native application shutdown; <paramref name="force"/> bypasses cancellable shutdown handling.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void PhotinoApplication_Shutdown(int exitCode, byte force);

    /// <summary>
    /// Returns whether the native application loop is running.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_IsRunning();

    /// <summary>
    /// Returns whether native application shutdown has started.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_IsShuttingDown();

    /// <summary>
    /// Returns whether the calling thread has native dispatcher access without creating the application instance.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_CheckAccess();

    /// <summary>
    /// Returns whether the calling thread satisfies the native Run() thread requirement without creating the application instance.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_IsMainThread();

    /// <summary>
    /// Invokes a callback synchronously on the native dispatcher thread.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_Invoke(InvokeStateCallback callback, IntPtr state);

    /// <summary>
    /// Invokes a callback synchronously on the native dispatcher thread for one run generation.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_InvokePrepared(ulong runGeneration, InvokeStateCallback callback, IntPtr state);

    /// <summary>
    /// Queues a callback for asynchronous execution on the native dispatcher thread.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_BeginInvoke(InvokeStateCallback callback, ReleaseStateCallback release, IntPtr state);

    /// <summary>
    /// Queues a callback for a specific prepared or active run generation.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_BeginInvokePrepared(ulong runGeneration,
        InvokeStateCallback callback, ReleaseStateCallback release, IntPtr state);

    /// <summary>
    /// Opens the native preparing phase for a future run and returns its generation.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_PrepareRun(out ulong runGeneration);

    /// <summary>
    /// Aborts a preparing run generation and releases its queued callbacks.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_AbortPreparedRun(ulong runGeneration);

    /// <summary>
    /// Returns whether the native layer still considers the given run generation active.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_IsRunGenerationActive(ulong runGeneration);

    /// <summary>
    /// Writes the native window state pointers into the supplied buffer and returns their count.
    /// </summary>
    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_GetWindows(IntPtr states, out int count);

    #region Prepared-run helpers

    /// <summary>
    /// Calls the native prepared-run export.
    /// </summary>
    internal static bool PrepareRunNative(out ulong runGeneration)
    {
        return PhotinoApplication_PrepareRun(out runGeneration);
    }

    /// <summary>
    /// Calls the native abort-prepared-run export.
    /// </summary>
    internal static bool AbortPreparedRunNative(ulong runGeneration)
    {
        return PhotinoApplication_AbortPreparedRun(runGeneration);
    }

    /// <summary>
    /// Calls the native run-generation activity query.
    /// </summary>
    internal static bool IsRunGenerationActiveNative(ulong runGeneration)
    {
        return PhotinoApplication_IsRunGenerationActive(runGeneration);
    }

    #endregion

    #region Sync helpers

    /// <summary>
    /// Marshals a synchronous <see cref="Action"/> invocation and rethrows callback exceptions on the caller thread.
    /// </summary>
    internal static bool InvokeNative(Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var state = new InvokeState { Callback = callback };
        var handle = GCHandle.Alloc(state);

        bool result;

        Interlocked.Increment(ref s_invokeCount);
        try
        {
            result = PhotinoApplication_Invoke(s_invokeCallback, GCHandle.ToIntPtr(handle));
        }
        catch
        {
            Interlocked.Increment(ref s_rejectedInvocationCount);
            throw;
        }
        finally
        {
            Interlocked.Decrement(ref s_invokeCount);
            handle.Free();
        }

        if (!result)
            Interlocked.Increment(ref s_rejectedInvocationCount);
        else
            Interlocked.Increment(ref s_totalInvocationCount);

        if (state.Exception is not null)
            ExceptionDispatchInfo.Capture(state.Exception).Throw();

        return result;
    }

    /// <summary>
    /// Native callback that runs the synchronous <see cref="Action"/> and captures any exception.
    /// </summary>
    private static void OnInvoke(IntPtr value)
    {
        Debug.Assert(value != IntPtr.Zero);
        if (value == IntPtr.Zero)
            return;

        var handle = GCHandle.FromIntPtr(value);
        var state = (InvokeState)handle.Target!;

        try
        {
            state.Callback();
        }
        catch (Exception ex)
        {
            state.Exception = ex;
        }
    }

    /// <summary>
    /// Marshals a synchronous state callback invocation and rethrows callback exceptions on the caller thread.
    /// </summary>
    internal static bool InvokeNative(SendOrPostCallback callback, object? state)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var invokeState = new SendInvokeState
        {
            Callback = callback,
            State = state
        };

        var handle = GCHandle.Alloc(invokeState);

        bool result;

        Interlocked.Increment(ref s_invokeCount);
        try
        {
            result = PhotinoApplication_Invoke(s_invokeStateCallback, GCHandle.ToIntPtr(handle));
        }
        catch
        {
            Interlocked.Increment(ref s_rejectedInvocationCount);
            throw;
        }
        finally
        {
            Interlocked.Decrement(ref s_invokeCount);
            handle.Free();
        }

        if (!result)
            Interlocked.Increment(ref s_rejectedInvocationCount);
        else
            Interlocked.Increment(ref s_totalInvocationCount);

        if (invokeState.Exception is not null)
            ExceptionDispatchInfo.Capture(invokeState.Exception).Throw();

        return result;
    }

    /// <summary>
    /// Marshals a synchronous state callback invocation for a specific run generation and rethrows callback exceptions on the caller thread.
    /// </summary>
    internal static bool InvokePreparedNative(ulong runGeneration, SendOrPostCallback callback, object? state)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var invokeState = new SendInvokeState
        {
            Callback = callback,
            State = state
        };

        var handle = GCHandle.Alloc(invokeState);

        bool result;

        Interlocked.Increment(ref s_invokeCount);
        try
        {
            result = PhotinoApplication_InvokePrepared(runGeneration, s_invokeStateCallback, GCHandle.ToIntPtr(handle));
        }
        catch
        {
            Interlocked.Increment(ref s_rejectedInvocationCount);
            throw;
        }
        finally
        {
            Interlocked.Decrement(ref s_invokeCount);
            handle.Free();
        }

        if (!result)
            Interlocked.Increment(ref s_rejectedInvocationCount);
        else
            Interlocked.Increment(ref s_totalInvocationCount);

        if (invokeState.Exception is not null)
            ExceptionDispatchInfo.Capture(invokeState.Exception).Throw();

        return result;
    }

    /// <summary>
    /// Native callback that runs the synchronous state callback and captures any exception.
    /// </summary>
    private static void OnInvokeState(IntPtr value)
    {
        Debug.Assert(value != IntPtr.Zero);
        if (value == IntPtr.Zero)
            return;

        var handle = GCHandle.FromIntPtr(value);
        var state = (SendInvokeState)handle.Target!;

        try
        {
            state.Callback(state.State);
        }
        catch (Exception ex)
        {
            state.Exception = ex;
        }
    }

    #endregion

    #region Async helpers

    /// <summary>
    /// Queues an <see cref="Action"/> for asynchronous execution and updates dispatcher statistics.
    /// </summary>
    internal static bool BeginInvokeNative(Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var handle = GCHandle.Alloc(callback);
        Interlocked.Increment(ref s_postCount);
        try
        {
            if (PhotinoApplication_BeginInvoke(s_postCallback, s_releaseCallback, GCHandle.ToIntPtr(handle)))
            {
                Interlocked.Increment(ref s_totalInvocationCount);
                return true;
            }
            Interlocked.Increment(ref s_rejectedInvocationCount);
        }
        catch
        {
            Interlocked.Increment(ref s_rejectedInvocationCount);
            if (handle.IsAllocated)
            {
                Interlocked.Decrement(ref s_postCount);
                handle.Free();
            }
            throw;
        }

        if (handle.IsAllocated)
        {
            Interlocked.Decrement(ref s_postCount);
            handle.Free();
        }

        return false;
    }

    /// <summary>
    /// Native callback that runs a queued <see cref="Action"/> and reports unhandled exceptions.
    /// </summary>
    private static void OnPost(IntPtr state)
    {
        Debug.Assert(state != IntPtr.Zero);
        if (state == IntPtr.Zero)
            return;

        var handle = GCHandle.FromIntPtr(state);
        try
        {
            var callback = (Action)handle.Target!;
            callback();
        }
        catch (Exception ex)
        {
            OnDispatcherUnhandledException(ex);
        }
        finally
        {
            Interlocked.Decrement(ref s_postCount);
            handle.Free();
        }
    }

    /// <summary>
    /// Queues a state callback for a specific run generation and updates dispatcher statistics.
    /// </summary>
    internal static bool BeginInvokePreparedNative(ulong runGeneration, SendOrPostCallback callback, object? state)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var invokeState = new PostInvokeState
        {
            Callback = callback,
            State = state,
            OnDiscard = null
        };

        var handle = GCHandle.Alloc(invokeState);
        Interlocked.Increment(ref s_postCount);
        try
        {
            if (PhotinoApplication_BeginInvokePrepared(runGeneration, s_postStateCallback, s_releaseCallback, GCHandle.ToIntPtr(handle)))
            {
                Interlocked.Increment(ref s_totalInvocationCount);
                return true;
            }
            Interlocked.Increment(ref s_rejectedInvocationCount);
        }
        catch
        {
            Interlocked.Increment(ref s_rejectedInvocationCount);
            Interlocked.Decrement(ref s_postCount);
            handle.Free();
            throw;
        }

        Interlocked.Decrement(ref s_postCount);
        handle.Free();

        return false;
    }

    /// <summary>
    /// Queues a state callback for asynchronous execution and invokes the discard handler if it is released before running.
    /// </summary>
    internal static bool BeginInvokeNative(SendOrPostCallback callback, object? state, Action<Exception>? onDiscard)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var invokeState = new PostInvokeState
        {
            Callback = callback,
            State = state,
            OnDiscard = onDiscard
        };

        var handle = GCHandle.Alloc(invokeState);
        Interlocked.Increment(ref s_postCount);
        try
        {
            if (PhotinoApplication_BeginInvoke(s_postStateCallback, s_releaseCallback, GCHandle.ToIntPtr(handle)))
            {
                Interlocked.Increment(ref s_totalInvocationCount);
                return true;
            }
            Interlocked.Increment(ref s_rejectedInvocationCount);
        }
        catch
        {
            Interlocked.Increment(ref s_rejectedInvocationCount);
            Interlocked.Decrement(ref s_postCount);
            handle.Free();
            throw;
        }

        Interlocked.Decrement(ref s_postCount);
        handle.Free();

        return false;
    }

    /// <summary>
    /// Native callback that runs a queued state callback and reports unhandled exceptions.
    /// </summary>
    private static void OnPostState(IntPtr value)
    {
        Debug.Assert(value != IntPtr.Zero);
        if (value == IntPtr.Zero)
            return;

        var handle = GCHandle.FromIntPtr(value);
        try
        {
            var state = (PostInvokeState)handle.Target!;
            state.Callback(state.State);
        }
        catch (Exception ex)
        {
            OnDispatcherUnhandledException(ex);
        }
        finally
        {
            Interlocked.Decrement(ref s_postCount);
            handle.Free();
        }
    }

    /// <summary>
    /// Native release callback that frees a discarded entry and invokes its discard handler, if any.
    /// </summary>
    private static void OnRelease(IntPtr state)
    {
        Debug.Assert(state != IntPtr.Zero);
        if (state == IntPtr.Zero)
            return;

        var handle = GCHandle.FromIntPtr(state);
        object? target = handle.Target;

        Interlocked.Decrement(ref s_postCount);
        Interlocked.Increment(ref s_discardedInvocationCount);
        handle.Free();

        if (target is not PostInvokeState postInvokeState || postInvokeState.OnDiscard is null)
            return;

        try
        {
            postInvokeState.OnDiscard(CreateDiscardedException());
        }
        catch (Exception ex)
        {
            OnDispatcherUnhandledException(ex);
        }
    }

    /// <summary>
    /// Creates the exception passed to a discard handler when a queued callback is dropped.
    /// </summary>
    private static InvalidOperationException CreateDiscardedException()
    {
        return new InvalidOperationException("The dispatcher callback was discarded before it ran.");
    }

    /// <summary>
    /// Forwards an unhandled asynchronous callback exception to the current dispatcher.
    /// </summary>
    internal static void OnDispatcherUnhandledException(Exception ex)
    {
        try
        {
            PhotinoApplication.Current.Dispatcher.OnUnhandledException(ex);
        }
        catch (Exception handlerException)
        {
            var message = $"Exception during dispatcher exception handling: {handlerException}";
            Trace.WriteLine(message);
            Debug.Fail(message);
        }
    }

    #endregion
}