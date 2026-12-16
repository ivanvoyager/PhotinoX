# ChromelessMenuDemo

Single chromeless window with a native menu and a custom HTML title bar.

Which menu:

- The window uses only its own menu (`window.Menu` in managed, `Window::SetMenu` in C++). No application menu is assigned.
- The menu has `File` (`Say Hello`, `Quit`), `View` (`Reload`, `Open DevTools`, zoom, `Show Status` checkbox), and `Help` (`About`).
- On Windows and Linux the menu belongs to the window; on Linux it is drawn as a `GtkMenuBar` inside the window. On macOS it is presented through the shared application menu bar.

Demonstrates:

- A chromeless window with a custom title bar and resize grips.
- Attaching a native menu to a window rather than to the application.
- Runtime state: the `Show Status` checkbox toggles the status area from both the menu and the HTML page.
- JSON messaging and menu invocation logging.
