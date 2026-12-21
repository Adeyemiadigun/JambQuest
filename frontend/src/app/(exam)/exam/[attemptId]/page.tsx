"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  ArrowRight,
  Calculator,
  Clock,
  Eraser,
  Flag,
  SquaresFour,
} from "@phosphor-icons/react";
import { attemptsApi } from "@/lib/api/attempts";
import { ApiError } from "@/lib/api/client";
import {
  readAttemptMeta,
  saveReviewSnapshot,
  useExamStore,
} from "@/stores/exam-store";
import { useCalculatorStore } from "@/stores/calculator-store";
import { cn, formatDurationSeconds } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import {
  BottomSheetMotion,
  QuestionTransition,
} from "@/components/shared/motion";
import { ErrorState, SkeletonBlock } from "@/components/shared/states";
import { DiagramLightbox } from "@/components/exam/diagram-lightbox";
import { ExamCalculator } from "@/components/exam/calculator";
import { NavigatorGridContent } from "@/components/exam/navigator-grid";

export default function ExamRunnerPage() {
  const params = useParams<{ attemptId: string }>();
  const router = useRouter();
  const queryClient = useQueryClient();
  const attemptId = Number(params.attemptId);

  const questions = useExamStore((s) => s.questions);
  const answers = useExamStore((s) => s.answers);
  const flaggedIds = useExamStore((s) => s.flaggedIds);
  const activeIndex = useExamStore((s) => s.activeIndex);
  const startedAtClientMs = useExamStore((s) => s.startedAtClientMs);
  const meta = useExamStore((s) => s.meta);
  const initializeExam = useExamStore((s) => s.initializeExam);
  const restoreFromSession = useExamStore((s) => s.restoreFromSession);
  const selectOption = useExamStore((s) => s.selectOption);
  const toggleFlag = useExamStore((s) => s.toggleFlag);
  const goToQuestion = useExamStore((s) => s.goToQuestion);
  const pauseDwell = useExamStore((s) => s.pauseDwell);
  const resumeDwell = useExamStore((s) => s.resumeDwell);
  const buildSubmitPayload = useExamStore((s) => s.buildSubmitPayload);
  const clearExam = useExamStore((s) => s.clearExam);

  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [mobileGridOpen, setMobileGridOpen] = useState(false);
  const [submitModalOpen, setSubmitModalOpen] = useState(false);
  const [offlineSubmitHold, setOfflineSubmitHold] = useState(false);
  const [calculatorOpen, setCalculatorOpen] = useState(false);
  const [remainingSeconds, setRemainingSeconds] = useState<number | null>(null);
  const autoSubmittedRef = useRef(false);

  const bindCalculator = useCalculatorStore((s) => s.bindAttempt);
  const clearCalculatorStore = useCalculatorStore((s) => s.clearCalculator);

  // Hydrate from sessionStorage or fetch all paginated questions from backend.
  useEffect(() => {
    if (!Number.isFinite(attemptId) || attemptId <= 0) {
      setLoadError("Invalid attempt ID.");
      setLoading(false);
      return;
    }

    let cancelled = false;

    async function hydrate() {
      setLoading(true);
      setLoadError(null);

      if (restoreFromSession(attemptId)) {
        setLoading(false);
        return;
      }

      try {
        const fetchedQuestions = await attemptsApi.getAllQuestions(attemptId);
        if (cancelled) return;
        const storedMeta = readAttemptMeta(attemptId);
        initializeExam({
          attemptId,
          questions: fetchedQuestions,
          meta: storedMeta ?? {
            mode: "practice",
            timeLimitMinutes: 30,
            totalQuestions: fetchedQuestions.length,
          },
        });
      } catch (err) {
        if (!cancelled) {
          setLoadError(
            err instanceof ApiError
              ? err.detail
              : "Could not load attempt questions."
          );
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    hydrate();
    return () => {
      cancelled = true;
    };
  }, [attemptId, initializeExam, restoreFromSession]);

  // Bind the attempt-scoped calculator so its expression/history survives
  // reloads mid-exam (sessionStorage backed in the store).
  useEffect(() => {
    if (!Number.isFinite(attemptId) || attemptId <= 0) return;
    bindCalculator(attemptId);
  }, [attemptId, bindCalculator]);

  // Pause/resume per-question dwell timer when tab visibility changes.
  useEffect(() => {
    function onVisibilityChange() {
      if (document.visibilityState === "hidden") {
        pauseDwell();
      } else {
        resumeDwell();
      }
    }
    document.addEventListener("visibilitychange", onVisibilityChange);
    return () =>
      document.removeEventListener("visibilitychange", onVisibilityChange);
  }, [pauseDwell, resumeDwell]);

  // Warn before accidental tab close while exam is active.
  useEffect(() => {
    if (questions.length === 0) return;
    function onBeforeUnload(e: BeforeUnloadEvent) {
      e.preventDefault();
    }
    window.addEventListener("beforeunload", onBeforeUnload);
    return () => window.removeEventListener("beforeunload", onBeforeUnload);
  }, [questions.length]);

  const submitMutation = useMutation({
    mutationFn: async () => {
      const payload = buildSubmitPayload();
      return attemptsApi.submit(attemptId, payload);
    },
    onSuccess: (response) => {
      const optionsByQuestionId: Record<number, (typeof questions)[number]["options"]> = {};
      for (const q of questions) {
        optionsByQuestionId[q.id] = q.options;
      }

      saveReviewSnapshot({
        attemptId,
        meta: meta ?? {
          mode: "practice",
          timeLimitMinutes: 30,
          totalQuestions: questions.length,
        },
        submitResponse: response,
        optionsByQuestionId,
      });

      clearExam(attemptId);
      clearCalculatorStore(attemptId);
      queryClient.invalidateQueries({ queryKey: ["dashboard"] });
      queryClient.invalidateQueries({ queryKey: ["attempts", "history"] });
      queryClient.invalidateQueries({ queryKey: ["mistakes"] });
      queryClient.invalidateQueries({ queryKey: ["mocks", "history"] });
      queryClient.invalidateQueries({ queryKey: ["questions", "availability"] });
      queryClient.invalidateQueries({
        queryKey: ["prerequisites", "weak-foundations"],
      });

      router.replace(
        `/exam/${attemptId}/review${meta?.mode === "mock" ? "?type=mock" : ""}`
      );
    },
  });

  const triggerSubmit = useCallback(() => {
    if (submitMutation.isPending) return;
    if (typeof navigator !== "undefined" && !navigator.onLine) {
      setOfflineSubmitHold(true);
      setSubmitModalOpen(true);
      return;
    }
    setOfflineSubmitHold(false);
    submitMutation.mutate();
  }, [submitMutation]);

  // Global countdown clock.
  useEffect(() => {
    if (!startedAtClientMs || !meta) return;
    const totalLimitSeconds = meta.timeLimitMinutes * 60;

    const tick = () => {
      const elapsed = Math.floor((Date.now() - startedAtClientMs) / 1000);
      const nextRemaining = Math.max(0, totalLimitSeconds - elapsed);
      setRemainingSeconds(nextRemaining);

      if (nextRemaining === 0 && !autoSubmittedRef.current) {
        autoSubmittedRef.current = true;
        triggerSubmit();
      }
    };

    tick();
    const interval = window.setInterval(tick, 1000);
    return () => window.clearInterval(interval);
  }, [startedAtClientMs, meta, triggerSubmit]);

  const activeQuestion = questions[activeIndex] ?? null;

  // Desktop keyboard shortcuts (A/B/C/D, N/ArrowRight, P/ArrowLeft, F, G).
  useEffect(() => {
    if (!activeQuestion) return;
    function onKeyDown(e: KeyboardEvent) {
      // The calculator owns the keyboard while open so its number/operator
      // keys don't collide with exam shortcuts.
      if (calculatorOpen) return;
      const target = e.target as HTMLElement | null;
      if (
        target &&
        (target.tagName === "INPUT" ||
          target.tagName === "TEXTAREA" ||
          target.tagName === "SELECT")
      ) {
        return;
      }
      if (submitModalOpen) return;

      const key = e.key.toLowerCase();
      if (key === "n" || e.key === "ArrowRight") {
        e.preventDefault();
        goToQuestion(activeIndex + 1);
      } else if (key === "p" || e.key === "ArrowLeft") {
        e.preventDefault();
        goToQuestion(activeIndex - 1);
      } else if (key === "f") {
        e.preventDefault();
        toggleFlag(activeQuestion!.id);
      } else if (key === "g") {
        e.preventDefault();
        setMobileGridOpen((prev) => !prev);
      } else if (["a", "b", "c", "d"].includes(key)) {
        const option = activeQuestion!.options.find(
          (o) => o.optionLetter.toLowerCase() === key
        );
        if (option) {
          e.preventDefault();
          selectOption(activeQuestion!.id, option.id);
        }
      }
    }

    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [
    activeIndex,
    activeQuestion,
    calculatorOpen,
    goToQuestion,
    selectOption,
    submitModalOpen,
    toggleFlag,
  ]);

  // Subject tab ranges for 180-question UTME Mocks.
  const mockSubjectTabs = useMemo(() => {
    if (!meta?.subjectCounts || meta.subjectCounts.length === 0) return [];
    let offset = 0;
    return meta.subjectCounts.map((entry) => {
      const startIndex = offset;
      const endIndex = offset + entry.questionCount - 1;
      offset += entry.questionCount;
      return { ...entry, startIndex, endIndex };
    });
  }, [meta?.subjectCounts]);

  if (loading) {
    return (
      <div className="mx-auto flex w-full max-w-[820px] flex-1 flex-col gap-4 px-4 py-6">
        <SkeletonBlock className="h-12 w-full" />
        <SkeletonBlock className="h-64 w-full" />
        <SkeletonBlock className="h-14 w-full" />
        <SkeletonBlock className="h-14 w-full" />
      </div>
    );
  }

  if (loadError || !activeQuestion) {
    return (
      <div className="mx-auto w-full max-w-[680px] px-4 py-10">
        <ErrorState
          title="Unable to open exam"
          message={loadError ?? "No questions found for this attempt."}
          onRetry={() => router.refresh()}
        />
      </div>
    );
  }

  const selectedOptionId = answers[activeQuestion.id] ?? null;
  const isFlagged = flaggedIds.includes(activeQuestion.id);
  const answeredCount = questions.filter((q) => answers[q.id] != null).length;
  const unansweredCount = questions.length - answeredCount;
  const isLowTime = remainingSeconds !== null && remainingSeconds <= 120;
  const isWarnTime =
    remainingSeconds !== null && remainingSeconds > 120 && remainingSeconds <= 600;

  return (
    <div className="flex min-h-[100dvh] flex-col">
      {/* Compact Top Exam HUD (48px mobile / 56px desktop) */}
      <header className="sticky top-0 z-30 border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
        <div className="mx-auto flex h-12 max-w-[1440px] items-center justify-between gap-2 px-3 sm:h-14 sm:px-6">
          <div className="flex min-w-0 items-center gap-2">
            <span className="font-mono-tabular text-xs font-medium text-[var(--color-text-primary)] sm:text-sm">
              Q {activeIndex + 1} / {questions.length}
            </span>
            {meta?.subjectName ? (
              <span className="hidden truncate text-xs text-[var(--color-text-muted)] sm:inline">
                · {meta.subjectName}
                {meta.topicName ? ` (${meta.topicName})` : ""}
              </span>
            ) : null}
          </div>

          <div
            className={cn(
              "inline-flex items-center gap-1.5 rounded-[var(--radius-keycap)] border px-2.5 py-1 font-mono-tabular text-xs font-medium sm:text-sm",
              isLowTime
                ? "border-[var(--color-status-fail)] bg-[var(--color-status-fail-bg)] text-[var(--color-status-fail)]"
                : isWarnTime
                  ? "border-[var(--color-status-warn)]/40 bg-[var(--color-status-warn-bg)] text-[var(--color-status-warn)]"
                  : "border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] text-[var(--color-text-primary)]"
            )}
          >
            <Clock size={14} weight="regular" />
            <span>
              {remainingSeconds !== null
                ? formatDurationSeconds(remainingSeconds)
                : "--:--"}
            </span>
          </div>

          <div className="flex items-center gap-2">
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => setMobileGridOpen(true)}
              className="lg:hidden"
            >
              <SquaresFour size={16} weight="regular" />
              Grid
            </Button>
            <Button
              type="button"
              size="sm"
              onClick={() => setCalculatorOpen((prev) => !prev)}
              aria-label={calculatorOpen ? "Hide calculator" : "Open calculator"}
              className="relative"
            >
              <Calculator size={16} weight="regular" />
              {calculatorOpen && (
                <span className="absolute -top-1 -right-1 flex h-2 w-2 items-center justify-center rounded-full bg-[var(--color-accent)] p-[1px]">
                  <span className="flex h-[6px] w-[6px] rounded-full bg-white" />
                </span>
              )}
            </Button>
            <Button
              type="button"
              size="sm"
              onClick={() => setSubmitModalOpen(true)}
            >
              Submit
            </Button>
          </div>
        </div>

        {/* Reduced-mock notice: the paper shrank because the bank is incomplete */}
        {meta?.mode === "mock" && meta.isFullMock === false ? (
          <div className="border-t border-[var(--color-status-warn)]/25 bg-[var(--color-status-warn-bg)] px-3 py-1.5 text-[11px] font-medium text-[var(--color-status-warn)] sm:px-6">
            Reduced mock — {meta.totalQuestions} questions across{" "}
            {meta.subjectCounts?.length ?? 0} subject
            {(meta.subjectCounts?.length ?? 0) === 1 ? "" : "s"} in{" "}
            {meta.timeLimitMinutes} minutes. Subjects missing from the bank are
            not part of this paper.
          </div>
        ) : null}

        {/* 180-Q Mock Subject Switcher Bar */}
        {mockSubjectTabs.length > 0 ? (
          <div className="flex snap-x gap-1.5 overflow-x-auto border-t border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-3 py-1.5 sm:px-6">
            {mockSubjectTabs.map((tab) => {
              const inRange =
                activeIndex >= tab.startIndex && activeIndex <= tab.endIndex;
              return (
                <button
                  key={tab.subjectId}
                  type="button"
                  onClick={() => goToQuestion(tab.startIndex)}
                  className={cn(
                    "min-h-[34px] shrink-0 snap-start rounded-[var(--radius-keycap)] border px-3 text-xs font-medium",
                    inRange
                      ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                      : "border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                  )}
                >
                  {tab.subjectName}{" "}
                  <span className="font-mono-tabular text-[11px] opacity-75">
                    ({tab.questionCount})
                  </span>
                </button>
              );
            })}
          </div>
        ) : null}
      </header>

      {/* Main Content + Desktop Right Navigator */}
      <div className="mx-auto flex w-full max-w-[1440px] flex-1 gap-6 px-4 pb-24 pt-4 sm:px-6 lg:pb-10 lg:pt-6">
        <main className="mx-auto w-full max-w-[820px] flex-1 space-y-5">
          {/* Question metadata strip */}
          <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-[var(--color-text-muted)]">
            <div className="flex items-center gap-2">
              {activeQuestion.examReference ? (
                <span className="font-mono-tabular">
                  {activeQuestion.examReference}
                </span>
              ) : null}
              {activeQuestion.year ? (
                <span className="font-mono-tabular">{activeQuestion.year}</span>
              ) : null}
              {activeQuestion.difficulty ? (
                <span>· {activeQuestion.difficulty}</span>
              ) : null}
            </div>
            <span className="hidden font-mono-tabular text-[11px] lg:inline">
              Keys: A-D select · N/P move · F flag
            </span>
          </div>

          <QuestionTransition questionKey={activeQuestion.id}>
            <DoubleBezel innerClassName="space-y-5 p-4 sm:p-6">
            <p className="text-base leading-[1.65] text-[var(--color-text-primary)] sm:text-[17px]">
              {activeQuestion.questionText}
            </p>

            <DiagramLightbox
              key={activeQuestion.id}
              imageUrl={activeQuestion.imageUrl}
              hasDiagram={activeQuestion.hasDiagram}
              diagramDescription={activeQuestion.diagramDescription}
            />

            {/* Options (A/B/C/D) — min-h-[52px] mobile thumb targets */}
            <div role="radiogroup" aria-label="Answer options" className="space-y-2.5">
              {activeQuestion.options.map((option) => {
                const selected = selectedOptionId === option.id;
                return (
                  <button
                    key={option.id}
                    type="button"
                    role="radio"
                    aria-checked={selected}
                    onClick={() => selectOption(activeQuestion.id, option.id)}
                    className={cn(
                      "flex min-h-[52px] w-full items-center gap-3.5 rounded-[var(--radius-control)] border px-3.5 py-2.5 text-left text-sm leading-relaxed transition-[background-color,border-color,transform] duration-150 active:scale-[0.99] sm:text-base",
                      selected
                        ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-text-primary)]"
                        : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-primary)] hover:bg-[var(--color-surface-subtle)]"
                    )}
                  >
                    <span
                      className={cn(
                        "flex h-7 w-7 shrink-0 items-center justify-center rounded-[var(--radius-keycap)] font-mono-tabular text-xs font-medium",
                        selected
                          ? "bg-[var(--color-accent)] text-white"
                          : "border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] text-[var(--color-text-secondary)]"
                      )}
                    >
                      {option.optionLetter}
                    </span>
                    <span className="flex-1">{option.optionText}</span>
                  </button>
                );
              })}
            </div>
            </DoubleBezel>
          </QuestionTransition>
        </main>

        {/* Desktop Side Navigator (>= 1024px) */}
        <aside className="hidden lg:block lg:w-[280px] lg:shrink-0">
          <div className="sticky top-20 max-h-[calc(100dvh-6rem)] rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
            <NavigatorGridContent
              questions={questions}
              answers={answers}
              flaggedIds={flaggedIds}
              activeIndex={activeIndex}
              onSelectIndex={(idx) => goToQuestion(idx)}
            />
          </div>
        </aside>
      </div>

      {/* Sticky Thumb-Zone Bottom Action Bar */}
      <footer className="fixed inset-x-0 bottom-0 z-30 border-t border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]/95 pb-[env(safe-area-inset-bottom)] backdrop-blur-md">
        <div className="mx-auto flex max-w-[820px] items-center justify-between gap-2 px-3 py-2.5 sm:px-6">
          <Button
            type="button"
            variant="secondary"
            size="md"
            disabled={activeIndex === 0}
            onClick={() => goToQuestion(activeIndex - 1)}
          >
            <ArrowLeft size={16} weight="regular" />
            <span className="hidden sm:inline">Previous</span>
          </Button>

          <div className="flex items-center gap-2">
            <Button
              type="button"
              variant={isFlagged ? "secondary" : "ghost"}
              size="md"
              onClick={() => toggleFlag(activeQuestion.id)}
              aria-pressed={isFlagged}
              className={
                isFlagged
                  ? "border-[var(--color-status-warn)]/40 bg-[var(--color-status-warn-bg)] text-[var(--color-status-warn)]"
                  : undefined
              }
            >
              <Flag size={16} weight="regular" />
              <span className="text-xs sm:text-sm">
                {isFlagged ? "Flagged" : "Flag"}
              </span>
            </Button>

            {selectedOptionId !== null ? (
              <Button
                type="button"
                variant="ghost"
                size="md"
                onClick={() => selectOption(activeQuestion.id, null)}
                aria-label="Clear selected answer"
              >
                <Eraser size={16} weight="regular" />
                <span className="hidden sm:inline">Clear</span>
              </Button>
            ) : null}
          </div>

          {activeIndex < questions.length - 1 ? (
            <Button
              type="button"
              size="md"
              onClick={() => goToQuestion(activeIndex + 1)}
            >
              <span>Next</span>
              <ArrowRight size={16} weight="regular" />
            </Button>
          ) : (
            <Button
              type="button"
              size="md"
              onClick={() => setSubmitModalOpen(true)}
            >
              Finish
            </Button>
          )}
        </div>
      </footer>

      {/* Mobile Question Navigator Bottom Sheet (< 1024px) */}
      <BottomSheetMotion
        open={mobileGridOpen}
        onClose={() => setMobileGridOpen(false)}
        ariaLabel="Question navigator"
        className="h-[72dvh] lg:hidden"
      >
        <NavigatorGridContent
          questions={questions}
          answers={answers}
          flaggedIds={flaggedIds}
          activeIndex={activeIndex}
          onSelectIndex={(idx) => goToQuestion(idx)}
          onCloseMobile={() => setMobileGridOpen(false)}
        />
      </BottomSheetMotion>

      {/* Submit Confirmation Modal */}
      {submitModalOpen ? (
        <div className="fixed inset-0 z-50 flex items-end justify-center sm:items-center sm:p-4">
          <div
            aria-hidden="true"
            onClick={() => !submitMutation.isPending && setSubmitModalOpen(false)}
            className="fixed inset-0 bg-[var(--color-text-primary)]/40"
          />
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Submit exam"
            className="relative z-10 w-full rounded-t-[var(--radius-shell)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 pb-[calc(1.25rem+env(safe-area-inset-bottom))] shadow-[var(--shadow-floating)] sm:max-w-[440px] sm:rounded-[var(--radius-shell)] sm:pb-5"
          >
            <h2 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
              Submit exam
            </h2>
            <p className="mt-1 text-sm text-[var(--color-text-secondary)]">
              Once submitted, answers are scored and explanations unlock.
            </p>

            <dl className="mt-4 grid grid-cols-3 gap-2 rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-3 text-center">
              <div>
                <dt className="text-[11px] text-[var(--color-text-muted)]">
                  Answered
                </dt>
                <dd className="font-mono-tabular text-base font-medium text-[var(--color-accent-ink)]">
                  {answeredCount}
                </dd>
              </div>
              <div>
                <dt className="text-[11px] text-[var(--color-text-muted)]">
                  Unanswered
                </dt>
                <dd className="font-mono-tabular text-base font-medium text-[var(--color-text-primary)]">
                  {unansweredCount}
                </dd>
              </div>
              <div>
                <dt className="text-[11px] text-[var(--color-text-muted)]">
                  Flagged
                </dt>
                <dd className="font-mono-tabular text-base font-medium text-[var(--color-status-warn)]">
                  {flaggedIds.length}
                </dd>
              </div>
            </dl>

            {offlineSubmitHold ? (
              <p
                role="alert"
                className="mt-3 rounded-[var(--radius-control)] bg-[var(--color-status-warn-bg)] px-3 py-2 text-xs text-[var(--color-status-warn)]"
              >
                You are offline. Your answers are saved locally — tap Submit
                again once your connection returns.
              </p>
            ) : null}

            {submitMutation.isError ? (
              <p
                role="alert"
                className="mt-3 rounded-[var(--radius-control)] bg-[var(--color-status-fail-bg)] px-3 py-2 text-xs text-[var(--color-status-fail)]"
              >
                {submitMutation.error instanceof ApiError
                  ? submitMutation.error.detail
                  : "Submission failed. Your answers are still safe; retry now."}
              </p>
            ) : null}

            <div className="mt-5 flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
              <Button
                type="button"
                variant="secondary"
                disabled={submitMutation.isPending}
                onClick={() => setSubmitModalOpen(false)}
                className="w-full sm:w-auto"
              >
                Return to exam
              </Button>
              <Button
                type="button"
                disabled={submitMutation.isPending}
                onClick={triggerSubmit}
                className="w-full sm:w-auto"
              >
                {submitMutation.isPending ? "Scoring..." : "Confirm submit"}
              </Button>
            </div>
          </div>
        </div>
      ) : null}

      {/* In-exam calculator (bottom sheet mobile / floating panel desktop) */}
      <ExamCalculator
        open={calculatorOpen}
        onClose={() => setCalculatorOpen(false)}
      />
    </div>
  );
}
