"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, Clock } from "@phosphor-icons/react";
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
import { EditorialHeader, FluidTabs } from "@/components/shared/atelier-ui";
import { PageReveal } from "@/components/shared/motion";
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
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="06 / Practice Archive"
        title="Attempt history"
        description="Inspect completed subject-wide and topic-specific drills, score progression, and elapsed CBT time."
        actions={
          <Button asChild size="sm">
            <Link href="/practice/new">New practice</Link>
          </Button>
        }
      />

      {/* Spring-Animated Subject Filter + Optional Topic Select */}
      {subjects.length > 0 ? (
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <FluidTabs
            items={[
              { value: 0, label: "All subjects" },
              ...subjects.map((s) => ({ value: s.id, label: s.name })),
            ]}
            value={subjectId ?? 0}
            onChange={(val) => {
              setSubjectId(val === 0 ? null : val);
              setTopicId(null);
              setPage(1);
            }}
            layoutId="history-subject-tabs"
            ariaLabel="Filter history by subject"
          />

          {activeSubject ? (
            <select
              aria-label="Filter history by topic"
              value={topicId ?? ""}
              onChange={(e) => {
                setTopicId(e.target.value ? Number(e.target.value) : null);
                setPage(1);
              }}
              className="h-10 rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-sm text-[var(--color-text-primary)] sm:w-[240px]"
            >
              <option value="">All {activeSubject.name} topics</option>
              {activeSubject.topics.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name}
                </option>
              ))}
            </select>
          ) : null}
        </div>
      ) : null}

      {historyQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-20 w-full" />
          <SkeletonBlock className="h-20 w-full" />
          <SkeletonBlock className="h-20 w-full" />
        </div>
      ) : historyQuery.isError ? (
        <ErrorState
          message="Could not load attempt history."
          onRetry={() => historyQuery.refetch()}
        />
      ) : (historyQuery.data?.items.length ?? 0) === 0 ? (
        <EmptyState
          title="No completed drills yet"
          description="Finish a practice set to see your attempt record and full question-by-question review here."
          action={
            <Button asChild size="sm">
              <Link href="/practice/new">Start practice</Link>
            </Button>
          }
        />
      ) : (
        <>
          <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
            {historyQuery.data!.items.map((item) => {
              const passed = item.percentage >= 60;
              return (
                <Link
                  key={item.attemptId}
                  href={`/exam/${item.attemptId}/review`}
                  className="group flex flex-col gap-3 p-4 transition-colors hover:bg-[var(--color-surface-canvas)] sm:flex-row sm:items-center sm:justify-between sm:px-5"
                >
                  <div className="min-w-0 space-y-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="text-sm font-medium text-[var(--color-text-primary)] group-hover:text-[var(--color-accent-ink)]">
                        {item.subjectName}
                      </span>
                      {item.topicName ? (
                        <>
                          <span className="text-[var(--color-text-muted)]">·</span>
                          <span className="truncate text-sm text-[var(--color-text-secondary)]">
                            {item.topicName}
                          </span>
                        </>
                      ) : (
                        <span className="rounded-[3px] bg-[var(--color-surface-subtle)] px-1.5 py-0.5 font-mono-tabular text-[10px] uppercase tracking-wider text-[var(--color-text-muted)]">
                          {item.scope}
                        </span>
                      )}
                    </div>
                    <div className="flex flex-wrap items-center gap-3 font-mono-tabular text-xs text-[var(--color-text-muted)]">
                      <span>
                        {item.completedAt
                          ? formatUtcDate(item.completedAt)
                          : formatUtcDate(item.startedAt)}
                      </span>
                      <span className="inline-flex items-center gap-1">
                        <Clock size={12} weight="regular" />
                        {formatDurationSeconds(item.timeSpentSeconds)}
                      </span>
                    </div>
                  </div>

                  <div className="flex shrink-0 items-center justify-between gap-4 sm:justify-end">
                    <div className="text-right">
                      <span
                        className={cn(
                          "font-mono-tabular text-base font-medium",
                          passed
                            ? "text-[var(--color-accent-ink)]"
                            : "text-[var(--color-status-warn)]"
                        )}
                      >
                        {formatPercent(item.percentage)}
                      </span>
                      <span className="ml-2 font-mono-tabular text-xs text-[var(--color-text-muted)]">
                        {item.score}/{item.totalQuestions}
                      </span>
                    </div>
                    <ArrowRight
                      size={16}
                      weight="regular"
                      className="text-[var(--color-text-muted)] transition-transform group-hover:translate-x-0.5 group-hover:text-[var(--color-accent-ink)]"
                    />
                  </div>
                </Link>
              );
            })}
          </div>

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
        </>
      )}
    </PageReveal>
  );
}
