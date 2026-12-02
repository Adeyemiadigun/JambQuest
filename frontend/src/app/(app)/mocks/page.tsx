"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMutation, useQuery } from "@tanstack/react-query";
import { ArrowRight, Check, WarningCircle } from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { mocksApi } from "@/lib/api/learning";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { cn, formatUtcDate } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { DoubleBezel } from "@/components/shared/surfaces";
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
    timeLimitMinutes >= 60 &&
    timeLimitMinutes <= 180;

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
            subjectName: "UTME 180-Q Mock",
            timeLimitMinutes: res.timeLimitMinutes,
            totalQuestions: res.totalQuestions,
            subjectCounts: res.subjectCounts,
          })
        );
      }
      router.push(`/exam/${res.attemptId}`);
    },
  });

  return (
    <div className="space-y-6">
      <header className="space-y-1">
        <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
          UTME exam-day mock
        </h1>
        <p className="max-w-[60ch] text-sm text-[var(--color-text-secondary)]">
          Full 180-question simulation (60 English + 40 × 3 sciences) with
          projected /400 score, cutoff comparison, and fatigue analysis.
        </p>
      </header>

      {syllabusQuery.isLoading ? (
        <SkeletonBlock className="h-72 w-full" />
      ) : syllabusQuery.isError ? (
        <ErrorState
          message="Could not load subjects for UTME mock assembly."
          onRetry={() => syllabusQuery.refetch()}
        />
      ) : (
        <DoubleBezel innerClassName="space-y-6 p-4 sm:p-6">
          <div className="space-y-3">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                1. Subject combination
              </h2>
              <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                {englishSubject ? 1 : 0} English + {selectedScienceIds.length} / 3
                sciences
              </span>
            </div>

            {englishSubject ? (
              <div className="flex min-h-[48px] items-center justify-between rounded-[var(--radius-control)] border border-[var(--color-accent)] bg-[var(--color-accent-tint)] px-3.5 text-sm">
                <span className="inline-flex items-center gap-2 font-medium text-[var(--color-accent-ink)]">
                  <Check size={16} weight="regular" />
                  {englishSubject.name} (Required)
                </span>
                <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                  60 Qs
                </span>
              </div>
            ) : (
              <p className="text-xs text-[var(--color-status-warn)]">
                English Language is required in the syllabus bank to start a
                full mock.
              </p>
            )}

            <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
              {scienceSubjects.map((subject) => {
                const selected = selectedScienceIds.includes(subject.id);
                return (
                  <button
                    key={subject.id}
                    type="button"
                    onClick={() => toggleScience(subject.id)}
                    className={cn(
                      "flex min-h-[52px] items-center justify-between rounded-[var(--radius-control)] border px-3.5 text-left text-sm transition-[background-color,border-color] duration-150",
                      selected
                        ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                        : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
                    )}
                  >
                    <span>{subject.name}</span>
                    <span className="font-mono-tabular text-xs opacity-80">
                      40 Qs
                    </span>
                  </button>
                );
              })}
            </div>
          </div>

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Input
              label="Target cutoff (/400, optional)"
              type="number"
              min={0}
              max={400}
              value={targetCutoff}
              onChange={(e) => setTargetCutoff(e.target.value)}
              error={!cutoffValid ? "Enter a cutoff between 0 and 400" : undefined}
              helperText="Used to measure your gap to target"
            />

            <div className="flex flex-col gap-2">
              <label className="text-sm font-medium text-[var(--color-text-primary)]">
                Duration (minutes)
              </label>
              <div className="grid grid-cols-3 gap-2">
                {[90, 120, 150].map((mins) => (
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
          </div>

          {startMockMutation.isError ? (
            <div
              role="alert"
              className="flex items-start gap-2 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-3.5 py-3 text-xs text-[var(--color-status-fail)]"
            >
              <WarningCircle size={16} weight="regular" className="mt-0.5 shrink-0" />
              <span>
                {startMockMutation.error instanceof ApiError
                  ? startMockMutation.error.detail
                  : "Could not assemble the 180-question mock."}
              </span>
            </div>
          ) : null}

          <Button
            size="lg"
            className="w-full"
            disabled={!canStart || startMockMutation.isPending}
            onClick={() => startMockMutation.mutate()}
          >
            {startMockMutation.isPending
              ? "Assembling 180 questions..."
              : "Start 180-question UTME mock"}
            <ArrowRight size={18} weight="regular" />
          </Button>
        </DoubleBezel>
      )}

      {/* Past Mock History */}
      <section className="space-y-3">
        <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
          Mock history
        </h2>

        {historyQuery.isLoading ? (
          <SkeletonBlock className="h-32 w-full" />
        ) : !historyQuery.data || historyQuery.data.items.length === 0 ? (
          <EmptyState
            title="No completed UTME mocks yet"
            description="Your projected /400 scores, cutoff gaps, and fatigue trends will appear here after you finish a full mock."
          />
        ) : (
          <>
            <DoubleBezel innerClassName="divide-y divide-[var(--color-border-hairline)]">
              {historyQuery.data.items.map((mock) => (
                <div
                  key={mock.attemptId}
                  className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="space-y-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-mono-tabular text-base font-medium text-[var(--color-text-primary)]">
                        {Math.round(mock.projectedScore)} / 400
                      </span>
                      <span className="rounded-[var(--radius-keycap)] bg-[var(--color-surface-subtle)] px-2 py-0.5 text-xs text-[var(--color-text-secondary)]">
                        {mock.cutoffStatus.replace("_", " ")}
                      </span>
                      <span className="text-xs text-[var(--color-text-muted)]">
                        Fatigue: {mock.fatigueLevel}
                      </span>
                    </div>
                    <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                      {formatUtcDate(mock.completedAt)}
                      {mock.targetCutoff !== null
                        ? ` · Target ${mock.targetCutoff}`
                        : ""}
                    </p>
                  </div>

                  <Button asChild variant="secondary" size="sm">
                    <Link href={`/exam/${mock.attemptId}/review?type=mock`}>
                      View report
                      <ArrowRight size={14} weight="regular" />
                    </Link>
                  </Button>
                </div>
              ))}
            </DoubleBezel>

            {historyQuery.data.totalPages > 1 ? (
              <div className="flex items-center justify-between">
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => p - 1)}
                >
                  Previous
                </Button>
                <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                  Page {page} of {historyQuery.data.totalPages}
                </span>
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={page >= historyQuery.data.totalPages}
                  onClick={() => setPage((p) => p + 1)}
                >
                  Next
                </Button>
              </div>
            ) : null}
          </>
        )}
      </section>
    </div>
  );
}
