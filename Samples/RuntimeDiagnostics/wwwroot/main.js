(function () {
    const hostList = document.getElementById("host-list");
    const photinoxList = document.getElementById("photinox-list");
    const platformList = document.getElementById("platform-list");
    const dispatchList = document.getElementById("dispatch-list");

    const platformNames = {
        0: "Windows",
        1: "Linux",
        2: "MacOS"
    };

    function post(message) {
        if (window.external && typeof window.external.sendMessage === "function") {
            window.external.sendMessage(message);
            return;
        }

        renderError("Photino host bridge is not available.");
    }

    function render(info) {
        const platform = get(info, "Platform");
        const platformName = typeof platform === "number"
            ? platformNames[platform] || String(platform)
            : String(platform || "-");

        renderRows(hostList, [
            ["Platform", platformName],
            ["OS", get(info, "OSDescription")],
            ["OS architecture", formatArchitecture(get(info, "OSArchitecture"))],
            ["Process", formatArchitecture(get(info, "ProcessArchitecture"))],
            [".NET", get(info, "FrameworkDescription")]
        ]);

        renderRows(photinoxList, [
            ["Native", get(info, "NativeVersion")],
            ["Engine", get(info, "WebViewEngine")],
            ["WebView", get(info, "WebViewRuntimeVersion")]
        ]);

        const platformRows = getPlatformRows(info, platformName);
        const platformSection = document.querySelector(".platform-section");

        if (platformRows.length === 0) {
            platformSection.hidden = true;
        } else {
            platformSection.hidden = false;
            renderRows(platformList, platformRows);
        }
    }

    function getPlatformRows(info, platformName) {
        if (platformName === "Windows") {
            const windows = get(info, "Windows") || {};

            return compactRows([
                ["WebView2 runtime", get(windows, "WebView2RuntimeVersion")]
            ]);
        }

        if (platformName === "Linux") {
            const linux = get(info, "Linux") || {};

            return compactRows([
                ["glibc", get(linux, "GlibcVersion")],
                ["GTK", get(linux, "GtkVersion")],
                ["WebKitGTK API", get(linux, "WebKitGtkApiTarget")],
                ["WebKitGTK runtime", get(linux, "WebKitGtkRuntimeVersion")]
            ]);
        }

        if (platformName === "MacOS") {
            const macOS = get(info, "MacOS") || {};

            return compactRows([
                ["WebKit", get(macOS, "WebKitVersion")]
            ]);
        }

        return [];
    }

    function compactRows(rows) {
        return rows.filter(([, value]) =>
            value !== null &&
            value !== undefined &&
            value !== "");
    }

    function renderRows(container, rows) {
        container.innerHTML = rows
            .map(([name, value]) => {
                const text = normalizeValue(value);

                return `
                    <div>
                      <dt>${escapeHtml(name)}</dt>
                      <dd title="${escapeHtml(text)}">${escapeHtml(text)}</dd>
                    </div>
                `;
            })
            .join("");
    }

    function renderDispatchChecks(payload) {
        const checks = get(payload, "DispatcherChecks") || [];

        if (checks.length === 0) {
            renderDispatchPending("No checks reported");
            return;
        }

        dispatchList.innerHTML = checks.map((check) => {
            const passed = get(check, "Passed") === true;
            const name = normalizeValue(get(check, "Name"));
            const detail = normalizeValue(get(check, "Detail"));
            const status = passed ? "PASS" : "FAIL";
            const stateClass = passed ? "dispatch-check--pass" : "dispatch-check--fail";

            return `
                <li class="dispatch-check ${stateClass}">
                  <span class="dispatch-status">${status}</span>
                  <span class="dispatch-name">${escapeHtml(name)}</span>
                  <span class="dispatch-detail" title="${escapeHtml(detail)}">${escapeHtml(detail)}</span>
                </li>
            `;
        }).join("");
    }

    function renderDispatchPending(message) {
        dispatchList.innerHTML = `
            <li class="dispatch-check dispatch-check--pending">
              <span class="dispatch-status">...</span>
              <span class="dispatch-name">${escapeHtml(message)}</span>
              <span class="dispatch-detail"></span>
            </li>
        `;
    }

    function renderError(message) {
        renderRows(hostList, [["Error", message]]);
        renderRows(photinoxList, []);
        renderRows(platformList, []);
    }

    function get(source, name) {
        if (!source) {
            return null;
        }

        if (Object.prototype.hasOwnProperty.call(source, name)) {
            return source[name];
        }

        const camelName = name.charAt(0).toLowerCase() + name.slice(1);

        if (Object.prototype.hasOwnProperty.call(source, camelName)) {
            return source[camelName];
        }

        return null;
    }

    function normalizeValue(value) {
        if (value === null || value === undefined || value === "") {
            return "-";
        }

        return String(value);
    }

    function formatArchitecture(value) {
        return normalizeValue(value).toLowerCase();
    }

    function escapeHtml(value) {
        return String(value ?? "-")
            .replaceAll("&", "\u0026amp;")
            .replaceAll("<", "\u0026lt;")
            .replaceAll(">", "\u0026gt;")
            .replaceAll('"', "\u0026quot;")
            .replaceAll("'", "\u0026#39;");
    }

    if (window.external && typeof window.external.receiveMessage === "function") {
        window.external.receiveMessage(function (message) {
            try {
                const payload = JSON.parse(message);

                if (get(payload, "DispatcherChecks")) {
                    renderDispatchChecks(payload);
                    return;
                }

                render(payload);
            } catch (error) {
                console.error("Invalid runtime info message.", error, message);
                renderError("Invalid runtime info message.");
            }
        });
    }

    const runButton = document.getElementById("dispatch-run");
    const shutdownButton = document.getElementById("dispatch-shutdown");

    if (runButton) {
        runButton.addEventListener("click", function () {
            post("dispatchChecks");
        });
    }

    if (shutdownButton) {
        shutdownButton.addEventListener("click", function () {
            shutdownButton.disabled = true;
            renderDispatchPending("Closing the window - post-shutdown results go to the console and dispatch-shutdown.log");
            post("dispatchShutdown");
        });
    }

    post("getRuntimeInfo");
    post("dispatchChecks");
})();
