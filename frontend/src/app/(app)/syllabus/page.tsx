"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, BookOpenText, PlayCircle } from "@phosphor-icons/react";
import { syllabusApi } from "@/lib/api/syllabus";
import { attemptsApi } from "@/lib/api/attempts";
import { queryKeys } from "@/lib/query-keys";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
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
      return subjects.find((s) => s.id === selectedSubjectId) ?? subjects[0] ?? null;
    }
    return subjects[0] ?? null;
  }, [subjects, selectedSubjectId]);

  const masteryByTopicId = useMemo(() => {
    const map = new Map<number, { bestScore: number; attempts: number; mastered: boolean }>();
    for (const item of dashboardQuery.data?.masteries ?? []) {
      map.set(item.topicId, item);
    }
    return map;
  }, [dashboardQuery.data?.masteries]);

  if (syllabusQuery.isLoading) {
    return (
      <div className="space-y-5">
        <SkeletonBlock className="h-9 w-44" />
        <div className="flex gap-2 overflow-hidden">
          <SkeletonBlock className="h-10 w-24 shrink-0" />
          <SkeletonBlock className="h-10 w-24 shrink-0" />
          <SkeletonBlock className="h-10 w-24 shrink-0" />
          <SkeletonBlock className="h-10 w-24 shrink-0" />
        </div>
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

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
        <div className="space-y-1">
          <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
            UTME syllabus
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Read topic notes and practice directly against the 60% mastery mark.
          </p>
        </div>
        <Button asChild className="w-full sm:w-auto">
          <Link href={`/practice/new?subjectId=${activeSubject.id}`}>
            Practice {activeSubject.name}
            <ArrowRight size={16} weight="regular" />
          </Link>
        </Button>
      </header>

      {/* Mobile-first horizontal scroll-snap subject pills */}
      <div
        role="tablist"
        aria-label="Subjects"
        className="-mx-4 flex snap-x gap-2 overflow-x-auto px-4 pb-1 sm:mx-0 sm:px-0"
      >
        {subjects.map((subject) => {
          const selected = subject.id === activeSubject.id;
          return (
            <button
              key={subject.id}
              type="button"
              role="tab"
              aria-selected={selected}
              onClick={() => setSelectedSubjectId(subject.id)}
              className={cn(
                "flex min-h-[44px] shrink-0 snap-start items-center gap-2 rounded-[var(--radius-control)] border px-3.5 text-sm transition-[background-color,border-color,color] duration-150",
                selected
                  ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                  : "border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)]"
              )}
            >
              <span>{subject.name}</span>
              <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                {subject.questionCount}
              </span>
            </button>
          );
        })}
      </div>

      {/* Subject Summary Strip */}
      <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-[var(--color-text-secondary)]">
        <span>
          <span className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
            {activeSubject.topics.length}
          </span>{" "}
          topics ·{" "}
          <span className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
            {activeSubject.questionCount}
          </span>{" "}
          bank questions
        </span>
        <span className="font-mono-tabular">
          {masteredCount} / {activeSubject.topics.length} mastered (≥ 60%)
        </span>
      </div>

      {/* Topic List */}
      <DoubleBezel innerClassName="divide-y divide-[var(--color-border-hairline)]">
        {activeSubject.topics.map((topic) => {
          const mastery = masteryByTopicId.get(topic.id);
          const bestScore = mastery?.bestScore ?? 0;
          const mastered = mastery?.mastered ?? false;

          return (
            <div
              key={topic.id}
              className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between sm:p-5"
            >
              <div className="min-w-0 flex-1 space-y-2">
                <div className="flex items-baseline justify-between gap-2">
                  <h2 className="truncate text-sm font-medium text-[var(--color-text-primary)] sm:text-base">
                    {topic.name}
                  </h2>
                  <span className="shrink-0 font-mono-tabular text-xs text-[var(--color-text-muted)]">
                    {topic.questionCount} Qs
                  </span>
                </div>

                <div className="flex items-center gap-3">
                  <div className="relative h-1.5 flex-1 rounded-full bg-[var(--color-surface-subtle)]">
                    <div
                      className={cn(
                        "h-1.5 rounded-full",
                        mastered
                          ? "bg-[var(--color-accent)]"
                          : "bg-[var(--color-text-muted)]"
                      )}
                      style={{ width: `${Math.min(100, bestScore)}%` }}
                    />
                    <span
                      aria-hidden="true"
                      className="absolute -top-1 left-[60%] h-3.5 w-px bg-[var(--color-text-primary)]/35"
                    />
                  </div>
                  <span className="w-12 text-right font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                    {mastery ? `${bestScore}%` : "New"}
                  </span>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-2 sm:flex sm:shrink-0 sm:items-center">
                <Button asChild variant="secondary" size="sm" className="min-h-[40px]">
                  <Link href={`/syllabus/topics/${topic.id}?subjectId=${activeSubject.id}`}>
                    <BookOpenText size={16} weight="regular" />
                    Notes
                  </Link>
                </Button>
                <Button asChild size="sm" className="min-h-[40px]">
                  <Link
                    href={`/practice/new?subjectId=${activeSubject.id}&topicId=${topic.id}`}
                  >
                    <PlayCircle size={16} weight="regular" />
                    Practice
                  </Link>
                </Button>
              </div>
            </div>
          );
        })}
      </DoubleBezel>
    </div>
  );
}
