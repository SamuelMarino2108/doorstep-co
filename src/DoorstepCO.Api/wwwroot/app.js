"use strict";

const issueTexts = {
    Empty: () => "La dirección está vacía.",
    Unparseable: () => "No se reconoce como una dirección urbana (tipo de vía, número, cruce y placa).",
    RuralAddress: () => "Parece una dirección rural (vereda, finca, km…) y no sigue la nomenclatura urbana.",
    UnrecognizedText: (detail) => `No se reconoce un texto y se dejó al final: «${detail}».`,
    TextBeforeAddress: (detail) => `Hay un texto antes de la dirección y se dejó al final: «${detail}».`,
    ZeroNumber: () => "La vía, el cruce o la placa es 0.",
    PlateNumberOutOfRange: () => "El número de placa es demasiado alto.",
    NamedRoad: () => "La vía está escrita por su nombre y no se conoce su número oficial. Revisa que exista.",
    IncompleteComplement: (detail) => `Falta el valor de un complemento o no se reconoce: «${detail}».`,
    CorrectedTypo: (detail) => `El tipo de vía parecía mal escrito y se corrigió: «${detail}».`,
    RoadNumberOutOfRange: () => "El número de la vía o del cruce es mayor que los de Bogotá (calle 245, carrera 160).",
    NonStandardAddress: () => "No tiene vía, solo complementos, y no sigue la nomenclatura urbana.",
    DoubleLetterRoad: () => "La vía o el cruce tiene dos letras, y en Bogotá no existen vías así. Revisa cuál es la correcta.",
};

const issueNames = {
    Empty: "Dirección vacía",
    Unparseable: "No se reconoce la dirección",
    RuralAddress: "Dirección rural",
    UnrecognizedText: "Texto que no se reconoce",
    TextBeforeAddress: "Texto antes de la dirección",
    ZeroNumber: "Vía, cruce o placa en 0",
    PlateNumberOutOfRange: "Placa demasiado alta",
    NamedRoad: "Vía escrita por su nombre",
    IncompleteComplement: "Complemento incompleto",
    CorrectedTypo: "Tipo de vía corregido",
    RoadNumberOutOfRange: "Vía o cruce fuera de rango",
    NonStandardAddress: "Solo complementos, sin vía",
    DoubleLetterRoad: "Vía con dos letras",
};

const severeIssues = new Set(["Empty", "Unparseable", "RuralAddress"]);

const localityAlertTexts = {
    "Dirección incompleta": "No se reconocen la vía y el cruce, o el cruce no está en Catastro.",
    "Falta la placa": "Solo tiene la vía y el cruce. La localidad es la de esa esquina.",
    "Otro municipio": "La dirección nombra otro municipio.",
    "Revisar Sur o Este": "Parece que falta escribir Sur o Este.",
    "Localidad no coincide": "La dirección nombra una localidad distinta a la de su placa.",
    "Límite de localidad": "La placa o el cruce está entre dos localidades.",
    "Placa no encontrada": "La localidad es la de la placa más cercana en la misma cuadra.",
    "Dirección no encontrada": "Ni la placa ni su cuadra están en Catastro. Si hay localidad, es la escrita o una estimada.",
};

const batchErrorTexts = {
    EmptyFile: "El archivo está vacío.",
    MissingAddressColumn: "No encontramos una columna de direcciones en la primera fila.",
    AmbiguousAddressColumn: "Hay varias columnas de direcciones y ninguna se llama DIRECCION.",
    MissingLocalityColumn: "El archivo no tiene una columna LOCALIDAD en la primera fila.",
    VerifiedFileUnavailable: "No se pudo leer o guardar la lista de verificadas. Si está abierta en Excel, ciérrala; si la editaste, revisa que todas las localidades existan.",
    UnreadableFile: "No se pudo abrir el archivo. ¿Es un Excel .xlsx válido?",
    UnsupportedFileType: "Solo se aceptan archivos .csv y .xlsx.",
    FileTooLarge: "El archivo supera el tamaño máximo de 10 MB.",
};

const roadTypeLabels = {
    Calle: "Calle",
    Carrera: "Carrera",
    Diagonal: "Diagonal",
    Transversal: "Transversal",
    Avenida: "Avenida",
    AvenidaCalle: "Avenida calle",
    AvenidaCarrera: "Avenida carrera",
};

const complementLabels = {
    Apartamento: "Apartamento",
    Torre: "Torre",
    Interior: "Interior",
    Bloque: "Bloque",
    Casa: "Casa",
    Manzana: "Manzana",
    Lote: "Lote",
    Conjunto: "Conjunto",
    ConjuntoResidencial: "Conjunto residencial",
};

const genericError = "Algo salió mal. Intenta de nuevo en unos segundos.";

const $ = (id) => document.getElementById(id);

