using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

using static Photino.NET.NativeDelegates;

namespace Photino.NET;

internal static partial class NativeMethods
{
    private sealed class InvokeState
    {
        public required Action Callback;
        public Exception? Exception;
    }

    private sealed class SendInvokeState
    {
        public required SendOrPostCallback Callback;
        public object? State;
        public Exception? Exception;
    }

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

    internal static int PendingInvokeCount => Volatile.Read(ref s_invokeCount);
    internal static int PendingPostCount => Volatile.Read(ref s_postCount);
    internal static int TotalInvocationCount => Volatile.Read(ref s_totalInvocationCount);
    internal static int RejectedInvocationCount => Volatile.Read(ref s_rejectedInvocationCount);
    internal static int DiscardedInvocationCount => Volatile.Read(ref s_discardedInvocationCount);

#pragma warning disable SYSLIB1054
    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int PhotinoApplication_Run(ref PhotinoApplicationNativeParameters parameters);
#pragma warning restore SYSLIB1054

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial void PhotinoApplication_Shutdown(int exitCode, byte force);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_IsRunning();

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_IsShuttingDown();

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool PhotinoApplication_CheckAccess();

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_Invoke(InvokeStateCallback callback, IntPtr state);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_BeginInvoke(InvokeStateCallback callback, ReleaseStateCallback release, IntPtr state);

    [LibraryImport(DLL_NAME)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool PhotinoApplication_GetWindows(IntPtr states, out int count);

    #region Sync helpers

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

    private static InvalidOperationException CreateDiscardedException()
    {
        return new InvalidOperationException("The dispatcher callback was discarded before it ran.");
    }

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