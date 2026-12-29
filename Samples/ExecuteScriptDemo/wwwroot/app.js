(function () {
  "use strict";

  var examples = [
    {
      label: "Read DOM: document.title",
      script: "document.title"
    },
    {
      label: "Modify DOM: change background color",
      script: "document.body.style.backgroundColor = '#fef3c7';\n'background color changed'"
    },
    {
      label: "Return JSON object",
      script: "({ title: document.title, url: location.href })"
    },
    {
      label: "Return array",
      script: "[1, 2, 3].map(x => x * 2)"
    },
    {
      label: "Throw Error (PhotinoScriptException)",
      script: "throw new Error('Demo error')"
    },
    {
      label: "DOM node (WebView2 and WebKit differ)",
      script: "document.body"
    }
  ];

  var exampleSelect = document.getElementById("example-select");
  var scriptEditor = document.getElementById("script-editor");
  var executeButton = document.getElementById("execute-button");
  var executeMeta = document.getElementById("execute-meta");
  var resultOutput = document.getElementById("result-output");
  var exceptionPanel = document.getElementById("exception-panel");
  var exceptionTitle = document.getElementById("exception-title");
  var exceptionOutput = document.getElementById("exception-output");
  var backgroundButton = document.getElementById("background-button");
  var parallelButton = document.getElementById("parallel-button");
  var cancelButton = document.getElementById("cancel-button");
  var asyncResults = document.getElementById("async-results");

  var nextRequestId = 1;

  examples.forEach(function (example, index) {
    var option = document.createElement("option");
    option.value = String(index);
    option.textContent = example.label;
    exampleSelect.appendChild(option);
  });

  exampleSelect.value = "2";
  scriptEditor.value = examples[2].script;

  exampleSelect.addEventListener("change", function () {
    var example = examples[Number(exampleSelect.value)];
    if (example)
      scriptEditor.value = example.script;
  });

  executeButton.addEventListener("click", function () {
    sendRequest({
      type: "execute",
      script: scriptEditor.value
    });

    executeMeta.textContent = "Running...";
    resultOutput.className = "output";
    resultOutput.textContent = "Running...";
    exceptionPanel.classList.add("hidden");
  });

  backgroundButton.addEventListener("click", function () {
    sendRequest({ type: "background" });
  });

  parallelButton.addEventListener("click", function () {
    sendRequest({ type: "parallel" });
  });

  cancelButton.addEventListener("click", function () {
    sendRequest({ type: "cancel" });
  });

  window.external.receiveMessage(function (message) {
    var data;

    try {
      data = JSON.parse(message);
    } catch (error) {
      return;
    }

    if (data.type === "result" && data.operation === "execute") {
      renderPlaygroundResult(data);
    } else if (data.type === "result") {
      renderAsyncResult(data);
    } else if (data.type === "error") {
      renderPlaygroundError({
        message: data.message || "Unknown error."
      });
    }
  });

  function sendRequest(payload) {
    payload.requestId = String(nextRequestId++);
    window.external.sendMessage(JSON.stringify(payload));
  }

  function renderPlaygroundResult(data) {
    executeMeta.textContent = "Elapsed: " + data.elapsedMs + " ms";
    exceptionPanel.classList.add("hidden");

    if (data.outcome === "result") {
      resultOutput.className = "output ok";
      resultOutput.textContent = data.resultJson;
      return;
    }

    resultOutput.className = "output";
    resultOutput.textContent = "(no result)";
    renderExceptionPanel(data.outcome, data.error);
  }

  function renderPlaygroundError(error) {
    executeMeta.textContent = "";
    resultOutput.className = "output";
    resultOutput.textContent = "(no result)";
    renderExceptionPanel("error", error);
  }

  function renderExceptionPanel(outcome, error) {
    exceptionPanel.classList.remove("hidden");
    exceptionTitle.textContent = exceptionTitleFor(outcome);

    var lines = [];
    if (!error) {
      lines.push("No error details were provided.");
    } else {
      lines.push("Type: " + error.type);
      lines.push("Message: " + error.message);
      if (error.name)
        lines.push("Name: " + error.name);
      if (error.line !== null && error.line !== undefined)
        lines.push("Line: " + error.line);
      if (error.column !== null && error.column !== undefined)
        lines.push("Column: " + error.column);
      if (error.detail)
        lines.push("Detail: " + error.detail);
    }

    exceptionOutput.textContent = lines.join("\n");
  }

  function exceptionTitleFor(outcome) {
    switch (outcome) {
      case "javascriptException":
        return "JavaScript exception";
      case "notSupported":
        return "Not supported by this web engine";
      case "cancelled":
        return "Waiting cancelled";
      default:
        return "Error";
    }
  }

  function renderAsyncResult(data) {
    if (data.operation === "parallel") {
      appendAsyncCard("Parallel calls", data.elapsedMs, function (body) {
        var note = document.createElement("p");
        note.className = "hint";
        note.textContent = "Execution order is determined by the web engine.";
        body.appendChild(note);

        (data.items || []).forEach(function (item, index) {
          body.appendChild(renderAsyncItem("Call " + (index + 1), item));
        });
      });
      return;
    }

    var isCancel = data.operation === "cancel";
    var title = isCancel
      ? "Cancel waiting after 250 ms"
      : "Background thread call";

    appendAsyncCard(title, data.elapsedMs, function (body) {
      if (isCancel) {
        var note = document.createElement("p");
        note.className = "hint";
        note.textContent = "The wait was cancelled, but the script kept running: the page stays blocked until the 2-second loop finishes.";
        body.appendChild(note);
      }

      body.appendChild(renderSingleOutcome(data));
    });
  }

  function appendAsyncCard(title, elapsedMs, fill) {
    var card = document.createElement("article");
    card.className = "async-result";

    var heading = document.createElement("h3");
    heading.textContent = title;
    card.appendChild(heading);

    var meta = document.createElement("div");
    meta.className = "meta";
    meta.textContent = typeof elapsedMs === "number" ? "Elapsed: " + elapsedMs + " ms" : "";
    card.appendChild(meta);

    var body = document.createElement("div");
    card.appendChild(body);
    fill(body);

    asyncResults.appendChild(card);
  }

  function renderAsyncItem(label, item) {
    var container = document.createElement("div");
    container.className = "async-item";

    var title = document.createElement("div");
    title.className = "meta";
    title.textContent = label + (typeof item.elapsedMs === "number" ? " - " + item.elapsedMs + " ms" : "");
    container.appendChild(title);

    var script = document.createElement("div");
    script.className = "script";
    script.textContent = item.script;
    container.appendChild(script);

    container.appendChild(renderSingleOutcome(item));
    return container;
  }

  function renderSingleOutcome(data) {
    var wrapper = document.createElement("div");

    var badge = document.createElement("span");
    badge.className = "badge " + (data.outcome === "result" ? "ok" : "error");
    badge.textContent = outcomeLabel(data.outcome);
    wrapper.appendChild(badge);

    var output = document.createElement("pre");
    if (data.outcome === "result") {
      output.textContent = data.resultJson;
    } else if (data.error) {
      var lines = [data.error.message];
      if (data.error.name)
        lines.push("Name: " + data.error.name);
      if (data.error.line !== null && data.error.line !== undefined)
        lines.push("Line: " + data.error.line);
      if (data.error.column !== null && data.error.column !== undefined)
        lines.push("Column: " + data.error.column);
      if (data.error.detail)
        lines.push("Detail: " + data.error.detail);
      output.textContent = lines.join("\n");
    } else {
      output.textContent = "(no result)";
    }

    wrapper.appendChild(output);
    return wrapper;
  }

  function outcomeLabel(outcome) {
    switch (outcome) {
      case "result":
        return "Result";
      case "javascriptException":
        return "JavaScript exception";
      case "notSupported":
        return "NotSupportedException";
      case "cancelled":
        return "Cancelled";
      default:
        return "Error";
    }
  }
})();
