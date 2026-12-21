"use client";

import { useEffect } from "react";
import { X } from "@phosphor-icons/react";
import { BottomSheetMotion } from "@/components/shared/motion";
import { useCalculatorStore } from "@/stores/calculator-store";
import { cn } from "@/lib/utils";

type KeyDef = {
  /** Token appended to the expression (empty for action keys). */
  token: string;
  /** Visible label. */
  label: string;
  ariaLabel?: string;
  action?: "clear" | "backspace" | "equals";
  variant?: "default" | "accent" | "muted";
  /** Span two grid columns (the = key). */
  wide?: boolean;
};

const KEYS: KeyDef[] = [
  { token: "", label: "C", ariaLabel: "Clear entry", action: "clear", variant: "muted" },
  { token: "(", label: "(", ariaLabel: "Open parenthesis" },
  { token: ")", label: ")", ariaLabel: "Close parenthesis" },
  { token: "", label: "⌫", ariaLabel: "Backspace", action: "backspace", variant: "muted" },

  { token: "√(", label: "√", ariaLabel: "Square root" },
  { token: "²", label: "x²", ariaLabel: "Square" },
  { token: "%", label: "%", ariaLabel: "Percent" },
  { token: "÷", label: "÷", ariaLabel: "Divide" },

  { token: "7", label: "7" },
  { token: "8", label: "8" },
  { token: "9", label: "9" },
  { token: "×", label: "×", ariaLabel: "Multiply" },

  { token: "4", label: "4" },
  { token: "5", label: "5" },
  { token: "6", label: "6" },
  { token: "−", label: "−", ariaLabel: "Subtract" },

  { token: "1", label: "1" },
  { token: "2", label: "2" },
  { token: "3", label: "3" },
  { token: "+", label: "+", ariaLabel: "Add" },

  { token: "0", label: "0" },
  { token: ".", label: ".", ariaLabel: "Decimal point" },
  { token: "", label: "=", ariaLabel: "Equals", action: "equals", variant: "accent", wide: true },
];

/** Physical-keyboard character → keypad token. Guarded by an allow-list. */
const KEYBOARD_TOKENS: Record<string, string> = {
  "0": "0", "1": "1", "2": "2", "3": "3", "4": "4",
  "5": "5", "6": "6", "7": "7", "8": "8", "9": "9",
  ".": ".", "+": "+", "-": "−", "*": "×", "/": "÷",
  "(": "(", ")": ")", "%": "%",
};

