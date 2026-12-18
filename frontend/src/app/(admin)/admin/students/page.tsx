"use client";

import { useEffect, useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import {
  ArrowClockwise,
  CaretLeft,
  CaretRight,
  MagnifyingGlass,
  X,
} from "@phosphor-icons/react";
import { adminStudentApi } from "@/lib/api/admin";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import type {
  AdminStudentRowDto,
  AdminStudentSort,
  StudentActivityStatus,
} from "@/types/api";
import { cn, formatPercent, formatUtcDate } from "@/lib/utils";
import { DoubleBezel } from "@/components/shared/surfaces";
import { EditorialHeader, FluidTabs } from "@/components/shared/atelier-ui";
import { BottomSheetMotion, PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";
import { Button } from "@/components/ui/button";

const PAGE_SIZE = 25;

const CHART_TICK = { fontSize: 11, fill: "#667085" };
const CHART_TOOLTIP_STYLE = {
  borderRadius: 4,
  border: "1px solid rgba(13,17,23,0.08)",
  fontSize: 12,
};

const STATUS_TABS: { value: StudentActivityStatus; label: string }[] = [
  { value: "all", label: "All" },
  { value: "active", label: "Active" },
  { value: "idle", label: "Idle" },
  { value: "dormant", label: "Dormant" },
  { value: "never_active", label: "Never active" },
];

const SORTS: { value: AdminStudentSort; label: string }[] = [
  { value: "lastActive", label: "Last seen" },
  { value: "joined", label: "Joined" },
  { value: "attempts", label: "Attempts" },
  { value: "studyMinutes", label: "Study time" },
  { value: "avgScore", label: "Average score" },
  { value: "streak", label: "Streak" },
];

const SELECT_CLASS =
  "min-h-[40px] rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-sm text-[var(--color-text-primary)]";

const STATUS_STYLES: Record<string, string> = {
  active:
    "border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] text-[var(--color-status-pass)]",
  idle:
    "border-[var(--color-status-warn)]/25 bg-[var(--color-status-warn-bg)] text-[var(--color-status-warn)]",
  dormant:
    "border-[var(--color-border-strong)] bg-[var(--color-surface-subtle)] text-[var(--color-text-secondary)]",
  never_active:
    "border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] text-[var(--color-status-fail)]",
};

function statusLabel(status: string): string {
  return status === "never_active" ? "Never active" : status.charAt(0).toUpperCase() + status.slice(1);
}

function formatSeen(iso: string | null): string {
  if (!iso) return "Never";
  const seen = new Date(iso);
  if (Number.isNaN(seen.getTime())) return "Never";

  const minutes = Math.max(0, Math.round((Date.now() - seen.getTime()) / 60_000));
  if (minutes < 1) return "Just now";
  if (minutes < 60) return `${minutes}m ago`;

  const hours = Math.round(minutes / 60);
  if (hours < 24) return `${hours}h ago`;

  const days = Math.round(hours / 24);
  if (days < 30) return `${days}d ago`;

  return formatUtcDate(iso);
}

function formatMinutes(minutes: number): string {
  if (minutes < 60) return `${minutes}m`;
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  return rest === 0 ? `${hours}h` : `${hours}h ${rest}m`;
}

export default function AdminStudentsPage() {
  const [search, setSearch] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");
  const [status, setStatus] = useState<StudentActivityStatus>("all");
  const [sort, setSort] = useState<AdminStudentSort>("lastActive");
  const [direction, setDirection] = useState<"asc" | "desc">("desc");
  const [page, setPage] = useState(1);
  const [selectedUserId, setSelectedUserId] = useState<number | null>(null);

  // Debounce keeps the roster query from firing on every keystroke.
  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(search.trim()), 300);
    return () => clearTimeout(timer);
  }, [search]);

  useEffect(() => {
    setPage(1);
  }, [debouncedSearch, status, sort, direction]);

  const rosterParams = useMemo(
    () => ({
      search: debouncedSearch || null,
      status,
      sort,
      direction,
      page,
      pageSize: PAGE_SIZE,
    }),
    [debouncedSearch, status, sort, direction, page]
  );

  const engagementQuery = useQuery({
    queryKey: queryKeys.adminStudentEngagement(30),
    queryFn: () => adminStudentApi.getEngagement(30),
    staleTime: 60_000,
  });

  const rosterQuery = useQuery({
    queryKey: queryKeys.adminStudents(rosterParams),
    queryFn: () => adminStudentApi.getRoster(rosterParams),
    placeholderData: (previous) => previous,
  });

  const summaryQuery = useQuery({
    queryKey: queryKeys.adminStudentSummary(selectedUserId ?? 0, {}),
    queryFn: () => adminStudentApi.getSummary(selectedUserId!),
    enabled: selectedUserId !== null,
  });

  const engagement = engagementQuery.data;
  const roster = rosterQuery.data;
  const rows = roster?.items ?? [];
  const summary = summaryQuery.data;

  const daily = engagement?.daily ?? [];
  const scoreTrendBuckets = summary?.scoreTrend ?? [];

  return (
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="Cohort intelligence"
        title="Students"
        description="Who is practising, how much, and how well. Study time counts only the minutes spent inside a submitted attempt — time browsing the app is not measured."
        actions={
          <Button
            variant="ghost"
            onClick={() => {
              engagementQuery.refetch();
              rosterQuery.refetch();
            }}
            disabled={rosterQuery.isFetching}
          >
            <ArrowClockwise size={16} weight="regular" />
            Refresh
          </Button>
        }
      />

      {/* Cohort strip */}
      {engagementQuery.isLoading ? (
        <SkeletonBlock className="h-40 w-full" />
      ) : engagementQuery.isError ? (
        <ErrorState
          message={
            engagementQuery.error instanceof ApiError
              ? engagementQuery.error.detail
              : "Could not load cohort engagement."
          }
          onRetry={() => engagementQuery.refetch()}
        />
      ) : engagement ? (
        <section className="space-y-4">
          <div className="grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-6">
            {[
              { label: "Students", value: engagement.totalStudents },
              { label: "Seen today", value: engagement.activeToday },
              { label: "Seen 7d", value: engagement.activeLast7 },
              { label: "Silent 7d+", value: engagement.inactiveOver7Days },
              { label: "Never active", value: engagement.neverActive },
              {
                label: "Median / active",
                value: formatMinutes(engagement.medianStudyMinutesPerActiveStudent),
              },
            ].map((tile) => (
              <DoubleBezel key={tile.label} innerClassName="space-y-1 p-3.5">
                <p className="font-mono-tabular text-[11px] uppercase tracking-[0.12em] text-[var(--color-text-muted)]">
                  {tile.label}
                </p>
                <p className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
                  {tile.value}
                </p>
              </DoubleBezel>
            ))}
          </div>

          <DoubleBezel innerClassName="space-y-3 p-4 sm:p-5">
            <div className="flex flex-wrap items-end justify-between gap-2">
              <div>
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Daily participation
                </h2>
                <p className="text-xs text-[var(--color-text-muted)]">
                  Students with at least one completed attempt, last{" "}
                  {engagement.days} days
                </p>
              </div>
              <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                {engagement.attemptsLast7} attempts ·{" "}
                {formatMinutes(engagement.studyMinutesLast7)} studied in 7d
              </p>
            </div>
            <div className="h-56 w-full">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart
                  data={daily}
                  margin={{ top: 8, right: 12, left: -18, bottom: 4 }}
                >
                  <CartesianGrid stroke="rgba(13,17,23,0.05)" vertical={false} />
                  <XAxis
                    dataKey="date"
                    tick={CHART_TICK}
                    axisLine={false}
                    tickLine={false}
                    tickFormatter={(value: string) => value.slice(5)}
                    interval="preserveStartEnd"
                    minTickGap={24}
                  />
                  <YAxis
                    allowDecimals={false}
                    tick={CHART_TICK}
                    axisLine={false}
                    tickLine={false}
                  />
                  <Tooltip contentStyle={CHART_TOOLTIP_STYLE} />
                  <Legend iconType="circle" iconSize={10} wrapperStyle={{ fontSize: 11 }} />
                  <Bar
                    dataKey="attemptingStudents"
                    name="Students"
                    fill="#0F766E"
                  />
                  <Bar dataKey="attempts" name="Attempts" fill="#B45309" />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </DoubleBezel>
        </section>
      ) : null}

      {/* Roster controls */}
      <div className="flex min-w-0 flex-col gap-3 border-y border-[var(--color-border-hairline)] py-3 lg:flex-row lg:items-center lg:justify-between">
        <FluidTabs
          items={STATUS_TABS}
          value={status}
          onChange={(value) => setStatus(value)}
          layoutId="admin-student-status-tabs"
          ariaLabel="Filter students by activity"
        />

        <div className="flex flex-wrap items-center gap-2">
          <div className="relative min-w-[220px] flex-1">
            <MagnifyingGlass
              size={16}
              weight="regular"
              className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-[var(--color-text-muted)]"
            />
            <input
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search by email"
              aria-label="Search students by email"
              className="min-h-[40px] w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] pl-9 pr-3 text-sm text-[var(--color-text-primary)] placeholder:text-[var(--color-text-muted)]"
            />
          </div>

          <select
            value={sort}
            onChange={(event) => setSort(event.target.value as AdminStudentSort)}
            aria-label="Sort students"
            className={SELECT_CLASS}
          >
            {SORTS.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>

          <button
            type="button"
            onClick={() =>
              setDirection((current) => (current === "desc" ? "asc" : "desc"))
            }
            aria-label={`Sort ${direction === "desc" ? "descending, switch to ascending" : "ascending, switch to descending"}`}
            className="inline-flex min-h-[40px] items-center gap-1.5 rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-sm text-[var(--color-text-secondary)]"
          >
            {direction === "desc" ? "High → low" : "Low → high"}
          </button>
        </div>
      </div>

      {/* Roster */}
      {rosterQuery.isLoading ? (
        <div className="space-y-2">
          {Array.from({ length: 6 }).map((_, index) => (
            <SkeletonBlock key={index} className="h-14 w-full" />
          ))}
        </div>
      ) : rosterQuery.isError ? (
        <ErrorState
          message={
            rosterQuery.error instanceof ApiError
              ? rosterQuery.error.detail
              : "Could not load the student roster."
          }
          onRetry={() => rosterQuery.refetch()}
        />
      ) : rows.length === 0 ? (
        <EmptyState
          title="No matching students"
          description="No student matches this search and activity filter. Clear the search or widen the filter to see the whole cohort."
        />
      ) : (
        <div className="space-y-3">
          <div className="hidden overflow-hidden rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] lg:block">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-[var(--color-border-hairline)] text-[11px] uppercase tracking-[0.1em] text-[var(--color-text-muted)]">
                  <th className="px-4 py-2.5 font-medium">Student</th>
                  <th className="px-4 py-2.5 font-medium">Status</th>
                  <th className="px-4 py-2.5 font-medium">Last seen</th>
                  <th className="px-4 py-2.5 text-right font-medium">Attempts</th>
                  <th className="px-4 py-2.5 text-right font-medium">Study time</th>
                  <th className="px-4 py-2.5 text-right font-medium">Avg score</th>
                  <th className="px-4 py-2.5 text-right font-medium">Streak</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <RosterTableRow
                    key={row.userId}
                    row={row}
                    onOpen={() => setSelectedUserId(row.userId)}
                  />
                ))}
              </tbody>
            </table>
          </div>

          <div className="space-y-2 lg:hidden">
            {rows.map((row) => (
              <RosterCard
                key={row.userId}
                row={row}
                onOpen={() => setSelectedUserId(row.userId)}
              />
            ))}
          </div>

          <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between sm:gap-3">
            <p className="w-full font-mono-tabular text-xs text-[var(--color-text-muted)] sm:w-auto">
              Page {roster?.page ?? 1} of {roster?.totalPages || 1} ·{" "}
              {roster?.totalCount ?? 0} student
              {(roster?.totalCount ?? 0) === 1 ? "" : "s"}
            </p>
            <div className="flex w-full items-center justify-between gap-2 sm:w-auto sm:justify-end">
              <Button
                variant="ghost"
                className="flex-1 sm:flex-none"
                onClick={() => setPage((current) => Math.max(1, current - 1))}
                disabled={page <= 1 || rosterQuery.isFetching}
              >
                <CaretLeft size={16} weight="regular" />
                Previous
              </Button>
              <Button
                variant="ghost"
                className="flex-1 sm:flex-none"
                onClick={() => setPage((current) => current + 1)}
                disabled={
                  !roster || page >= roster.totalPages || rosterQuery.isFetching
                }
              >
                Next
                <CaretRight size={16} weight="regular" />
              </Button>
            </div>
          </div>
        </div>
      )}

      {/* Drill-down */}
      <BottomSheetMotion
        open={selectedUserId !== null}
        onClose={() => setSelectedUserId(null)}
        ariaLabel="Student performance detail"
        className="max-h-[92dvh] overflow-y-auto sm:inset-x-auto sm:inset-y-0 sm:right-0 sm:w-[620px] sm:max-h-none sm:rounded-none sm:border-l sm:border-t-0 sm:pb-6"
      >
        <div className="space-y-5">
          <div className="flex items-start justify-between gap-3">
            <div>
              <p className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-[var(--color-accent-ink)]">
                Student detail
              </p>
              <h2 className="font-display mt-1 text-xl font-medium text-[var(--color-text-primary)]">
                {summary?.profile.email ?? "Loading…"}
              </h2>
            </div>
            <button
              type="button"
              onClick={() => setSelectedUserId(null)}
              aria-label="Close student detail"
              className="rounded-[4px] border border-[var(--color-border-hairline)] p-2 text-[var(--color-text-secondary)]"
            >
              <X size={16} weight="regular" />
            </button>
          </div>

          {summaryQuery.isLoading ? (
            <div className="space-y-2">
              <SkeletonBlock className="h-20 w-full" />
              <SkeletonBlock className="h-40 w-full" />
            </div>
          ) : summaryQuery.isError ? (
            <ErrorState
              message={
                summaryQuery.error instanceof ApiError
                  ? summaryQuery.error.detail
                  : "Could not load this student's summary."
              }
              onRetry={() => summaryQuery.refetch()}
            />
          ) : summary ? (
            <div className="space-y-5">
              <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-4">
                {[
                  { label: "Attempts", value: summary.totals.attemptCount },
                  { label: "Study time", value: formatMinutes(summary.totals.studyMinutes) },
                  { label: "Avg score", value: `${summary.totals.averageScorePercentage}%` },
                  { label: "Accuracy", value: `${summary.totals.accuracy}%` },
                ].map((tile) => (
                  <DoubleBezel key={tile.label} innerClassName="space-y-0.5 p-3">
                    <p className="font-mono-tabular text-[10px] uppercase tracking-[0.1em] text-[var(--color-text-muted)]">
                      {tile.label}
                    </p>
                    <p className="text-lg font-medium text-[var(--color-text-primary)]">
                      {tile.value}
                    </p>
                  </DoubleBezel>
                ))}
              </div>

              <p className="text-xs text-[var(--color-text-muted)]">
                Joined {formatUtcDate(summary.profile.joinedAt)} · Last seen{" "}
                {formatSeen(summary.profile.lastActiveAt)} · Streak{" "}
                {summary.profile.currentStreak} (best {summary.profile.longestStreak})
              </p>

              {scoreTrendBuckets.some((b) => b.attemptCount > 0) ? (
                <DoubleBezel innerClassName="space-y-2 p-4">
                  <h3 className="text-sm font-medium text-[var(--color-text-primary)]">
                    Score trend
                  </h3>
                  <div className="h-44 w-full">
                    <ResponsiveContainer width="100%" height="100%">
                      <LineChart
                        data={scoreTrendBuckets}
                        margin={{ top: 8, right: 12, left: -20, bottom: 0 }}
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
                          minTickGap={16}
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
              ) : null}

              <section className="space-y-2">
                <h3 className="text-sm font-medium text-[var(--color-text-primary)]">
                  By subject
                </h3>
                {summary.subjects.length === 0 ? (
                  <p className="text-xs text-[var(--color-text-muted)]">
                    No completed attempts in this window.
                  </p>
                ) : (
                  <div className="overflow-hidden rounded-[4px] border border-[var(--color-border-hairline)]">
                    <table className="w-full text-left text-xs">
                      <thead>
                        <tr className="border-b border-[var(--color-border-hairline)] text-[10px] uppercase tracking-[0.1em] text-[var(--color-text-muted)]">
                          <th className="px-3 py-2 font-medium">Subject</th>
                          <th className="px-3 py-2 text-right font-medium">Attempts</th>
                          <th className="px-3 py-2 text-right font-medium">Accuracy</th>
                          <th className="px-3 py-2 text-right font-medium">Avg</th>
                          <th className="px-3 py-2 text-right font-medium">Topics</th>
                        </tr>
                      </thead>
                      <tbody>
                        {summary.subjects.map((subject) => (
                          <tr
                            key={subject.subjectId}
                            className="border-b border-[var(--color-border-hairline)] last:border-b-0"
                          >
                            <td className="px-3 py-2 text-[var(--color-text-primary)]">
                              {subject.subjectName}
                            </td>
                            <td className="px-3 py-2 text-right font-mono-tabular text-[var(--color-text-secondary)]">
                              {subject.attemptCount}
                            </td>
                            <td className="px-3 py-2 text-right font-mono-tabular text-[var(--color-text-secondary)]">
                              {subject.accuracy}%
                            </td>
                            <td className="px-3 py-2 text-right font-mono-tabular text-[var(--color-text-secondary)]">
                              {subject.averageScorePercentage}%
                            </td>
                            <td className="px-3 py-2 text-right font-mono-tabular text-[var(--color-text-secondary)]">
                              {subject.masteredTopics}/{subject.totalTopics}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>

              <section className="space-y-2">
                <h3 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Error patterns
                </h3>
                {!summary.errorTaxonomy.hasSufficientData ? (
                  <p className="text-xs text-[var(--color-text-muted)]">
                    {summary.errorTaxonomy.totalTaggedMisses} tagged miss
                    {summary.errorTaxonomy.totalTaggedMisses === 1 ? "" : "es"} — at
                    least 5 are needed before patterns are meaningful.
                  </p>
                ) : (
                  <ul className="space-y-1.5">
                    {summary.errorTaxonomy.categories.map((category) => (
                      <li
                        key={category.category}
                        className="flex items-center justify-between gap-3 text-xs"
                      >
                        <span className="text-[var(--color-text-secondary)]">
                          {category.label}
                        </span>
                        <span className="font-mono-tabular text-[var(--color-text-muted)]">
                          {Math.round(category.share * 100)}% ·{" "}
                          {category.taggedMisses}
                        </span>
                      </li>
                    ))}
                  </ul>
                )}
              </section>

              <section className="space-y-2">
                <h3 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Recent attempts
                </h3>
                {summary.recentAttempts.length === 0 ? (
                  <p className="text-xs text-[var(--color-text-muted)]">
                    Nothing completed in this window.
                  </p>
                ) : (
                  <ul className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)]">
                    {summary.recentAttempts.map((attempt) => (
                      <li
                        key={attempt.attemptId}
                        className="flex items-center justify-between gap-3 px-3 py-2 text-xs"
                      >
                        <div className="min-w-0">
                          <p className="truncate text-[var(--color-text-primary)]">
                            {attempt.topicName ?? attempt.subjectName ?? "Mixed practice"}
                          </p>
                          <p className="font-mono-tabular text-[10px] uppercase tracking-[0.08em] text-[var(--color-text-muted)]">
                            {attempt.attemptType} · {formatUtcDate(attempt.completedAt)}
                          </p>
                        </div>
                        <div className="text-right">
                          <p
                            className={cn(
                              "font-mono-tabular text-sm font-medium",
                              attempt.passed
                                ? "text-[var(--color-status-pass)]"
                                : "text-[var(--color-status-fail)]"
                            )}
                          >
                            {formatPercent(attempt.percentage)}
                          </p>
                          <p className="font-mono-tabular text-[10px] text-[var(--color-text-muted)]">
                            {attempt.score}/{attempt.totalQuestions}
                          </p>
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </section>

              {summary.mocks.length > 0 ? (
                <section className="space-y-2">
                  <h3 className="text-sm font-medium text-[var(--color-text-primary)]">
                    UTME mocks
                  </h3>
                  <ul className="space-y-1.5">
                    {summary.mocks.map((mock) => (
                      <li
                        key={mock.attemptId}
                        className="flex items-center justify-between gap-3 text-xs"
                      >
                        <span className="text-[var(--color-text-secondary)]">
                          {formatUtcDate(mock.completedAt)}
                        </span>
                        <span className="font-mono-tabular text-[var(--color-text-muted)]">
                          {Math.round(mock.projectedScore)} / 400 ·{" "}
                          {mock.cutoffStatus}
                        </span>
                      </li>
                    ))}
                  </ul>
                </section>
              ) : null}
            </div>
          ) : null}
        </div>
      </BottomSheetMotion>
    </PageReveal>
  );
}

function StatusPill({ status }: { status: string }) {
  return (
    <span
      className={cn(
        "inline-flex shrink-0 items-center whitespace-nowrap rounded-[3px] border px-1.5 py-0.5 text-[10px] font-medium uppercase tracking-[0.08em]",
        STATUS_STYLES[status] ?? STATUS_STYLES.dormant
      )}
    >
      {statusLabel(status)}
    </span>
  );
}

function RosterTableRow({
  row,
  onOpen,
}: {
  row: AdminStudentRowDto;
  onOpen: () => void;
}) {
  return (
    <tr
      onClick={onOpen}
      className="cursor-pointer border-b border-[var(--color-border-hairline)] transition-colors last:border-b-0 hover:bg-[var(--color-surface-subtle)]"
    >
      <td className="px-4 py-2.5">
        <button
          type="button"
          onClick={onOpen}
          className="text-left text-[var(--color-text-primary)] hover:underline"
        >
          {row.email}
        </button>
      </td>
      <td className="px-4 py-2.5">
        <StatusPill status={row.status} />
      </td>
      <td className="px-4 py-2.5 font-mono-tabular text-xs text-[var(--color-text-secondary)]">
        {formatSeen(row.lastActiveAt)}
      </td>
      <td className="px-4 py-2.5 text-right font-mono-tabular text-xs text-[var(--color-text-secondary)]">
        {row.attemptCount}
      </td>
      <td className="px-4 py-2.5 text-right font-mono-tabular text-xs text-[var(--color-text-secondary)]">
        {formatMinutes(row.studyMinutes)}
      </td>
      <td className="px-4 py-2.5 text-right font-mono-tabular text-xs text-[var(--color-text-secondary)]">
        {row.attemptCount > 0 ? `${row.averageScorePercentage}%` : "—"}
      </td>
      <td className="px-4 py-2.5 text-right font-mono-tabular text-xs text-[var(--color-text-secondary)]">
        {row.currentStreak}d
      </td>
    </tr>
  );
}

function RosterCard({
  row,
  onOpen,
}: {
  row: AdminStudentRowDto;
  onOpen: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onOpen}
      className="w-full rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3.5 text-left"
    >
      <div className="flex items-start justify-between gap-2">
        <p className="min-w-0 truncate text-sm text-[var(--color-text-primary)]">
          {row.email}
        </p>
        <StatusPill status={row.status} />
      </div>
      <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
        <span>Seen {formatSeen(row.lastActiveAt)}</span>
        <span>{row.attemptCount} attempts</span>
        <span>{formatMinutes(row.studyMinutes)}</span>
      </div>
    </button>
  );
}
