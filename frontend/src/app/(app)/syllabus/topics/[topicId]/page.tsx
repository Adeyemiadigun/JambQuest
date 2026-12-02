"use client";

import Link from "next/link";
import { useParams, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowLeft,
  ArrowSquareOut,
  PlayCircle,
  TreeStructure,
} from "@phosphor-icons/react";
import { prerequisitesApi, studyNotesApi } from "@/lib/api/learning";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

export default function TopicStudyNotePage() {
  const params = useParams<{ topicId: string }>();
  const searchParams = useSearchParams();
  const topicId = Number(params.topicId);
  const subjectId = searchParams.get("subjectId");

  const noteQuery = useQuery({
    queryKey: queryKeys.studyNote(topicId),
    queryFn: () => studyNotesApi.getByTopic(topicId),
    enabled: Number.isFinite(topicId) && topicId > 0,
  });

  const prereqQuery = useQuery({
    queryKey: queryKeys.topicPrerequisites(topicId),
    queryFn: () => prerequisitesApi.getForTopic(topicId),
    enabled: Number.isFinite(topicId) && topicId > 0,
  });

  const practiceHref = subjectId
    ? `/practice/new?subjectId=${subjectId}&topicId=${topicId}`
    : `/practice/new?topicId=${topicId}`;

  const isNotFound =
    noteQuery.isError &&
    noteQuery.error instanceof ApiError &&
    noteQuery.error.status === 404;

  return (
    <div className="mx-auto flex w-full max-w-[780px] flex-col gap-6">
      <div className="flex items-center justify-between gap-3">
        <Link
          href="/syllabus"
          className="inline-flex min-h-[40px] items-center gap-1.5 text-sm text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
        >
          <ArrowLeft size={16} weight="regular" />
          Back to syllabus
        </Link>

        <Button asChild size="sm" className="min-h-[40px]">
          <Link href={practiceHref}>
            <PlayCircle size={16} weight="regular" />
            Practice topic
          </Link>
        </Button>
      </div>

      {noteQuery.isLoading ? (
        <div className="space-y-4">
          <SkeletonBlock className="h-10 w-2/3" />
          <SkeletonBlock className="h-44 w-full" />
          <SkeletonBlock className="h-32 w-full" />
        </div>
      ) : isNotFound ? (
        <EmptyState
          title="No study note published for this topic yet"
          description="You can still practice questions in this topic and review step-by-step explanations after submitting."
          action={
            <Button asChild>
              <Link href={practiceHref}>Practice this topic</Link>
            </Button>
          }
        />
      ) : noteQuery.isError || !noteQuery.data ? (
        <ErrorState
          message="Could not load study notes for this topic."
          onRetry={() => noteQuery.refetch()}
        />
      ) : (
        <article className="space-y-5">
          <header className="space-y-1">
            <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)] sm:text-4xl">
              {noteQuery.data.title}
            </h1>
          </header>

          <DoubleBezel innerClassName="space-y-6 p-5 sm:p-6">
            <section className="space-y-2">
              <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                Concept summary
              </h2>
              <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.7] text-[var(--color-text-secondary)] sm:text-base">
                {noteQuery.data.content}
              </p>
            </section>

            {noteQuery.data.keyConcepts ? (
              <section className="space-y-2 border-t border-[var(--color-border-hairline)] pt-5">
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Key concepts
                </h2>
                <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.7] text-[var(--color-text-secondary)]">
                  {noteQuery.data.keyConcepts}
                </p>
              </section>
            ) : null}

            {noteQuery.data.keyFormulas ? (
              <section className="space-y-2 border-t border-[var(--color-border-hairline)] pt-5">
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Key formulas
                </h2>
                <pre className="drafting-grid overflow-x-auto rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4 font-mono-tabular text-xs leading-relaxed text-[var(--color-text-primary)] sm:text-sm">
                  {noteQuery.data.keyFormulas}
                </pre>
              </section>
            ) : null}

            {noteQuery.data.workedExample ? (
              <section className="space-y-2 border-t border-[var(--color-border-hairline)] pt-5">
                <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
                  Worked example
                </h2>
                <div className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4">
                  <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.7] text-[var(--color-text-secondary)]">
                    {noteQuery.data.workedExample}
                  </p>
                </div>
              </section>
            ) : null}

            {noteQuery.data.videoUrl ? (
              <section className="border-t border-[var(--color-border-hairline)] pt-5">
                <a
                  href={noteQuery.data.videoUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="inline-flex min-h-[44px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--color-border-strong)] px-4 text-sm font-medium text-[var(--color-accent-ink)] hover:bg-[var(--color-surface-subtle)]"
                >
                  Watch walkthrough video
                  <ArrowSquareOut size={16} weight="regular" />
                </a>
              </section>
            ) : null}
          </DoubleBezel>
        </article>
      )}

      {/* Foundation Prerequisites */}
      {prereqQuery.data && prereqQuery.data.length > 0 ? (
        <DoubleBezel innerClassName="p-5">
          <div className="mb-3 flex items-center gap-2 text-sm font-medium text-[var(--color-text-primary)]">
            <TreeStructure size={18} weight="regular" className="text-[var(--color-accent-ink)]" />
            <h2>Foundation prerequisites</h2>
          </div>
          <ul className="divide-y divide-[var(--color-border-hairline)]">
            {prereqQuery.data.map((item) => (
              <li
                key={item.prerequisiteTopicId}
                className="flex items-center justify-between gap-3 py-3 first:pt-0 last:pb-0"
              >
                <span className="text-sm text-[var(--color-text-primary)]">
                  {item.prerequisiteTopicName}
                </span>
                <Link
                  href={`/syllabus/topics/${item.prerequisiteTopicId}${subjectId ? `?subjectId=${subjectId}` : ""}`}
                  className="text-xs font-medium text-[var(--color-accent-ink)] hover:underline"
                >
                  Open notes
                </Link>
              </li>
            ))}
          </ul>
        </DoubleBezel>
      ) : null}
    </div>
  );
}