function CalculatorPanelContent({ onClose }: { onClose: () => void }) {
  const expression = useCalculatorStore((s) => s.expression);
  const history = useCalculatorStore((s) => s.history);
  const lastError = useCalculatorStore((s) => s.lastError);
  const press = useCalculatorStore((s) => s.press);
  const backspace = useCalculatorStore((s) => s.backspace);
  const clearEntry = useCalculatorStore((s) => s.clearEntry);
  const evaluate = useCalculatorStore((s) => s.evaluate);
  const useHistoryResult = useCalculatorStore((s) => s.useHistoryResult);
  const clearHistory = useCalculatorStore((s) => s.clearHistory);

  // Physical keyboard input while the calculator is open. The exam page's own
  // shortcuts (A–D, N, P, F, G) are suspended while the calculator is open, so
  // there is no conflict between typing and answering.
  useEffect(() => {
    function onKeyDown(e: KeyboardEvent) {
      if (e.ctrlKey || e.metaKey || e.altKey) return;
      const token = KEYBOARD_TOKENS[e.key];
      if (token !== undefined) {
        e.preventDefault();
        press(token);
        return;
      }
      if (e.key === "Enter" || e.key === "=") {
        e.preventDefault();
        evaluate();
      } else if (e.key === "Backspace") {
        e.preventDefault();
        backspace();
      } else if (e.key === "Escape") {
        e.preventDefault();
        onClose();
      }
    }
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [press, evaluate, backspace, onClose]);

  const onKey = (key: KeyDef) => {
    if (key.action === "clear") clearEntry();
    else if (key.action === "backspace") backspace();
    else if (key.action === "equals") evaluate();
    else if (key.token) press(key.token);
  };

  return (
    <div role="group" aria-label="Calculator" className="flex h-full flex-col">
      {/* Display */}
      <div className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-3.5 py-2.5">
        <div
          aria-live="polite"
          className="min-h-[2.25rem] break-all text-right font-mono-tabular text-xl sm:text-2xl font-medium leading-snug text-[var(--color-text-primary)]"
        >
          {expression === "" ? (
            <span className="text-[var(--color-text-muted)]">0</span>
          ) : (
            expression
          )}
        </div>
        {lastError ? (
          <p role="alert" className="text-right text-xs text-[var(--color-status-fail)]">
            {lastError}
          </p>
        ) : null}
      </div>

      {/* Attempt-scoped history */}
      <div className="mt-3 flex min-h-[3.5rem] flex-1 flex-col overflow-hidden">
        <div className="flex items-center justify-between px-0.5 pb-1.5">
          <span className="text-[11px] font-medium uppercase tracking-[0.08em] text-[var(--color-text-muted)]">
            History · this attempt
          </span>
          {history.length > 0 ? (
            <button
              type="button"
              onClick={clearHistory}
              className="text-[11px] font-medium text-[var(--color-text-muted)] underline-offset-2 hover:text-[var(--color-status-fail)] hover:underline"
            >
              Clear history
            </button>
          ) : null}
        </div>
        {history.length === 0 ? (
          <p className="flex-1 rounded-[var(--radius-control)] border border-dashed border-[var(--color-border-hairline)] px-3 py-2 text-center text-xs leading-relaxed text-[var(--color-text-muted)]">
            Calculations you run during this paper appear here.
          </p>
        ) : (
          <ul
            aria-label="Calculation history"
            className="flex-1 space-y-1.5 overflow-y-auto pr-0.5"
          >
            {history.map((entry) => (
              <li key={entry.id}>
                <button
                  type="button"
                  onClick={() => useHistoryResult(entry.id)}
                  title="Tap to reuse this result"
                  className="flex w-full items-baseline justify-between gap-2 rounded-[var(--radius-keycap)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] px-2.5 py-1.5 text-left transition-[border-color,background-color] duration-150 hover:border-[var(--color-accent)] hover:bg-[var(--color-accent-tint)]"
                >
                  <span className="truncate font-mono-tabular text-xs text-[var(--color-text-muted)]">
                    {entry.expression}
                  </span>
                  <span className="shrink-0 font-mono-tabular text-sm font-medium text-[var(--color-accent-ink)]">
                    = {entry.result}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>

      {/* Keypad — min-h 48px thumb targets */}
      <div className="mt-3 grid shrink-0 grid-cols-4 gap-2">
        {KEYS.map((key) => (
          <button
            key={key.label + (key.token || "")}
            type="button"
            onClick={() => onKey(key)}
            aria-label={key.ariaLabel ?? key.label}
            className={cn(
              "flex min-h-[48px] items-center justify-center rounded-[var(--radius-keycap)] border font-mono-tabular text-lg font-medium transition-[background-color,border-color,transform] duration-150 active:scale-[0.97]",
              key.variant === "accent"
                ? "border-[var(--color-accent)] bg-[var(--color-accent)] text-white hover:border-[var(--color-accent-ink)]"
                : key.variant === "muted"
                  ? "border-[var(--color-border-strong)] bg-[var(--color-surface-subtle)] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-canvas)]"
                  : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-primary)] hover:border-[var(--color-accent)]",
              key.wide ? "col-span-2" : undefined
            )}
          >
            {key.label}
          </button>
        ))}
      </div>
    </div>
  );
}

/**
 * In-exam calculator. Opens as a bottom sheet on mobile and a floating panel
 * on desktop. History is scoped to the attempt bound in `useCalculatorStore`
 * and dies with the attempt (cleared on submit).
 */
export function ExamCalculator({
  open,
  onClose,
}: {
  open: boolean;
  onClose: () => void;
}) {
  if (!open) return null;

  return (
    <>
      {/* Mobile (< lg): bottom sheet — capped at a generous fraction of the
          viewport so the history list scrolls internally while the keypad
          stays anchored at the bottom. */}
      <BottomSheetMotion
        open={open}
        onClose={onClose}
        ariaLabel="Calculator"
        className="h-[88dvh] lg:hidden"
      >
        <div className="mb-2 flex items-center justify-between">
          <h2 className="font-display text-lg font-medium text-[var(--color-text-primary)]">
            Calculator
          </h2>
          <button
            type="button"
            onClick={onClose}
            aria-label="Close calculator"
            className="flex h-11 w-11 items-center justify-center rounded-[var(--radius-keycap)] text-[var(--color-text-muted)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
          >
            <X size={18} weight="regular" />
          </button>
        </div>
        <CalculatorPanelContent onClose={onClose} />
      </BottomSheetMotion>

      {/* Desktop (>= lg): floating panel anchored bottom-left, clear of the
          fixed bottom action bar and the right-side question navigator. */}
      <div
        role="dialog"
        aria-label="Calculator"
        className="fixed bottom-[84px] left-4 z-40 hidden w-[340px] rounded-[var(--radius-shell)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4 shadow-[var(--shadow-floating)] lg:block"
      >
        <div className="mb-2.5 flex items-center justify-between">
          <h2 className="font-display text-lg font-medium text-[var(--color-text-primary)]">
            Calculator
          </h2>
          <button
            type="button"
            onClick={onClose}
            aria-label="Close calculator"
            className="flex h-11 w-11 items-center justify-center rounded-[var(--radius-keycap)] text-[var(--color-text-muted)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
          >
            <X size={18} weight="regular" />
          </button>
        </div>
        {/* Fixed-height desktop panel: history scrolls inside, keypad stays put. */}
        <div className="h-[430px]">
          <CalculatorPanelContent onClose={onClose} />
        </div>
      </div>
    </>
  );
}
