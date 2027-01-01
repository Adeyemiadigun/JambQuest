import { describe, expect, it } from "vitest";
import {
  evaluateExpression,
  formatCalculatorValue,
  normalizeExpression,
  tidyExpression,
} from "@/lib/calculator-eval";
import type { CalculatorEvalResult } from "@/lib/calculator-eval";

function evalOk(input: string): number {
  const result: CalculatorEvalResult = evaluateExpression(input);
  if (!result.ok) throw new Error(`expected ok, got ${result.error}`);
  return result.value;
}

function evalError(input: string): string {
  const result: CalculatorEvalResult = evaluateExpression(input);
  if (result.ok) throw new Error(`expected error, got ${result.value}`);
  return result.error;
}

describe("normalizeExpression", () => {
  it("converts display glyphs to ASCII operators", () => {
    expect(normalizeExpression("12×3÷4−5")).toBe("12*3/4-5");
  });

  it("leaves ASCII operators untouched", () => {
    expect(normalizeExpression("1+2*(3-4)/5")).toBe("1+2*(3-4)/5");
  });
});

describe("tidyExpression", () => {
  it("drops trailing binary operators", () => {
    expect(tidyExpression("12+")).toBe("12");
    expect(tidyExpression("12+3-")).toBe("12+3");
    expect(tidyExpression("12*3/")).toBe("12*3");
  });

  it("drops trailing decimal points", () => {
    expect(tidyExpression("12.")).toBe("12");
    expect(tidyExpression("3.14.")).toBe("3.14");
  });

  it("auto-closes unbalanced opening parentheses", () => {
    expect(tidyExpression("(1+2")).toBe("(1+2)");
    expect(tidyExpression("((1+2)")).toBe("((1+2))");
  });

  it("does not add closing parens when balanced", () => {
    expect(tidyExpression("(1+2)")).toBe("(1+2)");
  });
});

describe("evaluateExpression — basic arithmetic", () => {
  it("adds two integers", () => {
    expect(evalOk("2+3")).toBe(5);
  });

  it("subtracts", () => {
    expect(evalOk("10-4")).toBe(6);
  });

  it("multiplies using the × glyph", () => {
    expect(evalOk("6×7")).toBe(42);
  });

  it("divides using the ÷ glyph", () => {
    expect(evalOk("100÷4")).toBe(25);
  });

  it("handles a full mixed expression", () => {
    expect(evalOk("12+7-3×2")).toBe(13);
  });
});

describe("evaluateExpression — operator precedence", () => {
  it("multiplication before addition", () => {
    expect(evalOk("2+3×4")).toBe(14);
  });

  it("division before subtraction", () => {
    expect(evalOk("20-10÷2")).toBe(15);
  });

  it("evaluates left-to-right for equal precedence", () => {
    expect(evalOk("10-5-2")).toBe(3);
    expect(evalOk("100÷2÷5")).toBe(10);
  });

  it("mixes * and / left-to-right", () => {
    expect(evalOk("100÷2×5")).toBe(250);
  });
});

describe("evaluateExpression — parentheses", () => {
  it("forces addition before multiplication", () => {
    expect(evalOk("(2+3)×4")).toBe(20);
  });

  it("handles nested parentheses", () => {
    expect(evalOk("((1+2)×(3+4))")).toBe(21);
  });

  it("handles parens around a single value", () => {
    expect(evalOk("((7))")).toBe(7);
  });

  it("auto-closes a dangling open paren", () => {
    expect(evalOk("(1+2")).toBe(3);
  });
});

describe("evaluateExpression — sqrt, square, percent", () => {
  it("computes square root", () => {
    expect(evalOk("√16")).toBe(4);
    expect(evalOk("√25")).toBe(5);
  });

  it("computes square", () => {
    expect(evalOk("5²")).toBe(25);
    expect(evalOk("3+2²")).toBe(7);
  });

  it("computes percent", () => {
    expect(evalOk("50%")).toBe(0.5);
    expect(evalOk("20%×50")).toBe(10);
  });

  it("chains postfix operators", () => {
    expect(evalOk("5²²")).toBe(625);
    expect(evalOk("50%%")).toBe(0.005);
  });

  it("sqrt of an expression in parens", () => {
    expect(evalOk("√(9+16)")).toBe(5);
  });

  it("sqrt of a negative number is malformed", () => {
    expect(evalError("√-4")).toBe("malformed");
  });
});

describe("evaluateExpression — unary negation", () => {
  it("negates a single number", () => {
    expect(evalOk("-5+3")).toBe(-2);
  });

  it("double negation", () => {
    expect(evalOk("--5")).toBe(5);
  });

  it("negation inside parens", () => {
    expect(evalOk("(-3)×4")).toBe(-12);
  });
});

describe("evaluateExpression — errors", () => {
  it("division by zero returns division-by-zero", () => {
    expect(evalError("5÷0")).toBe("division-by-zero");
    expect(evalError("10/(2-2)")).toBe("division-by-zero");
  });

  it("empty expression returns empty", () => {
    expect(evalError("")).toBe("empty");
    expect(evalError("   ")).toBe("empty");
  });

  it("trailing incomplete operator is lenient, not an error", () => {
    // Only the trailing operator is dropped; "7-3*" becomes "7-3".
    expect(evalOk("12+")).toBe(12);
    expect(evalOk("7-3*")).toBe(4);
  });

  it("garbage input returns malformed", () => {
    expect(evalError("abc")).toBe("malformed");
    expect(evalError("2++3")).toBe("malformed");
    expect(evalError("()")).toBe("malformed");
  });

  it("unmatched closing paren returns malformed", () => {
    expect(evalError("1+2)")).toBe("malformed");
  });
});

describe("evaluateExpression — floating point noise", () => {
  it("0.1 + 0.2 renders as 0.3 through formatting", () => {
    expect(formatCalculatorValue(evalOk("0.1+0.2"))).toBe("0.3");
  });

  it("avoids binary floating point artefacts", () => {
    expect(formatCalculatorValue(evalOk("0.2+0.1"))).toBe("0.3");
  });

  it("handles division producing a repeating decimal", () => {
    expect(formatCalculatorValue(evalOk("1÷3"))).toBe("0.333333333333");
  });
});

describe("formatCalculatorValue", () => {
  it("formats zero", () => {
    expect(formatCalculatorValue(0)).toBe("0");
    expect(formatCalculatorValue(-0)).toBe("0");
  });

  it("formats integers plainly", () => {
    expect(formatCalculatorValue(42)).toBe("42");
    expect(formatCalculatorValue(-7)).toBe("-7");
  });

  it("formats decimals without noise", () => {
    expect(formatCalculatorValue(2.5)).toBe("2.5");
    expect(formatCalculatorValue(3.14159)).toBe("3.14159");
  });

  it("switches to exponential form for huge values", () => {
    expect(formatCalculatorValue(1e13)).toMatch(/^1e\+13$/);
  });

  it("switches to exponential form for tiny values", () => {
    expect(formatCalculatorValue(1e-10)).toMatch(/^1e\-10$/);
  });
});
