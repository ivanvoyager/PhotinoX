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

For a deeper description of the managed layers and runtime behavior see [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md).

> **Note:** PhotinoX is an independent fork of [tryphotino/photino.NET](https://github.com/tryphotino/photino.NET) under the Apache-2.0 license and is **not affiliated** with the original project or organization.

## How PhotinoX differs from Photino.NET

Compared with the original Photino.NET managed API, PhotinoX introduces an explicit `PhotinoApplication` model with application-owned multi-window lifetime, centralized UI-thread dispatching through `PhotinoDispatcher` and a run-bound `PhotinoSynchronizationContext`, native application and window menus, application-owned notifications, native-driven window state tracking, and explicit application and window lifecycle APIs.

`PhotinoApplication` and `PhotinoDispatcher` were introduced in PhotinoX 5.0; native menus and the run-bound `PhotinoSynchronizationContext` were introduced in PhotinoX 5.7.

### Application model

`PhotinoApplication` is the explicit application lifetime object. Window creation, shutdown behavior, and UI-thread dispatching are coordinated through the application and its dispatcher instead of implicit global state. The application owns the message loop; all open windows share it and the dispatcher instead of competing for loop ownership. The native application tracks open windows as the source of truth, while `MainWindow` and the observable `Windows` collection expose the synchronized managed application state.

| Photino.NET model                                                                                        | PhotinoX model                                                                                                                                                                            |
|----------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `PhotinoWindow.WaitForClose()` creates the window and starts the message loop.                           | `PhotinoApplication.Run(window)` owns application lifetime and message-loop execution.                                                                                                    |
| Window creation and message-loop state are controlled from `PhotinoWindow`.                              | `PhotinoApplication.Run(window)` shows the main window; explicit window creation/showing is available through `PhotinoWindow.Show()`.                                                     |
| Window lifetime is centered around individual `PhotinoWindow` instances.                                 | `PhotinoApplication` tracks open windows through `MainWindow` and `Windows`.                                                                                                              |
| `PhotinoWindow.Invoke(...)` dispatches through window-level invoke helpers.                              | UI-thread dispatching is centralized through `PhotinoApplication.Dispatcher`, including `CheckAccess`, `Invoke`, `TryInvoke`, `BeginInvoke`, and `InvokeAsync`.                           |
| Callbacks have no run-bound synchronization context; `await` continuations may resume on the ThreadPool. | `PhotinoApplication.Run()` installs a run-bound synchronization context; `await` continuations in callbacks resume on the dispatcher thread by default; `ConfigureAwait(false)` opts out. |
| Notification display is tied to window-level APIs.                                                       | Notifications are exposed through `PhotinoApplication`, with application-level enabled state (disabled by default) and notification events.                                               |
| Shutdown behavior is implicit around the native message loop.                                            | Shutdown behavior is controlled by `PhotinoShutdownMode`, `PhotinoApplication.Shutdown(...)`, and `ShutdownRequested`.                                                                    |

Notable application APIs:

| Area                | API                                                                                            |
|---------------------|------------------------------------------------------------------------------------------------|
| Lifecycle           | `Run`, `Shutdown`, `Startup`, `ShutdownRequested`, `Exit`                                      |
| Windows             | `MainWindow`, observable `Windows` collection                                                  |
| Shutdown behavior   | `ShutdownMode`, `ShutdownRequestedEventArgs`, `PhotinoShutdownRequestReason`                   |
| Notifications       | `ShowNotification`, `NotificationsEnabled`, notification activation/dismissal/failure events   |
| Runtime diagnostics | `GetRuntimeInfo`, `GetNativeVersion`                                                           |
| WebView2 runtime    | `IsWebView2RuntimeAvailable`, `SetWebView2RuntimePath`, `SetWebView2RuntimeAutoInstallEnabled` |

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

`PhotinoDispatcher` provides application-level UI-thread dispatching; `PhotinoApplication.Run()` installs a run-bound `PhotinoSynchronizationContext`, and notifications and runtime diagnostics are exposed through `PhotinoApplication`. Dispatcher semantics, synchronization-context and run-generation rules, telemetry, shutdown, notification details and runtime diagnostics are described in [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#application-model).

### Window events

Window event names are simplified to remove redundant `Window` prefixes and align better with common .NET event naming. Closing now uses standard `CancelEventArgs`, focus events are exposed as `Activated` and `Deactivated`, and window state events are driven by actual native state transitions instead of transient resize messages.

| Photino.NET API         | PhotinoX API           |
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
| -                       | `ZoomChanged`          |
| -                       | `NavigationStarting`   |
| -                       | `NewWindowRequested`   |
| -                       | `ContentLoading`       |
| -                       | `ContentLoaded`        |
| -                       | `InitialContentLoaded` |
| -                       | `ContentLoadFailed`    |
| -                       | `WebViewAttachFailed`  |

`Closing` uses `EventHandler<CancelEventArgs>`; location, size and web-message payloads are strongly typed; navigation, new-window, content-loading, content-load-failed, `WebViewAttachFailed` and browser zoom events expose the detailed lifecycle signals. See [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#events-and-payloads) for event semantics.

`WebMessageReceived` and `SendWebMessage(...)` use the `window.external` bridge and a string-only payload contract in both directions: `window.external.sendMessage(string)` reaches `WebMessageReceived` as a string, and `SendWebMessage(string)` reaches `window.external.receiveMessage(callback)` as a string. Non-string JavaScript values are not delivered on any platform; serialize structured data to a string (for example with `JSON.stringify`) before sending it.

| Photino.NET registration helper      | PhotinoX registration helper               |
|--------------------------------------|--------------------------------------------|
| `RegisterWindowCreatingHandler(...)` | `RegisterCreatingHandler(...)`             |
| `RegisterWindowCreatedHandler(...)`  | `RegisterCreatedHandler(...)`              |
| `RegisterWindowClosingHandler(...)`  | `RegisterClosingHandler(...)`              |
| `RegisterFocusInHandler(...)`        | `RegisterActivatedHandler(...)`            |
| `RegisterFocusOutHandler(...)`       | `RegisterDeactivatedHandler(...)`          |
| -                                    | `RegisterClosedHandler(...)`               |
| -                                    | `RegisterFullScreenEnteredHandler(...)`    |
| -                                    | `RegisterFullScreenExitedHandler(...)`     |
| -                                    | `RegisterZoomChangedHandler(...)`          |
| -                                    | `RegisterStateChangedHandler(...)`         |
| -                                    | `RegisterNavigationStartingHandler(...)`   |
| -                                    | `RegisterNewWindowRequestedHandler(...)`   |
| -                                    | `RegisterContentLoadingHandler(...)`       |
| -                                    | `RegisterContentLoadedHandler(...)`        |
| -                                    | `RegisterInitialContentLoadedHandler(...)` |
| -                                    | `RegisterContentLoadFailedHandler(...)`    |
| -                                    | `RegisterWebViewAttachFailedHandler(...)`  |

### Window API

`PhotinoWindow` now provides explicit initialization, visibility, and lifecycle APIs, unified `WindowState` tracking, and simplified lifecycle events.

| Photino.NET API                                                         | PhotinoX API / direction                                                                                                |
|-------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------|
| `WaitForClose()`                                                        | `PhotinoApplication.Run(window)` for application startup; `PhotinoWindow.Show()` for explicit window creation/showing.  |
| `LoadRawString(...)`                                                    | `LoadString(...)`                                                                                                       |
| Windows-only `WindowHandle`                                             | Platform-specific handle: `HWND`, `GtkWidget*`, or `NSWindow*`                                                          |
| No explicit closed state                                                | `IsClosed`                                                                                                              |
| No explicit initialization or visibility state                          | `IsInitialized`, `IsVisible`                                                                                            |
| `FullScreen`, `Maximized`, and `Minimized` properties                   | Unified native-driven `WindowState` with `Normal`, `Minimized`, `Maximized`, and `FullScreen`                           |
| `TemporaryFilesPath`                                                    | `UserDataFolder`                                                                                                        |
| `SetTemporaryFilesPath(...)`                                            | `SetUserDataFolder(...)`                                                                                                |
| No navigation history or reload API                                     | `CanGoBack`, `CanGoForward`, `GoBack()`, `GoForward()`, `CanReload`, `Reload()`, `CurrentUrl`                           |
| No mouse side-button navigation on Linux/macOS                          | Back/Forward mouse buttons navigate WebView history on Windows, macOS and Linux                                         |
| `SendWebMessageAsync(string)` — `Task.Run` wrapper without cancellation | `SendWebMessageAsync(string, CancellationToken)` — dispatcher-backed cancellable `Task`                                 |
| No JavaScript execution API with result                                 | `ExecuteScriptAsync(string, CancellationToken)` — dispatcher-backed `Task<string>` returning JSON text or a typed error |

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
| WebView attach failure                    | `WebViewAttachFailed`, `WebViewAttachErrorCode`                                                                                       |
| Browser zoom                              | `ZoomEnabled` (user zoom; on Linux stored only, use the zoom menu roles with `MenuShortcut`), `Zoom` (25..500), `ZoomChanged`         |
| Browser load                              | `NavigationStarting` (cancelable), `NewWindowRequested`, `ContentLoading`, `ContentLoaded`, `InitialContentLoaded`                    |
| Browser load failure                      | `ContentLoadFailed` (`Uri`, `ErrorDomain`, `long ErrorCode`, `ErrorMessage`)                                                          |
| JavaScript execution                      | `ExecuteScriptAsync`, `PhotinoScriptException`                                                                                        |

`Initialize()` creates the native window and WebView without showing it; `Show()` and `Hide()` control visibility without destroying the window. Window state, DPI scaling, monitor queries and Linux chromeless drag/resize configuration are described in [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#window-model).

### JavaScript execution

`PhotinoWindow.ExecuteScriptAsync(string script, CancellationToken cancellationToken = default)` runs JavaScript in the current document and returns the engine's JSON text as `Task<string>`. It may be called from any thread; the call is marshalled to the UI thread and the task completes asynchronously. `null` and `undefined` are returned as `"null"`, and a cyclic object is returned as `"null"`. DOM nodes, functions and promises serialize as `"{}"` on Windows, while macOS and Linux treat them as an unsupported result type and fail the task with `NotSupportedException`.

A JavaScript exception fails the task with `PhotinoScriptException` (`Message` is always present; `Name`, `LineNumber`, `ColumnNumber` and `DetailJson` are set when the engine provides them). Parallel calls are accepted independently and may complete in a different order; execution ordering is determined by the underlying web engine. `CancellationToken` cancels only the pending .NET wait; it does not stop JavaScript that is already running. Calling before the window is initialized or after it has been closed throws `InvalidOperationException`; closing the window while a call is pending fails the task with `ObjectDisposedException`.

```csharp
var title = await window.ExecuteScriptAsync("document.title");
```

Native ABI and threading details are described in [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#javascript-execution).

### Native menus

Menus are a tree and are dispatched by the platform. `PhotinoApplication.MainMenu` applies to every window without a menu of its own, and `PhotinoWindow.Menu` overrides it for a single window. A `null` or empty `PhotinoMenu` on a window clears its own menu and falls back to `MainMenu` (or the platform default on macOS); an empty menu cannot suppress `MainMenu` for a single window. On macOS, AppKit always presents an application menu bar: without a custom menu, PhotinoX installs a default application menu (application, Edit and Window menus). On Windows and Linux, a window has no menu bar unless a menu is assigned.

```csharp
var modifiers = PhotinoMenuShortcutModifiers.Primary | PhotinoMenuShortcutModifiers.Shift;

var file = PhotinoMenuItem.Submenu("file", "File");
file.Items
    .AddCommand("hello", "Hello", shortcut: new PhotinoMenuShortcut("H", modifiers))
    .AddSeparator()
    .AddCommand("quit", "Quit", PhotinoMenuItemRole.Quit);

application
    .SetMainMenu(new PhotinoMenu().AddSubmenu(file))
    .RegisterMenuItemInvokedHandler((_, e) =>
        Console.WriteLine(
            $"{e.ItemId} from {(e.Window is null ? "the application menu" : "a window menu")}"));
```

Menu tree validation, role and shortcut behavior, runtime state changes, frozen structure and item lookup APIs are described in [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#menus).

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

WebView2 runtime availability and auto-install, environment reuse, user data folder and browser feature toggles are described in [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#webview-runtime-behavior).

### Compatibility

These changes may require source-level updates for applications that use older Photino.NET event names, `WaitForClose()`-based startup, focus-in/focus-out event handlers, old bool-returning close handlers, direct `Point` / `Size` / `string` event payloads, older `WebMessageReceived` handlers that only expected a message string, or the previous separate fullscreen/maximized/minimized state model now replaced by `WindowState`.

### Native runtime foundation

The managed API is built on the updated `PhotinoX.Native` runtime. Platform-specific native behavior is described in [ARCHITECTURE.md](https://github.com/ivanvoyager/PhotinoX/blob/master/ARCHITECTURE.md#native-runtime-foundation) and in the [PhotinoX.Native architecture](https://github.com/ivanvoyager/PhotinoX.Native/blob/master/ARCHITECTURE.md).

## Core (ecosystem)

- [**PhotinoX.App**](https://github.com/ivanvoyager/PhotinoX.App) - application composition layer for PhotinoX desktop applications.
- [**PhotinoX.Cpp**](https://github.com/ivanvoyager/PhotinoX.Cpp) - a modern cross-platform C++20 desktop application framework built on native OS WebViews.
- [**PhotinoX.Native**](https://github.com/ivanvoyager/PhotinoX.Native) - native binaries for Windows/macOS/Linux.
- [**PhotinoX.Blazor**](https://github.com/ivanvoyager/PhotinoX.Blazor) - Blazor integration for building native desktop applications with PhotinoX.
- [**PhotinoX.Server**](https://github.com/ivanvoyager/PhotinoX.Server) - optional local static-file server for SPA and static web assets.
- [**PhotinoX.Samples**](https://github.com/ivanvoyager/PhotinoX.Samples) - sample projects showcasing common PhotinoX scenarios.

## Application hosting with PhotinoX.App

For applications that need dependency injection, configuration, logging, or initialization services, use [**PhotinoX.App**](https://github.com/ivanvoyager/PhotinoX.App). It provides an application builder based on Microsoft.Extensions infrastructure, while keeping the core PhotinoX API lightweight and independent of application hosting concerns.

See [**PhotinoX.App.Dashboard**](https://github.com/ivanvoyager/PhotinoX.App/tree/master/Samples/PhotinoX.App.Dashboard) for a complete sample application using dependency injection, configuration, logging, and initialization services.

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
dotnet test    tests/PhotinoX.Tests.csproj -c Release
dotnet pack    Photino.NET/PhotinoX.csproj -c Release -o artifacts
```
> `PhotinoX.Tests` covers `PhotinoSynchronizationContext`, `PhotinoDispatcher` and the application run lifecycle. The dispatcher tests call the native prepared-run exports, so `PhotinoX.Native` must be available from the package or a local native build. The message-loop async scenario runs on Windows; on other platforms it is reported as skipped.
>
> CI: see [`.github/workflows/build.yml`](https://github.com/ivanvoyager/PhotinoX/blob/master/.github/workflows/build.yml) (Windows build + test + pack + upload `.nupkg`/`.snupkg`, and macOS dispatcher tests).

## Contributing

Issues and PRs are welcome. Keep PRs focused, minimal, and consistent with the rest of PhotinoX.

## Contributors

<a href="https://github.com/ivanvoyager/PhotinoX/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=ivanvoyager/PhotinoX" />
</a>

## License

PhotinoX is licensed under **Apache-2.0**.