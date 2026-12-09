"use client";

import { useEffect, useMemo, useState, type ReactNode } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { FunnelSimple, X } from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { analyticsApi, metricsApi } from "@/lib/api/learning";
import { queryKeys } from "@/lib/query-keys";
import type {
  MetricAttemptType,
  MetricGranularity,
  MetricOutcome,
} from "@/types/api";
import { cn, formatDurationSeconds, formatPercent, formatTopicName } from "@/lib/utils";
import { DoubleBezel } from "@/components/shared/surfaces";
import { EditorialHeader, FluidTabs } from "@/components/shared/atelier-ui";
import { TopicPicker } from "@/components/shared/topic-picker";
import { BottomSheetMotion, PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";
import { Button } from "@/components/ui/button";

const GRANULARITIES: { value: MetricGranularity; label: string }[] = [
  { value: "day", label: "Daily" },
  { value: "week", label: "Weekly" },
  { value: "month", label: "Monthly" },
];

const TIMEFRAMES: { value: string; label: string; days: number | null }[] = [
  { value: "7", label: "Last 7 days", days: 7 },
  { value: "30", label: "Last 30 days", days: 30 },
  { value: "90", label: "Last 90 days", days: 90 },
  { value: "365", label: "Last 12 months", days: 365 },
  { value: "all", label: "All time", days: null },
];

const ATTEMPT_TYPES: { value: MetricAttemptType; label: string }[] = [
  { value: "practice", label: "Practice only" },
  { value: "mock", label: "Mocks only" },
  { value: "all", label: "Practice and mocks" },
];

const OUTCOMES: { value: MetricOutcome; label: string }[] = [
  { value: "all", label: "All attempts" },
  { value: "passed", label: "Passed only" },
  { value: "failed", label: "Failed only" },
];

const SELECT_CLASS =
  "min-h-[40px] rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-sm text-[var(--color-text-primary)] disabled:bg-[var(--color-surface-subtle)] disabled:text-[var(--color-text-muted)]";

function FilterField({
  id,
  label,
  children,
}: {
  id: string;
  label: string;
  children: ReactNode;
}) {
  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={id} className="text-xs text-[var(--color-text-muted)]">
        {label}
      </label>
      {children}
    </div>
  );
}

const CHART_TICK = { fontSize: 11, fill: "#667085" };
const CHART_TOOLTIP_STYLE = {
  borderRadius: 8,
  border: "1px solid rgba(13,17,23,0.08)",
  fontSize: 12,
};

function toUtcIso(date: Date): string {
  return date.toISOString();
}

