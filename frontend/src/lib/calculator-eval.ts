/**
 * Expression evaluator for the in-exam calculator.
 *
 * The only inputs are tokens emitted by the calculator keypad and a whitelist
 * of keyboard characters, so the grammar stays deliberately small:
 *   expr    := term (('+'|'-') term)*
 *   term    := factor (('*'|'/') factor)*
 *   factor  := '-' factor | postfix
 *   postfix := primary ('²' | '%')*
 *   primary := number | '(' expr ')' | '√' factor
 *
 * Lenient clean-up before parsing (standard calculator behaviour):
 *   - trailing binary operators and dangling decimal points are dropped
 *     ("12+" evaluates as 12, not as an error)
 *   - unbalanced parentheses are auto-closed ("(1+2" evaluates as 3)
 */

export type CalculatorEvalResult =
  | { ok: true; value: number }
  | { ok: false; error: CalculatorEvalError };

export type CalculatorEvalError =
  | "empty"
  | "malformed"
  | "division-by-zero";

/** Display glyphs are normalised to plain ASCII operators before tokenising. */
export function normalizeExpression(input: string): string {
  return input.replace(/×/g, "*").replace(/÷/g, "/").replace(/−/g, "-");
}

/** Drop trailing incomplete operators / decimal points and auto-close parens. */
export function tidyExpression(input: string): string {
  let src = input.trim();
  src = src.replace(/[+\-*/.]+$/u, "");
  const opens = (src.match(/\(/gu) ?? []).length;
  const closes = (src.match(/\)/gu) ?? []).length;
  if (opens > closes) {
    src += ")".repeat(opens - closes);
  }
  return src;
}

type Token =
  | { kind: "num"; value: number }
  | { kind: "op"; op: "+" | "-" | "*" | "/" }
  | { kind: "lparen" }
  | { kind: "rparen" }
  | { kind: "sqrt" }
  | { kind: "square" }
  | { kind: "percent" };

function tokenize(src: string): Token[] | null {
  const tokens: Token[] = [];
  let i = 0;
  while (i < src.length) {
    const ch = src[i]!;
    if (ch === " ") {
      i += 1;
      continue;
    }
    if (/[0-9.]/u.test(ch)) {
      const match = /^(?:\d+(?:\.\d*)?|\.\d+)/u.exec(src.slice(i));
      if (!match) return null;
      const value = Number(match[0]);
      if (!Number.isFinite(value)) return null;
      tokens.push({ kind: "num", value });
      i += match[0].length;
      continue;
    }
    switch (ch) {
      case "+":
      case "-":
        tokens.push({ kind: "op", op: ch });
        break;
      case "*":
      case "/":
        tokens.push({ kind: "op", op: ch });
        break;
      case "(":
        tokens.push({ kind: "lparen" });
        break;
      case ")":
        tokens.push({ kind: "rparen" });
        break;
      case "√":
        tokens.push({ kind: "sqrt" });
        break;
      case "²":
        tokens.push({ kind: "square" });
        break;
      case "%":
        tokens.push({ kind: "percent" });
        break;
      default:
        return null;
    }
    i += 1;
  }
  return tokens;
}

class Parser {
  private pos = 0;
  /** Set when a division by zero is attempted, so callers can tell it apart from malformed input. */
  divisionByZero = false;

  constructor(private readonly tokens: Token[]) {}

  parse(): number | null {
    const value = this.parseExpr();
    if (this.divisionByZero) return null;
    if (value === null || this.pos !== this.tokens.length) return null;
    return value;
  }

  private peek(): Token | null {
    return this.tokens[this.pos] ?? null;
  }

  private parseExpr(): number | null {
    let left = this.parseTerm();
    if (left === null) return null;
    while (true) {
      const tok = this.peek();
      if (tok?.kind !== "op" || (tok.op !== "+" && tok.op !== "-")) break;
      this.pos += 1;
      const right = this.parseTerm();
      if (right === null) return null;
      left = tok.op === "+" ? left + right : left - right;
    }
    return left;
  }

  private parseTerm(): number | null {
    let left = this.parseFactor();
    if (left === null) return null;
    while (true) {
      const tok = this.peek();
      if (tok?.kind !== "op" || (tok.op !== "*" && tok.op !== "/")) break;
      this.pos += 1;
      const right = this.parseFactor();
      if (right === null) return null;
      if (tok.op === "*") {
        left = left * right;
      } else {
        if (right === 0) {
          this.divisionByZero = true;
          return null;
        }
        left = left / right;
      }
    }
    return left;
  }

  private parseFactor(): number | null {
    const tok = this.peek();
    if (tok?.kind === "op" && tok.op === "-") {
      this.pos += 1;
      const value = this.parseFactor();
      return value === null ? null : -value;
    }
    return this.parsePostfix();
  }

  private parsePostfix(): number | null {
    let value = this.parsePrimary();
    if (value === null) return null;
    while (true) {
      const tok = this.peek();
      if (tok?.kind === "square") {
        this.pos += 1;
        value = value * value;
      } else if (tok?.kind === "percent") {
        this.pos += 1;
        value = value / 100;
      } else {
        break;
      }
    }
    return value;
  }

  private parsePrimary(): number | null {
    const tok = this.peek();
    if (!tok) return null;
    if (tok.kind === "num") {
      this.pos += 1;
      return tok.value;
    }
    if (tok.kind === "lparen") {
      this.pos += 1;
      const value = this.parseExpr();
      if (value === null) return null;
      if (this.peek()?.kind !== "rparen") return null;
      this.pos += 1;
      return value;
    }
    if (tok.kind === "sqrt") {
      this.pos += 1;
      const value = this.parseFactor();
      if (value === null || value < 0) return null;
      return Math.sqrt(value);
    }
    return null;
  }
}

export function evaluateExpression(input: string): CalculatorEvalResult {
  const tidy = tidyExpression(normalizeExpression(input));
  if (tidy === "") return { ok: false, error: "empty" };

  const tokens = tokenize(tidy);
  if (!tokens || tokens.length === 0) return { ok: false, error: "malformed" };

  const parser = new Parser(tokens);
  const value = parser.parse();
  if (parser.divisionByZero) return { ok: false, error: "division-by-zero" };
  if (value === null || !Number.isFinite(value)) {
    return { ok: false, error: "malformed" };
  }
  return { ok: true, value };
}

/**
 * Human-friendly result formatting: 12 significant digits kill float noise
 * (0.1 + 0.2 renders as 0.3) and huge/tiny values switch to exponent form.
 */
export function formatCalculatorValue(value: number): string {
  if (!Number.isFinite(value)) return "Error";
  if (value === 0) return "0";
  const rounded = Number(value.toPrecision(12));
  const abs = Math.abs(rounded);
  if (abs >= 1e12 || abs < 1e-9) {
    return rounded
      .toExponential(6)
      .replace(/\.?0+eu/, "e")
      .replace(/\.?0+e/u, "e");
  }
  return String(rounded);
}
