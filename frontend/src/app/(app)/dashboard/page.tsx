"use client";

import { Suspense } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, TreeStructure } from "@phosphor-icons/react";
import {
  Bar,
  BarChart,
  Cell,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { attemptsApi } from "@/lib/api/attempts";
import { syllabusApi } from "@/lib/api/syllabus";
import { mistakesApi } from "@/lib/api/learning";
import { queryKeys } from "@/lib/query-keys";
import { formatPercent } from "@/lib/utils";
import { Button, ButtonIconWell } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import {
  PageReveal,
  StaggerGroup,
  StaggerItem,
} from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

function DashboardContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const subjectId = Number(searchParams.get("subjectId")) || null;
  const topicId = subjectId ? Number(searchParams.get("topicId")) || null : null;

  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const dashboardQuery = useQuery({
    queryKey: queryKeys.dashboard(subjectId, topicId),
    queryFn: () => attemptsApi.getDashboard(subjectId, topicId),
  });

  const mistakesQuery = useQuery({
    queryKey: queryKeys.mistakeCounts,
    queryFn: () => mistakesApi.counts(),
  });

  const subjects = syllabusQuery.data ?? [];
  const selectedSubject = subjects.find((s) => s.id === subjectId) ?? null;

  function setFilters(nextSubjectId: number | null, nextTopicId: number | null) {
    const params = new URLSearchParams();
    if (nextSubjectId) params.set("subjectId", String(nextSubjectId));
    if (nextSubjectId && nextTopicId) params.set("topicId", String(nextTopicId));
    const qs = params.toString();
    router.replace(qs ? `/dashboard?${qs}` : "/dashboard");
  }

  if (dashboardQuery.isLoading) {
    return (
      <div className="space-y-6">
        <SkeletonBlock className="h-9 w-48" />
        <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
          <SkeletonBlock className="h-24" />
          <SkeletonBlock className="h-24" />
          <SkeletonBlock className="h-24" />
          <SkeletonBlock className="h-24" />
        </div>
        <SkeletonBlock className="h-72" />
      </div>
    );
  }

  if (dashboardQuery.isError || !dashboardQuery.data) {
    return (
      <ErrorState
        message="Could not load your study overview."
        onRetry={() => dashboardQuery.refetch()}
      />
    );
  }

  const data = dashboardQuery.data;
  const activeMistakes = mistakesQuery.data?.activeCount ?? 0;
  const resolvedMistakes = mistakesQuery.data?.resolvedCount ?? 0;

  // Focal chart data: topic accuracy when a subject is selected, otherwise subject averages.
  const chartData =
    subjectId && data.topics.length > 0
      ? data.topics.slice(0, 8).map((t) => ({
          name: t.topicName.length > 18 ? `${t.topicName.slice(0, 17)}…` : t.topicName,
          fullName: t.topicName,
          score: Math.round(t.accuracy),
          mastered: t.mastered,
        }))
      : data.subjects.map((s) => ({
          name: s.subjectName,
          fullName: s.subjectName,
          score: Math.round(s.averageScore),
          mastered: s.averageScore >= 60,
        }));

  const weakFoundations = data.weakFoundations ?? [];
  const errorTaxonomy = data.errorTaxonomy;

  return (
    <PageReveal className="space-y-6">
      <header className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
        <div className="space-y-1">
          <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
            Study overview
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Topic mastery, weak foundations, and UTME mark-loss diagnostics.
          </p>
        </div>
        <div className="grid grid-cols-2 gap-2 sm:flex">
          <Button asChild variant="secondary">
            <Link href="/mocks">UTME Mock</Link>
          </Button>
          <Button asChild>
            <Link href="/practice/new">
              <span>New practice</span>
              <ButtonIconWell>
                <ArrowRight size={14} weight="regular" />
              </ButtonIconWell>
            </Link>
          </Button>
        </div>
      </header>

      {/* Mobile-First URL-Synced Subject / Topic Filter */}
      {subjects.length > 0 ? (
        <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-2 lg:max-w-[540px]">
          <select
            aria-label="Filter dashboard by subject"
            value={subjectId ?? ""}
            onChange={(e) => {
              const next = e.target.value ? Number(e.target.value) : null;
              setFilters(next, null);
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

          <select
            aria-label="Filter dashboard by topic"
            disabled={!selectedSubject}
            value={topicId ?? ""}
            onChange={(e) => {
              const next = e.target.value ? Number(e.target.value) : null;
              setFilters(subjectId, next);
            }}
            className="min-h-[44px] rounded-[var(--radius-control)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-base text-[var(--color-text-primary)] disabled:bg-[var(--color-surface-subtle)] disabled:text-[var(--color-text-muted)]"
          >
            <option value="">All topics</option>
            {selectedSubject?.topics.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name}
              </option>
            ))}
          </select>
        </div>
      ) : null}

      {/* 4 Compact Stat Cards (Numbers only — no decorative mini-charts) */}
      <StaggerGroup className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <StaggerItem className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Current streak</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-text-primary)]">
            {data.currentStreak}d
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            Longest: {data.longestStreak}d
          </p>
        </StaggerItem>

        <StaggerItem className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Attempts</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-text-primary)]">
            {data.totalAttempts}
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            Completed tests
          </p>
        </StaggerItem>

        <StaggerItem className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Average score</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-text-primary)]">
            {formatPercent(data.averageScore)}
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            60% mastery mark
          </p>
        </StaggerItem>

        <StaggerItem className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Active mistakes</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-text-primary)]">
            {activeMistakes}
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            {resolvedMistakes} resolved
          </p>
        </StaggerItem>
      </StaggerGroup>

      {data.totalAttempts === 0 ? (
        <EmptyState
          title="No completed attempts yet"
          description="Complete your first timed subject or topic drill to unlock mastery charts, weak-foundation prerequisites, and speed-accuracy advice."
          action={
            <Button asChild>
              <Link href="/practice/new">Start your first practice</Link>
            </Button>
          }
        />
      ) : (
        <>
          {/* Focal Chart (8 cols) + Top Study Actions (4 cols) */}
          <section className="grid grid-cols-1 gap-4 lg:grid-cols-12">
            <DoubleBezel className="lg:col-span-8" innerClassName="p-4 sm:p-5">
              <div className="mb-4 flex items-center justify-between gap-2">
                <div>
                  <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                    {selectedSubject
                      ? `${selectedSubject.name} topic accuracy`
                      : "Subject performance"}
                  </h2>
                  <p className="text-xs text-[var(--color-text-muted)]">
                    Dashed line marks the 60% UTME mastery threshold
                  </p>
                </div>
              </div>

              {chartData.length > 0 ? (
                <div className="h-64 w-full">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart
                      data={chartData}
                      layout="vertical"
                      margin={{ top: 4, right: 16, left: 4, bottom: 4 }}
                    >
                      <XAxis
                        type="number"
                        domain={[0, 100]}
                        tickFormatter={(v) => `${v}%`}
                        tick={{ fontSize: 11, fill: "#667085" }}
                        axisLine={false}
                        tickLine={false}
                      />
                      <YAxis
                        type="category"
                        dataKey="name"
                        width={118}
                        tick={{ fontSize: 12, fill: "#475467" }}
                        axisLine={false}
                        tickLine={false}
                      />
                      <Tooltip
                        formatter={(value) => [`${value}%`, "Accuracy"]}
                        contentStyle={{
                          borderRadius: 8,
                          border: "1px solid rgba(13,17,23,0.08)",
                          fontSize: 12,
                        }}
                      />
                      <ReferenceLine
                        x={60}
                        stroke="#0D1117"
                        strokeOpacity={0.35}
                        strokeDasharray="3 3"
                      />
                      <Bar dataKey="score" radius={[0, 4, 4, 0]} barSize={18}>
                        {chartData.map((entry) => (
                          <Cell
                            key={entry.fullName}
                            fill={entry.mastered ? "#0F766E" : "#98A2B3"}
                          />
                        ))}
                      </Bar>
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              ) : (
                <p className="py-10 text-sm text-[var(--color-text-secondary)]">
                  No scored topics under this filter yet.
                </p>
              )}
            </DoubleBezel>

            <DoubleBezel className="lg:col-span-4" innerClassName="p-4 sm:p-5">
              <h2 className="mb-4 text-sm font-medium text-[var(--color-text-primary)]">
                Top study actions
              </h2>
              {data.topStudyActions.length === 0 ? (
                <p className="text-sm text-[var(--color-text-secondary)]">
                  Complete more drills to rank your highest-priority topics.
                </p>
              ) : (
                <ul className="divide-y divide-[var(--color-border-hairline)]">
                  {data.topStudyActions.slice(0, 4).map((action) => (
                    <li key={action.topicId} className="py-3 first:pt-0 last:pb-0">
                      <div className="flex items-start justify-between gap-2">
                        <div className="space-y-1">
                          <Link
                            href={`/practice/new?topicId=${action.topicId}`}
                            className="text-sm font-medium text-[var(--color-text-primary)] hover:text-[var(--color-accent-ink)]"
                          >
                            {action.topicName}
                          </Link>
                          <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
                            {action.teacherAdvice}
                          </p>
                        </div>
                        <span className="shrink-0 font-mono-tabular text-xs text-[var(--color-text-muted)]">
                          {action.masteryScore}%
                        </span>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </DoubleBezel>
          </section>

          {/* Diagnostic Intelligence: Weak Foundations + Error Taxonomy & Skills */}
          <section className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <DoubleBezel innerClassName="p-4 sm:p-5">
              <div className="mb-3 flex items-center gap-2 text-sm font-medium text-[var(--color-text-primary)]">
                <TreeStructure
                  size={18}
                  weight="regular"
                  className="text-[var(--color-accent-ink)]"
                />
                <h2>Weak foundations</h2>
              </div>

              {weakFoundations.length === 0 ? (
                <p className="text-sm text-[var(--color-text-secondary)]">
                  No prerequisite blockers detected for your weak topics right
                  now.
                </p>
              ) : (
                <ul className="divide-y divide-[var(--color-border-hairline)]">
                  {weakFoundations.slice(0, 4).map((item) => (
                    <li
                      key={`${item.topicId}-${item.prerequisiteTopicId}`}
                      className="space-y-2 py-3 first:pt-0 last:pb-0"
                    >
                      <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
                        {item.advice}
                      </p>
                      <div className="flex items-center gap-3 text-xs">
                        <Link
                          href={`/syllabus/topics/${item.prerequisiteTopicId}`}
                          className="font-medium text-[var(--color-accent-ink)] hover:underline"
                        >
                          Read {item.prerequisiteTopicName} notes
                        </Link>
                        <Link
                          href={`/practice/new?topicId=${item.prerequisiteTopicId}`}
                          className="text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
                        >
                          Practice foundation
                        </Link>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </DoubleBezel>

            <DoubleBezel innerClassName="space-y-5 p-4 sm:p-5">
              <div className="space-y-2">
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Mark-loss error taxonomy
                </h2>

                {errorTaxonomy && errorTaxonomy.hasSufficientData ? (
                  <div className="space-y-3">
                    {errorTaxonomy.topCategory ? (
                      <div className="rounded-[var(--radius-control)] bg-[var(--color-accent-tint)] p-3 text-xs">
                        <p className="font-medium text-[var(--color-accent-ink)]">
                          Top mark-loser: {errorTaxonomy.topCategory.label} (
                          {formatPercent(errorTaxonomy.topCategory.share)})
                        </p>
                        <p className="mt-1 text-[var(--color-text-secondary)]">
                          {errorTaxonomy.topCategory.advice}
                        </p>
                      </div>
                    ) : null}

                    <div className="space-y-2">
                      {errorTaxonomy.categories.map((cat) => (
                        <div key={cat.category} className="space-y-1 text-xs">
                          <div className="flex items-center justify-between">
                            <span className="text-[var(--color-text-secondary)]">
                              {cat.label}
                            </span>
                            <span className="font-mono-tabular text-[var(--color-text-primary)]">
                              {cat.taggedMisses} · {formatPercent(cat.share)}
                            </span>
                          </div>
                          <div className="h-1.5 w-full rounded-full bg-[var(--color-surface-subtle)]">
                            <div
                              className="h-1.5 rounded-full bg-[var(--color-accent)]"
                              style={{ width: `${Math.min(100, cat.share)}%` }}
                            />
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                ) : (
                  <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
                    Tag at least 5 missed answers during post-attempt review to
                    unlock your #1 mark-loser report (
                    <span className="font-mono-tabular">
                      {errorTaxonomy?.totalTaggedMisses ?? 0} / 5
                    </span>{" "}
                    tagged).
                  </p>
                )}
              </div>

              {data.questionTypeMetrics.length > 0 ? (
                <div className="space-y-2 border-t border-[var(--color-border-hairline)] pt-4">
                  <h3 className="text-xs font-medium text-[var(--color-text-muted)]">
                    Skill-type accuracy
                  </h3>
                  <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
                    {data.questionTypeMetrics.map((metric) => (
                      <div
                        key={metric.skillType}
                        className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-2.5"
                      >
                        <p className="text-xs capitalize text-[var(--color-text-secondary)]">
                          {metric.skillType}
                        </p>
                        <p className="mt-0.5 font-mono-tabular text-base font-medium text-[var(--color-text-primary)]">
                          {formatPercent(metric.accuracy)}
                        </p>
                      </div>
                    ))}
                  </div>
                </div>
              ) : null}
            </DoubleBezel>
          </section>
        </>
      )}
    </PageReveal>
  );
}

export default function DashboardPage() {
  return (
    <Suspense>
      <DashboardContent />
    </Suspense>
  );
}
