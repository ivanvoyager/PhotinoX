using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

using static Photino.NET.NativeMethods;

namespace Photino.NET;
/// <summary>
/// Represents a Photino application lifetime object.
/// </summary>
/// <remarks>
/// A <see cref="PhotinoApplication"/> owns the application-level lifetime, window tracking,
/// dispatcher access, shutdown behavior, and message-loop execution.
/// </remarks>
public sealed partial class PhotinoApplication
{
    private static readonly string s_defaultApplicationName = GetDefaultApplicationName();

    private PhotinoApplicationNativeParameters _startupParameters = new()
    {
        Size = Marshal.SizeOf<PhotinoApplicationNativeParameters>(),
        AbiVersion = PhotinoApplicationNativeParameters.NativeAbiVersion,

        Callbacks = new()
        {
            StartupHandler = static state => GetApplicationFromHandle(state).OnStartup(),
            ShutdownRequestedHandler = static (reason, state) => GetApplicationFromHandle(state).OnShutdownRequested(reason),
            ExitHandler = static (exitCode, state) => GetApplicationFromHandle(state).OnExit(exitCode),
            WindowCollectionChangedHandler = static (action, newItems, newItemsCount, oldItems, oldItemsCount, state) => GetApplicationFromHandle(state).Windows.OnCollectionChanged(action, newItems, newItemsCount, oldItems, oldItemsCount)
        },

        Options = new()
        {
            ApplicationName = s_defaultApplicationName,
            NotificationRegistrationId = s_defaultApplicationName,
            NotificationsEnabled = false
        },

        NotificationCallbacks = new()
        {
            NotificationActivatedHandler = static (notificationId, notificationState, state) => GetApplicationFromHandle(state).OnNotificationActivated(notificationId, notificationState),
            NotificationActionActivatedHandler = static (notificationId, actionIndex, notificationState, state) => GetApplicationFromHandle(state).OnNotificationActionActivated(notificationId, actionIndex, notificationState),
            NotificationInputActivatedHandler = static (notificationId, response, notificationState, state) => GetApplicationFromHandle(state).OnNotificationInputActivated(notificationId, response, notificationState),
            NotificationDismissedHandler = static (notificationId, reason, notificationState, state) => GetApplicationFromHandle(state).OnNotificationDismissed(notificationId, reason, notificationState),
            NotificationFailedHandler = static (notificationId, notificationState, state) => GetApplicationFromHandle(state).OnNotificationFailed(notificationId, notificationState)
        }
    };

    private static PhotinoApplication? s_current;
    private PhotinoWindow? _mainWindow;
    private int _isRunning;
    private Exception? _callbackException;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotinoApplication"/> class.
    /// </summary>
    public PhotinoApplication() : this(registerCurrent: true)
    {
    }

    private PhotinoApplication(bool registerCurrent)
    {
        if (registerCurrent && Volatile.Read(ref s_current) is not null)
            ThrowApplicationAlreadyCreated();

        Dispatcher = new PhotinoDispatcher();
        Windows = new PhotinoWindowCollection(this);

        // Publish the fully initialized instance atomically. The earlier check is only a fast path;
        // this check is required to handle concurrent application construction.
        if (registerCurrent && Interlocked.CompareExchange(ref s_current, this, null) is not null)
            ThrowApplicationAlreadyCreated();
    }

    /// <summary>
    /// Gets or sets the application display name used by application-level native services.
    /// </summary>
    /// <remarks>
    /// This value is passed to the native application layer when <see cref="Run(PhotinoWindow?)"/> starts.
    /// It cannot be changed after the application has started.
    /// When the value is left <see langword="null"/> or empty, the native layer uses the name of the running executable.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when setting the value after the application has started.
    /// </exception>
    public string? Name
    {
        get => _startupParameters.Options.ApplicationName;
        set
        {
            ThrowIfRunning();

            _startupParameters.Options.ApplicationName = value;
        }
    }

    /// <summary>
    /// Gets or sets the application icon path used by application-level native services.
    /// </summary>
    /// <remarks>
    /// This value is passed to the native application layer when <see cref="Run(PhotinoWindow?)"/> starts.
    /// It cannot be changed after the application has started.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when setting the value after the application has started.
    /// </exception>
    public string? IconPath
    {
        get => _startupParameters.Options.ApplicationIconPath;
        set
        {
            ThrowIfRunning();

            _startupParameters.Options.ApplicationIconPath = value;
        }
    }

