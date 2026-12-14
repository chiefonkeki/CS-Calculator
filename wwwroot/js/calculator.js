
const calculatorEl = document.querySelector(".calculator");
const evaluateUrl = calculatorEl.dataset.evaluateUrl;

const $ = (id) => document.getElementById(id);

const MODES = [
    { id: "sci", name: "Scientific", icon: "fx" },
    { id: "disc", name: "Discrete", icon: "nCr" },
    { id: "bin", name: "Binary", icon: "2" },
    { id: "oct", name: "Octal", icon: "8" },
    { id: "hex", name: "Hexadecimal", icon: "16" },
    { id: "logic", name: "Logic Gates", icon: "&" },
    { id: "truth", name: "Truth Table", icon: "T/F" },
    { id: "sets", name: "Sets", icon: "∪" },
    { id: "conv", name: "Base Convert", icon: "⇄" }
];

const BASE_DIGITS = {
    bin: "01",
    oct: "01234567",
    dec: "0123456789",
    hex: "0123456789ABCDEF"
};

const state = {
    view: "calc",
    mode: "sci",
    expression: "",
    angle: "deg",
    base: "dec",
    shift: false,
    menuIndex: 0,
    steps: [],
    stepIndex: 0
};

const modeInfo = () =>
    MODES.find((m) => m.id === state.mode);

const activeBase = () => {
    if (["bin", "oct", "hex"].includes(state.mode)) {
        return state.mode;
    }

    return state.mode === "conv" ? state.base : "dec";
};

function allowedDigits() {
    if (state.mode === "logic" || state.mode === "truth") {
        return "01";
    }

    return BASE_DIGITS[activeBase()];
}

$("viewMenu").innerHTML = MODES.map((m, i) => `
    <div class="menu-item" data-i="${i}">
        <b>${m.icon}</b>
        <span>${m.name}</span>
    </div>
`).join("");

calculatorEl.addEventListener("click", (e) => {

    const item = e.target.closest(".menu-item");

    if (item) {
        openMode(MODES[Number(item.dataset.i)].id);
        render();
        return;
    }

    const button = e.target.closest("button");

    if (!button || button.disabled || button.hidden) {
        return;
    }

    const d = button.dataset;

    if (d.nav) {
        navigate(d.nav);
    }
    else if (d.insert !== undefined) {
        type(d);
    }
    else if (d.action) {
        actions[d.action]?.(d);
    }

    render();
});

function type(d) {

    if (state.view === "menu") {
        const n = Number(d.insert);

        if (n >= 1 && n <= MODES.length) {
            openMode(MODES[n - 1].id);
        }

        return;
    }

    if (state.view !== "calc") {
        return;
    }

    const value =
        state.shift && d.shift !== undefined
            ? d.shift
            : d.insert;

    state.expression += value;

    state.shift = false;
}

const actions = {

    shift() {
        state.shift = !state.shift;
    },

    menu() {
        state.view = "menu";

        state.menuIndex = MODES.findIndex(
            (m) => m.id === state.mode
        );
    },

    back() {
        if (state.view === "steps") {
            state.view = "calc";
        }
        else if (state.view === "calc") {
            state.view = "menu";
        }
        else {
            state.view = "calc";
        }
    },

    ok() {
        if (state.view === "menu") {
            openMode(MODES[state.menuIndex].id);
        }
        else if (state.view === "steps") {
            nextStep();
        }
        else {
            calculate(false);
        }
    },

    equals() {
        if (state.view === "calc") {
            calculate(false);
        }
    },

    steps() {
        if (state.view === "calc") {
            calculate(true);
        }
    },

    clear() {
        if (state.view === "calc") {
            state.expression = "";
            $("result").textContent = "0";
            $("tableOut").hidden = true;
            $("baseReadout").hidden = true;
        }
    },

    delete() {
        if (state.view === "calc") {
            state.expression = state.expression.slice(0, -1);
        }
    },

    angle() {
        state.angle =
            state.angle === "deg" ? "rad" : "deg";
    },

    base(d) {
        state.base = d.value;
        state.expression = "";
        $("result").textContent = "0";
    }
};

function openMode(id) {

    state.mode = id;
    state.base = "dec";
    state.expression = "";
    state.view = "calc";
    state.steps = [];
    state.stepIndex = 0;
    state.shift = false;

    $("result").textContent = "0";
    $("tableOut").hidden = true;
    $("baseReadout").hidden = true;
}

function navigate(dir) {

    if (state.view === "menu") {

        const step = {
            left: -1,
            right: 1,
            up: -3,
            down: 3
        }[dir];

        const next = state.menuIndex + step;

        if (next >= 0 && next < MODES.length) {
            state.menuIndex = next;
        }
    }

    else if (state.view === "steps") {

        const step =
            dir === "up" || dir === "left" ? -1 : 1;

        state.stepIndex = Math.min(
            Math.max(state.stepIndex + step, 0),
            state.steps.length - 1
        );
    }
}

