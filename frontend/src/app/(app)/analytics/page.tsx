"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { syllabusApi } from "@/lib/api/syllabus";
import { analyticsApi } from "@/lib/api/learning";
import { queryKeys } from "@/lib/query-keys";
import { cn, formatPercent } from "@/lib/utils";
import { DoubleBezel } from "@/components/shared/surfaces";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

export default function AnalyticsPage() {
  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const subjects = syllabusQuery.data ?? [];
  const [subjectId, setSubjectId] = useState<number | null>(null);
  const [selectedTrendTopicId, setSelectedTrendTopicId] = useState<number | null>(
    null
  );

  useEffect(() => {
    if (subjectId === null && subjects.length > 0) {
      setSubjectId(subjects[0]!.id);
    }
  }, [subjectId, subjects]);

  const hotQuery = useQuery({
    queryKey: queryKeys.subjectAnalytics(subjectId ?? 0, "hot"),
    queryFn: () => analyticsApi.getHotTopics(subjectId!, 8),
    enabled: Boolean(subjectId),
  });

  const overdueQuery = useQuery({
    queryKey: queryKeys.subjectAnalytics(subjectId ?? 0, "overdue"),
    queryFn: () => analyticsApi.getOverdueTopics(subjectId!, 8),
    enabled: Boolean(subjectId),
  });

  const trendsQuery = useQuery({
    queryKey: queryKeys.subjectAnalytics(subjectId ?? 0, "trends"),
    queryFn: () => analyticsApi.getSubjectTrends(subjectId!),
    enabled: Boolean(subjectId),
  });

  const modelsQuery = useQuery({
    queryKey: queryKeys.subjectAnalytics(subjectId ?? 0, "models", 1),
    queryFn: () => analyticsApi.getQuestionModels(subjectId!, 1, 12),
    enabled: Boolean(subjectId),
  });

  const trends = trendsQuery.data ?? [];
  const activeTrend =
    trends.find((t) => t.topicId === selectedTrendTopicId) ?? trends[0] ?? null;

  return (
    <div className="space-y-6">
      <header className="space-y-1">
        <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
          Exam intelligence
        </h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Inspect recurring JAMB topics, overdue appearances, and semantic
          question models by subject.
        </p>
      </header>

      {/* Mobile-first Subject Switcher */}
      <div className="-mx-4 flex snap-x gap-2 overflow-x-auto px-4 pb-1 sm:mx-0 sm:px-0">
        {subjects.map((subject) => (
          <button
            key={subject.id}
            type="button"
            onClick={() => {
              setSubjectId(subject.id);
              setSelectedTrendTopicId(null);
            }}
            className={cn(
              "min-h-[44px] shrink-0 snap-start rounded-[var(--radius-control)] border px-3.5 text-sm font-medium",
              subjectId === subject.id
                ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                : "border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
            )}
          >
            {subject.name}
          </button>
        ))}
      </div>

      {hotQuery.isLoading || trendsQuery.isLoading ? (
        <div className="space-y-4">
          <SkeletonBlock className="h-64 w-full" />
          <SkeletonBlock className="h-48 w-full" />
        </div>
      ) : hotQuery.isError ? (
        <ErrorState
          message="Could not load subject analytics."
          onRetry={() => {
            hotQuery.refetch();
            trendsQuery.refetch();
          }}
        />
      ) : (
        <>
          {/* Focal Yearly Trend Line Chart */}
          <DoubleBezel innerClassName="space-y-4 p-4 sm:p-5">
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Topic recurrence over exam years
                </h2>
                <p className="text-xs text-[var(--color-text-muted)]">
                  Question count per JAMB year for the selected topic
                </p>
              </div>
              {trends.length > 0 ? (
                <select
                  aria-label="Select topic trend"
                  value={activeTrend?.topicId ?? ""}
                  onChange={(e) => setSelectedTrendTopicId(Number(e.target.value))}
                  className="min-h-[40px] rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-base text-[var(--color-text-primary)] sm:max-w-[260px] sm:text-sm"
                >
                  {trends.map((t) => (
                    <option key={t.topicId} value={t.topicId}>
                      {t.topicName}
                    </option>
                  ))}
                </select>
              ) : null}
            </div>

            {activeTrend && activeTrend.yearlyTrends.length > 0 ? (
              <div className="h-60 w-full">
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart
                    data={activeTrend.yearlyTrends}
                    margin={{ top: 8, right: 16, left: -12, bottom: 4 }}
                  >
                    <XAxis
                      dataKey="year"
                      tick={{ fontSize: 11, fill: "#667085" }}
                      axisLine={false}
                      tickLine={false}
                    />
                    <YAxis
                      allowDecimals={false}
                      tick={{ fontSize: 11, fill: "#667085" }}
                      axisLine={false}
                      tickLine={false}
                    />
                    <Tooltip
                      contentStyle={{
                        borderRadius: 8,
                        border: "1px solid rgba(13,17,23,0.08)",
                        fontSize: 12,
                      }}
                    />
                    <Line
                      type="monotone"
                      dataKey="questionCount"
                      name="Questions"
                      stroke="#0F766E"
                      strokeWidth={2}
                      dot={{ r: 3, fill: "#0F766E" }}
                    />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            ) : (
              <p className="py-8 text-sm text-[var(--color-text-secondary)]">
                No yearly trend data computed for this subject yet.
              </p>
            )}
          </DoubleBezel>

          {/* Hot Topics & Overdue Topics */}
          <section className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <DoubleBezel innerClassName="p-4 sm:p-5">
              <h2 className="mb-3 text-sm font-medium text-[var(--color-text-primary)]">
                High-recurrence hot topics
              </h2>
              {hotQuery.data && hotQuery.data.length > 0 ? (
                <ul className="divide-y divide-[var(--color-border-hairline)]">
                  {hotQuery.data.map((item) => (
                    <li
                      key={item.topicId}
                      className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0 text-sm"
                    >
                      <Link
                        href={`/practice/new?subjectId=${subjectId}&topicId=${item.topicId}`}
                        className="font-medium text-[var(--color-text-primary)] hover:text-[var(--color-accent-ink)]"
                      >
                        {item.topicName}
                      </Link>
                      <span className="shrink-0 font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                        {formatPercent(item.recurrenceRate * 100)} · {item.lastYearSeen}
                      </span>
                    </li>
                  ))}
                </ul>
              ) : (
                <p className="text-sm text-[var(--color-text-secondary)]">
                  No hot topics available yet.
                </p>
              )}
            </DoubleBezel>

            <DoubleBezel innerClassName="p-4 sm:p-5">
              <h2 className="mb-3 text-sm font-medium text-[var(--color-text-primary)]">
                Overdue topics
              </h2>
              {overdueQuery.data && overdueQuery.data.length > 0 ? (
                <ul className="divide-y divide-[var(--color-border-hairline)]">
                  {overdueQuery.data.map((item) => (
                    <li
                      key={item.topicId}
                      className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0 text-sm"
                    >
                      <Link
                        href={`/practice/new?subjectId=${subjectId}&topicId=${item.topicId}`}
                        className="font-medium text-[var(--color-text-primary)] hover:text-[var(--color-accent-ink)]"
                      >
                        {item.topicName}
                      </Link>
                      <span className="shrink-0 font-mono-tabular text-xs text-[var(--color-status-warn)]">
                        {item.yearsSinceLastAppearance} yrs since seen
                      </span>
                    </li>
                  ))}
                </ul>
              ) : (
                <p className="text-sm text-[var(--color-text-secondary)]">
                  No overdue topics flagged for this subject.
                </p>
              )}
            </DoubleBezel>
          </section>

          {/* Recurring Question Models */}
          <section className="space-y-3">
            <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
              Recurring question models
            </h2>
            {modelsQuery.data && modelsQuery.data.items.length > 0 ? (
              <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
                {modelsQuery.data.items.map((model) => (
                  <div
                    key={model.id}
                    className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4"
                  >
                    <div className="flex items-start justify-between gap-2">
                      <p className="text-sm font-medium text-[var(--color-text-primary)]">
                        {model.modelName}
                      </p>
                      <span className="shrink-0 font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                        {model.totalOccurrences}×
                      </span>
                    </div>
                    {model.description ? (
                      <p className="mt-1.5 text-xs leading-relaxed text-[var(--color-text-secondary)]">
                        {model.description}
                      </p>
                    ) : null}
                    <p className="mt-2 font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                      {model.firstYearSeen}–{model.lastYearSeen} · avg every{" "}
                      {model.avgYearsBetween.toFixed(1)} yrs
                    </p>
                  </div>
                ))}
              </div>
            ) : (
              <EmptyState
                title="No semantic question models computed yet"
                description="Once question models are computed for this subject, recurring exam templates will appear here."
              />
            )}
          </section>
        </>
      )}
    </div>
  );
}
