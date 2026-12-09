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
import { Button, KineticLabel } from "@/components/ui/button";
import { PageReveal } from "@/components/shared/motion";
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
    <PageReveal className="mx-auto flex w-full max-w-[820px] flex-col gap-7">
      <div className="flex items-center justify-between gap-3 border-b border-[var(--color-border-hairline)] pb-4">
        <Link
          href="/syllabus"
          className="inline-flex min-h-[40px] items-center gap-1.5 text-sm text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
        >
          <ArrowLeft size={16} weight="regular" />
          Back to syllabus
        </Link>

        <Button asChild size="sm">
          <Link href={practiceHref}>
            <PlayCircle size={15} weight="regular" />
            <KineticLabel text="Practice topic" hoverText="Start drill →" />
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
        <article className="space-y-6">
          <header className="space-y-2">
            <p className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-[var(--color-accent-ink)]">
              Topic study dossier
            </p>
            <h1 className="font-display text-3xl font-medium tracking-tight text-[var(--color-text-primary)] sm:text-4xl">
              {noteQuery.data.title}
            </h1>
          </header>

          <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
            <section className="space-y-2.5 p-6">
              <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                01 / Concept summary
              </h2>
              <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.75] text-[var(--color-text-primary)] sm:text-base">
                {noteQuery.data.content}
              </p>
            </section>

            {noteQuery.data.keyConcepts ? (
              <section className="space-y-2.5 p-6">
                <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                  02 / Key concepts
                </h2>
                <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.75] text-[var(--color-text-secondary)]">
                  {noteQuery.data.keyConcepts}
                </p>
              </section>
            ) : null}

            {noteQuery.data.keyFormulas ? (
              <section className="space-y-2.5 p-6">
                <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-accent-ink)]">
                  03 / Key formulas
                </h2>
                <pre className="overflow-x-auto rounded-[4px] border-l-2 border-[var(--color-accent)] bg-[var(--color-surface-canvas)] p-4 font-mono-tabular text-xs leading-relaxed text-[var(--color-text-primary)] sm:text-sm">
                  {noteQuery.data.keyFormulas}
                </pre>
              </section>
            ) : null}

            {noteQuery.data.workedExample ? (
              <section className="space-y-2.5 p-6">
                <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
                  04 / Worked example
                </h2>
                <div className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4">
                  <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.75] text-[var(--color-text-secondary)]">
                    {noteQuery.data.workedExample}
                  </p>
                </div>
              </section>
            ) : null}

            {noteQuery.data.videoUrl ? (
              <section className="p-6">
                <a
                  href={noteQuery.data.videoUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="inline-flex min-h-[44px] items-center gap-2 rounded-[4px] border border-[var(--color-border-strong)] px-4 text-sm font-medium text-[var(--color-accent-ink)] transition-colors hover:bg-[var(--color-accent-tint)]"
                >
                  Watch walkthrough video
                  <ArrowSquareOut size={16} weight="regular" />
                </a>
              </section>
            ) : null}
          </div>
        </article>
      )}

      {prereqQuery.data && prereqQuery.data.length > 0 ? (
        <section className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5">
          <div className="mb-3 flex items-center gap-2 border-b border-[var(--color-border-hairline)] pb-3 text-sm font-medium text-[var(--color-text-primary)]">
            <TreeStructure
              size={18}
              weight="regular"
              className="text-[var(--color-accent-ink)]"
            />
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
                  Open notes →
                </Link>
              </li>
            ))}
          </ul>
        </section>
      ) : null}
    </PageReveal>
  );
}
