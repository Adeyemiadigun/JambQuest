"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMutation, useQuery } from "@tanstack/react-query";
import { ArrowRight, Check, LockSimple, WarningCircle } from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { mocksApi } from "@/lib/api/learning";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { cn, formatUtcDate } from "@/lib/utils";
import { Button, KineticLabel } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { EditorialHeader } from "@/components/shared/atelier-ui";
import { PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

/* Mirrors UtmeMockScoring on the API so the ticket matches what will be built. */
const FULL_MOCK_QUESTIONS = 180;
const FULL_MOCK_MINUTES = 120;
const MAX_MOCK_SUBJECTS = 4;
const MIN_MOCK_MINUTES = 30;
const ENGLISH_QUESTIONS = 60;
const OTHER_SUBJECT_QUESTIONS = 40;

const CORE_UTME_SUBJECTS = [
  { code: "ENG", label: "Use of English" },
  { code: "PHY", label: "Physics" },
  { code: "CHM", label: "Chemistry" },
  { code: "BIO", label: "Biology" },
] as const;

function isEnglishSubject(subject: { code: string; name: string }) {
  return (
    subject.code.toUpperCase() === "ENG" ||
    subject.name.toLowerCase().includes("english")
  );
}

function recommendedMinutes(totalQuestions: number) {
  if (totalQuestions <= 0) return MIN_MOCK_MINUTES;
  const scaled = Math.ceil((totalQuestions * FULL_MOCK_MINUTES) / FULL_MOCK_QUESTIONS);
  return Math.max(scaled, MIN_MOCK_MINUTES);
}

export default function UtmeMocksPage() {
  const router = useRouter();
  const [page, setPage] = useState(1);

  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const historyQuery = useQuery({
    queryKey: queryKeys.mockHistory(page, 10),
    queryFn: () => mocksApi.getHistory(page, 10),
  });

  const subjects = syllabusQuery.data ?? [];
  const englishSubject = useMemo(
    () => subjects.find(isEnglishSubject) ?? null,
    [subjects]
  );
  const otherSubjects = useMemo(
    () =>
      subjects
        .filter((s) => !isEnglishSubject(s))
        .filter((s) => s.questionCount > 0),
    [subjects]
  );

  const maxOtherSubjects = englishSubject ? MAX_MOCK_SUBJECTS - 1 : MAX_MOCK_SUBJECTS;

  const [selectedOtherIds, setSelectedOtherIds] = useState<number[]>([]);
  const [targetCutoff, setTargetCutoff] = useState<string>("280");
  const [requestedMinutes, setRequestedMinutes] = useState<number | null>(null);
  const [selectionSeeded, setSelectionSeeded] = useState(false);

  useEffect(() => {
    if (selectionSeeded || otherSubjects.length === 0) return;
    setSelectedOtherIds(otherSubjects.slice(0, maxOtherSubjects).map((s) => s.id));
    setSelectionSeeded(true);
  }, [otherSubjects, maxOtherSubjects, selectionSeeded]);

  function toggleOther(id: number) {
    setSelectedOtherIds((prev) => {
      if (prev.includes(id)) return prev.filter((item) => item !== id);
      if (prev.length >= maxOtherSubjects) return [...prev.slice(1), id];
      return [...prev, id];
    });
  }

  const selectedOthers = otherSubjects.filter((s) => selectedOtherIds.includes(s.id));

  const plan = useMemo(() => {
    const entries: { id: number; name: string; code: string; questions: number }[] = [];
    if (englishSubject && englishSubject.questionCount > 0) {
      entries.push({
        id: englishSubject.id,
        name: englishSubject.name,
        code: "ENG",
        questions: Math.min(ENGLISH_QUESTIONS, englishSubject.questionCount),
      });
    }
    for (const subject of selectedOthers) {
      if (subject.questionCount <= 0) continue;
      entries.push({
        id: subject.id,
        name: subject.name,
        code: subject.code,
        questions: Math.min(OTHER_SUBJECT_QUESTIONS, subject.questionCount),
      });
    }
    return entries;
  }, [englishSubject, selectedOthers]);

  const plannedQuestions = plan.reduce((sum, entry) => sum + entry.questions, 0);
  const maxMinutes = recommendedMinutes(plannedQuestions);

  const timeOptions = useMemo(() => {
    const shorter = Math.max(MIN_MOCK_MINUTES, Math.round(maxMinutes * 0.75));
    return shorter < maxMinutes ? [maxMinutes, shorter] : [maxMinutes];
  }, [maxMinutes]);

  const timeLimitMinutes =
    requestedMinutes !== null && requestedMinutes <= maxMinutes
      ? requestedMinutes
      : maxMinutes;

  const availableCoreCodes = useMemo(() => {
    const codes = new Set<string>();
    if (englishSubject) codes.add("ENG");
    for (const subject of otherSubjects) codes.add(subject.code.toUpperCase());
    return codes;
  }, [englishSubject, otherSubjects]);

  const missingCoreSubjects = CORE_UTME_SUBJECTS.filter(
    (core) => !availableCoreCodes.has(core.code)
  );

  const isFullMock = plan.length >= MAX_MOCK_SUBJECTS && plannedQuestions >= FULL_MOCK_QUESTIONS;

  const parsedCutoff = targetCutoff.trim() === "" ? null : Number(targetCutoff);
  const cutoffValid =
    parsedCutoff === null ||
    (Number.isFinite(parsedCutoff) && parsedCutoff >= 0 && parsedCutoff <= 400);

  // Surface the same reason the API would reject with, before the round trip.
  const startMockValidationError =
    plan.length === 0
      ? "Select at least one subject."
      : plan.some((entry) => entry.questions < 10)
        ? "One of the selected subjects has too few questions for a mock."
        : null;

  const canStart =
    plan.length >= 1 && cutoffValid && plannedQuestions > 0 && !startMockValidationError;

  const startMockMutation = useMutation({
    mutationFn: () =>
      mocksApi.start({
        subjectIds: plan.map((entry) => entry.id),
        targetCutoff: parsedCutoff,
        timeLimitMinutes,
      }),
    onSuccess: (res) => {
      if (typeof window !== "undefined") {
        window.sessionStorage.setItem(
          `jamquest:attempt-meta:${res.attemptId}`,
          JSON.stringify({
            mode: "mock",
            subjectName: res.isFullMock
              ? "UTME 4-Subject Mock"
              : `UTME ${res.subjectCounts.length}-Subject Mock`,
            timeLimitMinutes: res.timeLimitMinutes,
            totalQuestions: res.totalQuestions,
            targetCutoff: res.targetCutoff,
            subjectCounts: res.subjectCounts,
            isFullMock: res.isFullMock,
          })
        );
      }
      router.push(`/exam/${res.attemptId}`);
    },
  });

  return (
    <PageReveal className="space-y-8">
      <EditorialHeader
        eyebrow={isFullMock ? "Official Simulation" : "Reduced Simulation"}
        title={
          isFullMock
            ? "180-question UTME mock"
            : `${plannedQuestions || 0}-question UTME mock`
        }
        description={
          isFullMock
            ? "Sit a full 4-subject JAMB simulation: Use of English (60 Qs) plus three science subjects (40 Qs each), weighted to a projected /400 score with endurance tracking."
            : "Sit a timed UTME simulation built from the subjects JamQuest has loaded so far. The paper and the clock shrink with the available bank, so you still practise working against the real clock."
        }
      />

      {syllabusQuery.isLoading ? (
        <SkeletonBlock className="h-72 w-full" />
      ) : syllabusQuery.isError ? (
        <ErrorState
          message="Unable to load subjects for UTME mock."
          onRetry={() => syllabusQuery.refetch()}
        />
      ) : (
        <div className="grid grid-cols-1 gap-8 lg:grid-cols-12 lg:items-start">
          {/* Left: Subject Combination & Cutoff */}
          <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] lg:col-span-7">
            <section className="space-y-3 p-5 sm:p-6">
              <div className="flex items-center justify-between">
                <span className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                  Compulsory subject
                </span>
                <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                  60 questions
                </span>
              </div>

              {englishSubject ? (
                <div className="flex items-center justify-between rounded-[4px] border border-[var(--color-accent)]/30 bg-[var(--color-accent-tint)] px-4 py-3">
                  <div className="flex items-center gap-2.5">
                    <LockSimple
                      size={16}
                      weight="regular"
                      className="text-[var(--color-accent-ink)]"
                    />
                    <span className="text-sm font-medium text-[var(--color-text-primary)]">
                      {englishSubject.name}
                    </span>
                  </div>
                  <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                    Locked · ENG
                  </span>
                </div>
              ) : (
                <div className="flex items-start gap-2.5 rounded-[4px] border border-[var(--color-status-warn)]/30 bg-[var(--color-status-warn-bg)] px-4 py-3">
                  <WarningCircle
                    size={16}
                    weight="regular"
                    className="mt-0.5 shrink-0 text-[var(--color-status-warn)]"
                  />
                  <div className="space-y-0.5">
                    <p className="text-sm font-medium text-[var(--color-status-warn)]">
                      Use of English is not loaded yet
                    </p>
                    <p className="text-xs text-[var(--color-status-warn)]">
                      This mock will only cover the subjects below.
                    </p>
                  </div>
                </div>
              )}
            </section>

            <section className="space-y-3 p-5 sm:p-6">
              <div className="flex items-center justify-between">
                <span className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                  Choose up to {maxOtherSubjects} subjects
                </span>
                <span className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                  {selectedOtherIds.length} / {maxOtherSubjects} selected
                </span>
              </div>

              {otherSubjects.length === 0 ? (
                <p className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-4 py-3 text-xs text-[var(--color-text-secondary)]">
                  No other subjects have questions yet. Add a question bank to
                  unlock a wider mock.
                </p>
              ) : (
                <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
                  {otherSubjects.map((subject) => {
                    const selected = selectedOtherIds.includes(subject.id);
                    return (
                      <button
                        key={subject.id}
                        type="button"
                        onClick={() => toggleOther(subject.id)}
                        className={cn(
                          "flex min-h-[52px] items-center justify-between rounded-[4px] border px-4 py-3 text-left transition-colors",
                          selected
                            ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)]"
                            : "border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] hover:border-[var(--color-border-strong)]"
                        )}
                      >
                        <div>
                          <p className="text-sm font-medium text-[var(--color-text-primary)]">
                            {subject.name}
                          </p>
                          <p className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                            {Math.min(OTHER_SUBJECT_QUESTIONS, subject.questionCount)} Qs ·{" "}
                            {subject.questionCount} in bank
                          </p>
                        </div>
                        <span
                          className={cn(
                            "inline-flex h-5 w-5 items-center justify-center rounded-[3px] border",
                            selected
                              ? "border-[var(--color-accent)] bg-[var(--color-accent)] text-white"
                              : "border-[var(--color-border-strong)] bg-white"
                          )}
                        >
                          {selected ? <Check size={12} weight="bold" /> : null}
                        </span>
                      </button>
                    );
                  })}
                </div>
              )}
            </section>

            <section className="grid grid-cols-1 gap-4 p-5 sm:grid-cols-2 sm:p-6">
              <Input
                label="Target cutoff (/400)"
                type="number"
                min={0}
                max={400}
                value={targetCutoff}
                onChange={(e) => setTargetCutoff(e.target.value)}
                error={!cutoffValid ? "Enter a cutoff between 0 and 400" : undefined}
              />

              <div className="space-y-1.5">
                <label className="block text-xs font-medium text-[var(--color-text-secondary)]">
                  Time limit
                </label>
                <div className="grid grid-cols-2 gap-2 pt-1">
                  {timeOptions.map((mins) => (
                    <button
                      key={mins}
                      type="button"
                      onClick={() => setRequestedMinutes(mins)}
                      className={cn(
                        "h-10 rounded-[4px] border font-mono-tabular text-xs font-medium transition-colors",
                        timeLimitMinutes === mins
                          ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                          : "border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] text-[var(--color-text-secondary)]"
                      )}
                    >
                      {mins} min
                    </button>
                  ))}
                </div>
                <p className="pt-1 text-[11px] leading-relaxed text-[var(--color-text-muted)]">
                  Scaled from JAMB&apos;s 120 minutes for 180 questions.
                </p>
              </div>
            </section>
          </div>

          {/* Right: Deep Emerald-Teal Official Exam Ticket */}
          <aside className="space-y-4 lg:sticky lg:top-8 lg:col-span-5">
            <div className="rounded-[4px] bg-gradient-to-br from-[#0F766E] to-[#0B5A54] p-6 text-white">
              <div className="flex items-center justify-between">
                <span className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-white/70">
                  UTME Exam Ticket
                </span>
                <span className="font-mono-tabular text-xs text-white/80">
                  {plannedQuestions} Qs · {timeLimitMinutes}m
                </span>
              </div>

              <p className="font-display mt-3 text-3xl font-medium">
                {parsedCutoff !== null ? `${parsedCutoff} / 400` : "Unset cutoff"}
              </p>
              <p className="mt-1 text-xs text-white/75">
                Target admission benchmark · First vs. final 30-min fatigue tracked
              </p>

              {/* Question proportion strip */}
              <div className="mt-5 space-y-2">
                <div className="flex h-2 w-full overflow-hidden rounded-[2px] bg-white/15">
                  {plan.map((entry, index) => (
                    <span
                      key={entry.id}
                      className={cn(
                        "h-full bg-white",
                        index > 0 && "border-l border-[#0B5A54]"
                      )}
                      style={{ width: `${(entry.questions / (plannedQuestions || 1)) * 100}%` }}
                    />
                  ))}
                </div>
                <div className="flex flex-wrap gap-x-3 gap-y-1 font-mono-tabular text-[11px] text-white/80">
                  {plan.length === 0 ? <span>No subjects selected</span> : null}
                  {plan.map((entry) => (
                    <span key={entry.id}>
                      {entry.code} {entry.questions}
                    </span>
                  ))}
                </div>
              </div>

              <button
                type="button"
                disabled={!canStart || startMockMutation.isPending}
                onClick={() => startMockMutation.mutate()}
                className="mt-6 inline-flex h-11 w-full items-center justify-center rounded-[4px] bg-white px-4 text-sm font-medium text-[#0B5A54] transition-colors hover:bg-white/90 disabled:cursor-not-allowed disabled:opacity-50"
              >
                {startMockMutation.isPending ? (
                  `Assembling ${plannedQuestions} questions...`
                ) : (
                  <KineticLabel
                    text={`Start ${plannedQuestions}-question mock`}
                    hoverText="Enter timed exam hall →"
                  />
                )}
              </button>
            </div>

            {!isFullMock ? (
              <div className="rounded-[4px] border border-[var(--color-status-warn)]/30 bg-[var(--color-status-warn-bg)] p-4">
                <div className="flex items-start gap-2.5">
                  <WarningCircle
                    size={16}
                    weight="regular"
                    className="mt-0.5 shrink-0 text-[var(--color-status-warn)]"
                  />
                  <div className="space-y-1.5">
                    <p className="text-xs font-semibold text-[var(--color-status-warn)]">
                      This is a reduced mock, not a full 180-question paper
                    </p>
                    <p className="text-xs leading-relaxed text-[var(--color-status-warn)]">
                      You are answering <strong>{plannedQuestions} questions</strong> across{" "}
                      <strong>
                        {plan.length} subject{plan.length === 1 ? "" : "s"}
                      </strong>{" "}
                      in <strong>{timeLimitMinutes} minutes</strong> instead of 180
                      questions in 120 minutes. The clock keeps JAMB&apos;s own pace,
                      so the pressure is still real.
                    </p>
                    {missingCoreSubjects.length > 0 ? (
                      <p className="font-mono-tabular text-[11px] text-[var(--color-status-warn)]/85">
                        Not in the bank yet:{" "}
                        {missingCoreSubjects.map((s) => s.label).join(", ")}
                      </p>
                    ) : null}
                  </div>
                </div>
              </div>
            ) : null}

            {startMockValidationError && plan.length > 0 ? (
              <p className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-3.5 py-2.5 text-xs text-[var(--color-text-secondary)]">
                {startMockValidationError}
              </p>
            ) : null}

            {startMockMutation.isError ? (
              <div
                role="alert"
                className="flex items-start gap-2 rounded-[4px] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] p-3.5 text-xs text-[var(--color-status-fail)]"
              >
                <WarningCircle size={16} weight="regular" className="mt-0.5 shrink-0" />
                <span>
                  {startMockMutation.error instanceof ApiError
                    ? startMockMutation.error.detail
                    : "Unable to start UTME mock right now."}
                </span>
              </div>
            ) : null}
          </aside>
        </div>
      )}

      {/* Past Mock History Ledger */}
      <section className="space-y-4">
        <div className="flex items-end justify-between border-b border-[var(--color-border-hairline)] pb-3">
          <div>
            <h2 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
              Past UTME mocks
            </h2>
            <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
              Inspect projected /400 score, cutoff gap, and the late-exam endurance curve.
            </p>
          </div>
          {historyQuery.data ? (
            <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
              {historyQuery.data.totalCount} total
            </span>
          ) : null}
        </div>

        {historyQuery.isLoading ? (
          <SkeletonBlock className="h-44 w-full" />
        ) : historyQuery.isError ? (
          <ErrorState
            message="Could not load mock history."
            onRetry={() => historyQuery.refetch()}
          />
        ) : (historyQuery.data?.items.length ?? 0) === 0 ? (
          <EmptyState
            title="No completed UTME mocks yet"
            description="Complete your first mock above to see your projected /400 score and late-exam fatigue curve."
          />
        ) : (
          <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
            {historyQuery.data!.items.map((mock) => (
              <Link
                key={mock.attemptId}
                href={`/exam/${mock.attemptId}/review?type=mock`}
                className="group flex flex-col gap-3 p-4 transition-colors hover:bg-[var(--color-surface-canvas)] sm:flex-row sm:items-center sm:justify-between sm:px-5"
              >
                <div className="space-y-1">
                  <div className="flex flex-wrap items-center gap-2.5">
                    <span className="font-mono-tabular text-lg font-medium text-[var(--color-text-primary)]">
                      {mock.projectedScore}
                      <span className="text-xs text-[var(--color-text-muted)]">
                        {" "}
                        / 400
                      </span>
                    </span>
                    <span
                      className={cn(
                        "rounded-[3px] px-2 py-0.5 font-mono-tabular text-[11px] font-medium",
                        mock.cutoffStatus === "on_track"
                          ? "bg-[var(--color-status-pass-bg)] text-[var(--color-status-pass)]"
                          : "bg-[var(--color-status-warn-bg)] text-[var(--color-status-warn)]"
                      )}
                    >
                      {mock.cutoffStatus.replace("_", " ")}
                    </span>
                    {!mock.isFullMock ? (
                      <span className="rounded-[3px] bg-[var(--color-surface-subtle)] px-2 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-text-secondary)]">
                        reduced
                      </span>
                    ) : null}
                    <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                      Fatigue: {mock.fatigueLevel}
                    </span>
                  </div>
                  <p className="text-xs text-[var(--color-text-secondary)]">
                    {mock.completedAt
                      ? formatUtcDate(mock.completedAt)
                      : "In progress"}{" "}
                    · {mock.diagnosis}
                  </p>
                </div>

                <span className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-accent-ink)]">
                  <span>Open report</span>
                  <ArrowRight
                    size={14}
                    weight="regular"
                    className="transition-transform group-hover:translate-x-0.5"
                  />
                </span>
              </Link>
            ))}
          </div>
        )}

        {historyQuery.data && historyQuery.data.totalPages > 1 ? (
          <div className="flex items-center justify-between pt-2 text-xs">
            <span className="font-mono-tabular text-[var(--color-text-muted)]">
              Page {historyQuery.data.page} of {historyQuery.data.totalPages}
            </span>
            <div className="flex gap-2">
              <Button
                type="button"
                variant="secondary"
                size="sm"
                disabled={page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
              >
                Previous
              </Button>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                disabled={page >= historyQuery.data.totalPages}
                onClick={() => setPage((p) => p + 1)}
              >
                Next
              </Button>
            </div>
          </div>
        ) : null}
      </section>
    </PageReveal>
  );
}