    /// <summary>
    /// Occurs when an exception thrown by an asynchronous dispatcher callback is not handled by the callback path.
    /// </summary>
    /// <remarks>
    /// This event forwards dispatcher-level unhandled exception notifications.
    /// The supplied <see cref="UnhandledExceptionEventArgs"/> does not provide a handled flag.
    /// </remarks>
    public event UnhandledExceptionEventHandler? DispatcherUnhandledException
    {
        add => Dispatcher.UnhandledException += value;
        remove => Dispatcher.UnhandledException -= value;
    }

    /// <summary>
    /// Gets the current application instance.
    /// </summary>
    /// <remarks>
    /// The current application is created on first access if no application instance has been created explicitly.
    /// </remarks>
    public static PhotinoApplication Current
    {
        get
        {
            var current = Volatile.Read(ref s_current);
            if (current is not null)
                return current;

            var application = new PhotinoApplication(registerCurrent: false);
            current = Interlocked.CompareExchange(ref s_current, application, null);

            return current ?? application;
        }
    }

    /// <summary>
    /// Gets or sets the main application window.
    /// </summary>
    /// <remarks>
    /// The main window can be assigned explicitly or by passing a window to
    /// <see cref="Run(PhotinoWindow?)"/>. Assigning the property does not show the window.
    /// The value may be <c>null</c> when the application runs without a main window.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when setting the value from a non-dispatcher thread while the application is running,
    /// or while the application is shutting down.
    /// </exception>
    public PhotinoWindow? MainWindow
    {
        get => Volatile.Read(ref _mainWindow);
        set
        {
            if (IsRunning)
                Dispatcher.VerifyAccess();

            ThrowIfShuttingDown();
            Volatile.Write(ref _mainWindow, value);
        }
    }

    /// <summary>
    /// Gets the windows currently owned by the application.
    /// </summary>
    public PhotinoWindowCollection Windows { get; }

    /// <summary>
    /// Gets the dispatcher associated with the application UI thread.
    /// </summary>
    public PhotinoDispatcher Dispatcher { get; }

    /// <summary>
    /// Gets a value indicating whether the application is running or starting.
    /// </summary>
    public bool IsRunning => Volatile.Read(ref _isRunning) == 1;

    /// <summary>
    /// Gets or sets the shutdown mode for the application.
    /// </summary>
    /// <remarks>
    /// The shutdown mode controls whether the application exits when the main window closes,
    /// when the last window closes, or only when <see cref="Shutdown(int, bool)"/> is called explicitly.
    /// </remarks>
    /// <exception cref="InvalidEnumArgumentException">
    /// Thrown when setting an undefined <see cref="PhotinoShutdownMode"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when setting the value while the application is shutting down.
    /// </exception>
    public PhotinoShutdownMode ShutdownMode
    {
        get;
        set
        {
            ThrowIfInvalidShutdownMode(value);
            ThrowIfShuttingDown();
            field = value;
        }
    } = PhotinoShutdownMode.OnLastWindowClose;

    private static bool NativeIsRunning => PhotinoApplication_IsRunning();

    private static bool NativeIsShuttingDown => PhotinoApplication_IsShuttingDown();

    /// <summary>
    /// Gets a value indicating whether the native application is shutting down.
    /// </summary>
    public bool IsShuttingDown => IsRunning && NativeIsShuttingDown;