export default function AnalyticsPage() {
  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const subjects = syllabusQuery.data ?? [];

  const [subjectId, setSubjectId] = useState<number | null>(null);
  const [topicId, setTopicId] = useState<number | null>(null);
  const [timeframe, setTimeframe] = useState("30");
  const [granularity, setGranularity] = useState<MetricGranularity>("day");
  const [attemptType, setAttemptType] =
    useState<MetricAttemptType>("practice");
  const [outcome, setOutcome] = useState<MetricOutcome>("all");
  const [selectedTrendTopicId, setSelectedTrendTopicId] = useState<
    number | null
  >(null);
  const [filtersOpen, setFiltersOpen] = useState(false);

  useEffect(() => {
    if (subjectId === null && subjects.length > 0) {
      setSubjectId(subjects[0]!.id);
    }
  }, [subjectId, subjects]);

  const activeSubject =
    subjects.find((subject) => subject.id === subjectId) ?? null;

  // A topic filter only makes sense inside the selected subject.
  useEffect(() => {
    setTopicId(null);
  }, [subjectId]);

  const activeFilterCount = [
    topicId !== null,
    timeframe !== "30",
    granularity !== "day",
    attemptType !== "practice",
    outcome !== "all",
  ].filter(Boolean).length;

  const filterSummary = [
    activeSubject && topicId !== null
      ? activeSubject.topics.find((topic) => topic.id === topicId)?.name
      : null,
    TIMEFRAMES.find((option) => option.value === timeframe)?.label,
    granularity === "day"
      ? null
      : GRANULARITIES.find((option) => option.value === granularity)?.label,
  ]
    .filter(Boolean)
    .join(" · ");

  const metricFilters = useMemo(() => {
    const days = TIMEFRAMES.find((t) => t.value === timeframe)?.days ?? null;
    const to = new Date();
    const from = days === null ? null : new Date(to.getTime() - days * 86_400_000);

    return {
      subjectId,
      topicId,
      fromUtc: from ? toUtcIso(from) : null,
      toUtc: days === null ? null : toUtcIso(to),
      granularity,
      attemptType,
      outcome,
    };
  }, [subjectId, topicId, timeframe, granularity, attemptType, outcome]);

  const metricsEnabled = subjectId !== null || topicId !== null;

  const scoreTrendQuery = useQuery({
    queryKey: queryKeys.studentMetric("score-trend", metricFilters),
    queryFn: () => metricsApi.getScoreTrend(metricFilters),
    enabled: metricsEnabled,
  });

  const attemptVolumeQuery = useQuery({
    queryKey: queryKeys.studentMetric("attempt-volume", metricFilters),
    queryFn: () => metricsApi.getAttemptVolume(metricFilters),
    enabled: metricsEnabled,
  });

  const accuracyTrendQuery = useQuery({
    queryKey: queryKeys.studentMetric("accuracy-trend", metricFilters),
    queryFn: () => metricsApi.getAccuracyTrend(metricFilters),
    enabled: metricsEnabled,
  });

  const studyTimeQuery = useQuery({
    queryKey: queryKeys.studentMetric("study-time", metricFilters),
    queryFn: () => metricsApi.getStudyTime(metricFilters),
    enabled: metricsEnabled,
  });

  const masteryQuery = useQuery({
    queryKey: queryKeys.studentMetric("mastery-by-topic", {
      subjectId,
      fromUtc: metricFilters.fromUtc,
      toUtc: metricFilters.toUtc,
    }),
    queryFn: () =>
      metricsApi.getMasteryByTopic({
        subjectId,
        fromUtc: metricFilters.fromUtc,
        toUtc: metricFilters.toUtc,
      }),
    enabled: metricsEnabled,
  });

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

  const scoreBuckets = scoreTrendQuery.data?.buckets ?? [];
  const volumeBuckets = attemptVolumeQuery.data?.buckets ?? [];
  const accuracyBuckets = accuracyTrendQuery.data?.buckets ?? [];
  const studyTimeBuckets = studyTimeQuery.data?.buckets ?? [];
  const masteryTopics = masteryQuery.data?.topics ?? [];

  const studyTimeMinutes = studyTimeBuckets.map((bucket) => ({
    ...bucket,
    totalMinutes: Math.round(bucket.totalSeconds / 60),
  }));

  const hasAnyMetric =
    scoreBuckets.some((b) => b.attemptCount > 0) ||
    volumeBuckets.some((b) => b.totalAttempts > 0) ||
    accuracyBuckets.some((b) => b.questionsAnswered > 0) ||
    studyTimeBuckets.some((b) => b.questionCount > 0) ||
    masteryTopics.length > 0;

  const metricsLoading =
    scoreTrendQuery.isLoading ||
    attemptVolumeQuery.isLoading ||
    accuracyTrendQuery.isLoading ||
    studyTimeQuery.isLoading ||
    masteryQuery.isLoading;

  const metricsError =
    scoreTrendQuery.isError ||
    attemptVolumeQuery.isError ||
    accuracyTrendQuery.isError ||
    studyTimeQuery.isError ||
    masteryQuery.isError;

  return (
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="Exam Intelligence"
        title="Exam trends & telemetry"
        description="Track your score trajectory over time, then inspect recurring JAMB syllabus topics, overdue topics, and semantic question models."
      />

      {/* Top Bar: Subject Switcher + Searchable Topic Picker */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        {subjects.length > 0 ? (
          <FluidTabs
            items={subjects.map((s) => ({
              value: s.id,
              label: s.name,
              count: s.code,
            }))}
            value={subjectId ?? subjects[0]?.id ?? 0}
            onChange={(id) => {
              setSubjectId(id);
              setSelectedTrendTopicId(null);
            }}
            layoutId="analytics-subject-tabs"
            ariaLabel="Analytics subject"
          />
        ) : null}

        {(activeSubject?.topics ?? []).length > 0 ? (
          <TopicPicker
            topics={activeSubject!.topics}
            value={topicId}
            onChange={setTopicId}
            allowAll
            allLabel={`All ${activeSubject!.name} topics`}
            className="w-full sm:w-[320px]"
          />
        ) : null}
      </div>

      {/* Mobile: filters live in a bottom sheet */}
      <div className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-1.5 sm:hidden">
        <button
          type="button"
          onClick={() => setFiltersOpen(true)}
          className="flex min-h-[40px] w-full items-center justify-between gap-3 rounded-[3px] px-2.5 text-left"
        >
          <span className="inline-flex shrink-0 items-center gap-2 text-sm font-medium text-[var(--color-text-primary)]">
            <FunnelSimple
              size={16}
              weight="regular"
              className="text-[var(--color-accent-ink)]"
            />
            Filters
            {activeFilterCount > 0 ? (
              <span className="rounded-[3px] bg-[var(--color-accent-tint)] px-1.5 py-0.5 font-mono-tabular text-[11px] text-[var(--color-accent-ink)]">
                {activeFilterCount}
              </span>
            ) : null}
          </span>
          <span className="truncate text-xs text-[var(--color-text-muted)]">
            {filterSummary}
          </span>
        </button>
      </div>

      {/* Desktop: Compact Single-Row Telemetry Toolbar (zero scrollbars) */}
      <div className="hidden flex-wrap items-center justify-between gap-3 border-y border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] px-4 py-3 sm:flex">
        <div className="flex flex-wrap items-center gap-3">
          {/* Time frame segmented strip */}
          <div className="inline-flex items-center rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-subtle)] p-0.5">
            {(
              [
                { value: "7", label: "7d" },
                { value: "30", label: "30d" },
                { value: "90", label: "90d" },
                { value: "365", label: "12m" },
                { value: "all", label: "All" },
              ] as const
            ).map((opt) => (
              <button
                key={opt.value}
                type="button"
                aria-pressed={timeframe === opt.value}
                onClick={() => setTimeframe(opt.value)}
                className={cn(
                  "h-8 rounded-[3px] px-2.5 font-mono-tabular text-xs font-medium transition-colors",
                  timeframe === opt.value
                    ? "bg-[var(--color-surface-elevated)] text-[var(--color-text-primary)] shadow-[var(--shadow-subtle)]"
                    : "text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
                )}
              >
                {opt.label}
              </button>
            ))}
          </div>

          {/* Granularity segmented strip */}
          <div className="inline-flex items-center rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-subtle)] p-0.5">
            {GRANULARITIES.map((opt) => (
              <button
                key={opt.value}
                type="button"
                aria-pressed={granularity === opt.value}
                onClick={() => setGranularity(opt.value)}
                className={cn(
                  "h-8 rounded-[3px] px-2.5 text-xs font-medium transition-colors",
                  granularity === opt.value
                    ? "bg-[var(--color-surface-elevated)] text-[var(--color-text-primary)] shadow-[var(--shadow-subtle)]"
                    : "text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
                )}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <select
            aria-label="Attempt type"
            value={attemptType}
            onChange={(e) => setAttemptType(e.target.value as MetricAttemptType)}
            className="h-9 rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-2.5 text-xs font-medium text-[var(--color-text-primary)]"
          >
            {ATTEMPT_TYPES.map((opt) => (
              <option key={opt.value} value={opt.value}>
                {opt.label}
              </option>
            ))}
          </select>

          <select
            aria-label="Outcome filter"
            value={outcome}
            onChange={(e) => setOutcome(e.target.value as MetricOutcome)}
            className="h-9 rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-2.5 text-xs font-medium text-[var(--color-text-primary)]"
          >
            {OUTCOMES.map((opt) => (
              <option key={opt.value} value={opt.value}>
                {opt.label}
              </option>
            ))}
          </select>

          {activeFilterCount > 0 ? (
            <button
              type="button"
              onClick={() => {
                setTopicId(null);
                setTimeframe("30");
                setGranularity("day");
                setAttemptType("practice");
                setOutcome("all");
              }}
              className="h-9 rounded-[4px] px-2.5 text-xs font-medium text-[var(--color-accent-ink)] hover:bg-[var(--color-accent-tint)]"
            >
              Reset
            </button>
          ) : null}
        </div>
      </div>

      <BottomSheetMotion
        open={filtersOpen}
        onClose={() => setFiltersOpen(false)}
        ariaLabel="Filter performance metrics"
        className="max-h-[85dvh] overflow-y-auto sm:hidden"
      >
        <div className="mb-4 flex items-center justify-between">
          <span className="text-sm font-medium text-[var(--color-text-primary)]">
            Filters
          </span>
          <button
            type="button"
            onClick={() => setFiltersOpen(false)}
            aria-label="Close filters"
            className="inline-flex h-11 w-11 items-center justify-center rounded-[4px] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)]"
          >
            <X size={18} weight="regular" />
          </button>
        </div>

        <div className="space-y-3">
          <FilterField id="sheet-metrics-topic" label="Topic">
            <select
              id="sheet-metrics-topic"
              value={topicId ?? ""}
              onChange={(e) =>
                setTopicId(e.target.value ? Number(e.target.value) : null)
              }
              className={SELECT_CLASS}
            >
              <option value="">All topics in subject</option>
              {(activeSubject?.topics ?? []).map((topic) => (
                <option key={topic.id} value={topic.id}>
                  {formatTopicName(topic.name)}
                </option>
              ))}
            </select>
          </FilterField>

          <FilterField id="sheet-metrics-timeframe" label="Time frame">
            <select
              id="sheet-metrics-timeframe"
              value={timeframe}
              onChange={(e) => setTimeframe(e.target.value)}
              className={SELECT_CLASS}
            >
              {TIMEFRAMES.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </FilterField>

          <FilterField id="sheet-metrics-granularity" label="Granularity">
            <select
              id="sheet-metrics-granularity"
              value={granularity}
              onChange={(e) =>
                setGranularity(e.target.value as MetricGranularity)
              }
              className={SELECT_CLASS}
            >
              {GRANULARITIES.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </FilterField>

          <FilterField id="sheet-metrics-attempt-type" label="Attempt type">
            <select
              id="sheet-metrics-attempt-type"
              value={attemptType}
              onChange={(e) =>
                setAttemptType(e.target.value as MetricAttemptType)
              }
              className={SELECT_CLASS}
            >
              {ATTEMPT_TYPES.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </FilterField>

          <FilterField
            id="sheet-metrics-outcome"
            label="Outcome (score trend)"
          >
            <select
              id="sheet-metrics-outcome"
              value={outcome}
              onChange={(e) => setOutcome(e.target.value as MetricOutcome)}
              className={SELECT_CLASS}
            >
              {OUTCOMES.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </FilterField>
        </div>

        <Button
          type="button"
          size="md"
          className="mt-4 w-full"
          onClick={() => setFiltersOpen(false)}
        >
          Done
        </Button>
      </BottomSheetMotion>

      {syllabusQuery.isLoading || metricsLoading ? (
        <div className="space-y-4">
          <SkeletonBlock className="h-64 w-full" />
          <SkeletonBlock className="h-48 w-full" />
        </div>
      ) : metricsError ? (
        <ErrorState
          message="Could not load your performance metrics."
          onRetry={() => {
            scoreTrendQuery.refetch();
            attemptVolumeQuery.refetch();
            accuracyTrendQuery.refetch();
            studyTimeQuery.refetch();
            masteryQuery.refetch();
          }}
        />
      ) : !hasAnyMetric ? (
        <EmptyState
          title="No attempts in this range yet"
          description="Complete a timed subject or topic drill to unlock your score, accuracy, and study-time trends. Widen the time frame or switch the attempt type to see older activity. The topic recurrence panels below come from the question bank, so they stay available."
        />
      ) : (
        <>
          {/* Score trend */}
          <DoubleBezel innerClassName="space-y-4 p-4 sm:p-5">
            <div>
              <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                Score trend
              </h2>
              <p className="text-xs text-[var(--color-text-muted)]">
                Average score per {granularity} with the 60% pass line
              </p>
            </div>
            <div className="h-60 w-full">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart
                  data={scoreBuckets}
                  margin={{ top: 8, right: 16, left: -12, bottom: 4 }}
                >
                  <CartesianGrid
                    stroke="rgba(13,17,23,0.05)"
                    vertical={false}
                  />
                  <XAxis
                    dataKey="period"
                    tick={CHART_TICK}
                    axisLine={false}
                    tickLine={false}
                  />
                  <YAxis
                    domain={[0, 100]}
                    tick={CHART_TICK}
                    axisLine={false}
                    tickLine={false}
                  />
                  <Tooltip contentStyle={CHART_TOOLTIP_STYLE} />
                  <ReferenceLine
                    y={60}
                    stroke="#B45309"
                    strokeDasharray="4 4"
                    label={{
                      value: "60% pass",
                      position: "insideTopRight",
                      fontSize: 10,
                      fill: "#B45309",
                    }}
                  />
                  <Line
                    type="monotone"
                    dataKey="averageScore"
                    name="Average score"
                    stroke="#0F766E"
                    strokeWidth={2}
                    dot={{ r: 3, fill: "#0F766E" }}
                  />
                </LineChart>
              </ResponsiveContainer>
            </div>
          </DoubleBezel>

          {/* Attempt volume + accuracy */}
          <section className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <DoubleBezel innerClassName="space-y-3 p-4 sm:p-5">
              <div>
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Attempt volume
                </h2>
                <p className="text-xs text-[var(--color-text-muted)]">
                  Passed versus failed attempts per {granularity}
                </p>
              </div>
              <div className="h-56 w-full">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart
                    data={volumeBuckets}
                    margin={{ top: 8, right: 16, left: -12, bottom: 4 }}
                  >
                    <CartesianGrid
                      stroke="rgba(13,17,23,0.05)"
                      vertical={false}
                    />
                    <XAxis
                      dataKey="period"
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <YAxis
                      allowDecimals={false}
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <Tooltip contentStyle={CHART_TOOLTIP_STYLE} />
                    <Legend
                      iconType="circle"
                      wrapperStyle={{ fontSize: 11 }}
                    />
                    <Bar
                      dataKey="passed"
                      name="Passed"
                      stackId="attempts"
                      fill="#15803D"
                    />
                    <Bar
                      dataKey="failed"
                      name="Failed"
                      stackId="attempts"
                      fill="#B91C1C"
                    />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </DoubleBezel>

            <DoubleBezel innerClassName="space-y-3 p-4 sm:p-5">
              <div>
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Answer accuracy
                </h2>
                <p className="text-xs text-[var(--color-text-muted)]">
                  Correct answers as a share of submitted answers
                </p>
              </div>
              <div className="h-56 w-full">
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart
                    data={accuracyBuckets}
                    margin={{ top: 8, right: 16, left: -12, bottom: 4 }}
                  >
                    <CartesianGrid
                      stroke="rgba(13,17,23,0.05)"
                      vertical={false}
                    />
                    <XAxis
                      dataKey="period"
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <YAxis
                      domain={[0, 100]}
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <Tooltip contentStyle={CHART_TOOLTIP_STYLE} />
                    <Line
                      type="monotone"
                      dataKey="accuracy"
                      name="Accuracy"
                      stroke="#115E59"
                      strokeWidth={2}
                      dot={{ r: 3, fill: "#115E59" }}
                    />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            </DoubleBezel>
          </section>

          {/* Study time + mastery */}
          <section className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <DoubleBezel innerClassName="space-y-3 p-4 sm:p-5">
              <div>
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Study time
                </h2>
                <p className="text-xs text-[var(--color-text-muted)]">
                  Minutes spent per {granularity}
                </p>
              </div>
              <div className="h-56 w-full">
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart
                    data={studyTimeMinutes}
                    margin={{ top: 8, right: 16, left: -12, bottom: 4 }}
                  >
                    <CartesianGrid
                      stroke="rgba(13,17,23,0.05)"
                      vertical={false}
                    />
                    <XAxis
                      dataKey="period"
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <YAxis
                      allowDecimals={false}
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <Tooltip
                      contentStyle={CHART_TOOLTIP_STYLE}
                      formatter={(value: number) => [
                        formatDurationSeconds(value * 60),
                        "Study time",
                      ]}
                    />
                    <Line
                      type="monotone"
                      dataKey="totalMinutes"
                      name="Minutes"
                      stroke="#475467"
                      strokeWidth={2}
                      dot={{ r: 3, fill: "#475467" }}
                    />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            </DoubleBezel>

            <DoubleBezel innerClassName="space-y-3 p-4 sm:p-5">
              <div>
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Mastery by topic
                </h2>
                <p className="text-xs text-[var(--color-text-muted)]">
                  Best score per topic against the 60% mastery threshold
                </p>
              </div>
              {masteryTopics.length > 0 ? (
                <div className="h-56 w-full">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart
                      data={masteryTopics}
                      layout="vertical"
                      margin={{ top: 8, right: 16, left: 8, bottom: 4 }}
                    >
                      <CartesianGrid
                        stroke="rgba(13,17,23,0.05)"
                        horizontal={false}
                      />
                      <XAxis
                        type="number"
                        domain={[0, 100]}
                        tick={CHART_TICK}
                        axisLine={false}
                        tickLine={false}
                      />
                      <YAxis
                        type="category"
                        dataKey="topicName"
                        width={110}
                        tick={CHART_TICK}
                        axisLine={false}
                        tickLine={false}
                      />
                      <Tooltip contentStyle={CHART_TOOLTIP_STYLE} />
                      <ReferenceLine
                        x={60}
                        stroke="#B45309"
                        strokeDasharray="4 4"
                      />
                      <Bar
                        dataKey="bestScore"
                        name="Best score"
                        fill="#0F766E"
                        radius={[0, 4, 4, 0]}
                      />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              ) : (
                <p className="py-8 text-sm text-[var(--color-text-secondary)]">
                  No topic mastery recorded in this range.
                </p>
              )}
            </DoubleBezel>
          </section>
        </>
      )}

      {/* Subject recurrence intelligence: derived from the whole question bank for the
          selected subject, so it must never be gated on the student's own attempts. */}
      {syllabusQuery.isLoading || trendsQuery.isLoading || hotQuery.isLoading ? (
        <div className="space-y-4">
          <SkeletonBlock className="h-64 w-full" />
          <SkeletonBlock className="h-48 w-full" />
        </div>
      ) : hotQuery.isError || trendsQuery.isError ? (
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
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <YAxis
                      allowDecimals={false}
                      tick={CHART_TICK}
                      axisLine={false}
                      tickLine={false}
                    />
                    <Tooltip contentStyle={CHART_TOOLTIP_STYLE} />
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
    </PageReveal>
  );
}