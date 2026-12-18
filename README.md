[![PhotinoX Logo](https://raw.githubusercontent.com/ivanvoyager/PhotinoX/refs/heads/master/assets/photinox-logo.png)](https://github.com/ivanvoyager/PhotinoX)

# PhotinoX

[![NuGet Version](https://img.shields.io/nuget/v/PhotinoX.svg)](https://www.nuget.org/packages/PhotinoX)
[![Ask DeepWiki](https://img.shields.io/badge/Ask-DeepWiki-blue)](https://deepwiki.com/ivanvoyager/PhotinoX)
[![Build](https://github.com/ivanvoyager/PhotinoX/actions/workflows/build.yml/badge.svg)](https://github.com/ivanvoyager/PhotinoX/actions/workflows/build.yml)
[![License](https://img.shields.io/github/license/ivanvoyager/PhotinoX?label=license)](https://github.com/ivanvoyager/PhotinoX/blob/master/LICENSE)
[![NuGet Downloads](https://img.shields.io/nuget/dt/PhotinoX.svg)](https://www.nuget.org/packages/PhotinoX)

Lightweight **.NET wrapper** for building desktop applications with native OS WebViews:
- **Windows**: WebView2
- **macOS**: WKWebView
- **Linux**: WebKitGTK 4.1

PhotinoX is a maintained fork of Photino.NET positioned between Electron/Tauri-style WebView desktop runtimes and traditional .NET UI frameworks such as WPF, Avalonia, and .NET MAUI. It focuses on predictable cross-platform desktop behavior, native runtime stability, and a cleaner managed API surface.

## What is PhotinoX?

PhotinoX builds on the original Photino design: native desktop windows hosted by modern **Web UI technologies** (Blazor, React, Vue, Angular, etc.), without bundling a full Chromium runtime.  
It relies entirely on **OS-native WebView engines**, keeping apps small and efficient.

The core model is native-first: `PhotinoX.Native` owns the platform windowing and WebView integration, while the .NET layer exposes that native runtime through `PhotinoApplication`, `PhotinoDispatcher`, and `PhotinoWindow`.

```text
.NET managed API
    ↓
PhotinoApplication / PhotinoDispatcher / PhotinoWindow
    ↓
PhotinoX.Native
    ↓
OS-native WebView
    ├── Windows: WebView2
    ├── macOS: WKWebView
    └── Linux: WebKitGTK 4.1
```

> **Note:** PhotinoX is an independent fork of [tryphotino/photino.NET](https://github.com/tryphotino/photino.NET) under the Apache-2.0 license and is **not affiliated** with the original project or organization.

## How PhotinoX differs from Photino.NET

Compared with the original Photino.NET managed API, PhotinoX introduces an explicit `PhotinoApplication` model, centralized UI-thread dispatching through `PhotinoDispatcher`, application-owned notifications, simplified window event names, native-driven window state tracking, and explicit application and window lifecycle APIs.

### Application model

`PhotinoApplication` is the explicit application lifetime object. Window creation, shutdown behavior, and UI-thread dispatching are coordinated through the application and its dispatcher instead of implicit global state. The native application tracks open windows as the source of truth, while `MainWindow` and the observable `Windows` collection expose the synchronized managed application state.

| Previous model                                                                 | New model                                                                                                                                                       |
|--------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `PhotinoWindow.WaitForClose()` creates the window and starts the message loop. | `PhotinoApplication.Run(window)` owns application lifetime and message-loop execution.                                                                          |
| Window creation and message-loop state are controlled from `PhotinoWindow`.    | `PhotinoApplication.Run(window)` shows the main window; explicit window creation/showing is available through `PhotinoWindow.Show()`.                           |
| Window lifetime is centered around individual `PhotinoWindow` instances.       | `PhotinoApplication` tracks open windows through `MainWindow` and `Windows`.                                                                                    |
| `PhotinoWindow.Invoke(...)` dispatches through window-level invoke helpers.    | UI-thread dispatching is centralized through `PhotinoApplication.Dispatcher`, including `CheckAccess`, `Invoke`, `TryInvoke`, `BeginInvoke`, and `InvokeAsync`. |
| Notification display is tied to window-level APIs.                             | Notifications are exposed through `PhotinoApplication`, with application-level enabled state and notification events.                                           |
| Shutdown behavior is implicit around the native message loop.                  | Shutdown behavior is controlled by `PhotinoShutdownMode`, `PhotinoApplication.Shutdown(...)`, and `ShutdownRequested`.                                          |

Notable application lifecycle APIs:

| Area              | API                                                                                          |
|-------------------|----------------------------------------------------------------------------------------------|
| Lifecycle         | `Run`, `Shutdown`, `Startup`, `ShutdownRequested`, `Exit`                                    |
| Windows           | `MainWindow`, observable `Windows` collection                                                |
| Shutdown behavior | `ShutdownMode`, `ShutdownRequestedEventArgs`, `PhotinoShutdownRequestReason`                 |
| Notifications     | `ShowNotification`, `NotificationsEnabled`, notification activation/dismissal/failure events |

```csharp
var app = new PhotinoApplication();

var window = new PhotinoWindow()
    .SetTitle("PhotinoX")
    .Load("index.html")
    .RegisterClosingHandler((_, e) => e.Cancel = true);

return app.Run(window);
```

On Windows, `PhotinoApplication.Run()` performs native window initialization and runs the message loop on an STA thread when the calling thread is not an STA thread.

On macOS and Linux, `PhotinoApplication.Run()` must be called on the process main thread. Calling it from another thread throws `InvalidOperationException` before native initialization.

Initial native window creation through `PhotinoWindow.Show()` or `PhotinoWindow.Initialize()` has the same main-thread requirement on macOS and Linux. Repeated operations on an already initialized window keep the existing thread-affinity contract.

`PhotinoDispatcher` provides application-level UI-thread dispatching. `Invoke(...)` executes work on the dispatcher thread and throws when scheduling fails, while `TryInvoke(...)` returns `false` for scheduling failures. `BeginInvoke(...)` reports scheduling success as `bool`, while `InvokeAsync(...)` and `PostAsync(...)` return a task that completes when the dispatched callback completes, is canceled, or faults if scheduling fails or the operation is discarded during shutdown (`InvalidOperationException`). Cancellation-aware overloads accept `CancellationToken`, and async callback overloads use `ValueTask` / `ValueTask<TResult>` for allocation-friendly completion paths. State-based overloads are available to avoid closure captures.

`PhotinoApplication.Run()` installs a `PhotinoSynchronizationContext` on the dispatcher thread for the duration of the run and restores the previous context when the run exits. `await` inside `Startup`, window, menu, and dispatcher callbacks continues on the dispatcher thread unless `ConfigureAwait(false)` is used. The context is bound to the current run generation: both `Post` and `Send` are accepted only during startup preparation and while that run is active, and throw `InvalidOperationException` once shutdown begins or after the run has ended. `Post` queues asynchronously; `Send` executes inline on the dispatcher thread or queues a generation-bound synchronous wait when called from another thread.

`PhotinoDispatcher` also reports telemetry. `PendingInvokeCount` and `PendingPostCount` show how many synchronous invocations wait for the dispatcher thread and how many asynchronous invocations are queued or running; a value that stays above zero indicates a busy or blocked UI thread. `TotalInvocationCount` counts accepted invocations since startup. `RejectedInvocationCount` counts scheduling failures, typically calls made before the application starts or while it is shutting down, and `DiscardedInvocationCount` counts accepted invocations dropped during shutdown.

`ShutdownRequested` is raised for cancellable shutdown requests. `ShutdownRequestedEventArgs.Reason` identifies application requests, Windows session logoff, Windows system shutdown/restart, or an unknown platform shutdown source. Canceling Windows session shutdown requests may prevent logoff or system shutdown.

`PhotinoApplication` also owns native notification integration. Notifications are shown through the application surface instead of individual windows, with enable/disable state, optional user state, and notification events for activation, action activation, input activation, dismissal, and asynchronous failure.

`ShowNotification(...)` returns a positive notification identifier when the request is accepted. It returns `0` when the notification is skipped by policy or application state, `-1` for invalid or untracked requests, `-2` when native notification backend initialization fails, and `-3` when native notification display fails synchronously.

`PhotinoApplication.GetRuntimeInfo()` exposes runtime diagnostics for the current application process, including OS, .NET, PhotinoX native version, WebView engine, WebView runtime version, and platform-specific runtime details. See [Samples/RuntimeDiagnostics](https://github.com/ivanvoyager/PhotinoX/tree/master/Samples/RuntimeDiagnostics) for a minimal diagnostics sample.

### Window events

Window event names are simplified to remove redundant `Window` prefixes and align better with common .NET event naming. Closing now uses standard `CancelEventArgs`, focus events are exposed as `Activated` and `Deactivated`, and window state events are driven by actual native state transitions instead of transient resize messages.

| Photino.NET API         | New API                |
|-------------------------|------------------------|
| `WindowCreating`        | `Creating`             |
| `WindowCreated`         | `Created`              |
| `WindowClosing`         | `Closing`              |
| -                       | `Closed`               |
| `WindowLocationChanged` | `LocationChanged`      |
| `WindowSizeChanged`     | `SizeChanged`          |
| `WindowFocusIn`         | `Activated`            |
| `WindowFocusOut`        | `Deactivated`          |
| `WindowMaximized`       | `Maximized`            |
| `WindowRestored`        | `Restored`             |
| `WindowMinimized`       | `Minimized`            |
| -                       | `FullScreenEntered`    |
| -                       | `FullScreenExited`     |
| -                       | `StateChanged`         |
| -                       | `NavigationStarting`   |
| -                       | `NewWindowRequested`   |
| -                       | `ContentLoading`       |
| -                       | `ContentLoaded`        |
| -                       | `InitialContentLoaded` |

`Closing` now uses `EventHandler<CancelEventArgs>`; set `CancelEventArgs.Cancel` to cancel the close operation.

`LocationChanged`, `SizeChanged`, and `WebMessageReceived` now use strongly typed event payload records instead of raw `Point`, `Size`, and `string` values. `WebMessageReceivedEventArgs` includes both the message and the top-level WebView URI at the time the message was received.

`NavigationStarting` is raised before the WebView starts navigating to top-level content. Set `NavigationStartingEventArgs.Cancel` to cancel the current-window navigation.

`NewWindowRequested` is raised when WebView content requests opening content in a new window, such as through `target="_blank"` links or `window.open(...)`. PhotinoX does not create browser-controlled popup windows. Applications can handle this event and open the requested URI externally if needed.

`ContentLoading`, `ContentLoaded`, and `InitialContentLoaded` are available for observing top-level WebView content loading. `ContentLoading` is raised when top-level content starts loading after navigation has committed. `ContentLoaded` is raised after each completed top-level content load, while `InitialContentLoaded` is raised once after the initial top-level content load completes. These events do not indicate that a JavaScript framework, SPA route, Blazor component tree, or all asynchronous page work has finished rendering.

`WebViewAttachFailed` is raised when the native backend cannot attach the WebView to the window, and `WebViewAttachErrorCode` keeps the reported code even after the native window is gone. Currently only the Windows backend reports this: its attach is asynchronous, so the event may fire after `Show()` and no content event follows a failure; macOS and Linux create the WebView synchronously and abort the process when that fails. The failure is also written to the window log, so it is visible even without a handler.

| Previous registration helper         | New registration helper                    |
|--------------------------------------|--------------------------------------------|
| `RegisterWindowCreatingHandler(...)` | `RegisterCreatingHandler(...)`             |
| `RegisterWindowCreatedHandler(...)`  | `RegisterCreatedHandler(...)`              |
| `RegisterWindowClosingHandler(...)`  | `RegisterClosingHandler(...)`              |
| `RegisterFocusInHandler(...)`        | `RegisterActivatedHandler(...)`            |
| `RegisterFocusOutHandler(...)`       | `RegisterDeactivatedHandler(...)`          |
| -                                    | `RegisterClosedHandler(...)`               |
| -                                    | `RegisterFullScreenEnteredHandler(...)`    |
| -                                    | `RegisterFullScreenExitedHandler(...)`     |
| -                                    | `RegisterStateChangedHandler(...)`         |
| -                                    | `RegisterNavigationStartingHandler(...)`   |
| -                                    | `RegisterNewWindowRequestedHandler(...)`   |
| -                                    | `RegisterContentLoadingHandler(...)`       |
| -                                    | `RegisterContentLoadedHandler(...)`        |
| -                                    | `RegisterInitialContentLoadedHandler(...)` |

### Window API

`PhotinoWindow` now provides explicit initialization, visibility, and lifecycle APIs, unified `WindowState` tracking, and simplified lifecycle events.

| Previous API                                          | New API / direction                                                                                                    |
|-------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------|
| `WaitForClose()`                                      | `PhotinoApplication.Run(window)` for application startup; `PhotinoWindow.Show()` for explicit window creation/showing. |
| `LoadRawString(...)`                                  | `LoadString(...)`                                                                                                      |
| Windows-only `WindowHandle`                           | Platform-specific handle: `HWND`, `GtkWidget*`, or `NSWindow*`                                                         |
| No explicit closed state                              | `IsClosed`                                                                                                             |
| No explicit initialization or visibility state        | `IsInitialized`, `IsVisible`                                                                                           |
| `FullScreen`, `Maximized`, and `Minimized` properties | Unified native-driven `WindowState` with `Normal`, `Minimized`, `Maximized`, and `FullScreen`                          |
| `TemporaryFilesPath`                                  | `UserDataFolder`                                                                                                       |
| `SetTemporaryFilesPath(...)`                          | `SetUserDataFolder(...)`                                                                                               |

Notable window lifecycle and API changes in PhotinoX:

| Area                                      | API                                                                                                                                   |
|-------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------|
| Window lifecycle                          | `Initialize`, `Show`, `Hide`, `Activate`, `BringToFront`                                                                              |
| Window state model                        | `WindowState`, `StateChanged`                                                                                                         |
| Window state commands                     | `Maximize`, `Minimize`, `Restore`, `SetWindowState`                                                                                   |
| Existing state helpers                    | `SetFullScreen`, `SetMaximized`, `SetMinimized`                                                                                       |
| Chromeless window helpers                 | `BeginWindowDrag`, `BeginWindowResize`                                                                                                |
| Linux chromeless native hit-test settings | `SetLinuxChromelessDragRegion`, `SetLinuxChromelessDragRegions`, `SetLinuxChromelessResizeBorderThickness`, `LinuxChromelessSettings` |
| Window/platform state                     | `IsInitialized`, `IsVisible`, `IsClosed`, cross-platform `WindowHandle`                                                               |

`Initialize()` creates the native window and WebView without showing the window, allowing initial content to load while the native window remains hidden. `Show()` initializes the window when necessary and makes it visible, while `Hide()` hides an initialized window without closing or destroying it. A hidden window can be shown again, but a closed window cannot be reinitialized or shown.

```csharp
var window = new PhotinoWindow()
    .SetTitle("PhotinoX")
    .SetSize(480, 300)
    .Load("wwwroot/index.html");

window.Initialize();

// Show the initialized window when the application is ready.
window.Show();

// The window remains initialized and can be shown again.
window.Hide();
window.Show();
```

`Initialize()` is useful for splash screens and other deferred-visibility scenarios where WebView content should begin loading before the native window is shown.

On Windows, window sizes and constraints use 96-DPI logical units and are converted to physical pixels using the window DPI for consistent sizing across scaling levels. Window positions and monitor rectangles remain in physical screen coordinates.

`WindowState` replaces the previous `FullScreen`, `Maximized`, and `Minimized` properties with a single state model. It supports `Normal`, `Minimized`, `Maximized`, and `FullScreen`, and is also used for startup state configuration.

`MainMonitor` represents the monitor that currently contains the native window. `Monitors` enumerates all available monitors and does not define which monitor is considered current.

Window state tracking is native-driven: `StateChanged`, `Maximized`, `Minimized`, `Restored`, `FullScreenEntered`, and `FullScreenExited` are raised from actual state transitions, not from transient resize messages. This avoids duplicate or misleading `Restored` notifications during operations such as resizing or minimizing from fullscreen.

`Maximize()`, `Minimize()`, and `Restore()` are new command-style APIs. Existing helpers such as `SetFullScreen(...)`, `SetMaximized(...)`, and `SetMinimized(...)` remain available and update the same underlying native state.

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

### Native menus

Menus are a tree and are dispatched by the platform. `PhotinoApplication.MainMenu` applies to every window without a menu of its own, and `PhotinoWindow.Menu` overrides it for a single window.

```csharp
var file = PhotinoMenuItem.Submenu("file", "File");
file.Items.Add(PhotinoMenuItem.Command(
    "hello",
    "Hello",
    shortcut: new PhotinoMenuShortcut("H", PhotinoMenuShortcutModifiers.Primary | PhotinoMenuShortcutModifiers.Shift)));
file.Items.Add(PhotinoMenuItem.Separator());
file.Items.Add(PhotinoMenuItem.Command("quit", "Quit", PhotinoMenuItemRole.Quit));

application.MainMenu = new PhotinoMenu().AddSubmenu(file);

application.MenuItemInvoked += (_, e) =>
    Console.WriteLine($"{e.ItemId} from {(e.Window is null ? "the application menu" : "a window menu")}");
```

Assigning a menu validates the whole tree first: every item except a separator needs a unique identifier and a title, a separator cannot have a role or a shortcut, container roles (`AppMenu`, `WindowMenu`, `HelpMenu`) require a top-level submenu, and an invalid tree throws before the current menu changes. Identifiers are assigned by the wrapper, so `PhotinoMenuItemInvokedEventArgs.ItemId` is the identifier given to the command item. The model is a tree: an item belongs to a single parent, a submenu cannot contain itself, and only a submenu accepts child items — those are rejected when the item is added to `PhotinoMenuItemCollection`, so a malformed shape never reaches validation.

Roles such as `Copy` or `Quit` are executed by the platform and do not raise `MenuItemInvoked`. Native menus are supported on Windows, macOS and Linux. Shortcuts are translated by the application loop, so they also work while the WebView has focus, unless browser accelerator keys are enabled and consume the same combination first. On macOS a shortcut may collide with the standard application menu: Command+H is Hide and Command+Q is Quit, and AppKit clears the duplicate on the custom item, so avoid these combinations — the example above uses Shift for that reason.

### Menu runtime state

Changing `Enabled`, `Checked` or `Text` on an item of an applied menu updates the native menu in place; on a detached item the model changes only. The model is the source of truth: for an applied item the native call happens first and the model changes after it succeeds. Container roles reject state changes, and on macOS the enabled state of AppKit roles belongs to the responder chain, so changing it throws. State belongs to the menu tree and is shared by every host the tree is applied to; a partial failure across several hosts is not rolled back.

Applying a menu freezes the tree structure: the item collection rejects adds, inserts, removals and clears, while `Enabled`, `Checked` and `Text` remain editable. `Shortcut` is part of the structure and cannot be changed after the menu is applied; to change the structure or a shortcut, build a new tree. A menu has at most 4095 command items.

```csharp
application.MainMenu = menu;

if (menu.TryGetMenuItem("hello", out var hello))
{
    hello.Enabled = false;
    hello.Checked = true;
    hello.Text = "Hello again";
}
```

`PhotinoMenu.TryGetMenuItem(string, out PhotinoMenuItem?)` and `PhotinoMenu.FindMenuItem(string)` look up an item by its identifier on any level of the tree; `PhotinoMenuItemCollection.FindMenuItem(string)` does the same on a single collection. A null identifier throws `ArgumentNullException`; an empty identifier or a missing item returns `false` or `null`. The `IsKnown`, `IsContainer`, `IsFramework` and `IsSupported` extension properties on `PhotinoMenuItemRole` come from the native role metadata, loaded once per process, and report whether the native library recognizes the role, classify it, and report whether the current platform executes the role's action.

### Custom schemes and startup content

Custom scheme registration is stricter and more predictable. Scheme names are validated, and reserved schemes such as `http`, `https`, and `file` are rejected.

Startup content selection is explicit: `Load(...)` sets URL content and clears raw string content, while `LoadString(...)` sets raw string content and clears URL content.

`Load(string)` treats only explicit URI strings such as `http://`, `https://`, `file://`, and registered custom schemes as URI navigation. Other strings are resolved as local file paths.

| Area | Behavior |
|---|---|
| `RegisterCustomSchemeHandler(...)` | Validates scheme names and rejects reserved schemes. |
| Managed custom scheme responses | Response data is backed by native-owned memory for safer managed/native interop. |
| `Load(...)` | Sets startup URL content and clears raw string content. |
| `LoadString(...)` | Sets raw string content and clears startup URL content. |

### WebView runtime behavior

On Windows, `UserDataFolder` specifies the WebView2 user data folder used by the WebView2 runtime. It is used for browser profile data such as cookies, permissions, cache, local storage, IndexedDB, and related WebView2 state.

`TemporaryFilesPath` and `SetTemporaryFilesPath(...)` were renamed to `UserDataFolder` and `SetUserDataFolder(...)` to match the actual WebView2 behavior.

PhotinoX reuses an existing WebView2 environment when the requested Windows WebView2 configuration is compatible with an environment that has already been created.

On Windows, `PhotinoApplication.IsWebView2RuntimeAvailable()` checks whether a WebView2 Runtime is available. Automatic runtime installation is disabled by default and can be explicitly enabled before creating the first window through `PhotinoApplication.SetWebView2RuntimeAutoInstallEnabled(...)`.

`BrowserAcceleratorKeysEnabled`, `GeneralAutofillEnabled`, `PasswordAutosaveEnabled`, and `ReputationCheckingRequired` expose the corresponding WebView2 settings on Windows. General autofill and password autosave changes take effect immediately. Changing browser accelerator keys or reputation checking settings after initialization reloads the current page.

`StatusBarEnabled` controls the embedded WebView status bar where supported. On Windows, it maps to WebView2 `IsStatusBarEnabled` and can disable the bottom-left link hover URL overlay. On macOS and Linux, the option is stored but currently has no native effect.

### Compatibility

These changes may require source-level updates for applications that use older Photino.NET event names, `WaitForClose()`-based startup, focus-in/focus-out event handlers, old bool-returning close handlers, direct `Point` / `Size` / `string` event payloads, older `WebMessageReceived` handlers that only expected a message string, or the previous separate fullscreen/maximized/minimized state model now replaced by `WindowState`.

### Native runtime foundation

The managed API is built on the updated `PhotinoX.Native` runtime, including safer native memory ownership, clearer platform isolation, improved interop layout, an application-oriented message-loop and dispatch model, native notification integration, application window tracking, and unified window state handling.

On Windows, fullscreen is handled as a native restore-aware state transition: the previous window style and placement are preserved before entering fullscreen and restored when leaving fullscreen. Startup state is synchronized without raising user callbacks before window creation completes.

On Linux Wayland, top-level window position is compositor-controlled. Move notifications and position restore are best-effort; state and size tracking remain supported. Chromeless drag and resize use native GTK event-driven hit testing configured from the managed Linux chromeless settings.

## Core (ecosystem)

- [**PhotinoX.App**](https://github.com/ivanvoyager/PhotinoX.App) - application composition layer for PhotinoX desktop applications.
- [**PhotinoX.Cpp**](https://github.com/ivanvoyager/PhotinoX.Cpp) - a modern cross-platform C++20 desktop application framework built on native OS WebViews.
- [**PhotinoX.Native**](https://github.com/ivanvoyager/PhotinoX.Native) - native binaries for Windows/macOS/Linux.
- [**PhotinoX.Blazor**](https://github.com/ivanvoyager/PhotinoX.Blazor) - Blazor integration for building native desktop applications with PhotinoX.
- [**PhotinoX.Server**](https://github.com/ivanvoyager/PhotinoX.Server) - optional local static-file server for SPA and static web assets.
- [**PhotinoX.Samples**](https://github.com/ivanvoyager/PhotinoX.Samples) - sample projects showcasing common PhotinoX scenarios.

---

## Install

```bash
dotnet add package PhotinoX
```

`PhotinoX.Native` provides the native WebView host binaries and must be available for the target runtime identifier.
> Package targets **net8.0; net9.0; net10.0; net11.0**.

## Samples

See real, working examples here:
- [Samples](https://github.com/ivanvoyager/PhotinoX/tree/master/Samples)
- [PhotinoX.Samples](https://github.com/ivanvoyager/PhotinoX.Samples)
- [PhotinoX.Blazor](https://github.com/ivanvoyager/PhotinoX.Blazor) (with Blazor support, samples inside `Samples/`)

Original Photino concept docs: https://docs.tryphotino.io/

## Requirements

- **.NET 10 & 11 SDK** (build)
- **Target frameworks:** `net8.0; net9.0; net10.0; net11.0`
- Runtime deps: see [**PhotinoX.Native**](https://www.nuget.org/packages/PhotinoX.Native) (`runtimes/<rid>/native/`)
- **Windows:** Microsoft Edge WebView2 Runtime  
  https://learn.microsoft.com/microsoft-edge/webview2/
- **macOS:** WKWebView (system WebKit)  
  https://developer.apple.com/documentation/webkit/wkwebview/
- **Linux:** WebKitGTK 4.1 runtime packages  
  https://webkitgtk.org/

## Build from source

```bash
dotnet restore Photino.NET/PhotinoX.csproj
dotnet build   Photino.NET/PhotinoX.csproj -c Release
dotnet pack    Photino.NET/PhotinoX.csproj -c Release -o artifacts
```
> CI: see [`.github/workflows/build.yml`](https://github.com/ivanvoyager/PhotinoX/blob/master/.github/workflows/build.yml) (build + pack + upload `.nupkg`/`.snupkg`).

## Contributing

Issues and PRs are welcome. Keep PRs focused, minimal, and consistent with the rest of PhotinoX.

## Contributors

<a href="https://github.com/ivanvoyager/PhotinoX/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=ivanvoyager/PhotinoX" />
</a>

## License

PhotinoX is licensed under **Apache-2.0**.