function show(element, text) {
    element.textContent = text;
    element.hidden = false;
}

function hide(...elements) {
    elements.forEach((element) => { element.hidden = true; });
}

async function postJson(url, body) {
    const response = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
    });
    if (!response.ok) {
        throw new Error(await errorText(response));
    }
    return response.json();
}

async function errorText(response) {
    const problem = await response.json().catch(() => null);
    return batchErrorTexts[problem?.code] ?? genericError;
}

/* Single address */

const singleForm = $("single-form");
const addressInput = $("address");
const singleModes = {
    localities: { action: "Asignar localidad", result: $("locality-result") },
    normalize: { action: "Normalizar", result: $("normalize-result") },
};
let singleMode = "localities";
let hasSingleResult = false;

function showSingleResult() {
    Object.entries(singleModes).forEach(([mode, { result }]) => {
        result.hidden = !hasSingleResult || mode !== singleMode;
    });
}

document.querySelectorAll("[name=single-mode]").forEach((option) => option.addEventListener("change", () => {
    singleMode = option.value;
    $("single-submit").textContent = singleModes[singleMode].action;
    showSingleResult();
}));

singleForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    hide($("single-error"));
    try {
        const address = addressInput.value;
        const [result, locality] = await Promise.all([
            postJson("normalize", { address }),
            postJson("localities", { address }),
        ]);
        renderResult(result);
        renderLocality(locality, result.normalized);
        hasSingleResult = true;
    } catch {
        hasSingleResult = false;
        show($("single-error"), genericError);
    }
    showSingleResult();
});

document.querySelectorAll("[data-example]").forEach((chip) => {
    chip.addEventListener("click", () => {
        addressInput.value = chip.dataset.example;
        singleForm.requestSubmit();
    });
});

function copyOnClick(button, source) {
    button.addEventListener("click", async () => {
        await navigator.clipboard.writeText(source.textContent);
        button.textContent = "Copiada";
        setTimeout(() => { button.textContent = "Copiar"; }, 1500);
    });
}

copyOnClick($("copy"), $("normalized"));
copyOnClick($("copy-locality"), $("locality"));

function renderResult(result) {
    const normalized = $("normalized");
    normalized.textContent = result.normalized ?? "No se pudo normalizar";
    normalized.classList.toggle("empty", result.normalized === null);
    $("copy").hidden = result.normalized === null;

    const percent = Math.round(result.confidence * 100);
    const bar = $("confidence-bar");
    $("confidence-value").textContent = `${percent} %`;
    bar.style.width = `${percent}%`;
    bar.style.background = percent >= 80 ? "var(--good)" : percent >= 50 ? "var(--warn)" : "var(--bad)";

    const issues = $("issues");
    issues.replaceChildren(...result.issues.map((issue) => {
        const item = document.createElement("li");
        const text = issueTexts[issue.code];
        item.textContent = text ? text(issue.detail) : issue.message;
        item.classList.toggle("severe", severeIssues.has(issue.code));
        return item;
    }));
    if (result.issues.length === 0) {
        const item = document.createElement("li");
        item.className = "ok";
        item.textContent = "Sin problemas detectados.";
        issues.append(item);
    }

    $("components").replaceChildren(...componentsOf(result.address).map(([label, value]) => {
        const wrapper = document.createElement("div");
        const term = document.createElement("dt");
        const description = document.createElement("dd");
        term.textContent = label;
        description.textContent = value;
        wrapper.append(term, description);
        return wrapper;
    }));
}

function renderLocality({ correction, alert }, normalized) {
    const locality = $("locality");
    locality.textContent = correction ?? "Sin localidad";
    locality.classList.toggle("empty", correction === null);
    $("copy-locality").hidden = correction === null;

    const item = listItem(alert ? "" : "Sin alertas.");
    if (alert) {
        const name = document.createElement("strong");
        name.textContent = alert;
        item.append(name, localityAlertTexts[alert] ? `: ${localityAlertTexts[alert]}` : "");
    } else {
        item.className = "ok";
    }
    $("locality-alert").replaceChildren(item);

    const address = $("locality-address");
    address.hidden = normalized === null;
    address.textContent = `Dirección leída: ${normalized}`;
}

function componentsOf(address) {
    if (!address) {
        return [];
    }

    return [
        ["Tipo de vía", roadTypeLabels[address.roadType] ?? address.roadType],
        ["Vía", formatRoad(address.road)],
        ["Cruce", formatRoad(address.cross)],
        ["Placa", String(address.plateNumber)],
        ...address.complements.map((complement) => [
            complementLabels[complement.type] ?? complement.type,
            complement.value,
        ]),
    ];
}

