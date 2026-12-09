"use client";

import { Suspense, useEffect, useMemo, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
  ArrowRight,
  Clock,
  Info,
  Stack,
  WarningCircle,
} from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { attemptsApi } from "@/lib/api/attempts";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { cn } from "@/lib/utils";
import { Button, KineticLabel } from "@/components/ui/button";
import { EditorialHeader, FluidTabs } from "@/components/shared/atelier-ui";
import { PageReveal } from "@/components/shared/motion";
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
  const [includePreviouslyAttempted, setIncludePreviouslyAttempted] =
    useState(true);
  const [conflictUnseenOnly, setConflictUnseenOnly] = useState(false);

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
  const activeTopic =
    activeSubject?.topics.find((t) => t.id === effectiveTopicId) ?? null;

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
          overrideRepeats !== undefined
            ? overrideRepeats
            : includePreviouslyAttempted,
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
            topicName: activeTopic?.name ?? null,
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
      <div className="space-y-6">
        <SkeletonBlock className="h-14 w-56" />
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
          <SkeletonBlock className="h-96 lg:col-span-8" />
          <SkeletonBlock className="h-80 lg:col-span-4" />
        </div>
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
  const targetQuestions = attemptAll
    ? eligibleCount
    : Math.min(questionCount, eligibleCount || questionCount);
  const secondsPerQuestion =
    targetQuestions > 0 ? Math.round((timeLimitMinutes * 60) / targetQuestions) : 0;

  return (
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="03 / Practice Configurator"
        title="Build a timed CBT drill"
        description="Dial in your subject, topic scope, question volume, and countdown timer. Every question tracks active dwell time against the 40-second UTME pace benchmark."
      />

      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12 lg:items-start">
        {/* Left: Configuration Controls */}
        <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] lg:col-span-8">
          {/* 1. Subject */}
          <section className="space-y-3 p-5 sm:p-6">
            <div className="flex items-center justify-between">
              <span className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                01 / Subject
              </span>
              {activeSubject ? (
                <span className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                  {activeSubject.questionCount} questions in bank
                </span>
              ) : null}
            </div>
            <FluidTabs
              items={subjects.map((s) => ({
                value: s.id,
                label: s.name,
                count: s.code,
              }))}
              value={subjectId ?? subjects[0]?.id ?? 0}
              onChange={(id) => {
                setSubjectId(id);
                setConflictUnseenOnly(false);
              }}
              layoutId="practice-subject-tabs"
              ariaLabel="Choose practice subject"
            />
          </section>

          {/* 2. Scope & Topic */}
          <section className="space-y-4 p-5 sm:p-6">
            <span className="block font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
              02 / Drill scope
            </span>

            <FluidTabs
              items={[
                { value: "subject", label: "Full subject mix" },
                { value: "topic", label: "Single syllabus topic" },
              ]}
              value={scope}
              onChange={(val) => {
                setScope(val);
                setConflictUnseenOnly(false);
              }}
              layoutId="practice-scope-tabs"
              ariaLabel="Choose drill scope"
            />

            {scope === "topic" && activeSubject ? (
              <div className="space-y-1.5 pt-1">
                <label
                  htmlFor="practice-topic"
                  className="text-xs font-medium text-[var(--color-text-secondary)]"
                >
                  Select topic in {activeSubject.name}
                </label>
                <select
                  id="practice-topic"
                  value={topicId ?? ""}
                  onChange={(e) => {
                    setTopicId(Number(e.target.value));
                    setConflictUnseenOnly(false);
                  }}
                  className="h-11 w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-sm text-[var(--color-text-primary)]"
                >
                  {activeSubject.topics.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.name} ({t.questionCount} Qs)
                    </option>
                  ))}
                </select>
              </div>
            ) : null}
          </section>

          {/* 3. Question Count */}
          <section className="space-y-3 p-5 sm:p-6">
            <div className="flex items-center justify-between">
              <span className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                03 / Question volume
              </span>
              <button
                type="button"
                onClick={() => setAttemptAll((prev) => !prev)}
                className={cn(
                  "rounded-[3px] px-2 py-1 font-mono-tabular text-[11px] font-medium transition-colors",
                  attemptAll
                    ? "bg-[var(--color-accent)] text-white"
                    : "border border-[var(--color-border-strong)] text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
                )}
              >
                {attemptAll ? "All available selected" : "Attempt all available"}
              </button>
            </div>

            {!attemptAll ? (
              <div className="grid grid-cols-4 gap-2">
                {QUESTION_PRESETS.map((preset) => {
                  const active = questionCount === preset;
                  return (
                    <button
                      key={preset}
                      type="button"
                      onClick={() => setQuestionCount(preset)}
                      className={cn(
                        "h-11 rounded-[4px] border font-mono-tabular text-sm font-medium transition-colors",
                        active
                          ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                          : "border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] text-[var(--color-text-secondary)] hover:border-[var(--color-border-strong)] hover:text-[var(--color-text-primary)]"
                      )}
                    >
                      {preset} Qs
                    </button>
                  );
                })}
              </div>
            ) : (
              <p className="text-xs text-[var(--color-text-secondary)]">
                Will include every eligible question from the selected pool (
                <span className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
                  {eligibleCount}
                </span>{" "}
                available).
              </p>
            )}
          </section>

          {/* 4. Time Limit & Unseen Toggle */}
          <section className="space-y-4 p-5 sm:p-6">
            <span className="block font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
              04 / Countdown & question pool
            </span>

            <div className="grid grid-cols-4 gap-2">
              {TIME_PRESETS.map((mins) => {
                const active = timeLimitMinutes === mins;
                return (
                  <button
                    key={mins}
                    type="button"
                    onClick={() => setTimeLimitMinutes(mins)}
                    className={cn(
                      "h-11 rounded-[4px] border font-mono-tabular text-sm font-medium transition-colors",
                      active
                        ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                        : "border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] text-[var(--color-text-secondary)] hover:border-[var(--color-border-strong)] hover:text-[var(--color-text-primary)]"
                    )}
                  >
                    {mins}m
                  </button>
                );
              })}
            </div>

            <label className="flex cursor-pointer items-start gap-3 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-3.5">
              <input
                type="checkbox"
                checked={!includePreviouslyAttempted}
                onChange={(e) => {
                  setIncludePreviouslyAttempted(!e.target.checked);
                  setConflictUnseenOnly(false);
                }}
                className="mt-0.5 h-4 w-4 accent-[var(--color-accent)]"
              />
              <span className="space-y-0.5 text-xs">
                <span className="block font-medium text-[var(--color-text-primary)]">
                  Unseen questions only
                </span>
                <span className="block text-[var(--color-text-secondary)]">
                  Exclude stems you have already answered in earlier attempts.
                </span>
              </span>
            </label>
          </section>
        </div>

        {/* Right: Deep Emerald-Teal Session Dossier Ticket */}
        <aside className="space-y-4 lg:sticky lg:top-8 lg:col-span-4">
          <div className="rounded-[4px] bg-gradient-to-br from-[#0F766E] to-[#0B5A54] p-6 text-white">
            <p className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-white/70">
              Session brief
            </p>
            <h2 className="font-display mt-1 text-2xl font-medium">
              {activeSubject?.name ?? "Select a subject"}
            </h2>
            <p className="mt-1 text-xs text-white/80">
              {activeTopic ? activeTopic.name : "Full subject mixed syllabus"}
            </p>

            <dl className="mt-6 space-y-3 border-y border-white/15 py-4 text-xs">
              <div className="flex items-center justify-between">
                <dt className="inline-flex items-center gap-1.5 text-white/75">
                  <Stack size={14} weight="regular" />
                  <span>Eligible pool</span>
                </dt>
                <dd className="font-mono-tabular font-medium">
                  {availabilityQuery.isLoading ? "…" : `${eligibleCount} Qs`}
                </dd>
              </div>
              <div className="flex items-center justify-between">
                <dt className="text-white/75">Unseen remaining</dt>
                <dd className="font-mono-tabular font-medium">
                  {avail ? `${avail.unseenQuestions} / ${avail.totalQuestions}` : "—"}
                </dd>
              </div>
              <div className="flex items-center justify-between">
                <dt className="inline-flex items-center gap-1.5 text-white/75">
                  <Clock size={14} weight="regular" />
                  <span>Target pace</span>
                </dt>
                <dd className="font-mono-tabular font-medium">
                  {secondsPerQuestion > 0 ? `${secondsPerQuestion}s / Q` : "—"}
                </dd>
              </div>
            </dl>

            <div className="mt-5">
              <button
                type="button"
                disabled={
                  !subjectId ||
                  startMutation.isPending ||
                  eligibleCount === 0
                }
                onClick={() => startMutation.mutate(undefined)}
                className="inline-flex h-11 w-full items-center justify-center gap-2 rounded-[4px] bg-white px-4 text-sm font-medium text-[#0B5A54] transition-colors hover:bg-white/90 disabled:cursor-not-allowed disabled:opacity-50"
              >
                {startMutation.isPending ? (
                  "Starting session..."
                ) : (
                  <KineticLabel
                    text={`Launch ${targetQuestions || questionCount}-Q drill`}
                    hoverText="Enter CBT exam →"
                  />
                )}
              </button>
            </div>

            {secondsPerQuestion > 0 && secondsPerQuestion <= 40 ? (
              <p className="mt-3 flex items-center gap-1.5 text-[11px] text-white/75">
                <Info size={14} weight="regular" className="shrink-0" />
                <span>Matches real UTME speed-accuracy pace (≤ 40s/Q).</span>
              </p>
            ) : null}
          </div>

          {conflictUnseenOnly ? (
            <div
              role="alert"
              className="space-y-3 rounded-[4px] border border-[var(--color-status-warn)]/30 bg-[var(--color-status-warn-bg)] p-4 text-xs text-[var(--color-status-warn)]"
            >
              <div className="flex items-start gap-2">
                <WarningCircle size={16} weight="regular" className="mt-0.5 shrink-0" />
                <p>
                  You have already answered every question in this selection.
                  Allow repeats to drill this pool again.
                </p>
              </div>
              <Button
                type="button"
                size="sm"
                variant="secondary"
                onClick={() => {
                  setIncludePreviouslyAttempted(true);
                  startMutation.mutate(true);
                }}
              >
                <span>Include answered questions</span>
                <ArrowRight size={14} weight="regular" />
              </Button>
            </div>
          ) : startMutation.isError ? (
            <div
              role="alert"
              className="rounded-[4px] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] p-3.5 text-xs text-[var(--color-status-fail)]"
            >
              {startMutation.error instanceof ApiError
                ? startMutation.error.detail
                : "Could not start this practice session."}
            </div>
          ) : null}
        </aside>
      </div>
    </PageReveal>
  );
}

export default function PracticeNewPage() {
  return (
    <Suspense>
      <PracticeConfigurator />
    </Suspense>
  );
}
