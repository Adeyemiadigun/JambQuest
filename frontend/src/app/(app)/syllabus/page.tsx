"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { BookOpenText, PlayCircle } from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { attemptsApi } from "@/lib/api/attempts";
import { queryKeys } from "@/lib/query-keys";
import { cn, formatTopicName } from "@/lib/utils";
import { Button, KineticLabel } from "@/components/ui/button";
import {
  EditorialHeader,
  FluidTabs,
  MasteryRing,
} from "@/components/shared/atelier-ui";
import { AnimatedBar, PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

export default function SyllabusPage() {
  const syllabusQuery = useQuery({
    queryKey: queryKeys.syllabus,
    queryFn: () => syllabusApi.getSyllabus(),
    staleTime: 5 * 60_000,
  });

  const dashboardQuery = useQuery({
    queryKey: queryKeys.dashboard(null, null),
    queryFn: () => attemptsApi.getDashboard(),
  });

  const [selectedSubjectId, setSelectedSubjectId] = useState<number | null>(null);

  const subjects = syllabusQuery.data ?? [];
  const activeSubject = useMemo(() => {
    if (subjects.length === 0) return null;
    if (selectedSubjectId !== null) {
      return (
        subjects.find((s) => s.id === selectedSubjectId) ?? subjects[0] ?? null
      );
    }
    return subjects[0] ?? null;
  }, [subjects, selectedSubjectId]);

  const masteryByTopicId = useMemo(() => {
    const map = new Map<
      number,
      { bestScore: number; attempts: number; mastered: boolean }
    >();
    for (const item of dashboardQuery.data?.masteries ?? []) {
      map.set(item.topicId, item);
    }
    return map;
  }, [dashboardQuery.data?.masteries]);

  if (syllabusQuery.isLoading) {
    return (
      <div className="space-y-5">
        <SkeletonBlock className="h-14 w-56" />
        <SkeletonBlock className="h-12 w-full" />
        <SkeletonBlock className="h-72 w-full" />
      </div>
    );
  }

  if (syllabusQuery.isError) {
    return (
      <ErrorState
        message="Unable to load the UTME syllabus."
        onRetry={() => syllabusQuery.refetch()}
      />
    );
  }

  if (subjects.length === 0 || !activeSubject) {
    return (
      <EmptyState
        title="No syllabus subjects available"
        description="Subjects and topics will appear here once the question bank is populated."
      />
    );
  }

  const masteredCount = activeSubject.topics.filter(
    (topic) => masteryByTopicId.get(topic.id)?.mastered
  ).length;
  const masteryRatio =
    activeSubject.topics.length > 0
      ? Math.round((masteredCount / activeSubject.topics.length) * 100)
      : 0;

  return (
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="UTME Syllabus"
        title="Topic mastery ledger"
        description="Study concise topic notes, inspect prerequisite foundations, and drill each syllabus topic past the 60% mastery line."
        actions={
          <Button asChild>
            <Link href={`/practice/new?subjectId=${activeSubject.id}`}>
              <KineticLabel
                text={`Practice ${activeSubject.name}`}
                hoverText="Open configurator →"
              />
            </Link>
          </Button>
        }
      />

      {/* Spring-Animated Subject Tabs */}
      <FluidTabs
        items={subjects.map((s) => ({
          value: s.id,
          label: s.name,
          count: s.questionCount,
        }))}
        value={activeSubject.id}
        onChange={(id) => setSelectedSubjectId(id)}
        layoutId="syllabus-subject-tabs"
        ariaLabel="UTME subjects"
      />

      {/* Subject Calibration Dossier Strip */}
      <section className="flex flex-col gap-4 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-4">
          <MasteryRing
            value={masteryRatio}
            size={76}
            strokeWidth={5}
            label={`${masteredCount}/${activeSubject.topics.length}`}
            sublabel="Mastered"
          />
          <div className="space-y-1">
            <div className="flex items-center gap-2">
              <span className="rounded-[3px] bg-[var(--color-surface-subtle)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-text-secondary)]">
                {activeSubject.code}
              </span>
              <h2 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
                {activeSubject.name}
              </h2>
            </div>
            <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
              {activeSubject.topics.length} syllabus topics ·{" "}
              {activeSubject.questionCount.toLocaleString()} past questions
            </p>
          </div>
        </div>
        <div className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
          Mastery benchmark: <strong className="text-[var(--color-accent-ink)]">≥ 60%</strong>
        </div>
      </section>

      {/* Numbered Hairline Topic Ledger */}
      <section className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
        {activeSubject.topics.map((topic, index) => {
          const mastery = masteryByTopicId.get(topic.id);
          const bestScore = mastery?.bestScore ?? 0;
          const attempts = mastery?.attempts ?? 0;
          const mastered = mastery?.mastered ?? false;

          return (
            <div
              key={topic.id}
              className="flex flex-col gap-4 p-4 transition-colors hover:bg-[var(--color-surface-canvas)] sm:flex-row sm:items-center sm:justify-between sm:px-5 sm:py-4"
            >
              <div className="min-w-0 flex-1 space-y-2">
                <div className="flex items-baseline gap-3">
                  <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                    {String(index + 1).padStart(2, "0")}
                  </span>
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <Link
                        href={`/syllabus/topics/${topic.id}?subjectId=${activeSubject.id}`}
                        className="text-sm font-medium text-[var(--color-text-primary)] hover:text-[var(--color-accent-ink)]"
                      >
                        {formatTopicName(topic.name)}
                      </Link>
                      {mastered ? (
                        <span className="rounded-[3px] bg-[var(--color-accent-tint)] px-1.5 py-0.5 font-mono-tabular text-[10px] font-medium uppercase tracking-wider text-[var(--color-accent-ink)]">
                          Mastered
                        </span>
                      ) : null}
                      {topic.hasPublishedStudyNote ? (
                        <span className="rounded-[3px] bg-[var(--color-surface-subtle)] px-1.5 py-0.5 font-mono-tabular text-[10px] font-medium uppercase tracking-wider text-[var(--color-text-secondary)]">
                          Note
                        </span>
                      ) : null}
                    </div>
                    <p className="mt-0.5 font-mono-tabular text-xs text-[var(--color-text-muted)]">
                      {topic.questionCount} questions
                      {attempts > 0
                        ? ` · Best ${bestScore}% across ${attempts} attempt${attempts === 1 ? "" : "s"}`
                        : " · Not attempted yet"}
                    </p>
                  </div>
                </div>

                {/* 60% Calibrated Progress Track */}
                <div className="relative pl-7 sm:max-w-[340px]">
                  <div className="relative">
                    <AnimatedBar
                      percent={bestScore}
                      className={cn(
                        mastered
                          ? "bg-[var(--color-accent)]"
                          : bestScore > 0
                            ? "bg-[var(--color-status-warn)]"
                            : "bg-[var(--color-border-strong)]"
                      )}
                    />
                    <span
                      aria-hidden="true"
                      className="pointer-events-none absolute -top-1 bottom-[-4px] left-[60%] w-[1px] bg-[var(--color-text-primary)]/35"
                    />
                  </div>
                </div>
              </div>

              <div className="flex shrink-0 items-center gap-2 pl-7 sm:pl-0">
                <Button asChild variant="secondary" size="sm">
                  <Link
                    href={`/syllabus/topics/${topic.id}?subjectId=${activeSubject.id}`}
                  >
                    <BookOpenText size={15} weight="regular" />
                    <span>Notes</span>
                  </Link>
                </Button>
                <Button asChild size="sm">
                  <Link
                    href={`/practice/new?subjectId=${activeSubject.id}&topicId=${topic.id}`}
                  >
                    <PlayCircle size={15} weight="regular" />
                    <span>Drill</span>
                  </Link>
                </Button>
              </div>
            </div>
          );
        })}
      </section>
    </PageReveal>
  );
}
