# MenuDemo

Native application and window menus across Windows, macOS, and Linux.

Which menu:

- The main window uses the application menu (`application.MainMenu` in managed, `Application::SetMainMenu` in C++). Every window without its own menu shares it.
- `File → New Window` opens a child window that inherits the application menu.
- `File → New Window with Own Menu` opens a child window whose own menu (`window.Menu` in managed, `Window::SetMenu` in C++) overrides the application menu for that window.
- The application menu has `File` (new windows, `Say hello`, `Quit`), `Edit` (platform roles, with an `(Unsupported)` suffix when the current platform cannot execute the role), `View` (`Reload`, `Open DevTools`, zoom, `Toggle Full Screen`, `Details Panel` checkbox), `Window` (`Close Child Window`, minimize/maximize/close roles), and `Help` (`About`, `Demo Info`).
- The `Window` and `Help` top-level submenus use the native container roles `WindowMenu` and `HelpMenu`.

Demonstrates:

- An application menu shared by several windows and a per-window menu override.
- Commands with shortcuts, separators, roles, and runtime state changes.
- Runtime state: `Details Panel` checkbox, enabling/disabling and renaming `Say hello`, and `Close Child Window` enabled only while child windows exist.
- Role capability checks through `IsSupported` / `IsRoleSupported`.
- JSON messaging between the controller and the HTML page, with menu invocations logged in the page.
