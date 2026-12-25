# NavigationHistorySmoke

Manual smoke sample for the `PhotinoWindow` navigation history API: `CanGoBack`, `CanGoForward`, `GoBack()`, `GoForward()`, `CanReload`, `Reload()`, and `CurrentUrl`. The window also has a `Navigate` menu with the `GoBack`, `GoForward`, and `Reload` roles, so the menu roles and their dynamic enabled state can be exercised together with the API.

The sample starts a local HTTP server with `page1`/`page2`/`page3` pages and opens them in a PhotinoX window. A local server is used instead of local files so `history.pushState`/`replaceState` work with a real origin.

It writes to the console and to `navigation-history-smoke.log` in the output directory:

- DOM `pointerdown`/`mousedown`/`pointerup`/`mouseup`/`auxclick`/`click` events for non-primary buttons (`button`/`buttons`) — mouse Back/Forward buttons appear here;
- `ready`/`pageshow`/`popstate` page signals;
- `CurrentUrl`, `CanGoBack`, and `CanGoForward` changes;
- automated lifecycle checks before initialization and after the window is closed (`PASS`/`FAIL`).

## Run

```bash
dotnet run -c Release -f net10.0 --project Samples/NavigationHistorySmoke/NavigationHistorySmoke.csproj
```

## Manual steps

1. Click the `page2` and `page3` links to build navigation history.
2. Use the on-page `GoBack()` / `GoForward()` buttons to exercise the managed API on any platform.
3. Use the `Navigate` menu: `Back` (`Primary+[`), `Forward` (`Primary+]`), and `Reload` run the `GoBack`, `GoForward`, and `Reload` roles and become enabled or disabled as the engine history and loaded content change.
4. Press the physical mouse Back/Forward buttons: WebView2 on Windows and the native handlers on macOS/Linux navigate the same engine history. DOM `button = 3/4` events are logged on Windows/macOS; on Linux WebKitGTK cannot expose them, so PhotinoX.Native consumes GDK 8/9 instead (no DOM `button = 0`).
5. Click `pushState /spa/one` and `replaceState /spa/two` and watch `STATE` lines: `CurrentUrl` updates while `CanGoBack`/`CanGoForward` reflect the engine history.
6. Close the window: the post-close checks run and the final `Navigation history smoke: PASS|FAIL` line is printed.

Expected behavior: `CurrentUrl` is `null` before initialization and after close; `about:blank` is returned as a normal URL when the engine reports it; `GoBack()`/`GoForward()` are asynchronous, so read `CurrentUrl` after the page signal or `ContentLoaded`. Mouse Back/Forward side buttons navigate the same engine history on Windows, macOS and Linux.
