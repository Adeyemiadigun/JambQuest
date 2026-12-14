"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useParams, useSearchParams } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  PlayCircle,
  TreeStructure,
} from "@phosphor-icons/react";
import { prerequisitesApi, studyNotesApi } from "@/lib/api/learning";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { Button, KineticLabel } from "@/components/ui/button";
import { PageReveal } from "@/components/shared/motion";
import { StudyNoteArticle } from "@/components/shared/study-note-article";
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

  const queryClient = useQueryClient();

  const libraryQuery = useQuery({
    queryKey: queryKeys.studyNoteLibrary,
    queryFn: () => studyNotesApi.getLibrary(),
    enabled: Number.isFinite(topicId) && topicId > 0,
  });

  const isSaved =
    libraryQuery.data?.some((item) => item.kind === "saved" && item.topicId === topicId) ?? false;

  // The library is newest-first, so the first matching personal item is the
  // current personal version for this topic.
  const personalForTopic =
    libraryQuery.data?.find(
      (item) => item.kind === "personal" && item.topicId === topicId
    ) ?? null;
  const hasReadyPersonal = personalForTopic?.status === "ready";

  const saveMutation = useMutation({
    mutationFn: (shouldSave: boolean) =>
      shouldSave ? studyNotesApi.save(topicId) : studyNotesApi.unsave(topicId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.studyNoteLibrary });
    },
  });
  const saveErrorDetail =
    saveMutation.error instanceof ApiError ? saveMutation.error.detail : null;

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
            <div className="flex flex-wrap items-start gap-3">
              <Button asChild>
                <Link href={practiceHref}>Practice this topic</Link>
              </Button>
              <PersonalRequestControl
                topicId={topicId}
                initialNoteId={personalForTopic?.noteId ?? null}
                initialStatus={personalForTopic?.status ?? null}
              />
            </div>
          }
        />
      ) : noteQuery.isError || !noteQuery.data ? (
        <ErrorState
          message="Could not load study notes for this topic."
          onRetry={() => noteQuery.refetch()}
        />
      ) : (
        <>
          <StudyNoteArticle note={noteQuery.data} />

          <div className="space-y-2">
            <div className="flex flex-wrap items-start gap-3">
              {hasReadyPersonal ? null : (
                <Button
                  variant={isSaved ? "secondary" : "primary"}
                  onClick={() => saveMutation.mutate(!isSaved)}
                  disabled={saveMutation.isPending || libraryQuery.isLoading}
                >
                  {isSaved ? "Saved" : "Save note"}
                </Button>
              )}
              <PersonalRequestControl
                topicId={topicId}
                initialNoteId={personalForTopic?.noteId ?? null}
                initialStatus={personalForTopic?.status ?? null}
              />
            </div>
            {saveErrorDetail ? (
              <p
                role="alert"
                className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-status-fail)]"
              >
                {saveErrorDetail}
              </p>
            ) : null}
          </div>
        </>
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

/**
 * "Make my version" personal-request flow: idle → requesting → processing
 * (polls the personal note every 5s until it leaves `processing`) → ready
 * (link to the revision library) or failed. Request failures (e.g. the 24h
 * cooldown) and poll errors surface the API error detail; a poll error stops
 * polling and re-enables the request button. Only one status message renders
 * at a time so processing/failed/error text never stacks. The control also
 * initialises from the student's library entry for the topic (ready renders
 * the library link immediately, processing resumes polling, failed starts
 * idle) and offers an optional focus text that is sent with the request.
 */
