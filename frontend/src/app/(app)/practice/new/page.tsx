"use client";

import { Suspense, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useMutation, useQuery } from "@tanstack/react-query";
import { ArrowRight, Info, WarningCircle } from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { attemptsApi } from "@/lib/api/attempts";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import { ErrorState, SkeletonBlock } from "@/components/shared/states";

const QUESTION_PRESETS = [10, 20, 30, 50] as const;
const TIME_PRESETS = [15, 30, 45, 60] as const;

function PracticeConfigurator() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const initialSubjectParam = Number(searchParams.get("subjectId")) || null;
  const initialTopicParam = Number(searchParams.get("topicId")) || null;

  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const subjects = syllabusQuery.data ?? [];

  const [subjectId, setSubjectId] = useState<number | null>(initialSubjectParam);
  const [scope, setScope] = useState<"subject" | "topic">(
    initialTopicParam ? "topic" : "subject"
  );
  const [topicId, setTopicId] = useState<number | null>(initialTopicParam);
  const [attemptAll, setAttemptAll] = useState(false);
  const [questionCount, setQuestionCount] = useState<number>(20);
  const [timeLimitMinutes, setTimeLimitMinutes] = useState<number>(30);
  const [includePreviouslyAttempted, setIncludePreviouslyAttempted] = useState(true);
  const [conflictUnseenOnly, setConflictUnseenOnly] = useState(false);

  // Resolve subject when only topicId was passed in URL or on initial load.
  useEffect(() => {
    if (subjects.length === 0) return;
    if (subjectId === null) {
      if (initialTopicParam) {
        const owner = subjects.find((s) =>
          s.topics.some((t) => t.id === initialTopicParam)
        );
        setSubjectId(owner?.id ?? subjects[0]?.id ?? null);
      } else {
        setSubjectId(subjects[0]?.id ?? null);
      }
    }
  }, [subjects, subjectId, initialTopicParam]);

  const activeSubject = useMemo(
    () => subjects.find((s) => s.id === subjectId) ?? null,
    [subjects, subjectId]
  );

  // Ensure topicId belongs to activeSubject when switching subjects.
  useEffect(() => {
    if (!activeSubject) return;
    if (scope === "topic") {
      const valid = activeSubject.topics.some((t) => t.id === topicId);
      if (!valid) {
        setTopicId(activeSubject.topics[0]?.id ?? null);
      }
    }
  }, [activeSubject, scope, topicId]);

  const effectiveTopicId = scope === "topic" ? topicId : null;

  const availabilityQuery = useQuery({
    queryKey: queryKeys.availability(subjectId ?? 0, effectiveTopicId),
    queryFn: () => syllabusApi.getPoolAvailability(subjectId!, effectiveTopicId),
    enabled: Boolean(subjectId && (scope === "subject" || effectiveTopicId)),
  });

  const startMutation = useMutation({
    mutationFn: (overrideRepeats?: boolean) =>
      attemptsApi.start({
        subjectId: subjectId!,
        topicId: effectiveTopicId,
        timeLimitMinutes,
        questionCount: attemptAll ? null : questionCount,
        attemptAll,
        includePreviouslyAttempted:
          overrideRepeats !== undefined ? overrideRepeats : includePreviouslyAttempted,
      }),
    onSuccess: (res) => {
      setConflictUnseenOnly(false);
      if (typeof window !== "undefined") {
        window.sessionStorage.setItem(
          `jamquest:attempt-meta:${res.attemptId}`,
          JSON.stringify({
            mode: "practice",
            subjectId,
            subjectName: activeSubject?.name ?? "Practice",
            topicId: effectiveTopicId,
            topicName:
              activeSubject?.topics.find((t) => t.id === effectiveTopicId)?.name ??
              null,
            timeLimitMinutes: res.timeLimitMinutes,
            totalQuestions: res.totalQuestions,
          })
        );
      }
      router.push(`/exam/${res.attemptId}`);
    },
    onError: (err) => {
      if (err instanceof ApiError && err.status === 409) {
        setConflictUnseenOnly(true);
      }
    },
  });

  if (syllabusQuery.isLoading) {
    return (
      <div className="mx-auto max-w-[720px] space-y-5">
        <SkeletonBlock className="h-9 w-52" />
        <SkeletonBlock className="h-80 w-full" />
      </div>
    );
  }

  if (syllabusQuery.isError) {
    return (
      <ErrorState
        message="Unable to load subjects for practice."
        onRetry={() => syllabusQuery.refetch()}
      />
    );
  }

  const avail = availabilityQuery.data;
  const eligibleCount = avail
    ? includePreviouslyAttempted
      ? avail.totalQuestions
      : avail.unseenQuestions
    : 0;

  return (
    <div className="mx-auto flex w-full max-w-[720px] flex-col gap-6">
      <header className="space-y-1">
        <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
          Configure practice
        </h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Choose a subject or single topic and set your timed CBT parameters.
        </p>
      </header>

      <DoubleBezel innerClassName="space-y-6 p-4 sm:p-6">
        {/* 1. Subject selector (mobile-first scroll pills) */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-[var(--color-text-primary)]">
            Subject
          </label>
          <div className="flex flex-wrap gap-2">
            {subjects.map((subj) => {
              const selected = subj.id === subjectId;
              return (
                <button
                  key={subj.id}
                  type="button"
                  onClick={() => {
                    setSubjectId(subj.id);
                    setConflictUnseenOnly(false);
                  }}
                  className={cn(
                    "min-h-[44px] rounded-[var(--radius-control)] border px-3.5 text-sm transition-[background-color,border-color,color] duration-150",
                    selected
                      ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                      : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                  )}
                >
                  {subj.name}
                </button>
              );
            })}
          </div>
        </div>

        {/* 2. Scope toggle */}
        <div className="space-y-3">
          <label className="text-sm font-medium text-[var(--color-text-primary)]">
            Practice scope
          </label>
          <div className="grid grid-cols-2 gap-2">
            {(
              [
                { id: "subject", label: "Whole subject" },
                { id: "topic", label: "Single topic" },
              ] as const
            ).map((opt) => (
              <button
                key={opt.id}
                type="button"
                onClick={() => {
                  setScope(opt.id);
                  setConflictUnseenOnly(false);
                }}
                className={cn(
                  "min-h-[44px] rounded-[var(--radius-control)] border px-3 text-sm font-medium transition-[background-color,border-color,color] duration-150",
                  scope === opt.id
                    ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                    : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                )}
              >
                {opt.label}
              </button>
            ))}
          </div>

          {scope === "topic" && activeSubject ? (
            <div className="flex flex-col gap-2 pt-1">
              <label
                htmlFor="topic-select"
                className="text-xs text-[var(--color-text-muted)]"
              >
                Topic
              </label>
              <select
                id="topic-select"
                value={topicId ?? ""}
                onChange={(e) => {
                  setTopicId(Number(e.target.value));
                  setConflictUnseenOnly(false);
                }}
                className="min-h-[44px] w-full rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-base text-[var(--color-text-primary)]"
              >
                {activeSubject.topics.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.name} ({t.questionCount} Qs)
                  </option>
                ))}
              </select>
            </div>
          ) : null}
        </div>

        {/* 3. Live Pool Availability */}
        <div className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4">
          {availabilityQuery.isLoading ? (
            <SkeletonBlock className="h-12 w-full" />
          ) : avail ? (
            <div className="space-y-3">
              <div className="grid grid-cols-3 gap-2 text-center">
                <div>
                  <p className="text-[11px] text-[var(--color-text-muted)]">
                    Total
                  </p>
                  <p className="font-mono-tabular text-lg font-medium text-[var(--color-text-primary)]">
                    {avail.totalQuestions}
                  </p>
                </div>
                <div>
                  <p className="text-[11px] text-[var(--color-text-muted)]">
                    Unseen
                  </p>
                  <p className="font-mono-tabular text-lg font-medium text-[var(--color-accent-ink)]">
                    {avail.unseenQuestions}
                  </p>
                </div>
                <div>
                  <p className="text-[11px] text-[var(--color-text-muted)]">
                    Answered
                  </p>
                  <p className="font-mono-tabular text-lg font-medium text-[var(--color-text-secondary)]">
                    {avail.previouslyAnsweredQuestions}
                  </p>
                </div>
              </div>

              {avail.allQuestionsAnswered ? (
                <div className="flex items-start gap-2 rounded-[var(--radius-keycap)] bg-[var(--color-surface-elevated)] px-3 py-2 text-xs text-[var(--color-text-secondary)]">
                  <Info size={16} weight="regular" className="mt-0.5 shrink-0 text-[var(--color-accent-ink)]" />
                  <span>
                    You have answered all available questions in this pool. Keep
                    repeats enabled to practice again.
                  </span>
                </div>
              ) : null}
            </div>
          ) : null}
        </div>

        {/* 4. Repeat preference */}
        <label className="flex min-h-[44px] cursor-pointer items-center justify-between gap-4 rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] px-3.5 py-2.5">
          <span className="space-y-0.5">
            <span className="block text-sm font-medium text-[var(--color-text-primary)]">
              Include previously attempted
            </span>
            <span className="block text-xs text-[var(--color-text-muted)]">
              Turn off to draw only unseen questions
            </span>
          </span>
          <input
            type="checkbox"
            checked={includePreviouslyAttempted}
            onChange={(e) => {
              setIncludePreviouslyAttempted(e.target.checked);
              setConflictUnseenOnly(false);
            }}
            className="h-5 w-5 accent-[var(--color-accent)]"
          />
        </label>

        {/* 5. Question count */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-[var(--color-text-primary)]">
            Question count
          </label>
          <div className="grid grid-cols-5 gap-2">
            {QUESTION_PRESETS.map((count) => {
              const selected = !attemptAll && questionCount === count;
              return (
                <button
                  key={count}
                  type="button"
                  onClick={() => {
                    setAttemptAll(false);
                    setQuestionCount(count);
                  }}
                  className={cn(
                    "min-h-[44px] rounded-[var(--radius-control)] border font-mono-tabular text-sm",
                    selected
                      ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                      : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                  )}
                >
                  {count}
                </button>
              );
            })}
            <button
              type="button"
              onClick={() => setAttemptAll(true)}
              className={cn(
                "min-h-[44px] rounded-[var(--radius-control)] border text-xs font-medium sm:text-sm",
                attemptAll
                  ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                  : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
              )}
            >
              All
            </button>
          </div>
        </div>

        {/* 6. Time limit */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-[var(--color-text-primary)]">
            Time limit (minutes)
          </label>
          <div className="grid grid-cols-4 gap-2">
            {TIME_PRESETS.map((mins) => (
              <button
                key={mins}
                type="button"
                onClick={() => setTimeLimitMinutes(mins)}
                className={cn(
                  "min-h-[44px] rounded-[var(--radius-control)] border font-mono-tabular text-sm",
                  timeLimitMinutes === mins
                    ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                    : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                )}
              >
                {mins}m
              </button>
            ))}
          </div>
        </div>

        {/* 409 Unseen-Only Conflict Recovery */}
        {conflictUnseenOnly ? (
          <div
            role="alert"
            className="flex flex-col gap-3 rounded-[var(--radius-control)] border border-[var(--color-status-warn)]/25 bg-[var(--color-status-warn-bg)] p-4 text-xs text-[var(--color-status-warn)]"
          >
            <div className="flex items-start gap-2">
              <WarningCircle size={18} weight="regular" className="shrink-0" />
              <span>
                No unseen questions remain in this pool. Enable repeats to start
                a review drill with previously answered questions.
              </span>
            </div>
            <Button
              size="sm"
              onClick={() => {
                setIncludePreviouslyAttempted(true);
                startMutation.mutate(true);
              }}
              disabled={startMutation.isPending}
              className="w-full sm:w-auto"
            >
              Include repeats and start
            </Button>
          </div>
        ) : startMutation.isError ? (
          <div
            role="alert"
            className="rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-3.5 py-2.5 text-xs text-[var(--color-status-fail)]"
          >
            {startMutation.error instanceof ApiError
              ? startMutation.error.detail
              : "Unable to start attempt."}
          </div>
        ) : null}

        <Button
          size="lg"
          className="w-full"
          disabled={
            !subjectId ||
            startMutation.isPending ||
            (avail !== undefined && avail.totalQuestions === 0)
          }
          onClick={() => startMutation.mutate(undefined)}
        >
          {startMutation.isPending
            ? "Preparing questions..."
            : eligibleCount === 0 && avail && !includePreviouslyAttempted
              ? "No unseen questions left"
              : "Start timed practice"}
          <ArrowRight size={18} weight="regular" />
        </Button>
      </DoubleBezel>
    </div>
  );
}

export default function NewPracticePage() {
  return (
    <Suspense>
      <PracticeConfigurator />
    </Suspense>
  );
}