function formatRoad(road) {
    const parts = [road.name ?? `${road.number}${road.letter ?? ""}${road.secondLetter ?? ""}`];
    if (road.isBis) {
        parts.push(road.bisLetter ? `BIS ${road.bisLetter}` : "BIS");
    }
    if (road.quadrant) {
        parts.push(road.quadrant.toUpperCase());
    }
    return parts.join(" ");
}

/* Batch file */

const dropzone = $("dropzone");
const fileInput = $("file");
const processButton = $("process");
let selectedFile = null;
let downloadUrl = null;
let batchUrl = "localities/batch";

document.querySelectorAll("[name=mode]").forEach((option) => option.addEventListener("change", () => {
    batchUrl = `${option.value}/batch`;
    document.querySelectorAll("[data-mode]").forEach((hint) => { hint.hidden = hint.dataset.mode !== option.value; });
    hideBatchResult();
}));

function hideBatchResult() {
    hide($("batch-status"), $("batch-error"), $("batch-summary"), $("column-form"));
}

function selectFile(file) {
    selectedFile = file ?? null;
    hideBatchResult();
    dropzone.classList.toggle("has-file", selectedFile !== null);
    processButton.disabled = selectedFile === null;
    const text = $("dropzone-text");
    if (selectedFile) {
        text.textContent = `${selectedFile.name} · ${formatSize(selectedFile.size)}`;
    } else {
        text.innerHTML = "<strong>Arrastra tu archivo aquí</strong> o haz clic para elegirlo";
    }
}

