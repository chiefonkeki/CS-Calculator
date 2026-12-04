const calculatorEl = document.querySelector(".calculator");
const evaluateUrl = calculatorEl.dataset.evaluateUrl;

const el = {
    expression: document.getElementById("expression"),
    result: document.getElementById("result"),
    statusMode: document.getElementById("statusMode"),
    statusAngle: document.getElementById("statusAngle"),
    statusBase: document.getElementById("statusBase"),
    baseReadout: document.getElementById("baseReadout"),
    angleKey: document.getElementById("angleKey"),
};

const state = { expression: "", mode: "sci", angle: "deg", base: "dec" };

// Which digits are valid in each number base
const BASE_DIGITS = {
    bin: "01",
    oct: "01234567",
    dec: "0123456789",
    hex: "0123456789ABCDEF",
};

// ---------- CLICK HANDLING (one listener for everything) ----------
calculatorEl.addEventListener("click", (event) => {
    const button = event.target.closest("button");
    if (!button || button.disabled) return;

    // Keys that type something into the expression
    if (button.dataset.insert !== undefined) {
        state.expression += button.dataset.insert;
        render();
        return;
    }

    // Keys that do something
    switch (button.dataset.action) {
        case "clear":
            state.expression = "";
            el.result.textContent = "0";
            break;
        case "delete":
            state.expression = state.expression.trimEnd().slice(0, -1);
            break;
        case "equals":
            calculate();
            break;
        case "mode":
            setMode(button.dataset.value);
            break;
        case "angle":
            state.angle = state.angle === "deg" ? "rad" : "deg";
            break;
        case "base":
            setBase(button.dataset.value);
            break;
    }
    render();
});

// ---------- MODES ----------
function setMode(mode) {
    state.mode = mode;
    state.expression = "";                 // start fresh in a new mode
    el.result.textContent = "0";

    document.querySelectorAll(".calc-panel").forEach((panel) => {
        panel.hidden = panel.dataset.panel !== mode;
    });
    document.querySelectorAll(".tab").forEach((tab) => {
        tab.classList.toggle("active", tab.dataset.value === mode);
    });
}

function setBase(base) {
    state.base = base;
    state.expression = "";                 // digits may no longer be valid
    el.result.textContent = "0";

    document.querySelectorAll('[data-action="base"]').forEach((key) => {
        key.classList.toggle("active", key.dataset.value === base);
    });
}

// ---------- DRAWING THE SCREEN ----------
function render() {
    el.expression.textContent = state.expression;

    // Status chips
    el.statusMode.textContent = state.mode.toUpperCase();
    el.statusAngle.textContent = state.angle.toUpperCase();
    el.angleKey.textContent = state.angle.toUpperCase();
    el.statusBase.textContent = state.base.toUpperCase();

    el.statusAngle.hidden = state.mode !== "sci";
    el.statusBase.hidden = state.mode !== "prog";
    el.baseReadout.hidden = state.mode !== "prog";

    // Disable digits that are invalid in the current base (PROG only)
    const activeBase = state.mode === "prog" ? state.base : "dec";
    const allowed = BASE_DIGITS[activeBase];
    document.querySelectorAll("[data-digit]").forEach((key) => {
        key.disabled = !allowed.includes(key.dataset.digit);
    });
    // Whole numbers only in PROG mode
    document.querySelectorAll(".dot").forEach((key) => {
        key.disabled = state.mode === "prog";
    });
}

// PROG mode: show the result in all four bases (backend fills this later)
function updateBaseReadout(values) {
    document.getElementById("outHex").textContent = values.hex ?? "0";
    document.getElementById("outDec").textContent = values.dec ?? "0";
    document.getElementById("outOct").textContent = values.oct ?? "0";
    document.getElementById("outBin").textContent = values.bin ?? "0";
}

// ---------- TALKING TO THE C# BACKEND ----------
async function calculate() {
    const params = new URLSearchParams({
        expression: state.expression,
        mode: state.mode,
        angle: state.angle,
        numberBase: state.base,
    });

    try {
        const response = await fetch(`${evaluateUrl}?${params}`);
        const data = await response.json();
        el.result.textContent = data.result;
        if (data.bases) updateBaseReadout(data.bases);
    } catch {
        el.result.textContent = "Error";
    }
}

render();