"use client";

import { Suspense } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowRight,
  Flame,
  TreeStructure,
  WarningDiamond,
} from "@phosphor-icons/react";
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
import { cn, formatPercent } from "@/lib/utils";
import { Button, KineticLabel } from "@/components/ui/button";
import {
  EditorialHeader,
  FluidTabs,
  MasteryRing,
  MetricStrip,
} from "@/components/shared/atelier-ui";
import { AnimatedBar, PageReveal } from "@/components/shared/motion";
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
        <SkeletonBlock className="h-14 w-64" />
        <SkeletonBlock className="h-44 w-full" />
        <SkeletonBlock className="h-24 w-full" />
        <SkeletonBlock className="h-72 w-full" />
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
  const masteredTopicsCount = data.masteries.filter((m) => m.mastered).length;
  const totalMasteryTracked = data.masteries.length;

  const chartData =
    subjectId && data.topics.length > 0
      ? data.topics.slice(0, 8).map((t) => ({
          name:
            t.topicName.length > 18
              ? `${t.topicName.slice(0, 17)}…`
              : t.topicName,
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
  const nextStudyAction = data.topStudyActions[0] ?? null;

  const subjectTabs = [
    { value: 0, label: "All subjects" },
    ...subjects.map((s) => ({
      value: s.id,
      label: s.name,
    })),
  ];

  return (
    <PageReveal className="space-y-8">
      <EditorialHeader
        eyebrow="01 / Study Overview"
        title="Exam readiness dossier"
        description="Track your 60% mastery line across UTME topics, clear weak prerequisite foundations, and eliminate repeat mark loss."
        actions={
          <>
            <Button asChild variant="secondary">
              <Link href="/mocks">UTME Mock</Link>
            </Button>
            <Button asChild>
              <Link href="/practice/new">
                <KineticLabel text="Start practice" hoverText="Configure drill →" />
              </Link>
            </Button>
          </>
        }
      />

      {/* Deep Emerald-Teal Focal Dossier Banner */}
      <section className="relative overflow-hidden rounded-[4px] bg-gradient-to-br from-[#0F766E] to-[#0B5A54] p-6 text-white sm:p-8">
        <svg
          aria-hidden="true"
          viewBox="0 0 400 220"
          className="pointer-events-none absolute -right-10 -top-10 h-64 w-64 text-white/10"
        >
          <circle
            cx="220"
            cy="110"
            r="96"
            fill="none"
            stroke="currentColor"
            strokeWidth="1"
            strokeDasharray="4 4"
          />
          <circle
            cx="220"
            cy="110"
            r="58"
            fill="none"
            stroke="currentColor"
            strokeWidth="1"
          />
          <line x1="220" y1="0" x2="220" y2="220" stroke="currentColor" strokeWidth="0.75" />
          <line x1="80" y1="110" x2="360" y2="110" stroke="currentColor" strokeWidth="0.75" />
        </svg>

        <div className="relative z-10 flex flex-col gap-6 lg:flex-row lg:items-center lg:justify-between">
          <div className="flex flex-col gap-5 sm:flex-row sm:items-center">
            <MasteryRing
              value={data.averageScore}
              size={104}
              strokeWidth={6}
              label={formatPercent(data.averageScore)}
              sublabel="Avg score"
              inverted
            />
            <div className="space-y-2">
              <p className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-white/75">
                {selectedSubject ? `${selectedSubject.name} focus` : "Overall UTME standing"}
              </p>
              <h2 className="font-display text-2xl font-medium tracking-tight text-white sm:text-3xl">
                {data.totalAttempts === 0
                  ? "Sit your first timed drill to calibrate mastery."
                  : data.averageScore >= 60
                    ? "Clearing the 60% mastery benchmark."
                    : "Build foundation mastery before timed mocks."}
              </h2>
              <p className="max-w-[54ch] text-sm leading-relaxed text-white/80">
                {nextStudyAction
                  ? `Next highest-yield topic: ${nextStudyAction.topicName} (${nextStudyAction.masteryScore}% mastery). ${nextStudyAction.teacherAdvice}`
                  : "Complete a 20-question topic drill to unlock personalized study actions, speed-accuracy quadrants, and prerequisite diagnostics."}
              </p>
            </div>
          </div>

          <div className="flex shrink-0 flex-wrap items-center gap-3">
            {nextStudyAction ? (
              <Link
                href={`/practice/new?topicId=${nextStudyAction.topicId}`}
                className="inline-flex h-11 items-center gap-2 rounded-[4px] bg-white px-5 text-sm font-medium text-[#0B5A54] transition-colors hover:bg-white/90"
              >
                <span>Drill {nextStudyAction.topicName}</span>
                <ArrowRight size={15} weight="regular" />
              </Link>
            ) : (
              <Link
                href="/practice/new"
                className="inline-flex h-11 items-center gap-2 rounded-[4px] bg-white px-5 text-sm font-medium text-[#0B5A54] transition-colors hover:bg-white/90"
              >
                <span>Begin first drill</span>
                <ArrowRight size={15} weight="regular" />
              </Link>
            )}
          </div>
        </div>
      </section>

      {/* Ruled Editorial Metric Strip */}
      <MetricStrip
        items={[
          {
            label: "Active streak",
            value: (
              <span className="inline-flex items-center gap-1.5">
                <Flame size={20} weight="regular" className="text-[var(--color-accent-ink)]" />
                {data.currentStreak}d
              </span>
            ),
            meta: `Best streak ${data.longestStreak}d`,
            tone: "accent",
          },
          {
            label: "Completed drills",
            value: data.totalAttempts,
            meta:
              totalMasteryTracked > 0
                ? `${masteredTopicsCount}/${totalMasteryTracked} topics ≥ 60%`
                : "No attempts yet",
          },
          {
            label: "Active mistakes",
            value: activeMistakes,
            meta: `${resolvedMistakes} resolved over 2 UTC days`,
            tone: activeMistakes > 0 ? "warn" : "pass",
          },
          {
            label: "Mastery threshold",
            value: "60%",
            meta:
              data.averageScore >= 60
                ? `+${Math.round(data.averageScore - 60)}% above line`
                : `${Math.max(0, Math.round(60 - data.averageScore))}% to clear`,
            tone: data.averageScore >= 60 ? "pass" : "default",
          },
        ]}
      />

      {/* Spring-Animated Subject Filter Bar + Optional Topic Selector */}
      {subjects.length > 0 ? (
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <FluidTabs
            items={subjectTabs}
            value={subjectId ?? 0}
            onChange={(val) => setFilters(val === 0 ? null : val, null)}
            layoutId="dashboard-subject-tabs"
            ariaLabel="Filter overview by subject"
          />

          {selectedSubject ? (
            <select
              aria-label="Filter dashboard by topic"
              value={topicId ?? ""}
              onChange={(e) => {
                const nextTopic = e.target.value ? Number(e.target.value) : null;
                setFilters(subjectId, nextTopic);
              }}
              className="h-10 rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3 text-sm text-[var(--color-text-primary)] sm:w-[240px]"
            >
              <option value="">All {selectedSubject.name} topics</option>
              {selectedSubject.topics.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name}
                </option>
              ))}
            </select>
          ) : null}
        </div>
      ) : null}

      {/* Main Editorial Grid: Accuracy Chart (7 cols) + Top Study Actions Ledger (5 cols) */}
      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
        <section className="space-y-4 lg:col-span-7">
          <div className="flex items-end justify-between border-b border-[var(--color-border-hairline)] pb-3">
            <div>
              <h2 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
                {selectedSubject
                  ? `${selectedSubject.name} topic accuracy`
                  : "Subject accuracy vs. 60% mastery"}
              </h2>
              <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                Teal bars meet or exceed the 60% UTME mastery line.
              </p>
            </div>
            <span className="font-mono-tabular text-[11px] uppercase tracking-wider text-[var(--color-text-muted)]">
              60% line
            </span>
          </div>

          {chartData.length === 0 ? (
            <EmptyState
              title="No completed drills in this view"
              description="Finish a practice set to plot your accuracy against the 60% mastery line."
              action={
                <Button asChild size="sm">
                  <Link href="/practice/new">Start practice</Link>
                </Button>
              }
            />
          ) : (
            <div className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-4 sm:p-5">
              <div className="h-[270px] w-full">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart
                    data={chartData}
                    margin={{ top: 12, right: 12, left: -18, bottom: 8 }}
                  >
                    <XAxis
                      dataKey="name"
                      tick={{ fontSize: 11, fill: "#667085" }}
                      axisLine={{ stroke: "rgba(13,17,23,0.12)" }}
                      tickLine={false}
                    />
                    <YAxis
                      domain={[0, 100]}
                      tick={{ fontSize: 11, fill: "#667085" }}
                      axisLine={false}
                      tickLine={false}
                      tickFormatter={(v) => `${v}%`}
                    />
                    <Tooltip
                      cursor={{ fill: "rgba(15,118,110,0.06)" }}
                      contentStyle={{
                        backgroundColor: "#FFFFFF",
                        border: "1px solid rgba(13,17,23,0.12)",
                        borderRadius: "4px",
                        fontSize: "12px",
                      }}
                      formatter={(value: number) => [`${value}%`, "Accuracy"]}
                    />
                    <ReferenceLine
                      y={60}
                      stroke="#0F766E"
                      strokeDasharray="4 4"
                      strokeWidth={1.5}
                    />
                    <Bar dataKey="score" radius={[2, 2, 0, 0]} maxBarSize={42}>
                      {chartData.map((entry, idx) => (
                        <Cell
                          key={`cell-${idx}`}
                          fill={entry.mastered ? "#0F766E" : "#B45309"}
                        />
                      ))}
                    </Bar>
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </div>
          )}
        </section>

        {/* Top Study Actions Hairline Ledger */}
        <section className="space-y-4 lg:col-span-5">
          <div className="flex items-end justify-between border-b border-[var(--color-border-hairline)] pb-3">
            <div>
              <h2 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
                Priority study ledger
              </h2>
              <p className="mt-0.5 text-xs text-[var(--color-text-secondary)]">
                Ranked by mastery gap and JAMB recurrence frequency.
              </p>
            </div>
            <Link
              href="/syllabus"
              className="text-xs font-medium text-[var(--color-accent-ink)] hover:underline"
            >
              Full syllabus →
            </Link>
          </div>

          {data.topStudyActions.length === 0 ? (
            <EmptyState
              title="No priority actions yet"
              description="Complete one practice drill and JamQuest will rank the exact topics that raise your score fastest."
            />
          ) : (
            <div className="divide-y divide-[var(--color-border-hairline)] border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
              {data.topStudyActions.slice(0, 5).map((action, idx) => (
                <Link
                  key={action.topicId}
                  href={`/practice/new?topicId=${action.topicId}`}
                  className="group flex items-start justify-between gap-4 px-4 py-3.5 transition-colors hover:bg-[var(--color-surface-canvas)]"
                >
                  <div className="min-w-0 space-y-1">
                    <div className="flex items-center gap-2.5">
                      <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                        {String(idx + 1).padStart(2, "0")}
                      </span>
                      <span className="truncate text-sm font-medium text-[var(--color-text-primary)] group-hover:text-[var(--color-accent-ink)]">
                        {action.topicName}
                      </span>
                    </div>
                    <p className="pl-6 text-xs leading-relaxed text-[var(--color-text-secondary)]">
                      {action.teacherAdvice}
                    </p>
                  </div>
                  <div className="flex shrink-0 flex-col items-end gap-1">
                    <span
                      className={cn(
                        "font-mono-tabular text-xs font-medium",
                        action.masteryScore >= 60
                          ? "text-[var(--color-accent-ink)]"
                          : "text-[var(--color-status-warn)]"
                      )}
                    >
                      {action.masteryScore}%
                    </span>
                    <ArrowRight
                      size={14}
                      weight="regular"
                      className="text-[var(--color-text-muted)] transition-transform group-hover:translate-x-0.5 group-hover:text-[var(--color-accent-ink)]"
                    />
                  </div>
                </Link>
              ))}
            </div>
          )}
        </section>
      </div>

      {/* Bottom Diagnostics: Weak Foundations + Error Taxonomy */}
      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
        {/* Weak Prerequisite Foundations */}
        <section className="space-y-4 lg:col-span-6">
          <div className="flex items-end justify-between border-b border-[var(--color-border-hairline)] pb-3">
            <div className="flex items-center gap-2">
              <TreeStructure
                size={18}
                weight="regular"
                className="text-[var(--color-accent-ink)]"
              />
              <h2 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
                Weak foundations
              </h2>
            </div>
            <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
              {weakFoundations.length} flagged
            </span>
          </div>

          {weakFoundations.length === 0 ? (
            <EmptyState
              title="No weak prerequisite foundations"
              description="When a topic stalls below 60% because of an earlier foundation topic, JamQuest surfaces the exact root prerequisite here."
            />
          ) : (
            <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
              {weakFoundations.slice(0, 4).map((wf) => (
                <div key={`${wf.topicId}-${wf.prerequisiteTopicId}`} className="space-y-2.5 p-4">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="flex items-center gap-2 text-sm">
                      <span className="font-medium text-[var(--color-text-primary)]">
                        {wf.prerequisiteTopicName}
                      </span>
                      <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                        → {wf.topicName}
                      </span>
                    </div>
                    <span className="font-mono-tabular text-xs font-medium text-[var(--color-status-fail)]">
                      {wf.prerequisiteBestScore}% foundation
                    </span>
                  </div>
                  <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
                    {wf.advice}
                  </p>
                  <div className="flex items-center gap-3 pt-0.5">
                    <Link
                      href={`/syllabus/topics/${wf.prerequisiteTopicId}`}
                      className="text-xs font-medium text-[var(--color-accent-ink)] hover:underline"
                    >
                      Read foundation notes
                    </Link>
                    <Link
                      href={`/practice/new?topicId=${wf.prerequisiteTopicId}`}
                      className="text-xs font-medium text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
                    >
                      Drill prerequisite →
                    </Link>
                  </div>
                </div>
              ))}
            </div>
          )}
        </section>

        {/* Error Taxonomy Mark-Loss Breakdown */}
        <section className="space-y-4 lg:col-span-6">
          <div className="flex items-end justify-between border-b border-[var(--color-border-hairline)] pb-3">
            <div className="flex items-center gap-2">
              <WarningDiamond
                size={18}
                weight="regular"
                className="text-[var(--color-accent-ink)]"
              />
              <h2 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
                Mark-loss taxonomy
              </h2>
            </div>
            <Link
              href="/mistakes"
              className="text-xs font-medium text-[var(--color-accent-ink)] hover:underline"
            >
              Mistake bank →
            </Link>
          </div>

          {!errorTaxonomy || !errorTaxonomy.hasSufficientData ? (
            <EmptyState
              title="Tag missed answers to diagnose patterns"
              description="After any attempt, tag whether you forgot a formula, misread the stem, or missed a concept to reveal your biggest mark-loss habit."
            />
          ) : (
            <div className="space-y-4 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5">
              {errorTaxonomy.topCategory ? (
                <div className="border-b border-[var(--color-border-hairline)] pb-3.5">
                  <p className="font-mono-tabular text-[11px] uppercase tracking-wider text-[var(--color-status-warn)]">
                    Primary mark-loss habit
                  </p>
                  <p className="mt-1 text-base font-medium text-[var(--color-text-primary)]">
                    {errorTaxonomy.topCategory.label} (
                    {Math.round(errorTaxonomy.topCategory.share * 100)}%)
                  </p>
                  <p className="mt-1 text-xs leading-relaxed text-[var(--color-text-secondary)]">
                    {errorTaxonomy.topCategory.advice}
                  </p>
                </div>
              ) : null}

              <div className="space-y-3">
                {errorTaxonomy.categories.map((cat) => (
                  <div key={cat.category} className="space-y-1.5">
                    <div className="flex items-center justify-between text-xs">
                      <span className="font-medium text-[var(--color-text-primary)]">
                        {cat.label}
                      </span>
                      <span className="font-mono-tabular text-[var(--color-text-muted)]">
                        {cat.taggedMisses} · {Math.round(cat.share * 100)}%
                      </span>
                    </div>
                    <AnimatedBar
                      percent={Math.round(cat.share * 100)}
                      className="bg-[var(--color-accent)]"
                    />
                  </div>
                ))}
              </div>
            </div>
          )}
        </section>
      </div>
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
