const summaryElement = document.getElementById("window-summary");
const detailsPanel = document.getElementById("details-panel");
const closeChildButton = document.getElementById("close-child");
const logElement = document.getElementById("log");
const clearLogButton = document.getElementById("clear-log");

function send(command) {
    window.external.sendMessage(command);
}

function appendLog(message) {
    const line = `[${new Date().toLocaleTimeString()}] ${message}`;
    logElement.textContent += `${logElement.textContent ? "\n" : ""}${line}`;
    logElement.scrollTop = logElement.scrollHeight;
}

function applyInit(message) {
    const role = message.isMain
        ? "Main window — shared application menu"
        : message.hasOwnMenu
            ? `Child window #${message.windowId} — own window menu`
            : `Child window #${message.windowId} — shared application menu`;

    summaryElement.textContent = `${role} · ${message.title}`;
}

function applyState(message) {
    detailsPanel.hidden = !message.detailsVisible;
    closeChildButton.disabled = !message.closeChildEnabled;

    document.getElementById("state-hello-enabled").textContent = message.helloEnabled ? "yes" : "no";
    document.getElementById("state-hello-text").textContent = message.helloText;
    document.getElementById("state-details-checked").textContent = message.detailsVisible ? "yes" : "no";
    document.getElementById("state-zoom").textContent = `${message.zoom}%`;
    document.getElementById("state-zoom-enabled").textContent = message.zoomEnabled ? "yes" : "no";
    document.getElementById("state-close-child-enabled").textContent = message.closeChildEnabled ? "yes" : "no";
    document.getElementById("state-window-count").textContent = `${message.windowCount} / ${message.childCount}`;
}

document.querySelectorAll("[data-command]").forEach(button => {
    button.addEventListener("click", () => send(button.dataset.command));
});

clearLogButton.addEventListener("click", () => {
    logElement.textContent = "";
});

window.external.receiveMessage(message => {
    let payload;

    try {
        payload = JSON.parse(message);
    }
    catch {
        appendLog(message);
        return;
    }

    if (payload.type === "init")
        applyInit(payload);
    else if (payload.type === "state")
        applyState(payload);
    else if (payload.type === "log")
        appendLog(payload.message);
});
