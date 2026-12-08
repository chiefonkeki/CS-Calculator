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
const SUPERSCRIPT_CHARACTERS = {
    "0": "⁰",
    "1": "¹",
    "2": "²",
    "3": "³",
    "4": "⁴",
    "5": "⁵",
    "6": "⁶",
    "7": "⁷",
    "8": "⁸",
    "9": "⁹",
    "-": "⁻",
};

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
    el.expression.textContent = formatExpression(state.expression);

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

function formatExpression(expression) {
    const formattedFunctions = formatFunctionCalls(expression);

    return formattedFunctions.replace(/\^(\(-?\d+(?:\.\d+)?\)|-?\d+(?:\.\d+)?)/g, (_, exponent) => {
        const digits = exponent.replace(/[()]/g, "");
        return Array.from(digits, (character) => SUPERSCRIPT_CHARACTERS[character] ?? character).join("");
    });
}

function formatFunctionCalls(expression) {
    let formatted = "";
    let position = 0;

    while (position < expression.length) {
        const absoluteValuePrefix = "abs(";
        const squareRootPrefix = "√(";
        const isAbsoluteValue = expression.startsWith(absoluteValuePrefix, position);
        const isSquareRoot = expression.startsWith(squareRootPrefix, position);

        if (isAbsoluteValue || isSquareRoot) {
            const prefix = isAbsoluteValue ? absoluteValuePrefix : squareRootPrefix;
            const openPosition = position + prefix.length - 1;
            const closePosition = findMatchingParenthesis(expression, openPosition);
            const argumentEnd = closePosition === -1 ? expression.length : closePosition;
            const argument = formatFunctionCalls(expression.slice(openPosition + 1, argumentEnd));

            if (isAbsoluteValue) {
                formatted += `|${argument}${closePosition === -1 ? "" : "|"}`;
            } else {
                const needsGrouping = /[+−×÷^]/.test(argument);
                formatted += `√${needsGrouping ? `(${argument}${closePosition === -1 ? "" : ")"}` : argument}`;
            }

            position = closePosition === -1 ? expression.length : closePosition + 1;
            continue;
        }

        if (expression[position] === "(") {
            const closePosition = findMatchingParenthesis(expression, position);
            const argumentEnd = closePosition === -1 ? expression.length : closePosition;
            formatted += `(${formatFunctionCalls(expression.slice(position + 1, argumentEnd))}${closePosition === -1 ? "" : ")"}`;
            position = closePosition === -1 ? expression.length : closePosition + 1;
            continue;
        }

        formatted += expression[position];
        position++;
    }

    return formatted;
}

function findMatchingParenthesis(expression, openPosition) {
    let depth = 0;

    for (let position = openPosition; position < expression.length; position++) {
        if (expression[position] === "(") {
            depth++;
        } else if (expression[position] === ")" && --depth === 0) {
            return position;
        }
    }

    return -1;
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