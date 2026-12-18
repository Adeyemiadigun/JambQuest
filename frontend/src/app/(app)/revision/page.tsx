"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, CaretDown } from "@phosphor-icons/react";
import { studyNotesApi } from "@/lib/api/learning";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import type { RevisionLibraryItemDto } from "@/types/api";
import { cn, formatUtcDate } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { EditorialHeader } from "@/components/shared/atelier-ui";
import { PageReveal } from "@/components/shared/motion";
import { StudyNoteArticle } from "@/components/shared/study-note-article";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

function StatusChip({ status }: { status: string }) {
  if (status === "processing") {
    return (
      <span className="shrink-0 rounded-[3px] bg-[var(--color-status-warn-bg)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-status-warn)]">
        Preparing…
      </span>
    );
  }
  if (status === "ready") {
    return (
      <span className="shrink-0 rounded-[3px] bg-[var(--color-accent-tint)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-accent-ink)]">
        Ready
      </span>
    );
  }
  if (status === "failed") {
    return (
      <span className="shrink-0 rounded-[3px] bg-[var(--color-status-fail-bg)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-status-fail)]">
        Failed
      </span>
    );
  }
  return (
    <span className="shrink-0 rounded-[3px] bg-[var(--color-surface-subtle)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-text-secondary)]">
      {status}
    </span>
  );
}

function itemMeta(item: RevisionLibraryItemDto) {
  const parts = [item.subjectName, item.topicName].filter(Boolean);
  const date = formatUtcDate(item.updatedAtUtc);
  return parts.length > 0 ? `${parts.join(" · ")} · ${date}` : date;
}