function formatSize(bytes) {
    return bytes < 1024 * 1024
        ? `${Math.max(1, Math.round(bytes / 1024))} KB`
        : `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

fileInput.addEventListener("change", () => selectFile(fileInput.files[0]));

["dragenter", "dragover"].forEach((type) => dropzone.addEventListener(type, (event) => {
    event.preventDefault();
    dropzone.classList.add("dragging");
}));

["dragleave", "drop"].forEach((type) => dropzone.addEventListener(type, (event) => {
    event.preventDefault();
    dropzone.classList.remove("dragging");
}));

dropzone.addEventListener("drop", (event) => selectFile(event.dataTransfer.files[0]));

processButton.addEventListener("click", () => processFile());

$("column-form").addEventListener("submit", (event) => {
    event.preventDefault();
    processFile($("column").value);
});

async function processFile(addressColumn) {
    if (!selectedFile) {
        return;
    }

    hideBatchResult();
    processButton.disabled = true;
    processButton.textContent = "Procesando…";
    try {
        const form = new FormData();
        form.append("file", selectedFile);
        if (addressColumn) {
            form.append("addressColumn", addressColumn);
        }
        const response = await fetch(batchUrl, { method: "POST", body: form });
        if (!response.ok) {
            showBatchError(await response.json().catch(() => null));
            return;
        }

        const blob = await response.blob();
        const fileName = fileNameOf(response) ?? "normalizada";
        if (downloadUrl) {
            URL.revokeObjectURL(downloadUrl);
        }
        downloadUrl = URL.createObjectURL(blob);
        download(downloadUrl, fileName);

        const status = $("batch-status");
        const link = document.createElement("a");
        link.href = downloadUrl;
        link.download = fileName;
        link.textContent = fileName;
        status.replaceChildren("Listo. Se descargó ", link, ".");
        status.hidden = false;
        showSummary(JSON.parse(response.headers.get("X-Batch-Summary")));
    } catch {
        show($("batch-error"), genericError);
    } finally {
        processButton.disabled = selectedFile === null;
        processButton.textContent = "Procesar archivo";
    }
}

function showBatchError(problem) {
    const text = batchErrorTexts[problem?.code] ?? genericError;
    if (!problem?.columns) {
        show($("batch-error"), text);
        return;
    }

    $("column-question").textContent = `${text} ¿Cuál usamos?`;
    $("column").replaceChildren(...problem.columns.map((name) => new Option(name, name)));
    $("column-form").hidden = false;
}

function showSummary({ addressColumn, rows, cleanRows, findings }) {
    $("summary-rows").textContent = rows;
    $("summary-clean").textContent = cleanRows;
    $("summary-review").textContent = rows - cleanRows;
    $("summary-findings").replaceChildren(...findings.map(({ name, count, firstRows }) => {
        const item = document.createElement("li");
        const title = document.createElement("strong");
        title.textContent = `${issueNames[name] ?? name}: ${count}`;
        const where = document.createElement("span");
        where.className = "finding-rows";
        where.textContent = `${count === 1 ? "Fila" : "Filas"} ${firstRows.join(", ")}${count > firstRows.length ? "…" : ""}`;
        item.append(title, where);
        return item;
    }));
    $("summary-column").textContent = `Direcciones leídas de la columna «${addressColumn}». `
        + "Este resumen solo se ve aquí: no se agrega al archivo.";
    $("batch-summary").hidden = false;
}

function fileNameOf(response) {
    const disposition = response.headers.get("Content-Disposition") ?? "";
    const encoded = disposition.match(/filename\*=UTF-8''([^;]+)/i);
    if (encoded) {
        return decodeURIComponent(encoded[1]);
    }
    const plain = disposition.match(/filename="?([^";]+)"?/i);
    return plain ? plain[1] : null;
}

function download(url, fileName) {
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    document.body.append(link);
    link.click();
    link.remove();
}

/* Verified addresses: only where the server keeps the list, never on the public demo */

const localities = [
    "USAQUEN", "CHAPINERO", "SANTA FE", "SAN CRISTOBAL", "USME", "TUNJUELITO", "BOSA", "KENNEDY", "FONTIBON",
    "ENGATIVA", "SUBA", "BARRIOS UNIDOS", "TEUSAQUILLO", "LOS MARTIRES", "ANTONIO NARINO", "PUENTE ARANDA",
    "CANDELARIA", "RAFAEL URIBE URIBE", "CIUDAD BOLIVAR", "SUMAPAZ",
];

const skipReasonTexts = {
    PendingAlert: "todavía tiene una alerta",
    UnknownLocality: "no tiene una localidad conocida",
    ConflictingLocalities: "aparece con localidades distintas",
};

const maxDetails = 50;
let sendVerified = null;

function closePreview() {
    sendVerified = null;
    $("verified-file").value = "";
    hide($("verified-preview"));
}

async function previewVerified(send) {
    closePreview();
    hide($("verified-status"), $("verified-error"));
    try {
        const summary = await send(false);
        const toSave = summary.added.length + summary.changed.length;
        $("verified-summary").textContent = `${summary.added.length} nuevas, ${summary.changed.length} cambian, `
            + `${summary.unchangedCount} ya estaban y ${summary.skipped.length} se omiten.`;
        const details = [
            ...summary.changed.map((change) => `${change.address}: ${change.from} → ${change.to}`),
            ...summary.skipped.map((row) => `Se omite ${row.address}: ${skipReasonTexts[row.reason] ?? row.reason}.`),
        ];
        const shown = details.slice(0, maxDetails);
        if (details.length > shown.length) {
            shown.push(`Y ${details.length - shown.length} más.`);
        }
        $("verified-details").replaceChildren(...shown.map(listItem));
        $("verified-confirm").disabled = toSave === 0;
        $("verified-preview").hidden = false;
        sendVerified = send;
    } catch (error) {
        show($("verified-error"), error instanceof TypeError ? genericError : error.message);
    }
}

function listItem(text) {
    const item = document.createElement("li");
    item.textContent = text;
    return item;
}

$("verified-form").addEventListener("submit", (event) => {
    event.preventDefault();
    const entry = { address: $("verified-address").value, locality: $("verified-locality").value };
    previewVerified((confirm) => postJson(`verified-addresses?confirm=${confirm}`, entry));
});

$("verified-file").addEventListener("change", () => {
    const file = $("verified-file").files[0];
    if (!file) {
        return;
    }
    previewVerified(async (confirm) => {
        const form = new FormData();
        form.append("file", file);
        const response = await fetch(`verified-addresses/batch?confirm=${confirm}`, { method: "POST", body: form });
        if (!response.ok) {
            throw new Error(await errorText(response));
        }
        return response.json();
    });
});

$("verified-confirm").addEventListener("click", async () => {
    const send = sendVerified;
    if (!send) {
        return;
    }
    closePreview();
    try {
        const summary = await send(true);
        show($("verified-status"), `Listo. Se guardaron ${summary.added.length + summary.changed.length}.`);
        $("verified-form").reset();
        await searchVerified();
    } catch (error) {
        show($("verified-error"), error instanceof TypeError ? genericError : error.message);
    }
});

$("verified-cancel").addEventListener("click", closePreview);

async function searchVerified() {
    const response = await fetch(`verified-addresses?search=${encodeURIComponent($("verified-search").value)}`);
    if (!response.ok) {
        show($("verified-error"), await errorText(response));
        return;
    }
    const found = await response.json();
    $("verified-results").replaceChildren(...(found.length > 0
        ? found.map((entry) => listItem(`${entry.address} · ${entry.locality}`))
        : [listItem("No hay direcciones para mostrar.")]));
}

$("verified-search-form").addEventListener("submit", (event) => {
    event.preventDefault();
    hide($("verified-error"));
    searchVerified();
});

async function showVerifiedIfEnabled() {
    const response = await fetch("features");
    if (!response.ok || !(await response.json()).verifiedAddresses) {
        return;
    }
    $("verified-locality").append(...localities.map((name) => new Option(name, name)));
    $("verified").hidden = false;
    await searchVerified();
}

showVerifiedIfEnabled().catch(() => {});
