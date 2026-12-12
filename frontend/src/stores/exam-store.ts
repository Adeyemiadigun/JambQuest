"use client";

import { create } from "zustand";
import type {
  MockSubjectCountDto,
  QuestionDto,
  QuestionOptionDto,
  SubmitAnswer,
  SubmitAttemptResponse,
} from "@/types/api";

export interface ExamMeta {
  mode: "practice" | "smart_retake" | "mock";
  subjectId?: number | null;
  subjectName?: string;
  topicId?: number | null;
  topicName?: string | null;
  timeLimitMinutes: number;
  totalQuestions: number;
  subjectCounts?: MockSubjectCountDto[];
  targetCutoff?: number | null;
  /** False when the paper is shorter than a real 180-question, four-subject mock. */
  isFullMock?: boolean;
}

interface PersistedExamState {
  attemptId: number;
  questions: QuestionDto[];
  answers: Record<number, number | null>;
  flaggedIds: number[];
  dwellSecondsByQuestionId: Record<number, number>;
  activeIndex: number;
  startedAtClientMs: number;
  meta: ExamMeta;
}

export interface ReviewCacheSnapshot {
  attemptId: number;
  meta: ExamMeta;
  submitResponse: SubmitAttemptResponse;
  optionsByQuestionId: Record<number, QuestionOptionDto[]>;
}

const examStorageKey = (attemptId: number) => `jamquest:exam:${attemptId}`;
const metaStorageKey = (attemptId: number) => `jamquest:attempt-meta:${attemptId}`;
const reviewCacheKey = (attemptId: number) => `jamquest:review:${attemptId}`;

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

export function readAttemptMeta(attemptId: number): ExamMeta | null {
  return safeReadJson<ExamMeta>(metaStorageKey(attemptId));
}

export function saveReviewSnapshot(snapshot: ReviewCacheSnapshot) {
  safeWriteJson(reviewCacheKey(snapshot.attemptId), snapshot);
}

export function readReviewSnapshot(attemptId: number): ReviewCacheSnapshot | null {
  return safeReadJson<ReviewCacheSnapshot>(reviewCacheKey(attemptId));
}

interface ExamStoreState {
  attemptId: number | null;
  questions: QuestionDto[];
  answers: Record<number, number | null>;
  flaggedIds: number[];
  dwellSecondsByQuestionId: Record<number, number>;
  activeIndex: number;
  activeQuestionEnteredAtMs: number | null;
  startedAtClientMs: number | null;
  meta: ExamMeta | null;

  initializeExam: (params: {
    attemptId: number;
    questions: QuestionDto[];
    meta: ExamMeta;
    nowMs?: number;
  }) => void;
  restoreFromSession: (attemptId: number, nowMs?: number) => boolean;
  selectOption: (questionId: number, optionId: number | null) => void;
  toggleFlag: (questionId: number) => void;
  goToQuestion: (index: number, nowMs?: number) => void;
  pauseDwell: (nowMs?: number) => void;
  resumeDwell: (nowMs?: number) => void;
  buildSubmitPayload: (nowMs?: number) => SubmitAnswer[];
  clearExam: (attemptId?: number) => void;
}

function persistState(state: ExamStoreState) {
  if (state.attemptId === null || !state.meta || state.startedAtClientMs === null) {
    return;
  }
  const snapshot: PersistedExamState = {
    attemptId: state.attemptId,
    questions: state.questions,
    answers: state.answers,
    flaggedIds: state.flaggedIds,
    dwellSecondsByQuestionId: state.dwellSecondsByQuestionId,
    activeIndex: state.activeIndex,
    startedAtClientMs: state.startedAtClientMs,
    meta: state.meta,
  };
  safeWriteJson(examStorageKey(state.attemptId), snapshot);
}

function computeFlushedDwell(
  state: ExamStoreState,
  nowMs: number
): Record<number, number> {
  const activeQuestion = state.questions[state.activeIndex];
  if (!activeQuestion || state.activeQuestionEnteredAtMs === null) {
    return state.dwellSecondsByQuestionId;
  }
  const delta = Math.max(
    0,
    Math.round((nowMs - state.activeQuestionEnteredAtMs) / 1000)
  );
  if (delta === 0) {
    return state.dwellSecondsByQuestionId;
  }
  return {
    ...state.dwellSecondsByQuestionId,
    [activeQuestion.id]:
      (state.dwellSecondsByQuestionId[activeQuestion.id] ?? 0) + delta,
  };
}

