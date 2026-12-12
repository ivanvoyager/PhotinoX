using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Photino.NET;

partial class PhotinoApplication
{
    /// <summary>
    /// Occurs before the native application message loop starts.
    /// </summary>
    public event EventHandler? Startup;

    /// <summary>
    /// Invokes registered handlers before the native application message loop starts.
    /// </summary>
    internal void OnStartup()
    {
        Debug.Assert(_notificationStates.IsEmpty);

        try
        {
            Startup?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            HandleLifecycleCallbackException(ex);
            Shutdown(-1, true);
        }
    }

    /// <summary>
    /// Occurs when application shutdown is requested.
    /// </summary>
    /// <remarks>
    /// Set <see cref="CancelEventArgs.Cancel"/> to <see langword="true"/> to cancel the shutdown request.
    /// On Windows, canceling a request with reason <see cref="PhotinoShutdownRequestReason.SessionLogoff"/>
    /// or <see cref="PhotinoShutdownRequestReason.SystemShutdown"/> may prevent the user session from ending.
    /// </remarks>
    public event EventHandler<ShutdownRequestedEventArgs>? ShutdownRequested;

    /// <summary>
    /// Invokes registered handlers when application shutdown is requested.
    /// </summary>
    /// <param name="reason">The reason for the shutdown request.</param>
    /// <returns>
    /// <c>1</c> to cancel shutdown; otherwise, <c>0</c>.
    /// </returns>
    internal byte OnShutdownRequested(PhotinoShutdownRequestReason reason)
    {
        var handler = ShutdownRequested;
        if (handler is null)
            return 0;
        // C++ expects a single byte (0 = allow shutdown, 1 = cancel shutdown)
        try
        {
            var args = new ShutdownRequestedEventArgs(reason);
            handler(this, args);
            return args.Cancel ? (byte)1 : (byte)0;
        }
        catch (Exception ex)
        {
            HandleLifecycleCallbackException(ex);
            return 0;
        }
    }

    /// <summary>
    /// Occurs after the native application message loop exits.
    /// </summary>
    /// <remarks>
    /// Handlers can change <see cref="ExitEventArgs.ApplicationExitCode"/> to alter the value returned by
    /// <see cref="Run(PhotinoWindow?)"/>.
    /// </remarks>
    public event EventHandler<ExitEventArgs>? Exit;

    /// <summary>
    /// Invokes registered handlers after the native application message loop exits.
    /// </summary>
    /// <param name="exitCode">The native application exit code.</param>
    /// <returns>The application exit code after registered handlers have run.</returns>
    internal int OnExit(int exitCode)
    {
        var handler = Exit;
        if (handler is null)
            return exitCode;

        try
        {
            var args = new ExitEventArgs(exitCode);
            handler(this, args);
            return args.ApplicationExitCode;
        }
        catch (Exception ex)
        {
            HandleLifecycleCallbackException(ex);
            return exitCode;
        }
    }

    /// <summary>
    /// Occurs when an application notification is activated.
    /// </summary>
    public event EventHandler<NotificationActivatedEventArgs>? NotificationActivated;

    /// <summary>
    /// Invokes registered handlers when an application notification is activated.
    /// </summary>
    /// <param name="notificationId">The application notification correlation identifier.</param>
    /// <param name="state">The notification state.</param>
    internal void OnNotificationActivated(int notificationId, IntPtr state)
    {
        InvokeNativeEvent(NotificationActivated, new NotificationActivatedEventArgs(notificationId, RemoveNotificationState(notificationId, state)));
    }

    /// <summary>
    /// Occurs when an application notification action is activated.
    /// </summary>
    public event EventHandler<NotificationActionActivatedEventArgs>? NotificationActionActivated;

    /// <summary>
    /// Invokes registered handlers when an application notification action is activated.
    /// </summary>
    /// <param name="notificationId">The application notification correlation identifier.</param>
    /// <param name="actionIndex">The activated action index.</param>
    /// <param name="state">The notification state.</param>
    internal void OnNotificationActionActivated(int notificationId, int actionIndex, IntPtr state)
    {
        InvokeNativeEvent(NotificationActionActivated, new NotificationActionActivatedEventArgs(notificationId, actionIndex, RemoveNotificationState(notificationId, state)));
    }

