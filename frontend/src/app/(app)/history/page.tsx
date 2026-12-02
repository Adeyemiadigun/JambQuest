"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight } from "@phosphor-icons/react";
import { attemptsApi } from "@/lib/api/attempts";
import { syllabusApi } from "@/lib/api/syllabus";
import { queryKeys } from "@/lib/query-keys";
import {
  cn,
  formatDurationSeconds,
  formatPercent,
  formatUtcDate,
} from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

export default function HistoryPage() {
  const [subjectId, setSubjectId] = useState<number | null>(null);
  const [topicId, setTopicId] = useState<number | null>(null);
  const [page, setPage] = useState(1);

  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const historyQuery = useQuery({
    queryKey: queryKeys.attemptHistory({
      subjectId,
      topicId: subjectId ? topicId : null,
      page,
      pageSize: 20,
    }),
    queryFn: () =>
      attemptsApi.getHistory({
        subjectId,
        topicId: subjectId ? topicId : null,
        page,
        pageSize: 20,
      }),
  });

  const subjects = syllabusQuery.data ?? [];
  const activeSubject = subjects.find((s) => s.id === subjectId) ?? null;

  return (
    <div className="space-y-6">
      <header className="space-y-1">
        <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
          Attempt history
        </h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Review completed subject-wide and topic-specific practice tests.
        </p>
      </header>

      {/* Mobile-first Filter Bar */}
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <div className="flex flex-col gap-1.5">
          <label
            htmlFor="history-subject"
            className="text-xs text-[var(--color-text-muted)]"
          >
            Filter by subject
          </label>
          <select
            id="history-subject"
            value={subjectId ?? ""}
            onChange={(e) => {
              const next = e.target.value ? Number(e.target.value) : null;
              setSubjectId(next);
              setTopicId(null);
              setPage(1);
            }}
            className="min-h-[44px] rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-base text-[var(--color-text-primary)]"
          >
            <option value="">All subjects</option>
            {subjects.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </select>
        </div>

        <div className="flex flex-col gap-1.5">
          <label
            htmlFor="history-topic"
            className="text-xs text-[var(--color-text-muted)]"
          >
            Filter by topic
          </label>
          <select
            id="history-topic"
            disabled={!activeSubject}
            value={topicId ?? ""}
            onChange={(e) => {
              setTopicId(e.target.value ? Number(e.target.value) : null);
              setPage(1);
            }}
            className="min-h-[44px] rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-base text-[var(--color-text-primary)] disabled:bg-[var(--color-surface-subtle)] disabled:text-[var(--color-text-muted)]"
          >
            <option value="">All topics</option>
            {activeSubject?.topics.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {historyQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-20 w-full" />
          <SkeletonBlock className="h-20 w-full" />
        </div>
      ) : historyQuery.isError ? (
        <ErrorState
          message="Could not load attempt history."
          onRetry={() => historyQuery.refetch()}
        />
      ) : !historyQuery.data || historyQuery.data.items.length === 0 ? (
        <EmptyState
          title="No completed attempts match this filter"
          description="Finish a practice attempt to record your score, timing diagnostics, and question-by-question review."
          action={
            <Button asChild>
              <Link href="/practice/new">Start practice</Link>
            </Button>
          }
        />
      ) : (
        <>
          <DoubleBezel innerClassName="divide-y divide-[var(--color-border-hairline)]">
            {historyQuery.data.items.map((item) => {
              const passed = item.percentage >= 60;
              return (
                <div
                  key={item.attemptId}
                  className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="space-y-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="text-sm font-medium text-[var(--color-text-primary)]">
                        {item.subjectName}
                        {item.topicName ? ` · ${item.topicName}` : ""}
                      </span>
                      <span className="rounded-[var(--radius-keycap)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-2 py-0.5 text-[11px] text-[var(--color-text-muted)]">
                        {item.scope}
                      </span>
                    </div>
                    <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                      {formatUtcDate(item.completedAt ?? item.startedAt)} ·{" "}
                      {formatDurationSeconds(item.timeSpentSeconds)}
                    </p>
                  </div>

                  <div className="flex items-center justify-between gap-4 sm:justify-end">
                    <div className="text-left sm:text-right">
                      <p
                        className={cn(
                          "font-mono-tabular text-sm font-medium",
                          passed
                            ? "text-[var(--color-accent-ink)]"
                            : "text-[var(--color-status-fail)]"
                        )}
                      >
                        {item.score} / {item.totalQuestions} (
                        {formatPercent(item.percentage)})
                      </p>
                    </div>
                    <Button asChild variant="secondary" size="sm">
                      <Link href={`/exam/${item.attemptId}/review`}>
                        Review
                        <ArrowRight size={14} weight="regular" />
                      </Link>
                    </Button>
                  </div>
                </div>
              );
            })}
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
    </div>
  );
}