function nextStep() {

    if (state.stepIndex < state.steps.length - 1) {
        state.stepIndex++;
    }
    else {
        state.view = "calc";
    }
}

function render() {

    $("viewMenu").hidden = state.view !== "menu";
    $("viewCalc").hidden = state.view !== "calc";
    $("viewSteps").hidden = state.view !== "steps";

    // Highlight selected menu item.
    document.querySelectorAll(".menu-item").forEach((m) => {
        m.classList.toggle(
            "sel",
            Number(m.dataset.i) === state.menuIndex
        );
    });


    $("expression").textContent =
        formatExpression(state.expression);

    $("statusMode").textContent =
        state.view === "menu"
            ? "MENU"
            : modeInfo().name.toUpperCase();


    const flags = [];

    if (state.shift) flags.push("S");

    if (state.mode === "sci") {
        flags.push(state.angle.toUpperCase());
    }

    if (["bin", "oct", "hex", "conv"].includes(state.mode)) {
        flags.push(activeBase().toUpperCase());
    }

    $("statusFlags").textContent = flags.join("  ");

    $("angleKey").hidden = state.mode !== "sci";
    $("angleKey").textContent = state.angle.toUpperCase();
    $("baseReadout").hidden =
        !["bin", "oct", "hex", "conv"].includes(state.mode);

    
    document.querySelectorAll(".panel").forEach((panel) => {

        const modes = panel.dataset.modes.split(" ");

        panel.hidden = !modes.includes(state.mode);
    });

    calculatorEl.querySelectorAll("[data-only]").forEach((button) => {

        const modes = button.dataset.only.split(" ");

        button.hidden = !modes.includes(state.mode);
    });

    const allowed = allowedDigits();

    calculatorEl.querySelectorAll("[data-digit]").forEach((button) => {

        button.disabled =
            !allowed.includes(button.dataset.digit);
    });


    if (state.mode === "conv") {

        calculatorEl.querySelectorAll(
            '.panel[data-modes~="conv"] [data-insert]'
        ).forEach((button) => {
            button.hidden = true;
        });
    }

    calculatorEl.querySelector(".shift")
        .classList.toggle("on", state.shift);


    calculatorEl.querySelectorAll('[data-action="base"]')
        .forEach((button) => {

            button.classList.toggle(
                "on",
                button.dataset.value === state.base
            );
        });

    if (state.view === "steps" && state.steps.length) {

        $("stepTitle").textContent =
            `STEP ${state.stepIndex + 1} / ${state.steps.length}`;

        $("stepBody").textContent =
            state.steps[state.stepIndex];
    }
}


function formatExpression(expression) {

    return expression
        .replaceAll("*", "×")
        .replaceAll("/", "÷")
        .replaceAll("-", "−");
}

function showTable(table) {

    const out = $("tableOut");

    out.hidden = !table;

    if (!table) return;

    out.innerHTML =
        "<table><tr>" +
        table.headers.map((h) => `<th>${h}</th>`).join("") +
        "</tr>" +
        table.rows.map((r) =>
            "<tr>" +
            r.map((c) => `<td>${c}</td>`).join("") +
            "</tr>"
        ).join("") +
        "</table>";
}

function updateBaseReadout(v) {

    $("outHex").textContent = v.hex ?? "0";
    $("outDec").textContent = v.dec ?? "0";
    $("outOct").textContent = v.oct ?? "0";
    $("outBin").textContent = v.bin ?? "0";
}

// Send calculation to the MVC controller.
async function calculate(wantSteps) {

    if (!state.expression.trim()) {
        $("result").textContent = "Enter an expression";
        return;
    }

    const params = new URLSearchParams({
        expression: state.expression,
        mode: state.mode,
        angle: state.angle,
        numberBase: activeBase(),
        steps: String(wantSteps)
    });

    try {

        const response = await fetch(
            `${evaluateUrl}?${params.toString()}`
        );

        if (!response.ok) {
            throw new Error("Server error");
        }

        const data = await response.json();

        if (data.error) {
            $("result").textContent = data.error;
            showTable(null);
            state.steps = [];
            render();
            return;
        }

        $("result").textContent = data.result ?? "0";

        showTable(data.table);

        if (data.bases) {
            updateBaseReadout(data.bases);
        }

        state.steps = data.steps ?? [];

        if (wantSteps) {

            if (state.steps.length > 0) {
                state.stepIndex = 0;
                state.view = "steps";
            }
            else {
                $("result").textContent = "No steps available";
            }
        }

    }
    catch (error) {

        console.error(error);

        $("result").textContent =
            "Calculation error";
    }

    render();
}

render();