    /// <summary>
    /// Occurs when an application notification input response is activated.
    /// </summary>
    public event EventHandler<NotificationInputActivatedEventArgs>? NotificationInputActivated;

    /// <summary>
    /// Invokes registered handlers when an application notification input response is activated.
    /// </summary>
    /// <param name="notificationId">The application notification correlation identifier.</param>
    /// <param name="response">The notification input response.</param>
    /// <param name="state">The notification state.</param>
    internal void OnNotificationInputActivated(int notificationId, string response, IntPtr state)
    {
        InvokeNativeEvent(NotificationInputActivated, new NotificationInputActivatedEventArgs(notificationId, response, RemoveNotificationState(notificationId, state)));
    }

    /// <summary>
    /// Occurs when an application notification is dismissed.
    /// </summary>
    public event EventHandler<NotificationDismissedEventArgs>? NotificationDismissed;

    /// <summary>
    /// Invokes registered handlers when an application notification is dismissed.
    /// </summary>
    /// <param name="notificationId">The application notification correlation identifier.</param>
    /// <param name="reason">The notification dismissal reason.</param>
    /// <param name="state">The notification state.</param>
    internal void OnNotificationDismissed(int notificationId, NotificationDismissalReason reason, IntPtr state)
    {
        InvokeNativeEvent(NotificationDismissed, new NotificationDismissedEventArgs(notificationId, reason, RemoveNotificationState(notificationId, state)));
    }

    /// <summary>
    /// Occurs when an application notification fails.
    /// </summary>
    public event EventHandler<NotificationFailedEventArgs>? NotificationFailed;

    /// <summary>
    /// Invokes registered handlers when an application notification fails.
    /// </summary>
    /// <param name="notificationId">The application notification correlation identifier.</param>
    /// <param name="state">The notification state.</param>
    internal void OnNotificationFailed(int notificationId, IntPtr state)
    {
        InvokeNativeEvent(NotificationFailed, new NotificationFailedEventArgs(notificationId, RemoveNotificationState(notificationId, state)));
    }

    /// <summary>
    /// Occurs when a command item of the application or window menu is invoked.
    /// </summary>
    /// <remarks>
    /// Roles such as <see cref="PhotinoMenuItemRole.Copy"/> are executed by the platform and do not raise this event.
    /// </remarks>
    public event EventHandler<PhotinoMenuItemInvokedEventArgs>? MenuItemInvoked;

    /// <summary>
    /// Invokes registered handlers when a command item of the application or window menu is invoked.
    /// </summary>
    /// <param name="item">The invoked item of the menu tree that was applied when the command was raised.</param>
    /// <param name="window">The window whose menu produced the command, or <see langword="null"/> for the application menu.</param>
    internal void OnMenuItemInvoked(PhotinoMenuItem item, PhotinoWindow? window)
    {
        InvokeNativeEvent(MenuItemInvoked, new PhotinoMenuItemInvokedEventArgs(item, window));
    }

    // Invoke helpers

    private void InvokeNativeEvent<TEventArgs>(EventHandler<TEventArgs>? handler, TEventArgs args, [CallerMemberName] string? caller = null)
    {
        if (handler is null)
            return;

        try
        {
            handler(this, args);
        }
        catch (Exception ex)
        {
            HandleAsynchronousCallbackException(ex, caller);
        }
    }

    private void InvokeNativeEvent(EventHandler? handler, [CallerMemberName] string? caller = null)
    {
        if (handler is null)
            return;

        try
        {
            handler(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            HandleAsynchronousCallbackException(ex, caller);
        }
    }

    internal void HandleAsynchronousCallbackException(Exception exception, [CallerMemberName] string? caller = null)
    {
        try
        {
            Debug.Fail($"Unhandled exception in native callback '{caller}': {exception}");
            Dispatcher.OnUnhandledException(exception);
        }
        catch (Exception ex)
        {
            var message = $"Exception during dispatcher exception handling: {ex}";
            Trace.WriteLine(message);
            Debug.Fail(message);
        }
    }

    private void HandleLifecycleCallbackException(Exception exception)
    {
        Interlocked.CompareExchange(ref _callbackException, exception, null);
    }
}