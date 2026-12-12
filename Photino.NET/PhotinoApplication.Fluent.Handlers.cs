namespace Photino.NET;

partial class PhotinoApplication
{
    /// <summary>
    /// Registers a handler for application startup.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterStartupHandler(EventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Startup += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application shutdown requests.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterShutdownRequestedHandler(EventHandler<ShutdownRequestedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ShutdownRequested += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application exit.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterExitHandler(EventHandler<ExitEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Exit += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for command items of the application and window menus.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// Roles such as <see cref="PhotinoMenuItemRole.Copy"/> are executed by the platform and do not reach the handler.
    /// </remarks>
    public PhotinoApplication RegisterMenuItemInvokedHandler(EventHandler<PhotinoMenuItemInvokedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        MenuItemInvoked += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application notification activation.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterNotificationActivatedHandler(EventHandler<NotificationActivatedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NotificationActivated += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application notification action activation.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterNotificationActionActivatedHandler(EventHandler<NotificationActionActivatedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NotificationActionActivated += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application notification input activation.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterNotificationInputActivatedHandler(EventHandler<NotificationInputActivatedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NotificationInputActivated += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application notification dismissal.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterNotificationDismissedHandler(EventHandler<NotificationDismissedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NotificationDismissed += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for application notification failure.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterNotificationFailedHandler(EventHandler<NotificationFailedEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NotificationFailed += handler;
        return this;
    }

    /// <summary>
    /// Registers a handler for dispatcher-level unhandled exceptions.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <returns>The current <see cref="PhotinoApplication"/> instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PhotinoApplication RegisterDispatcherUnhandledExceptionHandler(UnhandledExceptionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        DispatcherUnhandledException += handler;
        return this;
    }
}