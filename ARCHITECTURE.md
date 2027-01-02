# PhotinoX architecture

This document describes the managed architecture of PhotinoX for contributors and advanced users. For the quick comparison with Photino.NET, install instructions and samples see the [README](README.md).

## Goals

- Provide a lightweight managed desktop application framework over OS-native WebViews without bundling a browser runtime.
- Grow the managed layer beyond a thin window wrapper into a coherent application model: explicit application lifetime, centralized UI-thread dispatching and a run-bound `PhotinoSynchronizationContext`, window collection, menus, notifications, dialogs and runtime diagnostics.
- Keep `PhotinoX` as the low-level native-first application, dispatcher and window API; the higher-level composition layer — services, configuration, logging, environment paths, initialization services and reusable window settings — belongs to `PhotinoX.App`.
- Keep a native-first boundary to `PhotinoX.Native` while exposing consistent cross-platform behavior and predictable typed APIs.
- Make window lifecycle, threading, shutdown and failure reporting safe and predictable, including pre-run queueing and WebView attach failures.

## Layers

The core model is native-first: `PhotinoX.Native` owns the platform windowing and WebView integration, while the .NET layer exposes that native runtime through `PhotinoApplication`, `PhotinoDispatcher`, `PhotinoSynchronizationContext`, and `PhotinoWindow`.

```text
PhotinoX managed API
    ↓
PhotinoApplication / PhotinoDispatcher / PhotinoSynchronizationContext / PhotinoWindow
    ↓
PhotinoX.Native
    ↓
OS-native WebView
    ├── Windows: WebView2
    ├── macOS: WKWebView
    └── Linux: WebKitGTK 4.1
```

## Application model

`PhotinoApplication` is the explicit application lifetime object. Window creation, shutdown behavior, and UI-thread dispatching are coordinated through the application and its dispatcher instead of implicit global state. The application owns the message loop; all open windows share it and the dispatcher, so opening another window never starts or transfers a second loop. The native application tracks open windows as the source of truth, while `MainWindow` and the observable `Windows` collection expose the synchronized managed application state.

### Startup

`Run(mainWindow)` validates the main-thread/STA requirements, prepares the run, applies the application menu, assigns and shows `mainWindow`, and starts the native application loop. The native layer invokes `Startup` after platform initialization and before the message loop starts; handlers run on the dispatcher thread with the UI `SynchronizationContext` installed. Windows created before `Run` or during `Startup` are already tracked in `Windows`. An exception from a `Startup` handler is captured, requests forced shutdown with exit code `-1`, and is rethrown by `Run` after the loop exits.

### Shutdown

`PhotinoShutdownMode` controls what ends the loop: `OnLastWindowClose` (default) exits when the last tracked window closes, `OnMainWindowClose` exits when `MainWindow` closes, and `OnExplicitShutdown` keeps the loop alive without windows until `Shutdown(...)` is called. Implicit window-close shutdowns bypass `ShutdownRequested`; an explicit `Shutdown(exitCode = 0, force = false)` request is raised through `ShutdownRequested` unless `force` is `true`. `ShutdownRequestedEventArgs.Reason` identifies application requests, Windows session logoff, Windows system shutdown/restart, or an unknown platform shutdown source. Canceling Windows session shutdown requests may prevent logoff or system shutdown. A shutdown requested before `Run` is stored and honored by the next run after startup callbacks and the windows they create have run.