    /// <summary>
    /// Runs the application message loop.
    /// </summary>
    /// <param name="mainWindow">
    /// The main window to assign and show before the application starts.
    /// If <c>null</c>, the current <see cref="MainWindow"/> is not changed or shown.
    /// </param>
    /// <returns>
    /// The application exit code.
    /// </returns>
    /// <remarks>
    /// When <paramref name="mainWindow"/> is provided, it replaces the current
    /// <see cref="MainWindow"/> and is shown before the message loop starts.
    /// When it is <c>null</c>, the current main window is not changed or shown.
    /// The application continues running until its shutdown conditions are met or
    /// <see cref="Shutdown(int, bool)"/> is called.
    /// On Windows the native layer requires the calling thread to own a single-threaded apartment;
    /// the binding creates the apartment thread for you and never moves existing windows onto it.
    /// On macOS and Linux the calling thread must be the process main thread; calling this method
    /// from another thread throws an <see cref="InvalidOperationException"/> before native
    /// initialization.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the application is already running, when an initialised main window cannot be
    /// moved to the Windows STA thread, or when the method is called from a non-main thread on
    /// macOS or Linux.
    /// </exception>
    /// <exception cref="PhotinoWebView2RuntimeNotFoundException">
    /// Thrown on Windows when the WebView2 Runtime is unavailable and automatic installation is disabled or fails.
    /// </exception>
    public int Run(PhotinoWindow? mainWindow = null)
    {
        if (Interlocked.CompareExchange(ref _isRunning, 1, 0) == 1)
            ThrowApplicationAlreadyRunning();

        Interlocked.Exchange(ref _callbackException, null);
        try
        {
            VerifyMainThread();

            int exitCode;
            if (Platform.IsWindows && Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            {
                exitCode = RunOnStaThread(mainWindow);
            }
            else
            {
                exitCode = RunCore(mainWindow);
            }

            Exception? callbackException = Interlocked.Exchange(ref _callbackException, null);

            if (callbackException is not null)
                ExceptionDispatchInfo.Capture(callbackException).Throw();

            return exitCode;
        }
        finally
        {
            Interlocked.Exchange(ref _isRunning, 0);
        }
    }

    private int RunOnStaThread(PhotinoWindow? mainWindow)
    {
        if (mainWindow is not null && mainWindow.IsInitialized)
            ThrowNativeWindowCannotBeMovedToStaThread();

        var exitCode = 0;
        Exception? exception = null;

        var thread = new Thread(() =>
        {
            try
            {
                exitCode = RunCore(mainWindow);
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });
#pragma warning disable CA1416 // Only for Windows
        thread.SetApartmentState(ApartmentState.STA);
#pragma warning restore CA1416 // Only for Windows
        thread.IsBackground = false;
        thread.Start();
        thread.Join();

        if (exception is not null)
            ExceptionDispatchInfo.Capture(exception).Throw();

        return exitCode;
    }

    private int RunCore(PhotinoWindow? mainWindow)
    {
        Dispatcher.VerifyAccessToCreateWindow();

        if (!PrepareRunNative(out ulong runGeneration))
            ThrowPreparedRunRejected();

        var synchronizationContext = new PhotinoSynchronizationContext(Dispatcher, runGeneration);
        var previousSynchronizationContext = SynchronizationContext.Current;

        SynchronizationContext.SetSynchronizationContext(synchronizationContext);

        try
        {
            ApplyMainMenu();

            if (mainWindow is not null)
            {
                var previousMainWindow = MainWindow;

                // Startup bookkeeping, not a public mutation: the dispatcher thread is verified above,
                // and a shutdown in progress can only be the previous run's leftover state, which the
                // native run resets. The public setter's checks do not apply here.
                Volatile.Write(ref _mainWindow, mainWindow);

                try
                {
                    mainWindow.Show();
                }
                catch
                {
                    Volatile.Write(ref _mainWindow, previousMainWindow);
                    throw;
                }

                // The main window may be closed while it is being created (for example from a Created
                // handler). The implicit shutdown then happens before the native loop exists, so the
                // loop is not started when the shutdown mode says there is nothing to run; with
                // OnExplicitShutdown the application is expected to keep running without windows.
                if (mainWindow.IsClosed && !ShouldStartMainLoop())
                    return 0;
            }

            var handle = GCHandle.Alloc(this);
            _startupParameters.Callbacks.CallbackState = GCHandle.ToIntPtr(handle);

            Photino_SetMenuItemInvokedCallback(s_menuItemInvokedCallback, _startupParameters.Callbacks.CallbackState);
            try
            {
                return PhotinoApplication_Run(ref _startupParameters);
            }
            finally
            {
                Photino_SetMenuItemInvokedCallback(null, IntPtr.Zero);
                ClearNotificationStates();
                _startupParameters.Callbacks.CallbackState = IntPtr.Zero;
                handle.Free();
                Volatile.Write(ref _mainWindow, null);
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousSynchronizationContext);
            _ = AbortPreparedRunNative(runGeneration);
        }
    }

    internal static bool IsMainThread()
    {
        // Windows has no process-main-thread requirement: Run() can use an STA thread.
        return Platform.IsWindows || PhotinoApplication_IsMainThread();
    }

    internal static void VerifyMainThread()
    {
        if (!IsMainThread())
            ThrowRunRequiresMainThread();
    }

    /// <summary>
    /// Determines whether the event loop should be started when the main window was closed
    /// while it was being created, according to <see cref="ShutdownMode"/>.
    /// </summary>
    private bool ShouldStartMainLoop() => ShutdownMode switch
    {
        // The application is expected to keep running without windows until Shutdown() is called.
        PhotinoShutdownMode.OnExplicitShutdown => true,

        // The main window is gone: the implicit shutdown applies regardless of other windows.
        PhotinoShutdownMode.OnMainWindowClose => false,

        // Run only when another window is still open.
        _ => Windows.Count > 0,
    };

    /// <summary>
    /// Requests application shutdown.
    /// </summary>
    /// <param name="exitCode">
    /// The exit code returned by <see cref="Run(PhotinoWindow?)"/>.
    /// </param>
    /// <param name="force">
    /// <see langword="true"/> to bypass <see cref="ShutdownRequested"/>; otherwise, <see langword="false"/>
    /// to allow the shutdown request to be canceled.
    /// </param>
    /// <remarks>
    /// Unless <paramref name="force"/> is <see langword="true"/>, the request can be canceled by
    /// <see cref="ShutdownRequested"/> handlers.
    /// </remarks>
    public void Shutdown(int exitCode = 0, bool force = false)
    {
        PhotinoApplication_Shutdown(exitCode, force ? (byte)1 : (byte)0);
    }

    internal void OnWindowCreated(PhotinoWindow window, bool registered)
    {
        Debug.Assert(Dispatcher.CheckAccess(), "OnWindowCreated must be called on the application dispatcher thread.");

        if (registered)
        {
            Debug.Assert(Windows.Contains(window), "The registered native window is missing from the managed snapshot.");
            return;
        }

        Debug.Assert(!Windows.Contains(window), "The native window is already tracked by the managed snapshot.");
        Windows.Add(window);
    }

    internal void OnWindowClosed(PhotinoWindow window)
    {
        Debug.Assert(Dispatcher.CheckAccess(), "OnWindowClosed must be called on the application dispatcher thread.");

        // The managed snapshot owns an entry only while the native layer has not reported the
        // window as registered: that is the case for windows created before the application loop
        // starts, because Run installs the collection callback. Once the native add notification
        // was delivered, the matching remove notification keeps the snapshot in sync and the
        // assert below stays a real check instead of a tautology.
        if (!window.RegisteredNatively)
            Windows.Remove(window);

        Debug.Assert(!Windows.Contains(window), "Window closed that is not tracked by the application.");

        bool isMainWindow = ReferenceEquals(window, Volatile.Read(ref _mainWindow));
        if (isMainWindow)
            Volatile.Write(ref _mainWindow, null);

        // Nothing to shut down when the loop never started.
        if (!IsRunning)
            return;

        if (ShutdownMode == PhotinoShutdownMode.OnExplicitShutdown)
            return;

        if (ShutdownMode == PhotinoShutdownMode.OnMainWindowClose && isMainWindow)
        {
            Shutdown(force: true);
            return;
        }

        if (ShutdownMode == PhotinoShutdownMode.OnLastWindowClose && Windows.Count == 0)
            Shutdown(force: true);
    }

    private void CloseWindows()
    {
        var windowsToClose = Windows.ToArray();
        for (int i = windowsToClose.Length - 1; i >= 0; i--)
        {
            windowsToClose[i].InternalClose();
        }
    }

    private static string GetDefaultApplicationName()
    {
        var name = Assembly.GetEntryAssembly()?.GetName().Name;
        if (!string.IsNullOrWhiteSpace(name))
            return name;

        name = Process.GetCurrentProcess().ProcessName;
        if (!string.IsNullOrWhiteSpace(name))
            return name;

        return "PhotinoX";
    }

    internal void ResetCurrent()
    {
        Interlocked.CompareExchange(ref s_current, null, this);
    }
}
