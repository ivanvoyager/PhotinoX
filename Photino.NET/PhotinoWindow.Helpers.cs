using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Photino.NET;

partial class PhotinoWindow
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfCreating([CallerMemberName] string? callerName = null)
    {
        if (_isCreating)
            ThrowWindowIsBeingCreated(callerName);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfInitializedForCall([CallerMemberName] string? callerName = null)
    {
        if (_nativeInstance != IntPtr.Zero)
            ThrowWindowAlreadyInitializedForCall(callerName);
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowMustBeCreatedOnStaThread()
    {
        throw new InvalidOperationException("A Photino window must be created on an STA thread on Windows.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowMustBeInitializedOnMainThread()
    {
        var platformName = Platform.IsMacOS ? "macOS" : "Linux";

        throw new InvalidOperationException(
            $"A Photino window must be initialized on the main thread on {platformName}.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWebView2RuntimeNotFound()
    {
        throw new PhotinoWebView2RuntimeNotFoundException();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfClosedOrNotInitialized([CallerMemberName] string? callerName = null)
    {
        ThrowIfClosed(callerName);
        ThrowIfNotInitialized(callerName);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfClosed([CallerMemberName] string? callerName = null)
    {
        if (IsClosed)
            ThrowWindowAlreadyClosed(callerName);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfNotInitialized([CallerMemberName] string? callerName = null)
    {
        if (_nativeInstance == IntPtr.Zero)
            ThrowWindowNotInitialized(callerName);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfClosedOrInitialized([CallerMemberName] string? memberName = null)
    {
        ThrowIfClosed(memberName);

        if (_nativeInstance != IntPtr.Zero)
            ThrowWindowAlreadyInitialized(memberName);
    }

    private static void ThrowIfNotValidWindowState(PhotinoWindowState state)
    {
        if (!Enum.IsDefined(state))
            throw new ArgumentOutOfRangeException(nameof(state), state, "Invalid window state.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowIsBeingCreated(string? callerName)
    {
        throw new InvalidOperationException($"{callerName} cannot be called while the native window is being created.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowAlreadyInitializedForCall(string? callerName)
    {
        throw new InvalidOperationException($"{callerName} cannot continue because the native window has already been initialized.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowAlreadyClosed(string? callerName)
    {
        throw new InvalidOperationException($"{callerName} cannot be called after the Photino window has been closed.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowNotInitialized(string? callerName)
    {
        throw new InvalidOperationException($"{callerName} cannot be called until after the Photino window is initialized.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowAlreadyInitialized(string? memberName)
    {
        throw new InvalidOperationException($"{memberName} can only be set before the Photino window is initialized.");
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowWindowMenuRejected()
    {
        throw new InvalidOperationException("The native layer rejected the window menu.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static PhotinoWindow GetWindowFromHandle(IntPtr handle)
    {
        Debug.Assert(handle != IntPtr.Zero, "The native window handle is invalid.");
        var gcHandle = GCHandle.FromIntPtr(handle);
        Debug.Assert(gcHandle is { IsAllocated: true, Target: PhotinoWindow }, "The native window handle does not reference a valid GCHandle instance.");
        return (PhotinoWindow)gcHandle.Target!;
    }
}