export default function RevisionPage() {
  const [expandedNoteId, setExpandedNoteId] = useState<number | null>(null);

  const libraryQuery = useQuery({
    queryKey: queryKeys.studyNoteLibrary,
    queryFn: () => studyNotesApi.getLibrary(),
    // The backend reconciles orphaned processing notes on read, so a
    // processing item here is genuinely still running: poll until it
    // leaves that state, then stop (also stop on error).
    refetchInterval: (query) => {
      if (query.state.status === "error" || query.state.error) return false;
      return query.state.data?.some(
        (item) => item.kind === "personal" && item.status === "processing"
      )
        ? 5000
        : false;
    },
  });

  const detailQuery = useQuery({
    queryKey: queryKeys.myStudyNote(expandedNoteId ?? 0),
    queryFn: () => studyNotesApi.getMineById(expandedNoteId as number),
    enabled: expandedNoteId !== null,
    // Mirror the library / Task 11 personal-note poll: a detail that is
    // still processing (e.g. under a stale `ready` library row) refetches
    // every 5s until it leaves that state; ready/failed stops polling,
    // and an error stops it immediately.
    refetchInterval: (query) => {
      if (query.state.status === "error" || query.state.error) return false;
      return query.state.data?.status === "processing" ? 5000 : false;
    },
  });

  const items = libraryQuery.data ?? [];
  const personalItems = items.filter((item) => item.kind === "personal");
  const savedItems = items.filter((item) => item.kind === "saved");
  const detailErrorDetail =
    detailQuery.error instanceof ApiError ? detailQuery.error.detail : null;

  function toggleExpanded(noteId: number | null) {
    if (noteId === null) return;
    setExpandedNoteId((current) => (current === noteId ? null : noteId));
  }

  return (
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="Revision library"
        title="My revision"
        description="Your generated personal notes and the shared topic notes you have saved, ready to revise from."
      />

      {libraryQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-16 w-full" />
          <SkeletonBlock className="h-16 w-full" />
          <SkeletonBlock className="h-16 w-full" />
        </div>
      ) : libraryQuery.isError ? (
        <ErrorState
          message="Could not load your revision library."
          onRetry={() => libraryQuery.refetch()}
        />
      ) : items.length === 0 ? (
        <EmptyState
          title="No revision notes yet"
          description="Save a topic study note or request your own version from a topic page and it will appear here."
          action={
            <Button asChild>
              <Link href="/syllabus">Browse syllabus</Link>
            </Button>
          }
        />
      ) : (
        <>
          <section className="space-y-3">
            <h2 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
              My generated notes
            </h2>
            {personalItems.length === 0 ? (
              <p className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-text-secondary)]">
                No personal versions yet. Open a topic note and choose “Make my
                version” to generate one.
              </p>
            ) : (
              <ul className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
                {personalItems.map((item) => {
                  const isExpanded = expandedNoteId !== null && item.noteId === expandedNoteId;
                  const expandable = item.status === "ready" && item.noteId !== null;
                  const rowContent = (
                    <>
                      <span className="min-w-0 flex-1 space-y-0.5">
                        <span className="block truncate text-sm font-medium text-[var(--color-text-primary)]">
                          {item.title}
                        </span>
                        <span className="block text-xs text-[var(--color-text-muted)]">
                          {itemMeta(item)}
                        </span>
                        {item.requestFocus ? (
                          <span className="block truncate text-xs text-[var(--color-text-muted)]">
                            Focus: {item.requestFocus}
                          </span>
                        ) : null}
                        {item.status === "failed" ? (
                          <span className="block text-xs leading-relaxed text-[var(--color-status-fail)]">
                            This version could not be generated. Request a new
                            version from the topic page.
                          </span>
                        ) : null}
                      </span>
                      <StatusChip status={item.status} />
                      {expandable ? (
                        <CaretDown
                          size={16}
                          weight="regular"
                          aria-hidden="true"
                          className={cn(
                            "shrink-0 text-[var(--color-text-muted)] transition-transform duration-150",
                            isExpanded ? "rotate-180" : null
                          )}
                        />
                      ) : null}
                    </>
                  );

                  return (
                    <li key={`${item.kind}-${item.noteId ?? item.topicId}-${item.updatedAtUtc}`}>
                      {expandable ? (
                        <button
                          type="button"
                          aria-expanded={isExpanded}
                          aria-controls={`personal-note-${item.noteId}`}
                          onClick={() => toggleExpanded(item.noteId)}
                          className="flex min-h-[44px] w-full items-center gap-3 px-4 py-3 text-left transition-colors hover:bg-[var(--color-surface-subtle)]"
                        >
                          {rowContent}
                        </button>
                      ) : (
                        <div className="flex min-h-[44px] items-center gap-3 px-4 py-3">
                          {rowContent}
                        </div>
                      )}

                      {isExpanded && item.status === "ready" ? (
                        <div
                          id={`personal-note-${item.noteId}`}
                          className="border-t border-[var(--color-border-hairline)] px-4 py-5"
                        >
                          {detailQuery.isLoading ? (
                            <div className="space-y-3">
                              <SkeletonBlock className="h-8 w-2/3" />
                              <SkeletonBlock className="h-32 w-full" />
                            </div>
                          ) : detailQuery.isError ? (
                            <ErrorState
                              message={
                                detailErrorDetail ??
                                "Could not load this note."
                              }
                              onRetry={() => detailQuery.refetch()}
                            />
                          ) : detailQuery.data?.status === "ready" ? (
                            <StudyNoteArticle note={detailQuery.data} />
                          ) : detailQuery.data ? (
                            <p className="text-sm leading-[1.75] text-[var(--color-text-secondary)]">
                              Preparing…
                            </p>
                          ) : null}
                        </div>
                      ) : null}
                    </li>
                  );
                })}
              </ul>
            )}
          </section>

          <section className="space-y-3">
            <h2 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
              Saved notes
            </h2>
            {savedItems.length === 0 ? (
              <p className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-text-secondary)]">
                No saved notes yet. Use “Save note” on a topic page to keep it
                here.
              </p>
            ) : (
              <ul className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
                {savedItems.map((item) => (
                  <li key={`${item.kind}-${item.topicId}-${item.updatedAtUtc}`}>
                    <Link
                      href={`/syllabus/topics/${item.topicId}`}
                      className="flex min-h-[44px] items-center gap-3 px-4 py-3 transition-colors hover:bg-[var(--color-surface-subtle)]"
                    >
                      <span className="min-w-0 flex-1 space-y-0.5">
                        <span className="block truncate text-sm font-medium text-[var(--color-text-primary)]">
                          {item.title}
                        </span>
                        <span className="block text-xs text-[var(--color-text-muted)]">
                          {itemMeta(item)}
                        </span>
                      </span>
                      <ArrowRight
                        size={16}
                        weight="regular"
                        aria-hidden="true"
                        className="shrink-0 text-[var(--color-text-muted)]"
                      />
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </>
      )}
    </PageReveal>
  );
}
