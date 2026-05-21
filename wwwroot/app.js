const state = {
  records: []
};

const els = {
  manualTab: document.querySelector("#manualTab"),
  uploadTab: document.querySelector("#uploadTab"),
  manualForm: document.querySelector("#manualForm"),
  uploadForm: document.querySelector("#uploadForm"),
  manualTitle: document.querySelector("#manualTitle"),
  manualContent: document.querySelector("#manualContent"),
  markdownFile: document.querySelector("#markdownFile"),
  recordCount: document.querySelector("#recordCount"),
  recordList: document.querySelector("#recordList"),
  searchInput: document.querySelector("#searchInput"),
  searchButton: document.querySelector("#searchButton"),
  searchResults: document.querySelector("#searchResults"),
  chatForm: document.querySelector("#chatForm"),
  chatInput: document.querySelector("#chatInput"),
  chatLog: document.querySelector("#chatLog"),
  statusText: document.querySelector("#statusText")
};

els.manualTab.addEventListener("click", () => setMode("manual"));
els.uploadTab.addEventListener("click", () => setMode("upload"));
els.manualForm.addEventListener("submit", addManualRecord);
els.uploadForm.addEventListener("submit", uploadRecord);
els.searchButton.addEventListener("click", search);
els.searchInput.addEventListener("keydown", event => {
  if (event.key === "Enter") {
    search();
  }
});
els.chatForm.addEventListener("submit", chat);

loadRecords();

function setMode(mode) {
  const isManual = mode === "manual";
  els.manualTab.classList.toggle("active", isManual);
  els.uploadTab.classList.toggle("active", !isManual);
  els.manualForm.classList.toggle("hidden", !isManual);
  els.uploadForm.classList.toggle("hidden", isManual);
}

async function loadRecords() {
  const response = await fetch("/api/records");
  state.records = await response.json();
  renderRecords();
}

async function addManualRecord(event) {
  event.preventDefault();
  setStatus("Adding record...");

  const response = await fetch("/api/records/manual", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      title: els.manualTitle.value,
      content: els.manualContent.value
    })
  });

  if (!response.ok) {
    return showError(response);
  }

  els.manualTitle.value = "";
  els.manualContent.value = "";
  await loadRecords();
  setStatus("Record added");
}

async function uploadRecord(event) {
  event.preventDefault();
  const file = els.markdownFile.files[0];
  if (!file) {
    setStatus("Choose a markdown file first");
    return;
  }

  setStatus("Uploading file...");
  const form = new FormData();
  form.append("file", file);

  const response = await fetch("/api/records/upload", {
    method: "POST",
    body: form
  });

  if (!response.ok) {
    return showError(response);
  }

  els.markdownFile.value = "";
  await loadRecords();
  setStatus("File uploaded");
}

async function search() {
  const query = els.searchInput.value.trim();
  if (!query) {
    els.searchResults.innerHTML = "";
    return;
  }

  setStatus("Searching...");
  const response = await fetch(`/api/search?q=${encodeURIComponent(query)}`);
  const results = await response.json();
  renderResults(results);
  setStatus(`${results.length} result${results.length === 1 ? "" : "s"}`);
}

async function chat(event) {
  event.preventDefault();
  const message = els.chatInput.value.trim();
  if (!message) {
    return;
  }

  appendMessage("user", message);
  els.chatInput.value = "";
  setStatus("Retrieving context...");

  const response = await fetch("/api/chat", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ message })
  });

  if (!response.ok) {
    return showError(response);
  }

  const payload = await response.json();
  appendMessage("assistant", payload.answer, payload.sources);
  setStatus("Ready");
}

function renderRecords() {
  els.recordCount.textContent = `${state.records.length} record${state.records.length === 1 ? "" : "s"}`;
  els.recordList.innerHTML = "";

  if (state.records.length === 0) {
    els.recordList.innerHTML = `<li><div class="record-meta">No records yet.</div></li>`;
    return;
  }

  for (const record of [...state.records].reverse()) {
    const li = document.createElement("li");
    li.innerHTML = `
      <div class="record-title">${escapeHtml(record.title)}</div>
      <div class="record-meta">${escapeHtml(record.sourceType)} · ${new Date(record.createdAt).toLocaleString()}</div>
    `;
    els.recordList.append(li);
  }
}

function renderResults(results) {
  els.searchResults.innerHTML = "";

  if (results.length === 0) {
    els.searchResults.innerHTML = `<div class="result-card"><p>No matching chunks found.</p></div>`;
    return;
  }

  for (const result of results) {
    const card = document.createElement("article");
    card.className = "result-card";
    card.innerHTML = `
      <div class="result-title">${escapeHtml(result.recordTitle)}</div>
      <div class="result-score">Chunk ${result.chunkIndex + 1} · Score ${result.score}</div>
      <p>${escapeHtml(result.text)}</p>
    `;
    els.searchResults.append(card);
  }
}

function appendMessage(role, text, sources = []) {
  const message = document.createElement("div");
  message.className = `message ${role}`;
  message.textContent = text;

  if (sources.length > 0) {
    const sourceList = document.createElement("div");
    sourceList.className = "source-list";
    for (const source of sources) {
      const sourceChip = document.createElement("div");
      sourceChip.className = "source-chip";
      sourceChip.textContent = `${source.recordTitle}: ${source.text.slice(0, 220)}${source.text.length > 220 ? "..." : ""}`;
      sourceList.append(sourceChip);
    }
    message.append(sourceList);
  }

  els.chatLog.append(message);
  els.chatLog.scrollTop = els.chatLog.scrollHeight;
}

async function showError(response) {
  const payload = await response.json().catch(() => ({ error: "Something went wrong." }));
  setStatus(payload.error || "Something went wrong.");
}

function setStatus(text) {
  els.statusText.textContent = text;
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#039;");
}