`IsRunning` reports whether the application is running or starting, and `IsShuttingDown` reports an in-progress shutdown while running. During shutdown, dispatcher scheduling rejects new work and releases or discards queued work as described in [Threading and synchronization](#threading-and-synchronization).

### Exit

After the native message loop exits, the native layer invokes `Exit` on the dispatcher thread and then performs final cleanup. `ExitEventArgs.ApplicationExitCode` can change the value returned by `Run`; exceptions thrown by lifecycle callbacks are captured and rethrown by `Run` after the loop exits. `Run` then restores the previous synchronization context and clears the main window before returning.

### Notifications

`PhotinoApplication` owns native notification integration. Notifications are shown through the application surface instead of individual windows, with enable/disable state, optional user state, and notification events for activation, action activation, input activation, dismissal, and asynchronous failure.

Notifications are disabled by default. `NotificationsEnabled` set before `Run` is stored as startup configuration; while the application is running, setting it updates the native state through the dispatcher. `NotificationRegistrationId` can only be changed before `Run`. `ShowNotification` requires a running application that is not shutting down and throws otherwise; an empty or whitespace `iconPath` falls back to the application icon path.

`ShowNotification(...)` returns a positive notification identifier when the request is accepted. It returns `0` when the notification is skipped by policy or application state, `-1` for invalid or untracked requests, `-2` when native notification backend initialization fails, and `-3` when native notification display fails synchronously. An accepted notification gets a new positive correlation identifier; optional `state` is tracked until the first notification event for that identifier and is passed back in the event arguments. If the native request fails synchronously (`<= 0`), the tracked state is released immediately.

The notification event lifecycle:

- `NotificationActivated` — the user activated the notification itself.
- `NotificationActionActivated` — the user activated a notification action; `ActionIndex` identifies the action.
- `NotificationInputActivated` — the user submitted text input; `Response` contains the response.
- `NotificationDismissed` — the notification was dismissed; `Reason` is `Unknown`, `UserCanceled`, `ApplicationHidden` or `TimedOut`.
- `NotificationFailed` — native display failed asynchronously after the request had been accepted.

Events are dispatched on the application dispatcher thread. A notification normally produces one outcome event; the first event consumes its tracked state defensively, so a backend that reports more than one callback for the same identifier gets `null` state after the first. Exceptions from notification handlers are reported through the dispatcher unhandled-exception path (`DispatcherUnhandledException`), and remaining notification states are released when the run ends.

### Runtime diagnostics

`PhotinoApplication.GetRuntimeInfo()` exposes runtime diagnostics for the current application process, including OS, .NET, PhotinoX native version, WebView engine, WebView runtime version, and platform-specific runtime details. See [Samples/RuntimeDiagnostics](https://github.com/ivanvoyager/PhotinoX/tree/master/Samples/RuntimeDiagnostics) for a minimal diagnostics sample.

## Threading and synchronization

### Main UI thread invariant

Native OS message loops and WebView objects have thread affinity. On Windows, Win32 message queues, WebView2 controllers and window objects live on one STA thread; on macOS, AppKit and WKWebView objects must be used on the main thread; on Linux, GTK and WebKitGTK objects are bound to the thread running the GLib main context. Window creation, WebView attachment, event delivery and every native window or WebView mutation must happen on that dispatcher thread. The managed wrappers honor this invariant by marshaling native-backed window and application operations internally, so ordinary application code does not have to schedule a dispatcher invocation itself; see [Cross-thread window and application API access](#cross-thread-window-and-application-api-access).

The first native window creation binds `PhotinoDispatcher` to the current managed thread, and subsequent windows must be created on the same thread. `PhotinoApplication.Run()` runs on the process main thread on macOS and Linux and throws `InvalidOperationException` before native initialization when called from another thread. On Windows, `Run()` automatically runs native window initialization and the message loop on an STA thread when the calling thread is not already an STA thread; an already initialized main window cannot be moved to that thread. `PhotinoWindow.Show()` and `PhotinoWindow.Initialize()` keep the same requirement when called outside `Run()`: the process main thread on macOS and Linux, or an STA thread on Windows.

### async/await and PhotinoSynchronizationContext

In .NET, `await` captures `SynchronizationContext.Current`. When no synchronization context is installed, the continuation is scheduled through the captured `TaskScheduler` and can resume on a `ThreadPool` thread. Before `PhotinoSynchronizationContext`, an async handler started from a Photino callback could therefore continue on the ThreadPool after its first `await`, losing the UI synchronization context; ordinary window and application members still worked because they marshal internally, but code that relied on the callback thread or on UI-thread-only operations did not.

`PhotinoApplication.Run()` installs a `PhotinoSynchronizationContext` on the dispatcher thread for the duration of the run and restores the previous context when the run exits. `await` captures that context, so when an awaited operation completes asynchronously, its continuation inside `Startup`, window, menu and dispatcher callbacks is posted back to the dispatcher thread instead of the ThreadPool, and callback code sees the UI synchronization context as current. `ConfigureAwait(false)` disables synchronization-context capture for that `await`; it does not guarantee execution on a background thread (an already completed await can continue synchronously on the current thread). Regardless of where the continuation runs, ordinary window and application members still marshal to the dispatcher internally. Manual marshaling is required only for work that assumes the UI thread without marshaling: raw native handle or WebView access, multi-call sequences that must be atomic, and APIs documented as dispatcher-only.

The context is bound to the current run generation: `Post` and `Send` are accepted only during startup preparation and while that run is active, and throw `InvalidOperationException` once shutdown begins or after the run has ended. `Post` queues asynchronously; `Send` executes inline on the dispatcher thread or queues a generation-bound synchronous wait from another thread. `CreateCopy()` preserves the same run generation, so a captured copy targets the original run rather than a later one.

The public `PhotinoDispatcher` and `PhotinoSynchronizationContext` share the same native dispatch queue but have different lifetime contracts. The dispatcher is application-bound: each call targets whatever run is current when it is scheduled, so the same dispatcher can be used across a later run if the application is restarted. The synchronization context is run-bound: it captures a specific run generation, so continuations originating from an earlier run cannot be delivered into a later one. Prepared dispatch additionally allows the context to queue continuations during the preparing phase before the native run enters its running state. Public dispatcher scheduling retains the existing running-state requirement (see [Cross-thread window and application API access](#cross-thread-window-and-application-api-access)).

### Cross-thread window and application API access

**A framework-specific convenience.** Unlike WPF, WinForms, Avalonia, .NET MAUI and WinUI 3 — where UI objects are thread-affine and touching them from a background thread normally fails or requires `Dispatcher.Invoke`, `Control.Invoke`, `Dispatcher.UIThread`, `MainThread` or `DispatcherQueue` marshaling — most `PhotinoWindow` operations after native window initialization, and running-time `PhotinoApplication` operations, can be called from any thread because native access is marshaled internally. This behavior is inherited from Photino.NET: all native-backed `PhotinoWindow` operations after initialization — properties, setters, navigation, Web messages, dialogs, menus, chromeless drag/resize and runtime browser settings — marshal through `PhotinoDispatcher` internally, running inline when the caller is already on the dispatcher thread and synchronously moving the call to the dispatcher thread otherwise. `PhotinoApplication` marshals its running-time native operations the same way (`NotificationsEnabled`, `ShowNotification`, the `MainMenu` setter). Background code can therefore read or set `Size`, `Location`, `Title`, `WindowState`, `IsVisible`, call `Hide()`, `Close()`, `Activate()`, send Web messages, show dialogs, assign menus and show notifications without preparing a manual marshal call; first-time `Initialize()`/`Show()` creation keeps the main-thread requirement described below. Native work still executes on the dispatcher thread; the wrapper only removes the need for the caller to schedule it. Event handlers are raised on the dispatcher thread.

The convenience has limits:

- Each public call is marshaled independently, so a sequence of calls is not atomic. A read-modify-write such as `window.Width = window.Width + 1`, or a group of related property updates, can be interleaved with the UI thread or another caller. Use `Dispatcher.Invoke` or `Dispatcher.InvokeAsync` for multi-step updates that must execute as one unit. Wrapping a single call such as `window.Invoke(window.Close)` or `Dispatcher.Invoke(window.Close)` is redundant — the member already marshals to the dispatcher and executes inline there. Reserve `Invoke`/`InvokeAsync` for a multi-call unit, a dispatcher-only member such as `MainWindow`, or raw native handle/WebView access.
- Members that do not call into native code — startup-only configuration, plain cached state and event subscriptions — are ordinary managed state and are not marshaled. Event add/remove uses compiler-generated CAS. Configure startup values before `Initialize()` or `Run()` on the thread that will create the window or run the application. Public dispatcher scheduling is rejected until the native run enters its running state during `Run()`: `BeginInvoke`/`Post` return `false`, and `Invoke` throws when it cannot run inline (on the thread already bound as the dispatcher thread `CheckAccess()` is `true` and `Invoke`/`TryInvoke` run inline). `PhotinoSynchronizationContext` is separate: it is installed before the native loop starts and accepts `Post`/`Send` during startup preparation while that run is active (see [async/await and PhotinoSynchronizationContext](#asyncawait-and-photinosynchronizationcontext)). Concurrent mutation of plain state needs external synchronization or a dispatcher call.
- `PhotinoApplication.MainWindow` is dispatcher-only while the application is running: it is lifecycle state read by close and shutdown handling on the dispatcher thread, so its setter calls `Dispatcher.VerifyAccess()` and throws from another thread instead of marshaling. Assign it before `Run()`, from a lifecycle callback, or through `Dispatcher.Invoke`/`InvokeAsync`. `PhotinoApplication.Shutdown`, `IsRunning`, `IsShuttingDown`, the `Windows` collection, the static WebView2 helpers and runtime diagnostics do not require the dispatcher.
- Thread setup still has hard requirements. On macOS and Linux, `Run()` must be called on the process main thread; on Windows, it automatically uses an STA thread when necessary. First-time `Initialize()`/`Show()` window creation must happen on the process main thread on macOS and Linux, or on an STA thread on Windows, and binds the dispatcher thread. `WindowHandle` is retrieved through the dispatcher, but consuming the returned native handle or WebView pointer must still follow platform UI-thread rules.

### Marshaling from background threads

Use `PhotinoApplication.Dispatcher` to move work to the UI thread. Background threads do not have an ambient UI synchronization context. Ordinary window and application members marshal internally as described above, so an explicit dispatcher call is needed only for work that must be atomic, for APIs that require dispatcher access, or for direct use of raw native handles:

- `CheckAccess()` reports whether the current thread is the dispatcher thread; `VerifyAccess()` throws when it is not.
- `Invoke(...)` executes synchronously on the dispatcher thread and throws when scheduling fails; `TryInvoke(...)` returns `false` instead.
- `BeginInvoke(...)` queues work asynchronously and reports scheduling success as `bool`; `Post(...)` does the same for `SendOrPostCallback`.
- `InvokeAsync(...)` and `PostAsync(...)` return a `Task` that completes when the callback completes, is canceled, or faults if scheduling fails or the work is discarded during shutdown. Cancellation-aware overloads accept `CancellationToken`, and state-based overloads avoid closure captures.
- Exceptions thrown by queued callbacks are reported through the dispatcher unhandled-exception path (`PhotinoApplication.DispatcherUnhandledException`), while task-based operations surface failures on their returned tasks.

**Dispatch ordering.** Synchronous (`Invoke`/`Send`) and asynchronous (`BeginInvoke`/`Post`) operations share the same native FIFO queue. Synchronous operations do not have priority over previously queued asynchronous operations; they wait for their turn in the queue. FIFO ordering applies to queued operations, while calls made on the dispatcher thread may execute inline. The queue does not provide priority-based scheduling.

### Dispatcher telemetry

`PendingInvokeCount` and `PendingPostCount` show how many synchronous invocations wait for the dispatcher thread and how many asynchronous invocations are queued or running; a value that stays above zero indicates a busy or blocked UI thread. `TotalInvocationCount` counts accepted invocations since startup. `RejectedInvocationCount` counts scheduling failures, typically calls made before the application starts or while it is shutting down, and `DiscardedInvocationCount` counts accepted invocations dropped during shutdown.

## Performance and allocations

The managed layer is allocation-conscious on dispatch hot paths.

- Dispatcher overloads with `TState` pass caller state by value and pair it with static callbacks, avoiding compiler closure allocations. When the caller is already on the dispatcher thread, `Invoke`/`TryInvoke`/`Send` execute inline without scheduling or allocating dispatch state. Native-backed `PhotinoWindow` getters, setters and fluent methods use this pattern, so their dispatcher path adds no closure or dispatch wrapper on the UI thread.
- From a background thread, crossing the native boundary still requires a managed state object and a `GCHandle` to keep the callback alive until the message loop runs it. That is the interop lifetime cost; state overloads remove only the closure allocation. `PhotinoSynchronizationContext` delegates directly to the prepared dispatcher entries and keeps no queue of its own. `Task`-returning async APIs allocate task state only where the contract requires a `Task`.
- Logging uses an interpolated string handler: when `LogVerbosity` disables logging, format arguments are not formatted into a string. Optional notification user state allocates and tracks a `GCHandle` only when `state` is non-null. Linux chromeless region lists rent native struct arrays from `ArrayPool<T>`.
- Native callbacks are held in static delegates instead of being allocated per callback. Remaining allocations are structural: managed objects, strings for user data, `Task`/`TaskCompletionSource` for async dispatch, thread-safe `PhotinoWindowCollection` snapshots for enumeration, and native interop state/handles.

## Window model

### Events and payloads

`Closing` uses `EventHandler<CancelEventArgs>`; set `CancelEventArgs.Cancel` to cancel the close operation.

`LocationChanged`, `SizeChanged`, and `WebMessageReceived` use strongly typed event payload records instead of raw `Point`, `Size`, and `string` values. `WebMessageReceivedEventArgs` includes the message, the URI associated with the message, and the sender's origin. The URI is the URL of the document or frame that sent the message on all three platforms (Windows `Source`, macOS `WKScriptMessage.frameInfo.request.URL`, and on Linux the isolated-world relay described in the native architecture), so a message sent from an iframe reports that iframe; a frame without a URL of its own reports its frame-local value such as `about:blank` or `about:srcdoc`. The URI is a document URL rather than a security origin, so it must not be used for security-sensitive origin validation. Use `Origin` for security-origin information when available; `null` means the engine cannot provide a trustworthy origin. `Origin` is supplied by the engine, never derived from the URI: it is the serialized security origin `scheme://host[:port]` with the scheme's default port omitted, the literal string `"null"` for a confirmed opaque origin (a sandboxed frame, a `data:` document), or `null` when the engine cannot report a trustworthy origin; on Windows it is currently always `null`, while macOS and Linux report the real origin of the sending frame. The web message channel supports string payloads only in both directions: `window.external.sendMessage(string)` and `SendWebMessage(string)` exchange strings, and non-string JavaScript values are not delivered to `WebMessageReceived` on any platform. Serialize structured data to a string (for example with `JSON.stringify`) before sending it.

`NavigationStarting` is raised before the WebView starts navigating to top-level content. Set `NavigationStartingEventArgs.Cancel` to cancel the current-window navigation.

`NewWindowRequested` is raised when WebView content requests opening content in a new window, such as through `target="_blank"` links or `window.open(...)`. PhotinoX does not create browser-controlled popup windows. Applications can handle this event and open the requested URI externally if needed.

`ContentLoading`, `ContentLoaded`, and `InitialContentLoaded` are available for observing top-level WebView content loading. `ContentLoading` is raised when top-level content starts loading after navigation has committed. `ContentLoaded` is raised after each completed top-level content load, while `InitialContentLoaded` is raised once after the initial top-level content load completes. These events do not indicate that a JavaScript framework, SPA route, Blazor component tree, or all asynchronous page work has finished rendering. Internal error pages shown by Windows (WebView2) and Linux (WebKitGTK) after a failed navigation do not raise `ContentLoading` or `ContentLoaded`; macOS keeps the previous document after a failure and never finishes the failed navigation.

`ContentLoadFailed` reports top-level navigations that failed and left the WebView without the requested document. Subscribe with the `ContentLoadFailed` event or `RegisterContentLoadFailedHandler(...)`. `ContentLoadFailedEventArgs` carries `Uri` (the URI associated with the failed navigation, typically the final URI after redirects, when available; `null` when the backend does not provide one), `ErrorDomain` and `ErrorCode` (the backend's own domain and code, only meaningful together; `ErrorCode` is `long` because `NSError.code` is 64-bit), and `ErrorMessage` (the backend message when it has one; `null` on Windows). The event does not report navigations cancelled by the application or superseded by another navigation. On Windows, a network failure that WebView2 reports as `CONNECTION_ABORTED` is indistinguishable from a deliberate stop and is therefore not reported. A failed load never raises `ContentLoaded` or `InitialContentLoaded` for the same attempt, so a single attempt reports either `ContentLoaded` or `ContentLoadFailed`.

`WebViewAttachFailed` is raised when the native backend cannot attach the WebView to the window, and `WebViewAttachErrorCode` keeps the reported code even after the native window is gone. Subscribe with the `WebViewAttachFailed` event or `RegisterWebViewAttachFailedHandler(...)`. Currently only the Windows backend reports this: its attach is asynchronous, so the event may fire after `Show()` and no content event follows a failure; macOS and Linux create the WebView synchronously and abort the process when creation fails. The failure is also written to the window log, so it is visible even without a handler.

`ZoomChanged` reports the browser zoom in percent (25..500, rounded like `Zoom`) with the value the engine actually applied. It covers user zoom, page-driven zoom and changes made through `Zoom`; the initial zoom applied at startup is not reported. Subscribe with the `ZoomChanged` event or `RegisterZoomChangedHandler(...)`. On Windows, WebView2 does not raise its zoom event for programmatic zoom, so the native layer reports that change itself and reconciles the zoom after navigation completes. On macOS, zoom is implemented with `pageZoom` (layout reflow, like Windows and Linux), and KVO on `pageZoom` reports engine changes. `ZoomEnabled` gates user zoom: on Windows it drives WebView2 `IsZoomControlEnabled` and `IsPinchZoomEnabled`, so changing it reloads the page because the setting applies from the next top-level navigation; on macOS it gates trackpad pinch, which changes `pageZoom`; on Linux it is stored only because WebKitGTK has no setting to disable user zoom. On Linux, keyboard and menu zoom for applications comes from the `ZoomIn`, `ZoomOut` and `ResetZoom` menu roles, which have no default shortcut and need an explicit `MenuShortcut` (for example `Primary` with `=`, `-` and `0`); those shortcuts reach the menu while the WebView has focus. `Zoom` itself works regardless of `ZoomEnabled`.

### Initialization and visibility

`Initialize()` creates the native window and WebView without showing the window, allowing initial content to load while the native window remains hidden. `Show()` initializes the window when necessary and makes it visible, while `Hide()` hides an initialized window without closing or destroying it. A hidden window can be shown again, but a closed window cannot be reinitialized or shown. `Initialize()` is useful for splash screens and other deferred-visibility scenarios where WebView content should begin loading before the native window is shown.

### Window state and geometry

On Windows, window sizes and constraints use 96-DPI logical units and are converted to physical pixels using the window DPI for consistent sizing across scaling levels. Window positions and monitor rectangles remain in physical screen coordinates.

`WindowState` replaces the previous `FullScreen`, `Maximized`, and `Minimized` properties with a single state model. It supports `Normal`, `Minimized`, `Maximized`, and `FullScreen`, and is also used for startup state configuration.

`MainMonitor` represents the monitor that currently contains the native window. `Monitors` enumerates all available monitors and does not define which monitor is considered current.

Window state tracking is native-driven: `StateChanged`, `Maximized`, `Minimized`, `Restored`, `FullScreenEntered`, and `FullScreenExited` are raised from actual state transitions, not from transient resize messages. This avoids duplicate or misleading `Restored` notifications during operations such as resizing or minimizing from fullscreen.

`Maximize()`, `Minimize()`, and `Restore()` are new command-style APIs. Existing helpers such as `SetFullScreen(...)`, `SetMaximized(...)`, and `SetMinimized(...)` remain available and update the same underlying native state.

### Chromeless windows

Chromeless windows can use `BeginWindowDrag()` and `BeginWindowResize(...)` for custom title bar and resize implementations on Windows and macOS. On Linux, native chromeless drag and resize use GTK hit testing because Wayland requires the originating native pointer event.

Use `LinuxChromelessSettings` or `SetLinuxChromelessDragRegion(...)` to configure the initial drag region. `SetLinuxChromelessDragRegion(...)` can also replace the current drag region after native window initialization.

For dynamic or complex title bars, use `SetLinuxChromelessDragRegions(...)` to replace all drag and no-drag regions:

```csharp
window.SetLinuxChromelessDragRegions(
    dragRegions:
    [
        new LayoutRegion(
            width: 0,
            height: 44,
            horizontalAlignment: HorizontalAlignment.Stretch)
    ],
    noDragRegions:
    [
        new LayoutRegion(
            width: 120,
            height: 32,
            margin: new Thickness(left: 12, top: 6, right: 0, bottom: 0))
    ]);
```

No-drag regions take precedence over drag regions. Alignment and margins are resolved against the current WebView client area, allowing regions to adapt when the window is resized. Each call replaces all previously configured drag and no-drag regions.

Use `SetLinuxChromelessResizeBorderThickness(...)` to change the native resize border independently without replacing the current drag regions. These Linux-specific APIs are ignored on Windows and macOS.

## Menus

Assigning a menu validates the whole tree first: every item except a separator needs a title and a unique identifier, a separator cannot have a role or a shortcut, container roles (`AppMenu`, `WindowMenu`, `HelpMenu`) require a top-level submenu, and an invalid tree throws before the current menu changes. Identifiers are assigned by the wrapper, so `PhotinoMenuItemInvokedEventArgs.ItemId` is the identifier given to the command item. The model is a tree: an item belongs to a single parent, a submenu cannot contain itself, and only a submenu accepts child items — those are rejected when the item is added to `PhotinoMenuItemCollection`, so a malformed shape never reaches validation.

Window menu resolution is a fallback chain: a non-empty `PhotinoWindow.Menu` wins, otherwise a non-empty `PhotinoApplication.MainMenu` applies, otherwise macOS shows the platform default application menu and Windows/Linux show no menu bar. AppKit always presents an application menu bar, so the macOS default menu is installed even when no custom menu is configured. A `null` or empty window menu clears the window's own model and uses that fallback, so the current model has no per-window opt-out from a non-empty `MainMenu`.

Roles such as `Copy` or `Quit` are executed by the platform and do not raise `MenuItemInvoked`. Native menus are supported on Windows, macOS and Linux. Shortcuts are translated by the application loop, so they also work while the WebView has focus, unless browser accelerator keys are enabled and consume the same combination first. On macOS a shortcut may collide with the standard application menu: Command+H is Hide and Command+Q is Quit, and AppKit clears the duplicate on the custom item, so avoid these combinations — the example in the [README](README.md) uses Shift for that reason.

### Menu roles

A command item with `PhotinoMenuItemRole.None` is a plain command and raises `MenuItemInvoked` when invoked. Any other role marks an item as an action executed by the platform or by PhotinoX itself and does not raise `MenuItemInvoked`; container roles are not actions and only mark a top-level submenu as the application, window or help menu.

| Role(s) | Kind | Availability |
|---|---|---|
| `About`, `Quit`, `MinimizeWindow`, `CloseWindow`, `ToggleFullScreen` | Platform roles | Supported on Windows, macOS and Linux |
| `Hide`, `HideOthers`, `ShowAll`, `BringAllToFront` | AppKit application roles | macOS only; disabled on Windows and Linux |
| `Undo`, `Redo`, `Cut`, `Copy`, `Paste`, `Delete`, `SelectAll` | Editing roles | macOS only; disabled on Windows and Linux, where the WebView owns editing and browser accelerators |
| `Reload`, `GoBack`, `GoForward`, `ZoomIn`, `ZoomOut`, `ResetZoom`, `MaximizeWindow` | Framework roles | Executed by PhotinoX; supported on all platforms; `Reload`/`GoBack`/`GoForward` follow `CanReload`/`CanGoBack`/`CanGoForward` |
| `OpenDevTools` | Framework role | Supported on Windows and Linux; disabled on macOS because WKWebView cannot open the Web Inspector programmatically |
| `AppMenu`, `WindowMenu`, `HelpMenu` | Container roles | Top-level submenu markers; at most one of each |

Roles provide conventional default shortcuts when an item has no explicit shortcut, for example `Quit` (Primary+Q), `Copy` (Primary+C), `Reload` (Primary+R), and `OpenDevTools` (Primary+Alt+I on macOS, Primary+Shift+I on Windows and Linux); the history roles `GoBack` and `GoForward` and the zoom roles `ZoomIn`, `ZoomOut` and `ResetZoom` have no default shortcut and need an explicit `MenuShortcut` (for example `Primary` with `=`, `-` and `0` for zoom). Unsupported roles are shown disabled instead of acting as silent no-ops; `Reload`, `GoBack` and `GoForward` are also disabled when the window cannot currently reload or has no history entry in that direction, and the `IsKnown`, `IsSupported`, `IsContainer` and `IsFramework` extensions expose the native classification.

### Menu shortcuts

An item can carry a `PhotinoMenuShortcut(Key, Modifiers)`. `PhotinoMenuShortcutModifiers` is a flags enum with `Control`, `Alt`, `Shift`, `Meta` and `Primary`. `Primary` is the platform's conventional command modifier — Command on macOS, Control on Windows and Linux. `Meta` is the physical OS key — Command on macOS, the Windows key on Windows, Super on Linux — and is not a synonym for `Primary`; role default shortcuts use `Primary`, not `Meta`.

The key is either one printable character that needs no Shift on the US layout — `a`–`z`, `0`–`9`, the backtick, `-`, `=`, `[`, `]`, `\`, `;`, `'`, `,`, `.` or `/` — or a case-insensitive named key: `Enter`, `Tab`, `Escape`, `Space`, `Backspace`, `Delete`, `Insert`, `Left`, `Right`, `Up`, `Down`, `Home`, `End`, `PageUp`, `PageDown`, `Plus`, `Minus`, or `F1`–`F24`. An explicit shortcut overrides the role's default shortcut; an invalid key or a shortcut on a separator or submenu rejects the whole menu tree.

### Menu runtime state

Changing `Enabled`, `Checked` or `Text` on an item of an applied menu updates the native menu in place; on a detached item the model changes only. The model is the source of truth: for an applied item the native call happens first and the model changes after it succeeds. Container roles reject state changes, and on macOS the enabled state of AppKit roles belongs to the responder chain, so changing it throws. State belongs to the menu tree and is shared by every host the tree is applied to; a partial failure across several hosts is not rolled back.

Applying a menu freezes the tree structure: the item collection rejects adds, inserts, removals and clears, while `Enabled`, `Checked` and `Text` remain editable. `Shortcut` is part of the structure and cannot be changed after the menu is applied; to change the structure or a shortcut, build a new tree. A menu has at most 4095 command items.

`PhotinoMenu.TryGetMenuItem(string, out PhotinoMenuItem?)` and `PhotinoMenu.FindMenuItem(string)` look up an item by its identifier on any level of the tree; `PhotinoMenuItemCollection.FindMenuItem(string)` does the same on a single collection. A null identifier throws `ArgumentNullException`; an empty identifier or a missing item returns `false` or `null`. The `IsKnown`, `IsContainer`, `IsFramework` and `IsSupported` extension properties on `PhotinoMenuItemRole` come from the native role metadata, loaded once per process, and report whether the native library recognizes the role, classifies it, and reports whether the current platform executes the role's action.

## WebView runtime behavior

On Windows, `UserDataFolder` specifies the WebView2 user data folder used by the WebView2 runtime. It is used for browser profile data such as cookies, permissions, cache, local storage, IndexedDB, and related WebView2 state.

`TemporaryFilesPath` and `SetTemporaryFilesPath(...)` were renamed to `UserDataFolder` and `SetUserDataFolder(...)` to match the actual WebView2 behavior.

PhotinoX reuses an existing WebView2 environment when the requested Windows WebView2 configuration is compatible with an environment that has already been created.

On Windows, `PhotinoApplication.IsWebView2RuntimeAvailable()` checks whether a WebView2 Runtime is available, `PhotinoApplication.SetWebView2RuntimePath(...)` sets an explicit runtime path, and automatic runtime installation is disabled by default and can be explicitly enabled before creating the first window through `PhotinoApplication.SetWebView2RuntimeAutoInstallEnabled(...)`. When the runtime is unavailable and automatic installation is disabled or fails, window creation throws `PhotinoWebView2RuntimeNotFoundException`.

`BrowserAcceleratorKeysEnabled`, `GeneralAutofillEnabled`, `PasswordAutosaveEnabled`, and `ReputationCheckingRequired` expose the corresponding WebView2 settings on Windows. General autofill and password autosave changes take effect immediately. Changing browser accelerator keys or reputation checking settings after initialization reloads the current page.

`StatusBarEnabled` controls the embedded WebView status bar where supported. On Windows, it maps to WebView2 `IsStatusBarEnabled` and can disable the bottom-left link hover URL overlay. On macOS and Linux, the option is stored but currently has no native effect.

### JavaScript execution

`PhotinoWindow.ExecuteScriptAsync(string script, CancellationToken cancellationToken = default)` runs JavaScript in the document the engine selects at execution time and returns the engine's JSON text as `Task<string>`. The method can be called from any thread: calls on the UI thread run inline, calls from other threads are marshalled through `PhotinoApplication.Dispatcher`; the native call and its completion callback always run on the UI thread. The result is the engine's JSON text and is not deserialized: `null`, `undefined` and cyclic objects are returned as `"null"`. DOM nodes, functions and promises are serialized as `"{}"` by WebView2 on Windows, while macOS and Linux treat them as an unsupported result type and fail the task with `NotSupportedException`. Parallel calls are accepted independently and may complete in a different order; execution ordering is determined by the underlying web engine.

A JavaScript exception fails the task with `PhotinoScriptException`: `Message` is always present; `Name`, `LineNumber`, `ColumnNumber` and `DetailJson` are set only when the engine provides them. On Windows the exception name, message, line, column and JSON detail come from WebView2. On macOS the message, line and column come from `WKError` user info, `Name` is not provided and `DetailJson` carries the source URL. On Linux the whole `GError` text (`<uri>:<line>:<column>: <text>`) becomes `Message`, while `Name`, `LineNumber` and `ColumnNumber` are not provided. `CancellationToken` cancels only the pending .NET wait; it does not stop JavaScript that is already running. Calling before the window is initialized or after it has been closed throws `InvalidOperationException` through `ThrowIfClosedOrNotInitialized()`, like the other window methods; closing the window while a call is pending fails the task with `ObjectDisposedException`.

The native `PhotinoScriptStatus` outcomes surface as exceptions: `Ok` returns the JSON text; `JavaScriptException` produces `PhotinoScriptException`; `Closed` produces `ObjectDisposedException`; `NotSupported` produces `NotSupportedException` (an unsupported result type or a WebView2 Runtime without `ExecuteScriptWithResult`); `NotAvailable` produces `InvalidOperationException` (the web view or engine call is not available right now); `InvalidArgument` produces `ArgumentException` (a rejected native argument); `WrongThread` produces `InvalidOperationException`. `WrongThread` is a native ABI guard for callers that bypass the dispatcher; `ExecuteScriptAsync` dispatches every call, so managed code should not normally observe it. Native threading, callback lifetime and per-platform engine mapping are described in the [PhotinoX.Native architecture](https://github.com/ivanvoyager/PhotinoX.Native/blob/master/ARCHITECTURE.md).

### Navigation history

`PhotinoWindow.CanGoBack`, `CanGoForward`, `GoBack()`, `GoForward()` and `CurrentUrl` expose the WebView engine's history directly; PhotinoX does not keep its own history stack. The native calls map to `ICoreWebView2::get_CanGoBack`/`get_CanGoForward`/`GoBack`/`GoForward`/`get_Source` on Windows, `webkit_web_view_can_go_back`/`can_go_forward`/`go_back`/`go_forward`/`get_uri` on Linux, and `[WKWebView canGoBack]`/`canGoForward`/`goBack`/`goForward`/`URL` on macOS.

`PhotinoWindow.CanReload` and `Reload()` expose reloading the current top-level document: the native `Photino_CanReload`/`Photino_Reload` exports wrap the existing `CanReloadWebView()`/`ReloadWebView()` rules (WebView2 `Reload` gated by an issued initial navigation and an attached controller, WebKitGTK `webkit_web_view_reload` gated by a non-empty URL other than `about:blank`, and `[WKWebView reload]` gated by a non-empty URL other than `about:blank`). `CanReload` is `false` for content loaded from a string on Linux/macOS because reloading would replace it with an empty document, and on Windows before the initial navigation or when WebView2 never attached. `Reload()` does nothing when `CanReload` is `false`. On Linux a reload requested while a failed navigation cycle is still open is deferred until that cycle ends, so `CanReload` does not guarantee an immediate reload; observe `ContentLoaded` or `ContentLoadFailed` for the result.

Lifecycle and threading follow the existing window contracts. Before native initialization (`_nativeInstance == IntPtr.Zero`), the getters (`CanGoBack`, `CanGoForward`, `CanReload`) return `false`, `CurrentUrl` returns `null`, and `GoBack()`/`GoForward()`/`Reload()` are no-ops. After close, the getters keep returning `false`/`null` and the methods throw through `ThrowIfClosed()`. Calls on an active window marshal to the dispatcher; each call is a snapshot and does not wait for a history or reload transition.

`CurrentUrl` is the engine's current top-level URL, not the last argument passed to `Load`. It is `null` when the engine reports no URL; `about:blank` is a valid engine URL and is returned as-is rather than normalized to `null` (content loaded from a string may report `about:blank` depending on the engine). The value is updated after same-document history changes (`pushState`/`replaceState`). The native `Photino_GetCurrentUrl` export returns an owned UTF-8 string, or `null` when the engine reports no URL; the managed wrapper copies it and releases it with `Photino_FreeString`. `GoBack()`/`GoForward()`/`Reload()` complete asynchronously: read `CurrentUrl` after `ContentLoaded` for a document navigation, or after an explicit page signal for SPA history; no `CurrentUrlChanged` event is provided in 5.8.

Mouse Back/Forward side buttons navigate the same engine history. On Windows WebView2 handles them natively and keeps DOM `button = 3/4` events; on macOS the native backend preserves DOM `button = 3/4` events and calls `goBack`/`goForward` on button release; on Linux WebKitGTK does not expose usable DOM buttons for GDK 8/9, so the native backend consumes them and triggers the history transition without synthesizing DOM `button = 3/4`. There is no setting to disable side-button navigation in 5.8.0.

## Native runtime foundation

The managed API is built on the updated `PhotinoX.Native` runtime, including safer native memory ownership, clearer platform isolation, improved interop layout, an application-oriented message-loop and dispatch model, native notification integration, application window tracking, and unified window state handling. See the [PhotinoX.Native architecture](https://github.com/ivanvoyager/PhotinoX.Native/blob/master/ARCHITECTURE.md) for the native-side contracts.

On Windows, fullscreen is handled as a native restore-aware state transition: the previous window style and placement are preserved before entering fullscreen and restored when leaving fullscreen. Startup state is synchronized without raising user callbacks before window creation completes.

On Linux Wayland, top-level window position is compositor-controlled. Move notifications and position restore are best-effort; state and size tracking remain supported. Chromeless drag and resize use native GTK event-driven hit testing configured from the managed Linux chromeless settings.
