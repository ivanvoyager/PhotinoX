using System.Runtime.CompilerServices;

namespace Photino.NET;

partial class PhotinoDispatcher
{
    private sealed class InvokeActionState<TState>(Action<TState> callback, TState state)
    {
        internal void Execute() => callback(state);
    }

    private sealed class InvokeFuncState<TResult>(Func<TResult> callback)
    {
        internal TResult Result { get; private set; } = default!;

        internal void Execute() => Result = callback();
    }

    private sealed class InvokeFuncState<TState, TResult>(Func<TState, TResult> callback, TState state)
    {
        internal TResult Result { get; private set; } = default!;

        internal void Execute() => Result = callback(state);
    }

    private sealed class InvokeAsyncActionState(Action callback, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (state, token) => ((TaskCompletionSource)state!).TrySetCanceled(token),
                Completion);
        }

        internal void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                callback();
                Completion.TrySetResult();
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncState(SendOrPostCallback callback, object? state, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource)value!).TrySetCanceled(token),
                Completion);
        }

        internal void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                callback(state);
                Completion.TrySetResult();
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncActionState<TState>(Action<TState> callback, TState state, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource)value!).TrySetCanceled(token),
                Completion);
        }

        internal void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                callback(state);
                Completion.TrySetResult();
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncFuncState<TResult>(Func<TResult> callback, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource<TResult> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource<TResult>)value!).TrySetCanceled(token),
                Completion);
        }

        internal void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                TResult result = callback();
                Completion.TrySetResult(result);
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncFuncState<TState, TResult>(Func<TState, TResult> callback, TState state, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource<TResult> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource<TResult>)value!).TrySetCanceled(token),
                Completion);
        }

        internal void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                TResult result = callback(state);
                Completion.TrySetResult(result);
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncValueTaskState(Func<CancellationToken, ValueTask> callback, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource)value!).TrySetCanceled(token),
                Completion);
        }

        internal async void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                await callback(cancellationToken).ConfigureAwait(false);
                Completion.TrySetResult();
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncValueTaskState<TState>(Func<TState, CancellationToken, ValueTask> callback, TState state, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource)value!).TrySetCanceled(token),
                Completion);
        }

        internal async void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                await callback(state, cancellationToken).ConfigureAwait(false);
                Completion.TrySetResult();
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncValueTaskResultState<TResult>(Func<CancellationToken, ValueTask<TResult>> callback, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource<TResult> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource<TResult>)value!).TrySetCanceled(token),
                Completion);
        }

        internal async void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                TResult result = await callback(cancellationToken).ConfigureAwait(false);
                Completion.TrySetResult(result);
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }

    private sealed class InvokeAsyncValueTaskResultState<TState, TResult>(Func<TState, CancellationToken, ValueTask<TResult>> callback, TState state, CancellationToken cancellationToken)
    {
        internal readonly TaskCompletionSource<TResult> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationTokenRegistration _cancellationRegistration;

        internal void RegisterCancellation()
        {
            if (!cancellationToken.CanBeCanceled)
                return;

            _cancellationRegistration = cancellationToken.UnsafeRegister(
                static (value, token) => ((TaskCompletionSource<TResult>)value!).TrySetCanceled(token),
                Completion);
        }

        internal async void Execute()
        {
            _cancellationRegistration.Dispose();

            if (Completion.Task.IsCompleted || Completion.TrySetCanceledIfRequested(cancellationToken))
                return;

            try
            {
                TResult result = await callback(state, cancellationToken).ConfigureAwait(false);
                Completion.TrySetResult(result);
            }
            catch (OperationCanceledException ex) when (ex.IsCancellationRequested(cancellationToken))
            {
                Completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                Completion.TrySetException(ex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Fail(Exception exception)
        {
            _cancellationRegistration.Dispose();
            Completion.TrySetException(exception);
        }
    }
}