export const useExamStore = create<ExamStoreState>((set, get) => ({
  attemptId: null,
  questions: [],
  answers: {},
  flaggedIds: [],
  dwellSecondsByQuestionId: {},
  activeIndex: 0,
  activeQuestionEnteredAtMs: null,
  startedAtClientMs: null,
  meta: null,

  initializeExam: ({ attemptId, questions, meta, nowMs = Date.now() }) => {
    const next: Partial<ExamStoreState> = {
      attemptId,
      questions,
      answers: {},
      flaggedIds: [],
      dwellSecondsByQuestionId: {},
      activeIndex: 0,
      activeQuestionEnteredAtMs: nowMs,
      startedAtClientMs: nowMs,
      meta,
    };
    set(next);
    persistState(get());
  },

  restoreFromSession: (attemptId, nowMs = Date.now()) => {
    const saved = safeReadJson<PersistedExamState>(examStorageKey(attemptId));
    if (!saved || saved.questions.length === 0) {
      return false;
    }
    set({
      attemptId: saved.attemptId,
      questions: saved.questions,
      answers: saved.answers,
      flaggedIds: saved.flaggedIds,
      dwellSecondsByQuestionId: saved.dwellSecondsByQuestionId,
      activeIndex: Math.min(saved.activeIndex, saved.questions.length - 1),
      activeQuestionEnteredAtMs: nowMs,
      startedAtClientMs: saved.startedAtClientMs,
      meta: saved.meta,
    });
    return true;
  },

  selectOption: (questionId, optionId) => {
    set((state) => ({
      answers: {
        ...state.answers,
        [questionId]: optionId,
      },
    }));
    persistState(get());
  },

  toggleFlag: (questionId) => {
    set((state) => {
      const exists = state.flaggedIds.includes(questionId);
      return {
        flaggedIds: exists
          ? state.flaggedIds.filter((id) => id !== questionId)
          : [...state.flaggedIds, questionId],
      };
    });
    persistState(get());
  },

  goToQuestion: (index, nowMs = Date.now()) => {
    const state = get();
    if (index < 0 || index >= state.questions.length || index === state.activeIndex) {
      return;
    }
    const nextDwell = computeFlushedDwell(state, nowMs);
    set({
      dwellSecondsByQuestionId: nextDwell,
      activeIndex: index,
      activeQuestionEnteredAtMs: nowMs,
    });
    persistState(get());
  },

  pauseDwell: (nowMs = Date.now()) => {
    const state = get();
    if (state.activeQuestionEnteredAtMs === null) return;
    const nextDwell = computeFlushedDwell(state, nowMs);
    set({
      dwellSecondsByQuestionId: nextDwell,
      activeQuestionEnteredAtMs: null,
    });
    persistState(get());
  },

  resumeDwell: (nowMs = Date.now()) => {
    const state = get();
    if (state.attemptId === null || state.activeQuestionEnteredAtMs !== null) {
      return;
    }
    set({ activeQuestionEnteredAtMs: nowMs });
  },

  buildSubmitPayload: (nowMs = Date.now()) => {
    const state = get();
    const finalDwell = computeFlushedDwell(state, nowMs);
    set({
      dwellSecondsByQuestionId: finalDwell,
      activeQuestionEnteredAtMs: nowMs,
    });
    persistState(get());

    return state.questions.map((q) => ({
      questionId: q.id,
      selectedOptionId: state.answers[q.id] ?? null,
      timeTakenSeconds: finalDwell[q.id] ?? 0,
    }));
  },

  clearExam: (attemptId) => {
    const id = attemptId ?? get().attemptId;
    if (id !== null) {
      safeRemove(examStorageKey(id));
    }
    set({
      attemptId: null,
      questions: [],
      answers: {},
      flaggedIds: [],
      dwellSecondsByQuestionId: {},
      activeIndex: 0,
      activeQuestionEnteredAtMs: null,
      startedAtClientMs: null,
      meta: null,
    });
  },
}));
