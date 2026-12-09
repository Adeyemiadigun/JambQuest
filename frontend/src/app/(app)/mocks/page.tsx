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

function isEnglishSubject(subject: { code: string; name: string }) {
  return (
    subject.code.toUpperCase() === "ENG" ||
    subject.name.toLowerCase().includes("english")
  );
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
  const scienceSubjects = useMemo(
    () => subjects.filter((s) => !isEnglishSubject(s)),
    [subjects]
  );

  const [selectedScienceIds, setSelectedScienceIds] = useState<number[]>([]);
  const [targetCutoff, setTargetCutoff] = useState<string>("280");
  const [timeLimitMinutes, setTimeLimitMinutes] = useState<number>(120);

  useEffect(() => {
    if (selectedScienceIds.length === 0 && scienceSubjects.length >= 3) {
      setSelectedScienceIds(scienceSubjects.slice(0, 3).map((s) => s.id));
    }
  }, [scienceSubjects, selectedScienceIds.length]);

  function toggleScience(id: number) {
    setSelectedScienceIds((prev) => {
      if (prev.includes(id)) {
        return prev.filter((item) => item !== id);
      }
      if (prev.length >= 3) {
        return [...prev.slice(1), id];
      }
      return [...prev, id];
    });
  }

  const parsedCutoff = targetCutoff.trim() === "" ? null : Number(targetCutoff);
  const cutoffValid =
    parsedCutoff === null ||
    (Number.isFinite(parsedCutoff) && parsedCutoff >= 0 && parsedCutoff <= 400);

  const canStart =
    Boolean(englishSubject) &&
    selectedScienceIds.length === 3 &&
    cutoffValid &&
    timeLimitMinutes >= 30;

  const startMockMutation = useMutation({
    mutationFn: () =>
      mocksApi.start({
        subjectIds: [englishSubject!.id, ...selectedScienceIds],
        targetCutoff: parsedCutoff,
        timeLimitMinutes,
      }),
    onSuccess: (res) => {
      if (typeof window !== "undefined") {
        window.sessionStorage.setItem(
          `jamquest:attempt-meta:${res.attemptId}`,
          JSON.stringify({
            mode: "mock",
            subjectName: "UTME 4-Subject Mock",
            timeLimitMinutes: res.timeLimitMinutes,
            totalQuestions: res.totalQuestions,
            targetCutoff: res.targetCutoff,
          })
        );
      }
      router.push(`/exam/${res.attemptId}`);
    },
  });

  const selectedSciences = scienceSubjects.filter((s) =>
    selectedScienceIds.includes(s.id)
  );

  return (
    <PageReveal className="space-y-8">
      <EditorialHeader
        eyebrow="04 / Official Simulation"
        title="180-question UTME mock"
        description="Sit a full 4-subject JAMB simulation: Use of English (60 Qs) plus three science subjects (40 Qs each), weighted to a projected /400 score with endurance tracking."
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
                  01 / Compulsory subject
                </span>
                <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                  60 questions
                </span>
              </div>
              <div className="flex items-center justify-between rounded-[4px] border border-[var(--color-accent)]/30 bg-[var(--color-accent-tint)] px-4 py-3">
                <div className="flex items-center gap-2.5">
                  <LockSimple
                    size={16}
                    weight="regular"
                    className="text-[var(--color-accent-ink)]"
                  />
                  <span className="text-sm font-medium text-[var(--color-text-primary)]">
                    {englishSubject?.name ?? "Use of English"}
                  </span>
                </div>
                <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                  Locked · ENG
                </span>
              </div>
            </section>

            <section className="space-y-3 p-5 sm:p-6">
              <div className="flex items-center justify-between">
                <span className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                  02 / Choose 3 science subjects
                </span>
                <span className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                  {selectedScienceIds.length} / 3 selected
                </span>
              </div>
              <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2">
                {scienceSubjects.map((subject) => {
                  const selected = selectedScienceIds.includes(subject.id);
                  return (
                    <button
                      key={subject.id}
                      type="button"
                      onClick={() => toggleScience(subject.id)}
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
                          40 Qs · {subject.questionCount} in bank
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
                  {[120, 90].map((mins) => (
                    <button
                      key={mins}
                      type="button"
                      onClick={() => setTimeLimitMinutes(mins)}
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
                  180 Qs · {timeLimitMinutes}m
                </span>
              </div>

              <p className="font-display mt-3 text-3xl font-medium">
                {parsedCutoff !== null ? `${parsedCutoff} / 400` : "Unset cutoff"}
              </p>
              <p className="mt-1 text-xs text-white/75">
                Target admission benchmark · First vs. final 30-min fatigue tracked
              </p>

              {/* 180-Q Proportion Strip */}
              <div className="mt-5 space-y-2">
                <div className="flex h-2 w-full overflow-hidden rounded-[2px] bg-white/15">
                  <span className="w-1/3 bg-white" />
                  <span className="w-[22.2%] border-l border-[#0B5A54] bg-white/75" />
                  <span className="w-[22.2%] border-l border-[#0B5A54] bg-white/55" />
                  <span className="w-[22.2%] border-l border-[#0B5A54] bg-white/35" />
                </div>
                <div className="flex flex-wrap gap-x-3 gap-y-1 font-mono-tabular text-[11px] text-white/80">
                  <span>ENG 60</span>
                  {selectedSciences.map((s) => (
                    <span key={s.id}>{s.code} 40</span>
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
                  "Assembling 180 questions..."
                ) : (
                  <KineticLabel
                    text="Start 180-question mock"
                    hoverText="Enter timed exam hall →"
                  />
                )}
              </button>
            </div>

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
              Inspect projected /400 score, cutoff gap, and 120-minute endurance curve.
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
            description="Complete your first 4-subject mock above to see your projected /400 score and late-exam fatigue curve."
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
