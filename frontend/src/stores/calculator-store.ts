"use client";

import { create } from "zustand";
import {
  evaluateExpression,
  formatCalculatorValue,
} from "@/lib/calculator-eval";

export interface CalculatorHistoryEntry {
  id: number;
  /** Pretty expression exactly as typed, e.g. "12×3.5". */
  expression: string;
  /** Formatted evaluation result, e.g. "42". */
  result: string;
  /** Wall-clock ms at evaluation time (for optional ordering/labels). */
  atMs: number;
}

interface PersistedCalculatorState {
  expression: string;
  history: CalculatorHistoryEntry[];
  nextEntryId: number;
}

interface CalculatorStoreState {
  attemptId: number | null;
  expression: string;
  history: CalculatorHistoryEntry[];
  nextEntryId: number;
  /** Set when the last evaluate failed; cleared by the next keypress. */
  lastError: string | null;

  /** Bind the store to an attempt, restoring that attempt's saved calculator. */
  bindAttempt: (attemptId: number) => void;
  /** Append a keypad/keyboard token to the current expression. */
  press: (token: string) => void;
  /** Delete the last character of the current expression. */
  backspace: () => void;
  /** Clear the current expression (C key). History is untouched. */
  clearEntry: () => void;
  /** Evaluate the expression; on success, prepend a history entry and continue from the result. */
  evaluate: (nowMs?: number) => void;
  /** Reuse a history entry's result as the new current expression. */
  useHistoryResult: (entryId: number) => void;
  /** Wipe the history for the bound attempt. */
  clearHistory: () => void;
  /** Drop all calculator state and its persisted copy (called when the attempt ends). */
  clearCalculator: (attemptId?: number) => void;
}

const MAX_EXPRESSION_LENGTH = 120;
const MAX_HISTORY_ENTRIES = 50;

const calculatorStorageKey = (attemptId: number) =>
  `jamquest:calculator:${attemptId}`;

function safeReadJson<T>(key: string): T | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = window.sessionStorage.getItem(key);
    return raw ? (JSON.parse(raw) as T) : null;
  } catch {
    return null;
  }
}

function safeWriteJson(key: string, value: unknown) {
  if (typeof window === "undefined") return;
  try {
    window.sessionStorage.setItem(key, JSON.stringify(value));
  } catch {
    // Ignore storage quota errors on low-end devices.
  }
}

function safeRemove(key: string) {
  if (typeof window === "undefined") return;
  try {
    window.sessionStorage.removeItem(key);
  } catch {
    // Ignore storage errors.
  }
}

function persist(state: CalculatorStoreState) {
  if (state.attemptId === null) return;
  const snapshot: PersistedCalculatorState = {
    expression: state.expression,
    history: state.history,
    nextEntryId: state.nextEntryId,
  };
  safeWriteJson(calculatorStorageKey(state.attemptId), snapshot);
}

export const useCalculatorStore = create<CalculatorStoreState>((set, get) => ({
  attemptId: null,
  expression: "",
  history: [],
  nextEntryId: 1,
  lastError: null,

  bindAttempt: (attemptId) => {
    if (get().attemptId === attemptId) return;
    const saved = safeReadJson<PersistedCalculatorState>(
      calculatorStorageKey(attemptId)
    );
    if (saved) {
      set({
        attemptId,
        expression: saved.expression,
        history: saved.history,
        nextEntryId: saved.nextEntryId,
        lastError: null,
      });
      return;
    }
    set({
      attemptId,
      expression: "",
      history: [],
      nextEntryId: 1,
      lastError: null,
    });
  },

  press: (token) => {
    const state = get();
    if (state.expression.length + token.length > MAX_EXPRESSION_LENGTH) return;
    set({ expression: state.expression + token, lastError: null });
    persist(get());
  },

  backspace: () => {
    const state = get();
    if (state.expression === "") return;
    set({
      expression: state.expression.slice(0, -1),
      lastError: null,
    });
    persist(get());
  },

  clearEntry: () => {
    set({ expression: "", lastError: null });
    persist(get());
  },

  evaluate: (nowMs = Date.now()) => {
    const state = get();
    if (state.expression.trim() === "") return;

    const outcome = evaluateExpression(state.expression);
    if (!outcome.ok) {
      set({
        lastError:
          outcome.error === "division-by-zero"
            ? "Cannot divide by zero"
            : "Incomplete expression",
      });
      persist(get());
      return;
    }

    const result = formatCalculatorValue(outcome.value);
    const entry: CalculatorHistoryEntry = {
      id: state.nextEntryId,
      expression: state.expression,
      result,
      atMs: nowMs,
    };
    set({
      history: [entry, ...state.history].slice(0, MAX_HISTORY_ENTRIES),
      nextEntryId: state.nextEntryId + 1,
      expression: result,
      lastError: null,
    });
    persist(get());
  },

  useHistoryResult: (entryId) => {
    const entry = get().history.find((h) => h.id === entryId);
    if (!entry) return;
    set({ expression: entry.result, lastError: null });
    persist(get());
  },

  clearHistory: () => {
    set({ history: [], lastError: null });
    persist(get());
  },

  clearCalculator: (attemptId) => {
    const id = attemptId ?? get().attemptId;
    if (id !== null) {
      safeRemove(calculatorStorageKey(id));
    }
    set({
      attemptId: null,
      expression: "",
      history: [],
      nextEntryId: 1,
      lastError: null,
    });
  },
}));
