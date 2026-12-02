import { beforeEach, describe, expect, it } from "vitest";
import { useExamStore } from "@/stores/exam-store";
import type { QuestionDto } from "@/types/api";

const SAMPLE_QUESTIONS: QuestionDto[] = [
  {
    id: 101,
    questionText: "What is the SI unit of force?",
    explanation: null,
    imageUrl: null,
    difficulty: "easy",
    year: 2022,
    examReference: "JAMB 2022",
    hasDiagram: false,
    diagramDescription: null,
    options: [
      { id: 1, optionLetter: "A", optionText: "Newton" },
      { id: 2, optionLetter: "B", optionText: "Joule" },
    ],
  },
  {
    id: 102,
    questionText: "What is the SI unit of energy?",
    explanation: null,
    imageUrl: null,
    difficulty: "easy",
    year: 2023,
    examReference: "JAMB 2023",
    hasDiagram: false,
    diagramDescription: null,
    options: [
      { id: 3, optionLetter: "A", optionText: "Watt" },
      { id: 4, optionLetter: "B", optionText: "Joule" },
    ],
  },
];

describe("useExamStore dwell timer & session recovery", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    useExamStore.getState().clearExam();
  });

  it("accumulates dwell time across navigation and pauses on tab hide", () => {
    const t0 = 1_700_000_000_000;
    useExamStore.getState().initializeExam({
      attemptId: 55,
      questions: SAMPLE_QUESTIONS,
      meta: { mode: "practice", timeLimitMinutes: 30, totalQuestions: 2 },
      nowMs: t0,
    });

    // Spend 12s on Q101, select option 1, move to Q102
    useExamStore.getState().selectOption(101, 1);
    useExamStore.getState().goToQuestion(1, t0 + 12_000);

    // Spend 8s on Q102, then hide tab for 60s (should not count hidden time)
    useExamStore.getState().pauseDwell(t0 + 20_000);
    useExamStore.getState().resumeDwell(t0 + 80_000);

    // Spend 5 more seconds on Q102, select option 4, then submit
    useExamStore.getState().selectOption(102, 4);
    const payload = useExamStore.getState().buildSubmitPayload(t0 + 85_000);

    expect(payload).toEqual([
      { questionId: 101, selectedOptionId: 1, timeTakenSeconds: 12 },
      { questionId: 102, selectedOptionId: 4, timeTakenSeconds: 13 },
    ]);
  });

  it("persists answers, flags, and dwell timings to sessionStorage for reload recovery", () => {
    const t0 = 1_700_000_000_000;
    useExamStore.getState().initializeExam({
      attemptId: 88,
      questions: SAMPLE_QUESTIONS,
      meta: { mode: "mock", timeLimitMinutes: 120, totalQuestions: 2 },
      nowMs: t0,
    });

    useExamStore.getState().selectOption(101, 2);
    useExamStore.getState().toggleFlag(101);
    useExamStore.getState().goToQuestion(1, t0 + 25_000);

    // Simulate memory wipe (page reload) without clearing sessionStorage
    useExamStore.setState({
      attemptId: null,
      questions: [],
      answers: {},
      flaggedIds: [],
      dwellSecondsByQuestionId: {},
      activeIndex: 0,
    });

    const restored = useExamStore.getState().restoreFromSession(88, t0 + 30_000);
    expect(restored).toBe(true);
    expect(useExamStore.getState().answers[101]).toBe(2);
    expect(useExamStore.getState().flaggedIds).toEqual([101]);
    expect(useExamStore.getState().dwellSecondsByQuestionId[101]).toBe(25);
    expect(useExamStore.getState().activeIndex).toBe(1);
  });
});