function PersonalRequestControl({
  topicId,
  initialNoteId = null,
  initialStatus = null,
}: {
  topicId: number;
  initialNoteId?: number | null;
  initialStatus?: string | null;
}) {
  const [personalNoteId, setPersonalNoteId] = useState<number | null>(null);
  const [focusText, setFocusText] = useState("");
  const queryClient = useQueryClient();

  // The library query may resolve after this control mounts, so derive the
  // polling target from the props on every render instead of only seeding
  // state once: a processing library item resumes polling as soon as it
  // arrives. A ready library item needs no polling target (it renders the
  // ready branch directly), and a failed one starts idle.
  const effectivePersonalNoteId =
    personalNoteId ??
    (initialStatus === "processing" ? initialNoteId : null);

  const requestMutation = useMutation({
    mutationFn: (focus?: string) =>
      focus
        ? studyNotesApi.requestPersonal(topicId, focus)
        : studyNotesApi.requestPersonal(topicId),
    onSuccess: (note) => {
      setPersonalNoteId(note.id);
      // The backend returns the same still-processing note idempotently, so
      // a retry after a poll error reuses this query key; invalidating forces
      // a refetch (resuming polling) instead of leaving the errored query.
      void queryClient.invalidateQueries({ queryKey: queryKeys.myStudyNote(note.id) });
    },
  });

  const personalQuery = useQuery({
    queryKey: queryKeys.myStudyNote(effectivePersonalNoteId ?? 0),
    queryFn: () => studyNotesApi.getMineById(effectivePersonalNoteId as number),
    enabled: effectivePersonalNoteId !== null,
    refetchInterval: (query) => {
      if (query.state.status === "error" || query.state.error) return false;
      return query.state.data?.status === "processing" ? 5000 : false;
    },
  });

  const personalNote = personalQuery.data ?? requestMutation.data ?? null;
  // A processing library item counts as processing until its first poll
  // resolves, so the resumed poll shows the disabled "Preparing…" state
  // instead of flashing the request button.
  const isProcessingFromLibrary =
    personalNoteId === null &&
    initialStatus === "processing" &&
    effectivePersonalNoteId !== null;
  // A poll error supersedes retained (processing) data: the stored 202
  // response must not keep the button disabled after polling has failed.
  const isProcessing =
    !personalQuery.isError &&
    (personalNote?.status === "processing" ||
      (personalNote === null && isProcessingFromLibrary));
  const isReady = personalNote?.status === "ready" || initialStatus === "ready";
  const isFailed = personalNote?.status === "failed";
  const requestErrorDetail =
    requestMutation.error instanceof ApiError ? requestMutation.error.detail : null;
  const pollErrorDetail =
    personalQuery.error instanceof ApiError ? personalQuery.error.detail : null;

  // The focus text is retained while a request fails (so a retry can reuse
  // it) and cleared once the personal version is ready.
  useEffect(() => {
    if (isReady) setFocusText("");
  }, [isReady]);

  if (isReady) {
    return (
      <Button asChild>
        <Link href="/revision">View your version in the revision library</Link>
      </Button>
    );
  }

  return (
    <div className="space-y-2">
      {!isProcessing && !requestMutation.isPending ? (
        <div className="space-y-1.5">
          <label
            htmlFor="personal-version-focus"
            className="block text-sm font-medium text-[var(--color-text-primary)]"
          >
            What should your version focus on? (optional)
          </label>
          <textarea
            id="personal-version-focus"
            rows={3}
            maxLength={500}
            value={focusText}
            onChange={(event) => setFocusText(event.target.value)}
            placeholder="e.g. More practice on vernier calliper readings; less on SI units"
            className="w-72 max-w-full rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] p-3 text-sm text-[var(--color-text-primary)] placeholder:text-[var(--color-text-muted)]"
          />
          <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
            {focusText.length}/500
          </p>
        </div>
      ) : null}
      <Button
        variant="secondary"
        onClick={() => {
          const trimmedFocus = focusText.trim();
          requestMutation.mutate(trimmedFocus ? trimmedFocus : undefined);
        }}
        disabled={requestMutation.isPending || isProcessing}
      >
        {isProcessing
          ? "Preparing…"
          : requestMutation.isPending
            ? "Requesting…"
            : "Make my version"}
      </Button>

      {requestMutation.isPending ? null : requestErrorDetail ? (
        <p
          role="alert"
          className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-status-fail)]"
        >
          {requestErrorDetail}
        </p>
      ) : pollErrorDetail ? (
        <p
          role="alert"
          className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-status-fail)]"
        >
          {pollErrorDetail}
        </p>
      ) : isProcessing ? (
        <p
          role="status"
          className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-text-secondary)]"
        >
          Preparing your version — this can take a minute.
        </p>
      ) : isFailed ? (
        <p
          role="alert"
          className="max-w-[68ch] text-sm leading-[1.75] text-[var(--color-status-fail)]"
        >
          {personalNote.errorMessage ??
            "Your version could not be generated. Please try again later."}
        </p>
      ) : null}
    </div>
  );
}
