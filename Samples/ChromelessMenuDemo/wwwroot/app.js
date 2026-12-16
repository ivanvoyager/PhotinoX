const send = command => window.external.sendMessage(command);

const titlebar = document.getElementById("titlebar");
const statusPanel = document.getElementById("status-panel");
const statusLine = document.getElementById("status-line");
const logElement = document.getElementById("log");

function appendLog(message) {
    const line = `[${new Date().toLocaleTimeString()}] ${message}`;
    logElement.textContent += `${logElement.textContent ? "\n" : ""}${line}`;
    logElement.scrollTop = logElement.scrollHeight;
}

function applyState(message) {
    statusPanel.hidden = !message.showStatus;
    statusLine.textContent = `Show status: ${message.showStatus ? "yes" : "no"}`;
}

let dragStartX = 0;
let dragStartY = 0;
let dragPending = false;

titlebar.addEventListener("pointerdown", event => {
    if (event.button !== 0 || event.target.closest("button"))
        return;

    dragStartX = event.clientX;
    dragStartY = event.clientY;
    dragPending = true;
    titlebar.setPointerCapture(event.pointerId);
});

titlebar.addEventListener("pointermove", event => {
    if (!dragPending)
        return;

    if (Math.abs(event.clientX - dragStartX) < 4 && Math.abs(event.clientY - dragStartY) < 4)
        return;

    dragPending = false;
    send("begindrag");
});

titlebar.addEventListener("pointerup", event => {
    dragPending = false;

    if (titlebar.hasPointerCapture(event.pointerId))
        titlebar.releasePointerCapture(event.pointerId);
});

titlebar.addEventListener("pointercancel", event => {
    dragPending = false;

    if (titlebar.hasPointerCapture(event.pointerId))
        titlebar.releasePointerCapture(event.pointerId);
});

titlebar.addEventListener("dblclick", event => {
    if (event.button !== 0 || event.target.closest("button"))
        return;

    dragPending = false;
    event.preventDefault();
    send("maximize");
});

const hasNativeMenuBar = !/Mac/i.test(navigator.platform || navigator.userAgent);

if (hasNativeMenuBar)
    document.querySelectorAll(".grip.Top").forEach(grip => grip.remove());

function resizeEdgeFor(grip, event) {
    const corner = 8;
    let edge = grip.dataset.edge;

    if (edge === "Top" || edge === "Bottom") {
        if (event.clientX < corner) {
            if (edge === "Bottom" || !hasNativeMenuBar)
                edge += "Left";
        }
        else if (event.clientX > window.innerWidth - corner) {
            if (edge === "Bottom" || !hasNativeMenuBar)
                edge += "Right";
        }
    }
    else if (edge === "Left" || edge === "Right") {
        if (event.clientY < corner) {
            if (!hasNativeMenuBar)
                edge = "Top" + edge;
        }
        else if (event.clientY > window.innerHeight - corner) {
            edge = "Bottom" + edge;
        }
    }

    return edge;
}

function resizeCursorFor(edge) {
    if (edge === "TopLeft" || edge === "BottomRight")
        return "nwse-resize";

    if (edge === "TopRight" || edge === "BottomLeft")
        return "nesw-resize";

    if (edge === "Top" || edge === "Bottom")
        return "ns-resize";

    return "ew-resize";
}

document.querySelectorAll(".grip").forEach(grip => {
    grip.addEventListener("pointermove", event => {
        grip.style.cursor = resizeCursorFor(resizeEdgeFor(grip, event));
    });

    grip.addEventListener("pointerleave", () => {
        grip.style.cursor = resizeCursorFor(grip.dataset.edge);
    });

    grip.addEventListener("pointerdown", event => {
        if (event.button !== 0)
            return;

        event.preventDefault();
        send(`beginresize-${resizeEdgeFor(grip, event)}`);
    });
});

document.getElementById("min").addEventListener("click", () => send("minimize"));
document.getElementById("max").addEventListener("click", () => send("maximize"));
document.getElementById("close").addEventListener("click", () => send("close"));
document.getElementById("toggle-status").addEventListener("click", () => send("toggle-status"));
document.getElementById("say-hello").addEventListener("click", () => send("say-hello"));
document.getElementById("clear-log").addEventListener("click", () => { logElement.textContent = ""; });

window.external.receiveMessage(message => {
    let payload;

    try {
        payload = JSON.parse(message);
    }
    catch {
        appendLog(message);
        return;
    }

    if (payload.type === "state")
        applyState(payload);
    else if (payload.type === "log")
        appendLog(payload.message);
});
