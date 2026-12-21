(function (root) {
"use strict";

const PREC = { "↔":1,"⇔":1, "→":2,"⇒":2, "∨":3,"↓":3, "⊕":4,"⊙":4, "∧":5,"↑":5, "⊂":6,"⊆":6,"∈":6,"∉":6,
  "<<":7,">>":7, "+":8,"-":8,"∪":8,"∖":8,"Δ":8, "*":9,"/":9,"×":9,"÷":9,"mod":9,"∩":9, "^":10 };
const SYNTAX = "Syntax ERROR", MATH = "Math ERROR";

function lex(src, base, noFn) {
  const out = []; let s = src.replace(/−/g, "-"), m;
  const num = { 2: /^[01]+/, 8: /^[0-7]+/, 10: /^\d+/, 16: /^[0-9A-F]+/ }[base] || /^(\d+\.?\d*|\.\d+)(E[+-]?\d+)?/;
  while ((s = s.replace(/^\s+/, ""))) {
    if ((m = s.match(/^(<<|>>|mod)/))) out.push({ t: "op", v: m[0] });
    else if ((m = s.match(/^(TRU|FAL|Ans)/))) out.push({ t: "id", v: m[0] });
    else if ((m = s.match(num))) out.push({ t: "num", v: m[0] });
    else if (!noFn && (m = s.match(/^(?:[A-Za-z]+|Σ)(?=\()/))) out.push({ t: "fn", v: m[0] });
    else if ((m = s.match(/^[ℤℚℝℕπ]/)) || (m = s.match(/^[A-Za-z]/))) out.push({ t: "id", v: m[0] });
    else if ((m = s.match(/^[({\[]/))) out.push({ t: "(", set: m[0] !== "(" });
    else if ((m = s.match(/^[)}\]]/))) out.push({ t: ")" });
    else if ((m = s.match(/^,/))) out.push({ t: "," });
    else if ((m = s.match(/^[∀∃]/))) out.push({ t: "q", v: m[0] });
    else if ((m = s.match(/^[↔⇔→⇒∨↓⊕⊙∧↑⊂⊆∈∉∪∖Δ∩×÷+\-*\/^!′¬≡]/))) out.push({ t: "op", v: m[0] });
    else throw SYNTAX;
    s = s.slice(m[0].length);
  }
  return out;
}

function parse(toks, implicit) {
  let p = 0;
  const peek = () => toks[p];
  const opnd = (t) => t && (t.t === "num" || t.t === "id" || t.t === "fn" || t.t === "(" || t.t === "q" || (t.t === "op" && t.v === "¬"));
  function args() {
    const a = [];
    if (peek() && peek().t === ")") { p++; return a; }
    do { a.push(expr(0)); } while (peek() && peek().t === "," && ++p);
    if (!peek() || peek().t !== ")") throw SYNTAX;
    p++; return a;
  }
  function primary() {
    const t = toks[p++];
    if (!t) throw SYNTAX;
    if (t.t === "num" || t.t === "id") return { k: "v", v: t.v, num: t.t === "num" };
    if (t.t === "fn") { if (!peek() || peek().t !== "(") throw SYNTAX; p++; return { k: "f", n: t.v, a: args() }; }
    if (t.t === "(") { const a = args(); return a.length === 1 && !t.set ? { k: "g", a: a[0] } : { k: "l", a }; }
    throw SYNTAX;
  }
  function unary() {
    const t = peek();
    if (t && t.t === "q") {
      p++;
      const v = toks[p++];
      if (!v || v.t !== "id") throw SYNTAX;
      return { k: "q", q: t.v, v: v.v, a: unary() };
    }
    if (t && t.t === "op" && (t.v === "-" || t.v === "¬")) { p++; return { k: "u", op: t.v, a: t.v === "-" ? expr(10) : unary() }; }
    if (t && t.t === "op" && t.v === "+") { p++; return unary(); }
    let n = primary();
    while (peek() && peek().t === "op" && (peek().v === "!" || peek().v === "′")) n = { k: "u", op: toks[p++].v, a: n, post: 1 };
    return n;
  }
  function expr(min) {
    let l = unary();
    for (;;) {
      const t = peek(); if (!t) break;
      let op;
      if (t.t === "op" && PREC[t.v] !== undefined) op = t.v;
      else if (implicit && opnd(t)) op = implicit;
      else break;
      const pr = PREC[op]; if (pr < min) break;
      if (t.t === "op") p++;
      l = { k: "b", op, l, r: expr(op === "^" ? pr : pr + 1) };
    }
    return l;
  }
  const tree = expr(0);
  if (p < toks.length) throw SYNTAX;
  return tree;
}

const kids = (n) => n.k === "b" ? [n.l, n.r] : n.k === "u" || n.k === "g" || n.k === "q" ? [n.a] : n.k === "l" || n.k === "f" ? n.a : [];
const walk = (n, f) => { f(n); kids(n).forEach((c) => walk(c, f)); };

function freeVars(n, bound, out) {
  if (n.k === "v") {
    if (!n.num && !["TRU", "FAL"].includes(n.v) && !bound.has(n.v) && !out.includes(n.v)) out.push(n.v);
  }
  else if (n.k === "q") freeVars(n.a, new Set([...bound, n.v]), out);
  else kids(n).forEach((c) => freeVars(c, bound, out));
  return out;
}

function fmtN(x, eng) {
  if (!isFinite(x)) throw MATH;
  if (x === 0) return "0";
  if (eng) { const e = Math.floor(Math.log10(Math.abs(x)) / 3) * 3; return +(x / 10 ** e).toPrecision(10) + (e ? "E" + e : ""); }
  return String(+x.toPrecision(10)).replace("e+", "E").replace("e-", "E-");
}
const fact = (n) => { if (n < 0 || n !== Math.floor(n) || n > 170) throw MATH; let r = 1; for (let i = 2; i <= n; i++) r *= i; return r; };
const gcd = (a, b) => (b ? gcd(b, a % b) : Math.abs(a));
const A2D = (r, d) => (d ? (r * 180) / Math.PI : r);
const D2R = (x, d) => (d ? (x * Math.PI) / 180 : x);
const FNS = {
  sin: (x, d) => Math.sin(D2R(x, d)), cos: (x, d) => Math.cos(D2R(x, d)), tan: (x, d) => Math.tan(D2R(x, d)),
  asin: (x, d) => A2D(Math.asin(x), d), acos: (x, d) => A2D(Math.acos(x), d), atan: (x, d) => A2D(Math.atan(x), d),
  sinh: Math.sinh, cosh: Math.cosh, tanh: Math.tanh, asinh: Math.asinh, acosh: Math.acosh, atanh: Math.atanh,
  log: Math.log10, ln: Math.log, sqrt: Math.sqrt, cbrt: Math.cbrt, abs: Math.abs, floor: Math.floor, ceil: Math.ceil,
  frac: (a, b) => a / b, logb: (b, x) => Math.log(x) / Math.log(b),
  root: (n, x) => (x < 0 && n % 2 ? -Math.pow(-x, 1 / n) : Math.pow(x, 1 / n)),
  gcd: (...a) => a.reduce(gcd), lcm: (...a) => a.reduce((x, y) => Math.abs(x * y) / gcd(x, y)),
  nCr: (n, r) => Math.round(fact(n) / (fact(r) * fact(n - r))), nPr: (n, r) => Math.round(fact(n) / fact(n - r)),
};

const TRIG = new Set(["sin", "cos", "tan", "asin", "acos", "atan"]);
function evalNum(n, env, C) {
  const f = C.fmt;
  switch (n.k) {
    case "v":
      if (n.num) return parseFloat(n.v);
      if (n.v === "π") return Math.PI;
      if (n.v === "e") return Math.E;
      if (n.v === "Ans") return C.ans;
      if (n.v in env) return env[n.v];
      throw "Variable ERROR";
    case "g": return evalNum(n.a, env, C);
    case "u": {
      const a = evalNum(n.a, env, C);
      if (n.op === "-") return -a;
      if (n.op === "!") { const r = fact(a); C.log(`${f(a)}! = ${f(r)}`); return r; }
      throw SYNTAX;
    }
    case "b": {
      const a = evalNum(n.l, env, C), b = evalNum(n.r, env, C); let r;
      switch (n.op) {
        case "+": r = a + b; break;
        case "-": r = a - b; break;
        case "*": case "×": r = a * b; break;
        case "/": case "÷": if (b === 0) throw MATH; r = a / b; break;
        case "^": r = Math.pow(a, b); break;
        case "mod": if (b === 0) throw MATH; r = ((a % b) + b) % b; break;
        case "<<": case ">>":
          if (!Number.isInteger(a) || !Number.isInteger(b) || b < 0 || b > 52) throw MATH;
          r = n.op === "<<" ? a * 2 ** b : Math.trunc(a / 2 ** b); break;
        default: throw SYNTAX;
      }
      C.log(`${f(a)} ${n.op} ${f(b)} = ${f(r)}`); return r;
    }
    case "f": {
      if (n.n === "Σ") {
        const [body, v, lo, hi] = n.a;
        if (!v || v.k !== "v" || v.num || !body || !lo || !hi) throw SYNTAX;
        const a = evalNum(lo, env, C), b = evalNum(hi, env, C), quiet = { ...C, log() {} };
        let s = 0;
        for (let k = a; k <= b; k++) {
          const t = evalNum(body, { ...env, [v.v]: k }, quiet); s += t;
          C.log(`${v.v} = ${k}: term = ${f(t)}, sum = ${f(s)}`);
        }
        return s;
      }
      const fn = FNS[n.n]; if (!fn) throw SYNTAX;
      const a = n.a.map((x) => evalNum(x, env, C)), r = TRIG.has(n.n) ? fn(a[0], C.deg) : fn(...a);
      C.log(`${n.n}(${a.map(f).join(", ")}) = ${f(r)}`); return r;
    }
  }
  throw SYNTAX;
}

const ZERO = "Cannot divide by zero";
const SIZES = [4, 8, 16, 32, 64];
function cfgOf(o) {
  const bits = SIZES.includes(o.bits) ? o.bits : 8, signed = !!o.signed;
  const mod = 1n << BigInt(bits), mask = mod - 1n;
  return { bits, signed, mod, mask, lo: signed ? -(mod >> 1n) : 0n, hi: signed ? (mod >> 1n) - 1n : mask };
}
const fit = (r, c) => { const w = r & c.mask; return c.signed && w > c.hi ? w - c.mod : w; };

function evalBig(n, B, C) {
  const c = C.cfg, E = (x) => evalBig(x, B, C);
  const f = (v) => (B === 10 ? v.toString() : (v & c.mask).toString(B).toUpperCase());
  const warn = (r) => {
    C.over = true;
    C.log(`Overflow: ${r} does not fit in ${c.bits} bits (${c.signed ? "signed" : "unsigned"}), keep the lowest ${c.bits} bits`);
  };
  switch (n.k) {
    case "v": {
      if (n.v === "Ans") return fit(C.ans, c);
      if (!n.num) throw SYNTAX;
      const raw = BigInt({ 2: "0b", 8: "0o", 10: "", 16: "0x" }[B] + n.v);
      if (raw > (B === 10 ? c.hi : c.mask)) throw `Value exceeds ${c.bits} bits`;
      return B === 10 ? raw : fit(raw, c);
    }
    case "g": return E(n.a);
    case "u": {
      const a = E(n.a);
      if (n.op !== "-" && n.op !== "¬") throw SYNTAX;
      const r = n.op === "-" ? -a : ~a;
      if (n.op === "-" && (r < c.lo || r > c.hi)) warn(r);
      return fit(r, c);
    }
    case "b": {
      const a = E(n.l), b = E(n.r); let r, arith = false;
      switch (n.op) {
        case "+": r = a + b; arith = true; break;
        case "-": r = a - b; arith = true; break;
        case "*": case "×": r = a * b; arith = true; break;
        case "/": case "÷": if (!b) throw ZERO; r = a / b; arith = true; break;
        case "mod": if (!b) throw ZERO; r = a % b; break;
        case "∧": r = a & b; break;   case "∨": r = a | b; break;   case "⊕": r = a ^ b; break;
        case "⊙": r = ~(a ^ b); break; case "↑": r = ~(a & b); break; case "↓": r = ~(a | b); break;
        case "<<": if (b < 0n || b > 63n) throw MATH; r = a << b; arith = true; break;
        case ">>": if (b < 0n || b > 63n) throw MATH; r = a >> b; break;
        default: throw SYNTAX;
      }
      const v = fit(r, c);
      C.log(`${f(a)} ${n.op} ${f(b)} = ${f(v)}`);
      if (arith && (r < c.lo || r > c.hi)) warn(r);
      return v;
    }
  }
  throw SYNTAX;
}

function solveBase(src, mode, o, log) {
  const B = { bin: 2, oct: 8, dec: 10, hex: 16 }[mode], c = cfgOf(o), C = { log, cfg: c, over: false, ans: 0n };
  try { C.ans = BigInt(Math.trunc(Number(o.ans))); } catch (e) { }
  const v = evalBig(parse(lex(src, B), null), B, C), w = v & c.mask;
  const show = (b) => (b === 10 ? v.toString() : w.toString(b).toUpperCase());
  const main = B === 2 ? show(2).padStart(c.bits, "0") : show(B);
  log(`Result = ${v} (decimal, ${c.signed ? "signed" : "unsigned"}, ${c.bits} bits)`);
  if (c.signed && v < 0n) log(`Negative number in ${c.bits}-bit two's complement: ${c.mod} + (${v}) = ${w}`);
  if (B !== 10) {
    for (let q = w; q > 0n; q /= BigInt(B)) log(`${q} ÷ ${B} = ${q / BigInt(B)} remainder ${(q % BigInt(B)).toString(B).toUpperCase()}`);
    log(`Read the remainders upward → ${show(B)}`);
  }
  if (B === 2 && main !== show(2)) log(`Pad with zeros to ${c.bits} bits → ${main}`);
  const sub = [10, 16, 8, 2].filter((b) => b !== B).map((b) => ({ 10: "DEC", 16: "HEX", 8: "OCT", 2: "BIN" }[b] + " " + show(b))).join("  ");
  return { result: main, sub, ans: String(v), ovf: C.over };
}

function evalBool(n, env, log) {
  const T = (x) => (x ? "TRU" : "FAL");
  switch (n.k) {
    case "v":
      if (n.num) { if (n.v === "0" || n.v === "1") return +n.v; throw SYNTAX; }
      if (n.v === "TRU") return 1;
      if (n.v === "FAL") return 0;
      if (n.v in env) return env[n.v];
      throw "Variable ERROR";
    case "g": return evalBool(n.a, env, log);
    case "q": {
      const r0 = evalBool(n.a, { ...env, [n.v]: 0 }, null);
      const r1 = evalBool(n.a, { ...env, [n.v]: 1 }, null);
      const r = n.q === "∀" ? r0 & r1 : r0 | r1;
      log && log(`${n.q}${n.v}: ${n.v}=FAL → ${T(r0)}, ${n.v}=TRU → ${T(r1)}  ⇒  ${T(r)}`);
      return r;
    }
    case "u": {
      if (n.op !== "¬" && n.op !== "′") throw SYNTAX;
      const a = evalBool(n.a, env, log), r = a ? 0 : 1;
      log && log(`NOT ${T(a)} = ${T(r)}`); return r;
    }
    case "b": {
      const a = evalBool(n.l, env, log), b = evalBool(n.r, env, log);
      const r = { "∧": a & b, "∨": a | b, "⊕": a ^ b, "⊙": 1 - (a ^ b), "↑": 1 - (a & b), "↓": 1 - (a | b),
                  "→": (1 - a) | b, "⇒": (1 - a) | b, "↔": 1 - (a ^ b), "⇔": 1 - (a ^ b) }[n.op];
      if (r === undefined) throw SYNTAX;
      log && log(`${T(a)} ${n.op} ${T(b)} = ${T(r)}`); return r;
    }
  }
  throw SYNTAX;
}

function sop(names, rows) {
  const n = names.length, steps = [];
  const ones = [...new Set(rows.filter((r) => r[n] === 1).map((r) => r.slice(0, n).join("")))];
  if (!ones.length) return { expr: "S = 0", steps: ["No row has S = 1", "S = 0"] };
  const lit = (t) => t.split("").map((c, i) => (c === "-" ? "" : names[i] + (c === "0" ? "'" : ""))).join("") || "1";
  steps.push("Rows where S = 1:\n" + ones.map((t) => `${t} → ${lit(t)}`).join("\n"));
  steps.push("S = " + ones.map(lit).join(" + "));
  let cur = ones, pass = 0;
  for (;;) {
    const used = new Set(), next = new Set();
    for (let i = 0; i < cur.length; i++) for (let j = i + 1; j < cur.length; j++) {
      const a = cur[i], b = cur[j]; let d = -1, ok = true;
      for (let k = 0; k < n; k++) if (a[k] !== b[k]) { if (d >= 0 || a[k] === "-" || b[k] === "-") { ok = false; break; } d = k; }
      if (ok && d >= 0) { next.add(a.slice(0, d) + "-" + a.slice(d + 1)); used.add(a); used.add(b); }
    }
    if (!next.size) break;
    cur = [...new Set([...cur.filter((t) => !used.has(t)), ...next])];
    steps.push(`Combine pass ${++pass}:\n` + cur.map(lit).join(" + "));
  }
  cur.sort((a, b) => (a < b ? 1 : a > b ? -1 : 0));
  const expr = "S = " + cur.map(lit).join(" + ");
  steps.push(expr);
  return { expr, steps };
}

const NSN = ["", "ℕ", "ℤ", "ℚ", "ℝ"], NS = { "ℕ": 1, "ℤ": 2, "ℚ": 3, "ℝ": 4 };
const inNS = (r, x) => { const v = Number(x); return x !== "" && !isNaN(v) && (r >= 3 || (Number.isInteger(v) && (r === 2 || v >= 0))); };
const cmpEl = (a, b) => { const x = Number(a), y = Number(b); return !isNaN(x) && !isNaN(y) ? x - y : a < b ? -1 : a > b ? 1 : 0; };
const mk = (arr) => [...new Set(arr)].sort(cmpEl);
const showSet = (s) => s.bool !== undefined ? (s.bool ? "TRU" : "FAL") : s.num !== undefined ? String(s.num)
  : s.ns ? NSN[s.ns] : s.length ? "(" + s.join(",") + ")" : "∅";

function evalSet(n, C) {
  const E = (x) => evalSet(x, C), bad = () => { throw MATH; };
  switch (n.k) {
    case "v": if (NS[n.v]) return { ns: NS[n.v] }; if (n.v === "U") return C.U; return [n.v];
    case "g": return n.a.k === "v" && !NS[n.a.v] && n.a.v !== "U" ? [n.a.v] : E(n.a);
    case "l": return mk(n.a.map((x) => (x.k === "v" ? x.v
      : x.k === "u" && x.op === "-" && x.a.k === "v" && x.a.num ? "-" + x.a.v : showSet(E(x)))));
    case "u": {
      if (n.op !== "′") throw SYNTAX;
      const a = E(n.a); if (!Array.isArray(a)) bad();
      const r = C.U.filter((x) => !a.includes(x)); C.log(`${showSet(a)}′ = ${showSet(r)}`); return r;
    }
    case "f": {
      const a = n.a.length === 1 ? E(n.a[0]) : bad(); let r;
      if (n.n === "n") r = { num: Array.isArray(a) ? a.length : "∞" };
      else if (n.n === "P") {
        if (!Array.isArray(a) || a.length > 10) bad();
        const subs = []; for (let m = 0; m < 1 << a.length; m++) subs.push(showSet(a.filter((_, i) => m >> i & 1)));
        r = mk(subs);
      } else throw SYNTAX;
      C.log(`${n.n}(${showSet(a)}) = ${showSet(r)}`); return r;
    }
    case "b": {
      const isMem = n.op === "∈" || n.op === "∉";
      const negNum = (x) => x.k === "u" && x.op === "-" && x.a.k === "v" && x.a.num;
      const a = isMem && negNum(n.l) ? ["-" + n.l.a.v] : E(n.l);
      const b = E(n.r);
      const A = Array.isArray(a), Bq = Array.isArray(b);
      let r;
      switch (n.op) {
        case "∈": case "∉": {
          if (!A) bad();
          const el = n.l.k === "l" ? showSet(a) : a.length === 1 ? a[0] : showSet(a);
          const has = Bq ? b.includes(el) : inNS(b.ns, el);
          r = { bool: n.op === "∈" ? has : !has };
          break;
        }
        case "∪": r = A && Bq ? mk([...a, ...b]) : !A && !Bq ? { ns: Math.max(a.ns, b.ns) } : bad(); break;
        case "∩": r = A && Bq ? a.filter((x) => b.includes(x)) : !A && !Bq ? { ns: Math.min(a.ns, b.ns) }
                    : A ? a.filter((x) => inNS(b.ns, x)) : b.filter((x) => inNS(a.ns, x)); break;
        case "∖": if (!A) bad(); r = Bq ? a.filter((x) => !b.includes(x)) : a.filter((x) => !inNS(b.ns, x)); break;
        case "Δ": if (!A || !Bq) bad(); r = mk([...a.filter((x) => !b.includes(x)), ...b.filter((x) => !a.includes(x))]); break;
        case "×": if (!A || !Bq) bad(); r = mk(a.flatMap((x) => b.map((y) => `(${x},${y})`))); break;
        case "⊂": case "⊆": {
          const strict = n.op === "⊂";
          r = { bool: A && Bq ? a.every((x) => b.includes(x)) && (!strict || b.length > a.length)
                : A ? a.every((x) => inNS(b.ns, x)) : Bq ? false : strict ? a.ns < b.ns : a.ns <= b.ns };
          break;
        }
        default: throw SYNTAX;
      }
      C.log(`${showSet(a)} ${n.op} ${showSet(b)} = ${showSet(r)}`); return r;
    }
  }
  throw SYNTAX;
}

function solve(src, mode, o) {
  o = o || {};
  const steps = [], log = (s) => steps.push(s);

  if (mode === "sci") {
    const C = { deg: o.deg !== false, ans: Number(o.ans) || 0, log, fmt: (x) => fmtN(x, false) };
    const m = src.match(/^(.+?)≡(.+?)\s*mod\s*(.+)$/);
    if (m) {
      const [a, b, n] = [1, 2, 3].map((i) => evalNum(parse(lex(m[i]), "*"), {}, C));
      if (!n) throw MATH;
      const ok = (((a - b) % n) + n) % n === 0;
      log(`(${C.fmt(a)} − ${C.fmt(b)}) mod ${C.fmt(n)} = ${C.fmt((((a - b) % n) + n) % n)}`);
      return { result: ok ? "TRU" : "FAL", steps };
    }
    const r = evalNum(parse(lex(src), "*"), {}, C);
    return { result: fmtN(r, o.eng), steps, ans: String(r) };
  }

  if (["bin", "oct", "dec", "hex"].includes(mode)) return { ...solveBase(src, mode, o, log), steps };

  if (mode === "logic" || mode === "ttable") {
    const toks = lex(src, 0, true).map((t) => (t.t === "op" ? { ...t, v: { "+": "∨", "*": "∧", "×": "∧" }[t.v] || t.v } : t));
    const ast = parse(toks, "∧"), vars = [];
    freeVars(ast, new Set(), vars);
    vars.sort();
    if (!vars.length) { const r = evalBool(ast, {}, log); return { result: r ? "TRU" : "FAL", steps, ans: String(r) }; }
    if (vars.length > 6) throw "Too many variables";
    const rows = [];
    for (let i = 0; i < 1 << vars.length; i++) {
      const env = {}; vars.forEach((v, j) => (env[v] = (i >> (vars.length - 1 - j)) & 1));
      rows.push([...vars.map((v) => env[v]), evalBool(ast, env)]);
    }
    const s = sop(vars, rows);
    return {
      result: "", sub: s.expr, ans: "0",
      table: { head: [...vars, src.replace(/\s+/g, "")], rows: rows.map((r) => r.map(String)) },
      steps: [`Variables: ${vars.join(", ")}  →  ${rows.length} rows`, "Output column: " + rows.map((r) => r[vars.length]).join(""), ...s.steps],
    };
  }

  if (mode === "sets") {
    const ast = parse(lex(src).map((t) => (t.t === "op" && t.v === "*" ? { ...t, v: "×" } : t)), null), el = [];
    walk(ast, (n) => { if (n.k === "v" && !NS[n.v] && n.v !== "U") el.push(n.v); });
    const r = evalSet(ast, { U: mk(el), log });
    return { result: showSet(r), steps };
  }
  throw SYNTAX;
}
root.CSEngine = { solve, sop, lex, parse };

if (typeof document === "undefined" || !document.getElementById("calc")) return;

const $ = (s) => document.querySelector(s);

const evaluateUrl = $("#calc").dataset.evaluateUrl;
const MODES = JSON.parse($("#calc").dataset.modes || '{"sci":"sci","sets":"sets","base":"base","disc":"disc","numtheory":"numtheory","logic":"logic","truth":"truth","circuit":"circuit"}');

const esc = (s) => String(s).replace(/[&<>]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;" }[c]));
const MENU = [
  { n: "SCIENTIFIC", m: MODES.sci }, { n: "SETS", m: MODES.sets }, { n: "BASE CONVERSION", m: MODES.base },
  { n: "LOGIC GATES", m: MODES.logic }, { n: "T - TABLE", m: "ttable" }, { n: "CIRCUIT", m: MODES.circuit },
  { n: "DISCRETE", m: MODES.disc }, { n: "NUM THEORY", m: MODES.numtheory }, { n: "TABLE INSERT", m: "tin" },
  { n: () => "ANGLE: " + (S.deg ? "DEG" : "RAD"), m: "ang" },
  { n: () => "BITS: " + S.bits, m: "bits" },
  { n: () => "SIGN: " + (S.signed ? "SIGNED" : "UNSIGNED"), m: "sgn" },
];
const mname = (m) => (MENU.find((x) => x.m === m) || {}).n;
const BASE_TYPES = ["dec", "hex", "oct", "bin"];
const S = {
  view: "calc", mode: MODES.sci, baseType: "dec", buf: "", pos: 0, shift: false, alpha: false, hyp: false, eng: false, deg: true, bits: 64, signed: true, ovf: false,
  result: "", sub: "", table: null, circuit: null, steps: [], si: 0, ans: "0", hist: [], hi: 0, done: false,
  menuIdx: 0, menuTop: 0, size: "3 x 3", fresh: true, grid: null, gr: 0, gc: 0, stack: [],
  log: [], logIdx: 0, logTop: 0,
  setVars: { A: null, B: null, C: null, U: null },
};
function go(v) { if (S.view !== v) S.stack.push(S.view); S.view = v; }
function back() { S.view = S.stack.pop() || "calc"; }
function home() { S.stack = []; S.view = "calc"; }

const BX = '<i class="bx"></i>';
const G = {
  frac: '<span class="fr"><i class="bx sm"></i><i class="bar"></i><i class="bx sm"></i></span>',
  sqrt: `√${BX}`, cbrt: `<sup>3</sup>√${BX}`,
  sq: `${BX}<sup>2</sup>`, cube: `${BX}<sup>3</sup>`,
  pow: `${BX}<i class="bx sp"></i>`, root: `<i class="bx sp"></i>√${BX}`,
  sub: `${BX}<i class="bx bs"></i>`, card: `|${BX}|`,
  pset: `P(${BX})`, bar: '<i class="ln"></i>',
  cross: '<svg class="x" viewBox="0 0 20 14" aria-hidden="true"><path d="M1 1 19 13M19 1 1 13"/></svg>',
  fact: `${BX}!`,
  ncr: '(<span class="nr"><i>n</i><i>r</i></span>)', npr: '(<span class="nr"><i>n</i><i>P</i></span>)',
  tbl: `${BX}<i class="vb"></i>${BX}`,
  eqv: '<span class="t3"><i></i><i></i><i></i></span>',
};
const T = (s) => esc(s);
const SERIF = (s) => `<span class="sf">${s}</span>`;

const RIGHT = [
  [G.frac,"frac("], [G.sqrt,"sqrt(",G.cbrt,"cbrt("], [G.sq,"^2",G.cube,"^3"], ["log","log(","10ˣ","10^"], ["Ln","ln(","eˣ","e^"],
  ["(","(","{","{"], [")",")","}","}"], [G.pow,"^",G.root,"root("], ["sin","sin(","sin⁻¹","asin("], ["cos","cos(","cos⁻¹","acos("],
  ["∪","∪"], ["∩","∩"], [G.sub,"∖","Δ","Δ"], ["hyp",null,null,null,"hyp"], ["tan","tan(","tan⁻¹","atan("],
  ["⊂","⊂","⊆","⊆"], [G.card,"n("], [SERIF("U"),"U"], [SERIF("Z"),"ℤ"], [SERIF("Q"),"ℚ"],
  [G.pset,"P("], [G.bar,"′"], [G.cross,"×"], [SERIF("R"),"ℝ"], [SERIF("N"),"ℕ"],
  ["~–’","¬",null,null,null,"tl"], ["∧","∧","⊕","⊕"], ["∨","∨","⊙","⊙"], ["TRU","TRU"], ["FAL","FAL"],
  ["↑","↑","↓","↓"], ["→","→","⇒","⇒"], ["↔","↔","⇔","⇔"], ["RCL",null,"π","π","rcl"], ["ENG",null,"e","e","eng"],
  [G.fact,"!"], [G.ncr,"nCr(",G.npr,"nPr("], [G.tbl,null,null,null,"table"], [G.eqv,"≡"], ["mod"," mod "],
  ["⌊","floor(","⌈","ceil("], ["⌋",")","⌉",")"], ["Σ","Σ("], ["GCD","gcd("], ["LCM","lcm("],
];
const HTML_LABEL = new Set(Object.values(G));
const lbl = (s) => (s == null ? "" : HTML_LABEL.has(s) || s.startsWith("<span") ? s : T(s));
const PAD = [
  ["7","7","X"], ["8","8","Y"], ["9","9","Z"], ["DEL",null,null,"del"], ["AC",null,null,"ac"],
  ["4","4","D"], ["5","5","E"], ["6","6","F"], ["*","*",null,null,"wh"], ["/","/",null,null,"wh"],
  ["1","1","A"], ["2","2","B"], ["3","3","C"], ["+","+",null,null,"wh"], ["-","-",null,null,"wh"],
  ["EXP","E"], ["0","0","S"], [".",".",null,null,null,","], ["ANS","Ans",null,null,"wh"], ["=",null,null,"eq","wh"],
];
const DEF = {
  shift: { act: "shift" }, alpha: { act: "alpha" }, mode: { act: "menu" }, hist: { act: "hist", si: ">>", ai: "<<" },
  calc: { act: "calc" }, iter: { act: "iter" }, inv: { i: "^(-1)" }, logb: { i: "logb(" }, bits: { act: "bits" }, base: { act: "base" },
  up: { act: "up" }, down: { act: "down" }, left: { act: "left" }, right: { act: "right" }, ok: { act: "ok" },
};
const SM_LABELS = new Set(["n(", "P(", "TRU", "FAL", "DEL", "EXP", "ANS", "GCD", "LCM", "mod"]);
$("#keys").innerHTML = RIGHT.map((k, i) => {
  DEF["r" + i] = { i: k[1], si: k[3], act: k[4] };
  const sm = SM_LABELS.has(k[1]) || SM_LABELS.has(k[0]) ? "sm-lbl" : "";
  const cls = ["rk", k[3] ? "hs" : "", k[5] || "", sm].join(" ").trim();
  return `<button class="${cls}" data-k="r${i}"><b class="a">${lbl(k[0])}</b>${k[3] ? `<b class="s">${lbl(k[2])}</b>` : ""}</button>`;
}).join("");
$("#pad").innerHTML = PAD.map((k, i) => {
  DEF["n" + i] = { i: k[1], letter: k[2], act: k[3], si: k[5] };
  const sm = SM_LABELS.has(k[0]) ? "sm-lbl" : "";
  const cls = ["nk", k[4] || "", k[2] ? "hl" : "", k[5] ? "hs" : "", sm].join(" ").trim();
  return `<button class="${cls}" data-k="n${i}"><b class="a">${esc(k[0])}</b>${k[5] ? `<b class="s">${esc(k[5])}</b>` : ""}${k[2] ? `<b class="l">${k[2]}</b>` : ""}</button>`;
}).join("");

const DEL_TOKEN = /(?:asinh|acosh|atanh|sinh|cosh|tanh|asin|acos|atan|sin|cos|tan|logb|log|ln|sqrt|cbrt|root|abs|frac|floor|ceil|gcd|lcm|nCr|nPr)\($|Ans$|TRU$|FAL$| mod $|.$/;
const FWD_TOKEN = /^(?:(?:asinh|acosh|atanh|sinh|cosh|tanh|asin|acos|atan|sin|cos|tan|logb|log|ln|sqrt|cbrt|root|abs|frac|floor|ceil|gcd|lcm|nCr|nPr)\(|Ans|TRU|FAL| mod |.)/;
function moveCursor(dir) {
  if (S.done) { S.done = false; S.result = ""; S.sub = ""; S.table = null; S.pos = S.buf.length; }
  if (dir < 0) { const m = S.buf.slice(0, S.pos).match(DEL_TOKEN); if (m) S.pos -= m[0].length; }
  else { const m = S.buf.slice(S.pos).match(FWD_TOKEN); if (m) S.pos += m[0].length; }
}

const isNumMode = () => [MODES.sci, MODES.base, "bin", "oct", "dec", "hex", MODES.disc, MODES.numtheory].includes(S.mode);

const REMOTE_MODES = new Set([MODES.sets, MODES.base, MODES.disc, MODES.numtheory, MODES.logic, "ttable", MODES.circuit]);
const SERVER_MODE = { ttable: MODES.truth };

const ALWAYS_KEYS = ["shift", "alpha", "mode", "hist", "calc", "up", "down", "left", "right", "ok", "n3", "n4", "n19"];
const BASE_COMMON_KEYS = ["n8", "n9", "n13", "n14", "n18", "r5", "r6", "r25", "r26", "r27", "r30", "r33", "r39", "iter", "bits", "base"];
const LOGIC_COMMON_KEYS = ["n10", "n16", "r5", "r6", "r25", "r26", "r27", "r28", "r29", "r30", "r31", "r32", "r33", "iter"];

const MODE_KEYS = {
  [MODES.sci]: {
    keys: new Set([
      ...ALWAYS_KEYS, "inv", "logb",
      "n0", "n1", "n2", "n5", "n6", "n7", "n8", "n9", "n10", "n11", "n12", "n13", "n14", "n15", "n16", "n17", "n18",
      "r0", "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "r13", "r14", "r33", "r34", "r35", "r36", "r38", "r39", "r40", "r41", "r42", "r43", "r44"
    ]),
    exprPattern: /^[0-9+\-*\/^().,E\s×÷−a-zA-Zπ√≡]*$/
  },
  [MODES.sets]: {
    keys: new Set([
      ...ALWAYS_KEYS,
      "n0", "n1", "n2", "n5", "n6", "n7", "n10", "n11", "n12", "n14", "n16", "n17",
      "r5", "r6", "r10", "r11", "r12", "r15", "r16", "r17", "r20", "r21", "r22", "r33"
    ]),
    exprPattern: /^[0-9\s{},()\-−=∪∩\\∖Δ∆⊂∅Ø′'×nPABCU]*$/
  },
  "base:dec": {
    keys: new Set([...ALWAYS_KEYS, ...BASE_COMMON_KEYS, "n0", "n1", "n2", "n5", "n6", "n7", "n10", "n11", "n12", "n16"]),
    exprPattern: /^[0-9+\-*\/%&|^~<>()\s×÷−∧∨⊕↑↓¬a-zA-Z]*$/
  },
  "base:bin": {
    keys: new Set([...ALWAYS_KEYS, ...BASE_COMMON_KEYS, "n10", "n16"]),
    exprPattern: /^[01+\-*\/%&|^~<>()\s×÷−∧∨⊕↑↓¬a-zA-Z]*$/
  },
  "base:oct": {
    keys: new Set([...ALWAYS_KEYS, ...BASE_COMMON_KEYS, "n0", "n5", "n6", "n7", "n10", "n11", "n12", "n16"]),
    exprPattern: /^[0-7+\-*\/%&|^~<>()\s×÷−∧∨⊕↑↓¬a-zA-Z]*$/
  },
  "base:hex": {
    keys: new Set([...ALWAYS_KEYS, ...BASE_COMMON_KEYS, "n0", "n1", "n2", "n5", "n6", "n7", "n10", "n11", "n12", "n16"]),
    exprPattern: /^[0-9a-fA-F+\-*\/%&|^~<>()\s×÷−∧∨⊕↑↓¬a-zA-Z]*$/
  },
  [MODES.logic]: {
    keys: new Set([...ALWAYS_KEYS, ...LOGIC_COMMON_KEYS]),
    exprPattern: /^[01()\s¬∧∨⊕⊙↑↓→⇒↔⇔A-Za-z]*$/
  },
  ttable: {
    keys: new Set([...ALWAYS_KEYS, ...LOGIC_COMMON_KEYS, "n5", "n8", "n11", "n12", "n13", "r21", "r37"]),
    exprPattern: /^[01A-Da-d+\-*×()\s¬∧∨⊕⊙↑↓→⇒↔⇔′'A-Za-z]*$/
  },
  [MODES.circuit]: {
    keys: new Set([...ALWAYS_KEYS, ...LOGIC_COMMON_KEYS, "n5", "n6", "n7", "n8", "n11", "n12", "n13", "n17", "r21"]),
    exprPattern: /^[0-9A-Fa-f+\-*×⋅·(),\s¬∧∨⊕⊙↑↓→⇒↔⇔′'A-Za-z]*$/
  },
  [MODES.disc]: {
    keys: new Set([
      ...ALWAYS_KEYS, "iter",
      "n0", "n1", "n2", "n5", "n6", "n7", "n8", "n9", "n10", "n11", "n12", "n13", "n14", "n15", "n16", "n17",
      "r1", "r2", "r3", "r5", "r6", "r7", "r33", "r35", "r36", "r39", "r40", "r41", "r43", "r44"
    ]),
    exprPattern: /^[0-9.,+\-*\/^()\s×÷−!a-zA-Z0-9]*$/
  },
  [MODES.numtheory]: {
    keys: new Set([
      ...ALWAYS_KEYS, "iter",
      "n0", "n1", "n2", "n5", "n6", "n7", "n10", "n11", "n12", "n14", "n16", "n17",
      "r5", "r6", "r33", "r39", "r43", "r44"
    ]),
    exprPattern: /^[0-9,\-()\sa-zA-Z]*$/
  }
};

function modeConfigKey(mode, baseType) {
  return mode === MODES.base ? `base:${baseType || "dec"}` : mode;
}

function getModeConfig(mode, baseType) {
  return MODE_KEYS[modeConfigKey(mode, baseType)] || MODE_KEYS[MODES.sci];
}

function isKeyAllowed(id) {
  if (S.view !== "calc") return true;
  const cfg = getModeConfig(S.mode, S.baseType);
  return cfg.keys.has(id);
}

function isExprValidForMode(expr, mode, baseType) {
  if (!expr) return true;
  const cfg = getModeConfig(mode, baseType);
  return cfg.exprPattern.test(expr);
}

function type(t) {
  if (S.hyp) { const h = t.replace(/^(a?(?:sin|cos|tan))\(/, "$1h("); if (h !== t) { t = h; S.hyp = false; } }
  if (S.view === "menu") { if (/^[1-9]$/.test(t) && MENU[t - 1]) choose(t - 1); return; }
  if (S.view === "size") return sizeType(t);
  if (S.view === "grid") return gridType(t);
  if (S.view !== "calc") return;
  if (S.mode === "sets" && t === "*") t = "×";
  if (S.done) {
    S.done = false;
    S.buf = isNumMode() && /^[+\-*\/^×÷∧∨⊕⊙↑↓∪∩∖<>!′ ]/.test(t) ? "Ans" : "";
    S.pos = S.buf.length; S.result = ""; S.sub = ""; S.table = null;
  }
  S.buf = S.buf.slice(0, S.pos) + t + S.buf.slice(S.pos);
  S.pos += t.length;
}

function sizeType(t) {
  if (/^\d$/.test(t)) { if (S.fresh) { S.size = ""; S.fresh = false; } if (S.size.length < 7) S.size += t; }
  else if (["×", "*", "x"].includes(t) && /\d$/.test(S.size) && !/x/.test(S.size)) { S.fresh = false; S.size += " x "; }
}
function gridType(t) {
  const v = t === "TRU" ? "1" : t === "FAL" ? "0" : t;
  if (!/^[01]$/.test(v)) return;
  S.grid[S.gr][S.gc] = v;
  if (++S.gc >= S.grid[0].length) { S.gc = 0; if (S.gr < S.grid.length - 1) S.gr++; }
}
function sizeDims() {
  const m = S.size.match(/^(\d+)\s*x\s*(\d+)$/i);
  return m ? { r: +m[1], c: +m[2] } : null;
}
function confirmSize() {
  const d = sizeDims();
  if (!d || d.r < 1 || d.r > 8 || d.c < 2 || d.c > 8) { S.sizeErr = true; return; }
  S.sizeErr = false;
  S.grid = Array.from({ length: d.r }, () => Array(d.c).fill(""));
  S.gr = S.gc = 0; go("grid");
}
function solveGrid(withSteps) {
  const c = S.grid[0].length, names = Array.from({ length: c - 1 }, (_, i) => "ABCDEFG"[i]);
  const s = sop(names, S.grid.map((r) => r.map((x) => (x === "1" ? 1 : 0))));
  Object.assign(S, { buf: `${S.grid.length} x ${c} table`, pos: 0, result: s.expr, sub: "", table: null, steps: s.steps, si: 0, done: true });
  S.pos = S.buf.length; home(); if (withSteps) go("steps");
}
function openSize() { S.size = "3 x 3"; S.fresh = true; S.sizeErr = false; go("size"); }

function run(withSteps) {
  if (S.view !== "calc" || !S.buf.trim()) return;
  if (REMOTE_MODES.has(S.mode)) return runRemote(withSteps);

  let out;
  try { out = solve(S.buf, S.mode, { deg: S.deg, ans: S.ans, eng: S.eng, bits: S.bits, signed: S.signed }); }
  catch (e) { out = { result: typeof e === "string" ? e : SYNTAX, steps: [], err: true }; }
  Object.assign(S, { result: out.result, sub: out.sub || "", table: out.table || null, steps: out.steps, si: 0, done: true, ovf: !!out.ovf });
  if (out.ans != null) S.ans = out.ans;
  if (!out.err) {
    S.hist.push(S.buf); S.hi = S.hist.length;
    S.log.unshift({ e: S.buf, r: out.result, m: S.mode });
    saveHistory(S.mode, S.buf, String(out.result ?? ""));
    if (S.log.length > 50) S.log.pop();
  }
  if (withSteps) { if (out.steps.length) go("steps"); else S.sub = "No steps for this one"; }
}

async function runRemote(withSteps) {
  const serverMode = S.mode === MODES.base ? S.baseType : (SERVER_MODE[S.mode] || S.mode);
  const params = new URLSearchParams({
    expression: S.buf,
    mode: serverMode,
    angle: S.deg ? "deg" : "rad",
    steps: String(!!withSteps),
    bits: String(S.bits),
    signed: String(!!S.signed)
  });
  if (S.mode === MODES.sets) {
    params.set("vars", JSON.stringify(S.setVars));
  }

  let data;
  try {
    const res = await fetch(`${evaluateUrl}?${params}`);
    data = await res.json();
  } catch (err) {
    console.error("runRemote failed:", err);
    data = { result: "Error", error: "Server unreachable" };
  }

  const text = data.error ? data.error : (data.result ?? "0");
  const sub = !data.error && data.bases
    ? BASE_TYPES.filter((b) => b !== S.baseType).map((b) => `${b.toUpperCase()} ${data.bases[b]}`).join("  ")
    : "";

  const table = data.table && !data.error
    ? { head: data.table.headers, rows: data.table.rows }
    : null;

  Object.assign(S, {
    result: text, sub, table,
    circuit: data.circuit && !data.error ? data.circuit : null,
    circuitView: "simplified",
    steps: data.steps || [], si: 0, done: true
  });

  if (!data.error) {
    if (S.mode === MODES.sets) {
      const assign = S.buf.match(/^\s*([ABCU])\s*=/);
      if (assign) S.setVars[assign[1]] = text;
    }
    S.hist.push(S.buf); S.hi = S.hist.length;
    S.log.unshift({ e: S.buf, r: text, m: S.mode });
    if (S.log.length > 50) S.log.pop();
    saveHistory(S.mode, S.buf, text);
  }

  if (withSteps) {
    if (S.steps.length) go("steps");
    else S.sub = "No steps for this one";
  }
  render();
}

function cycleBaseType() {
  S.baseType = BASE_TYPES[(BASE_TYPES.indexOf(S.baseType) + 1) % BASE_TYPES.length];
}
function cycleBits() {
  S.bits = SIZES[(SIZES.indexOf(S.bits) + 1) % SIZES.length];
}
function choose(i) {
  const m = MENU[i].m;
  if (m === "tin") return openSize();
  if (m === "ang") S.deg = !S.deg;
  else if (m === "bits") cycleBits();
  else if (m === "sgn") S.signed = !S.signed;
  else {
    const keepBuf = isExprValidForMode(S.buf, m, S.baseType);
    Object.assign(S, {
      mode: m,
      buf: keepBuf ? S.buf : "",
      pos: keepBuf ? S.buf.length : 0,
      result: "", sub: "", table: null, circuit: null, steps: [], done: false
    });
  }
  home();
}
function menuMove(d) {
  S.menuIdx = (S.menuIdx + d + MENU.length) % MENU.length;
  if (S.menuIdx < S.menuTop) S.menuTop = S.menuIdx;
  if (S.menuIdx >= S.menuTop + 3) S.menuTop = S.menuIdx - 2;
}
function openHist() {
  if (S.view === "hist") return back();
  S.logIdx = 0; S.logTop = 0; go("hist");
}
function histMove(d) {
  if (!S.log.length) return;
  S.logIdx = Math.max(0, Math.min(S.log.length - 1, S.logIdx + d));
  if (S.logIdx < S.logTop) S.logTop = S.logIdx;
  if (S.logIdx >= S.logTop + 3) S.logTop = S.logIdx - 2;
}
function recallHist() {
  const it = S.log[S.logIdx]; if (!it) return back();
  const mode = ["bin", "oct", "hex", "dec"].includes(it.m) ? MODES.base : it.m;
  Object.assign(S, { mode, buf: it.e, pos: it.e.length, result: "", sub: "", table: null, steps: [], done: false });
  home();
}
function confirmKey() {
  if (S.view === "hist") return recallHist();
  if (S.view === "menu") choose(S.menuIdx);
  else if (S.view === "size") confirmSize();
  else if (S.view === "grid") solveGrid(false);
  else if (S.view === "steps") { if (S.si < S.steps.length - 1) S.si++; else back(); }
  else run(false);
}
function scrollTable(d) { const t = $("#lcd .tb"); if (t) t.scrollTop += d * 18; }

const ACT = {
  shift() { S.shift = !S.shift; if (S.shift) S.alpha = false; },
  alpha() { S.alpha = !S.alpha; if (S.alpha) S.shift = false; },
  hyp() { S.hyp = !S.hyp; },
  menu() {
    if (S.view === "menu") return back();
    go("menu"); S.menuIdx = Math.max(0, MENU.findIndex((x) => x.m === S.mode)); S.menuTop = Math.max(0, Math.min(S.menuIdx, MENU.length - 3));
  },
  eq: confirmKey, ok: confirmKey,
  calc() { if (S.view === "calc") run(false); else if (S.view === "grid") solveGrid(false); },
  iter() { if (S.view === "calc") run(true); else if (S.view === "grid") solveGrid(true); },
  table: openSize, hist: openHist,
  eng() { S.eng = !S.eng; if (S.view === "calc" && S.done && S.mode === "sci") run(false); },
  bits() { cycleBits(); if (S.view === "calc" && S.done && S.mode === MODES.base) run(false); },
  base() { if (S.mode !== MODES.base) return; cycleBaseType(); if (S.view === "calc" && S.done) run(false); },
  rcl() { if (S.view === "calc" && S.hist.length) { S.buf = S.hist[S.hist.length - 1]; S.pos = S.buf.length; S.done = false; S.result = ""; S.sub = ""; S.table = null; } },
  del() {
    if (S.view === "calc") { S.done = false; const b = S.buf.slice(0, S.pos), a = b.replace(DEL_TOKEN, ""); S.buf = a + S.buf.slice(S.pos); S.pos = a.length; }
    else if (S.view === "size") { S.fresh = false; S.size = S.size.replace(/( x |.)$/, ""); }
    else if (S.view === "grid") S.grid[S.gr][S.gc] = "";
  },
  ac() {
    if (S.view === "calc") Object.assign(S, { buf: "", pos: 0, result: "", sub: "", table: null, steps: [], done: false });
    else home();
  },
  up() {
    if (S.view === "menu") menuMove(-1);
    else if (S.view === "hist") histMove(-1);
    else if (S.view === "grid") S.gr = Math.max(0, S.gr - 1);
    else if (S.view === "calc") { if (S.table) scrollTable(-1); else if (S.hi > 0) { S.hi--; S.buf = S.hist[S.hi]; S.pos = S.buf.length; S.done = false; S.result = ""; } }
  },
  down() {
    if (S.view === "menu") menuMove(1);
    else if (S.view === "hist") histMove(1);
    else if (S.view === "steps") back();
    else if (S.view === "grid") S.gr = Math.min(S.grid.length - 1, S.gr + 1);
    else if (S.view === "calc") { if (S.table) scrollTable(1); else if (S.hi < S.hist.length - 1) { S.hi++; S.buf = S.hist[S.hi]; S.pos = S.buf.length; S.done = false; S.result = ""; } }
  },
  left() {
    if (S.view === "calc") moveCursor(-1);
    else if (S.view === "steps" && S.si > 0) S.si--;
    else if (S.view === "grid" && S.gc > 0) S.gc--;
    else back();
  },
  right() {
    if (S.view === "menu") choose(S.menuIdx);
    else if (S.view === "hist") recallHist();
    else if (S.view === "steps") S.si = Math.min(S.steps.length - 1, S.si + 1);
    else if (S.view === "grid") S.gc = Math.min(S.grid[0].length - 1, S.gc + 1);
    else if (S.view === "calc") moveCursor(1);
  },
};

function press(id) {
  if (!isKeyAllowed(id)) return;
  const d = DEF[id]; if (!d) return;
  const sh = S.shift, lt = S.alpha;
  let text = d.i, act = d.act;
  if (d.letter && lt) { text = d.letter; act = null; }
  else if (sh && d.si != null) { text = d.si; act = null; }
  else if (S.alpha && d.ai != null) { text = d.ai; act = null; }
  if (act !== "shift") S.shift = false;
  if (act) ACT[act]();
  else if (text != null) type(text);
  render();
}

function tableHTML(t) {
  return `<div class="tb"><table><tr>${t.head.map((h) => `<th>${esc(h)}</th>`).join("")}</tr>` +
    t.rows.map((r) => `<tr>${r.map((c) => `<td>${esc(c)}</td>`).join("")}</tr>`).join("") + "</table></div>";
}

async function saveHistory(mode, expression, result) {
  const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  if (!token) return;
  try {
    await fetch("/History/Create", {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        "RequestVerificationToken": token
      },
      body: JSON.stringify({ mode, expression, result })
    });
  }
  catch { }
}

async function loadHistory() {
  try {
    const res = await fetch("/History/Recent");
    if (res.ok) {
      const items = await res.json();
      if (items.length && S.log.length === 0) S.log = items;
    }
  } catch { }

  recallFromUrl();
  render();
}

function recallFromUrl() {
  const params = new URLSearchParams(location.search);
  const expr = params.get("expr");
  if (!expr) return;

  const keep = S.log;
  S.log = [{ e: expr, r: "", m: params.get("mode") || S.mode }];
  S.logIdx = 0;
  recallHist();
  S.log = keep;

  history.replaceState(null, "", location.pathname);
}

loadHistory();

function render() {
  const calc = $("#calc");
  calc.classList.toggle("sh", S.shift); calc.classList.toggle("lt", S.alpha);
  $('[data-k="shift"]').classList.toggle("on", S.shift); $('[data-k="alpha"]').classList.toggle("on", S.alpha);

  const nm = mname(S.mode), label = typeof nm === "function" ? nm() : nm;
  const bitsBtn = $("#bits-toggle");
  if (bitsBtn) bitsBtn.textContent = `${S.bits}-BIT`;
  const baseBtn = $("#base-toggle");
  if (baseBtn) {
    baseBtn.textContent = S.baseType.toUpperCase();
  }
  document.querySelectorAll("#calc button[data-k]").forEach((btn) => {
    const allowed = isKeyAllowed(btn.dataset.k);
    btn.disabled = !allowed;
    if (allowed) {
      btn.removeAttribute("aria-disabled");
      btn.removeAttribute("title");
    } else {
      btn.setAttribute("aria-disabled", "true");
      btn.title = `Not available in ${label || S.mode} mode`;
    }
  });
  const flags = [S.shift && "S", S.alpha && "A", S.hyp && "HYP", S.eng && "ENG", S.mode === "sci" && (S.deg ? "DEG" : "RAD"),
  [MODES.base, "bin", "oct", "dec", "hex"].includes(S.mode) && `${S.baseType.toUpperCase()} ${S.bits}-BIT ${S.signed ? "SIGNED" : "UNSIGNED"}`,
  S.done && S.ovf && "OVF"].filter(Boolean).join(" ");
  $("#calc").dataset.mode = label;
  let h = flags ? `<span class="tag">${esc(flags)}</span>` : "";

  if (S.view === "menu") {
    h += '<div class="mh">MENU</div>';
    MENU.slice(S.menuTop, S.menuTop + 3).forEach((m, i) => {
      const n = typeof m.n === "function" ? m.n() : m.n;
      h += `<div class="mi${S.menuTop + i === S.menuIdx ? " sel" : ""}">${esc(n)}</div>`;
    });
    h += (S.menuTop > 0 ? '<span class="ar up">▲</span>' : "") + (S.menuTop + 3 < MENU.length ? '<span class="ar dn">▼</span>' : "");
  } else if (S.view === "hist") {
    h += '<div class="mh">HISTORY</div>';
    if (!S.log.length) h += '<div class="mi">No computations yet</div>';
    S.log.slice(S.logTop, S.logTop + 3).forEach((it, i) => {
      h += `<div class="mi hi${S.logTop + i === S.logIdx ? " sel" : ""}"><span>${esc(it.e)}</span><b>${esc(it.r)}</b></div>`;
    });
    h += (S.logTop > 0 ? '<span class="ar up">▲</span>' : "") + (S.logTop + 3 < S.log.length ? '<span class="ar dn">▼</span>' : "");
  } else if (S.view === "steps") {
    const txt = S.steps[S.si] || "", small = txt.split("\n").length > 3 || txt.length > 60;
    h += `<div class="sth">STEP ${S.si + 1}</div><div class="sb${small ? " small" : ""}">${esc(txt)}</div><span class="pl">◀</span><span class="pr">▶</span>`;
  } else if (S.view === "size") {
    const d = sizeDims() || { r: 3, c: 3 }, r = Math.min(d.r, 8), c = Math.min(d.c, 8);
    let g = '<rect x="2" y="2" width="36" height="36"/>';
    for (let i = 1; i < r; i++) g += `<line x1="2" x2="38" y1="${2 + (36 * i) / r}" y2="${2 + (36 * i) / r}"/>`;
    for (let i = 1; i < c; i++) g += `<line y1="2" y2="38" x1="${2 + (36 * i) / c}" x2="${2 + (36 * i) / c}"/>`;
    h += `<div class="ex">${esc(S.size)}<i class="cur"></i></div><div class="sub">${S.sizeErr ? "rows 1-8, columns 2-8 (e.g. 2 x 3)" : ""}</div><svg class="pv" viewBox="0 0 40 40">${g}</svg>`;
  } else if (S.view === "grid") {
    const c = S.grid[0].length, names = [...Array.from({ length: c - 1 }, (_, i) => "ABCDEFG"[i]), "S"];
    h += `<table class="gt"><tr>${names.map((n) => `<th>${n}</th>`).join("")}</tr>` +
      S.grid.map((row, i) => `<tr>${row.map((v, j) => `<td class="${i === S.gr && j === S.gc ? "act" : ""}">${v || "&nbsp;"}</td>`).join("")}</tr>`).join("") + "</table>";
  } else {
    const ex = esc(S.buf.slice(0, S.pos)) + '<i class="cur"></i>' + esc(S.buf.slice(S.pos));
    h += `<div class="ex">${ex}</div>`;
    if (S.table) h += tableHTML(S.table);
    if (S.result) h += `<div class="rs${S.result.length > 14 ? " long" : ""}">${esc(S.result)}</div>`;
    h += S.table || S.result || S.sub ? `<div class="sub">${esc(S.sub)}</div>` : "";
  }
  $("#lcd").innerHTML = h;
  renderCircuitPanel();
}

function gateShapeSvg(node, x, y, w, h) {
  const cy = y + h / 2;
  const stroke = 'stroke="#1b1d1a" stroke-width="2" fill="#eef2f8"';
  const bubble = (bx, by) => `<circle cx="${bx}" cy="${by}" r="4" fill="#c8cec0" stroke="#1b1d1a" stroke-width="2"/>`;
  switch (node.kind) {
    case "INPUT":
    case "CONST":
      return `<rect x="${x}" y="${y + 4}" width="${w}" height="${h - 8}" rx="6" fill="#cdd3df" stroke="#1b1d1a" stroke-width="2"/>` +
             `<text x="${x + w / 2}" y="${cy + 4}" text-anchor="middle" font-size="13" font-weight="700" fill="#1b1d1a">${esc(node.label)}</text>`;
    case "OUTPUT":
      return `<rect x="${x}" y="${y + 4}" width="${w}" height="${h - 8}" rx="12" fill="#4fd658" stroke="#1b1d1a" stroke-width="2"/>` +
             `<text x="${x + w / 2}" y="${cy + 4}" text-anchor="middle" font-size="13" font-weight="700" fill="#0d1f0e">${esc(node.label)}</text>`;
    case "NOT":
      return `<polygon points="${x},${y + 4} ${x + w - 10},${cy} ${x},${y + h - 4}" ${stroke}/>` + bubble(x + w - 5, cy);
    case "AND":
    case "NAND": {
      const endX = node.kind === "NAND" ? x + w - 8 : x + w;
      const d = `M${x},${y + 2} L${x + (endX - x) * 0.52},${y + 2} A${(endX - x) * 0.48},${(h - 4) / 2} 0 0 1 ${x + (endX - x) * 0.52},${y + h - 2} L${x},${y + h - 2} Z`;
      return `<path d="${d}" ${stroke}/>` + (node.kind === "NAND" ? bubble(x + w - 4, cy) : "");
    }
    case "OR":
    case "NOR":
    case "XOR":
    case "XNOR": {
      const neg = node.kind === "NOR" || node.kind === "XNOR";
      const hasXor = node.kind === "XOR" || node.kind === "XNOR";
      const gx = hasXor ? x + 6 : x;
      const endX = neg ? x + w - 8 : x + w;
      const d = `M${gx},${y + 2} Q${gx + (endX - gx) * 0.55},${y + 2} ${endX},${cy} Q${gx + (endX - gx) * 0.55},${y + h - 2} ${gx},${y + h - 2} Q${gx + 10},${cy} ${gx},${y + 2} Z`;
      const xorArc = hasXor ? `<path d="M${x},${y + 2} Q${x + 10},${cy} ${x},${y + h - 2}" fill="none" stroke="#1b1d1a" stroke-width="2"/>` : "";
      return xorArc + `<path d="${d}" ${stroke}/>` + (neg ? bubble(x + w - 4, cy) : "");
    }
    default:
      return `<rect x="${x}" y="${y + 2}" width="${w}" height="${h - 4}" rx="4" ${stroke}/>` +
             `<text x="${x + w / 2}" y="${cy + 4}" text-anchor="middle" font-size="11" fill="#1b1d1a">${esc(node.label)}</text>`;
  }
}

function renderCircuitPanel() {
  const panel = $("#circuit-panel");
  if (!panel) return;
  if (S.mode !== MODES.circuit || !S.circuit) {
    panel.hidden = true;
    return;
  }

  panel.hidden = false;
  const isTyped = S.circuitView === "typed";
  const graph = isTyped ? S.circuit.asTypedCircuit : S.circuit.simplifiedCircuit;
  const exprText = isTyped ? S.circuit.expression : S.circuit.simplifiedExpression;

  document.querySelectorAll("[data-circuit-view]").forEach((b) => {
    b.classList.toggle("on", b.dataset.circuitView === S.circuitView);
  });

  const counts = Object.entries(graph.gateCounts || {}).map(([k, v]) => `${k}: ${v}`).join(" | ") || "Direct wire (0 gates)";
  $("#circuit-counts").textContent = `${exprText}  •  Gates: ${counts}`;

  const layers = new Map();
  graph.nodes.forEach((n) => {
    if (!layers.has(n.layer)) layers.set(n.layer, []);
    layers.get(n.layer).push(n);
  });

  const layerKeys = [...layers.keys()].sort((a, b) => a - b);
  const colW = 140, nodeW = 58, nodeH = 38, rowGap = 24, padX = 24, padY = 24;
  const maxRows = Math.max(1, ...layerKeys.map((k) => layers.get(k).length));
  const svgW = Math.max(320, padX * 2 + layerKeys.length * colW - (colW - nodeW));
  const svgH = Math.max(140, padY * 2 + maxRows * (nodeH + rowGap) - rowGap);

  const pos = new Map();
  layerKeys.forEach((lk, ci) => {
    const col = layers.get(lk);
    const totalH = col.length * nodeH + (col.length - 1) * rowGap;
    const startY = (svgH - totalH) / 2;
    col.forEach((n, ri) => {
      pos.set(n.id, { x: padX + ci * colW, y: startY + ri * (nodeH + rowGap) });
    });
  });

  const wires = graph.edges.map((e, idx) => {
    const a = pos.get(e.from), b = pos.get(e.to);
    if (!a || !b) return "";
    const targetNode = graph.nodes.find((n) => n.id === e.to);
    const isSinglePin = !targetNode || targetNode.kind === "NOT" || targetNode.kind === "OUTPUT";
    const x1 = a.x + nodeW, y1 = a.y + nodeH / 2;
    const x2 = b.x, y2 = b.y + (isSinglePin ? nodeH / 2 : (e.targetPin === 0 ? nodeH * 0.3 : nodeH * 0.7));
    const laneOffset = ((idx % 5) - 2) * 6;
    const midX = x1 + (x2 - x1) / 2 + laneOffset;
    return `<path d="M${x1},${y1} L${midX},${y1} L${midX},${y2} L${x2},${y2}" fill="none" stroke="#1b1d1a" stroke-width="2" stroke-linejoin="round"/>`;
  }).join("");

  const shapes = graph.nodes.map((n) => {
    const p = pos.get(n.id);
    const lblText = !["INPUT", "CONST", "OUTPUT"].includes(n.kind)
      ? `<text x="${p.x + nodeW / 2}" y="${p.y + nodeH + 12}" text-anchor="middle" font-size="10" fill="#1b1d1a">${esc(n.kind)}</text>`
      : "";
    return gateShapeSvg(n, p.x, p.y, nodeW, nodeH) + lblText;
  }).join("");

  $("#circuit-svg-wrap").innerHTML = `<svg id="circuit-svg" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${svgW} ${svgH}" width="${svgW}" height="${svgH}">${wires}${shapes}</svg>`;

  if (S.table) {
    $("#circuit-table-wrap").innerHTML = tableHTML(S.table);
  } else {
    $("#circuit-table-wrap").innerHTML = "";
  }
}

document.addEventListener("click", (e) => {
  const tab = e.target.closest("[data-circuit-view]");
  if (tab) {
    S.circuitView = tab.dataset.circuitView;
    renderCircuitPanel();
    return;
  }
  if (e.target.id === "dl-svg") {
    const svg = $("#circuit-svg");
    if (!svg) return;
    const blob = new Blob([svg.outerHTML], { type: "image/svg+xml;charset=utf-8" });
    const a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = "logic-circuit.svg";
    a.click();
    URL.revokeObjectURL(a.href);
  } else if (e.target.id === "dl-png") {
    const svg = $("#circuit-svg");
    if (!svg) return;
    const img = new Image();
    const url = URL.createObjectURL(new Blob([svg.outerHTML], { type: "image/svg+xml;charset=utf-8" }));
    img.onload = () => {
      const c = document.createElement("canvas");
      c.width = svg.viewBox.baseVal.width || 600;
      c.height = svg.viewBox.baseVal.height || 300;
      const ctx = c.getContext("2d");
      ctx.fillStyle = "#c8cec0";
      ctx.fillRect(0, 0, c.width, c.height);
      ctx.drawImage(img, 0, 0);
      URL.revokeObjectURL(url);
      c.toBlob((b) => {
        if (!b) return;
        const a = document.createElement("a");
        a.href = URL.createObjectURL(b);
        a.download = "logic-circuit.png";
        a.click();
        URL.revokeObjectURL(a.href);
      });
    };
    img.src = url;
  }
});

$("#calc").addEventListener("click", (e) => { const b = e.target.closest("button"); if (b && b.dataset.k) press(b.dataset.k); });

const KEYMAP = { Enter: "n19", Backspace: "n3", Escape: "n4", ArrowUp: "up", ArrowDown: "down",
  ArrowLeft: "left", ArrowRight: "right" };
PAD.forEach((k, i) => { if (/^[0-9.+\-*\/]$/.test(k[0])) KEYMAP[k[0]] = "n" + i; });

const KEY_TEXT = { "(": "(", ")": ")", "{": "{", "}": "}", ",": ",", "=": "=", "%": " mod ",
  "&": "∧", "|": "∨", "~": "¬", "'": "′", "!": "!", "^": "^" };

const ALT_TEXT = {
  KeyU: "∪", KeyI: "∩", KeyS: "∖", KeyD: "Δ", KeyC: "⊂", KeyK: "⊆",
  KeyA: "∧", KeyO: "∨", KeyX: "⊕", KeyP: "π", KeyN: "ℕ", KeyZ: "ℤ",
  KeyQ: "ℚ", KeyR: "ℝ", KeyT: "TRU", KeyF: "FAL", KeyM: " mod ",
  KeyG: "gcd(", KeyJ: "lcm(", KeyL: "logb(", KeyW: "↑", KeyE: "↓",
  KeyY: "→", KeyH: "↔", KeyV: "Σ(",
};

document.addEventListener("keydown", (e) => {
  if (e.ctrlKey || e.metaKey) return;

  if (e.altKey) {
    if (ALT_TEXT[e.code] !== undefined) {
      e.preventDefault();
      S.shift = false;
      type(ALT_TEXT[e.code]);
      render();
    }
    return;
  }

  const id = KEYMAP[e.key];
  if (id) {
    e.preventDefault();
    if (isKeyAllowed(id)) press(id);
    return;
  }

  if (KEY_TEXT[e.key] !== undefined) {
    e.preventDefault();
    S.shift = false;
    type(KEY_TEXT[e.key]);
    render();
    return;
  }

  if (/^[a-zA-Z]$/.test(e.key) && S.view === "calc") {
    e.preventDefault();
    S.shift = false;
    type(S.mode === "hex" ? e.key.toUpperCase() : e.key);
    render();
  }
});

render();
})(typeof window !== "undefined" ? window : globalThis);