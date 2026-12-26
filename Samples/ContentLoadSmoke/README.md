# ContentLoadSmoke

Automated smoke sample for the `PhotinoWindow` content load events: `ContentLoading`, `ContentLoaded`, `InitialContentLoaded`, and `ContentLoadFailed`.

The sample starts an embedded HTTP server on a loopback port and drives the window through the following scenarios:

- a successful load raises `ContentLoading` and `ContentLoaded` and no `ContentLoadFailed`;
- a connection to a closed loopback port raises `ContentLoadFailed` with a backend domain and code, and the internal error page raises no `ContentLoading` or `ContentLoaded`;
- a load after the failure succeeds normally (recovery);
- a navigation cancelled in `NavigationStarting` raises no `ContentLoadFailed` and no content events;
- a slow navigation superseded by a new one raises no `ContentLoadFailed` for the superseded load;
- a navigation started from inside the `ContentLoadFailed` handler works and reports only the original failure;
- navigating to the same failing URL twice reports a failure each time.

It writes the result of each check and the final `Content load smoke: PASS|FAIL (exit=N)` line to the console and to `content-load-smoke.log` in the output directory, then closes the window.

## Run

```bash
dotnet run -c Release -f net10.0 --project Samples/ContentLoadSmoke/ContentLoadSmoke.csproj
```

Expected behavior: the run finishes with `Content load smoke: PASS (exit=0)`. Error domains and codes are platform-specific: `CoreWebView2.WebErrorStatus` on Windows, an `NSError` domain on macOS, and a GLib GError domain on Linux. TLS certificate failures are not part of this sample.
