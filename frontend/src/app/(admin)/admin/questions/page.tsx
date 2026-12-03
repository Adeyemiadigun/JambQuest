"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  CheckCircle,
  ImageSquare,
  MagnifyingGlass,
  SpinnerGap,
  Trash,
  UploadSimple,
  WarningCircle,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

export default function AdminQuestionsPage() {
  const queryClient = useQueryClient();
  const [examRefInput, setExamRefInput] = useState("");
  const [searchInput, setSearchInput] = useState("");
  const [submittedFilters, setSubmittedFilters] = useState<{
    examReference?: string;
    search?: string;
  } | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const lookupQuery = useQuery({
    queryKey: queryKeys.adminQuestionLookup({
      examReference: submittedFilters?.examReference,
      search: submittedFilters?.search,
      limit: 40,
    }),
    queryFn: () =>
      adminApi.lookupQuestions({
        examReference: submittedFilters?.examReference,
        search: submittedFilters?.search,
        limit: 40,
      }),
    enabled: Boolean(
      submittedFilters &&
        (submittedFilters.examReference || submittedFilters.search)
    ),
  });

  const attachImageMutation = useMutation({
    mutationFn: ({ questionId, file }: { questionId: number; file: File }) =>
      adminApi.attachQuestionImage(questionId, file),
    onSuccess: (_data, variables) => {
      setActionError(null);
      setNotice(`Diagram uploaded for question #${variables.questionId}.`);
      queryClient.invalidateQueries({ queryKey: ["admin", "questions", "lookup"] });
    },
    onError: (err) => {
      setNotice(null);
      setActionError(
        err instanceof ApiError ? err.detail : "Failed to upload diagram."
      );
    },
  });

  const detachImageMutation = useMutation({
    mutationFn: (questionId: number) => adminApi.detachQuestionImage(questionId),
    onSuccess: (_data, questionId) => {
      setActionError(null);
      setNotice(`Diagram detached from question #${questionId}.`);
      queryClient.invalidateQueries({ queryKey: ["admin", "questions", "lookup"] });
    },
    onError: (err) => {
      setNotice(null);
      setActionError(
        err instanceof ApiError ? err.detail : "Failed to detach diagram."
      );
    },
  });

  function handleSearch(e: React.FormEvent) {
    e.preventDefault();
    const examReference = examRefInput.trim() || undefined;
    const search = searchInput.trim() || undefined;
    if (!examReference && !search) {
      setActionError("Enter an exam reference or question text to search.");
      return;
    }
    setActionError(null);
    setSubmittedFilters({ examReference, search });
  }

  function handleDiagramFile(questionId: number, file: File | null) {
    if (!file) return;
    if (file.size > 5 * 1024 * 1024) {
      setActionError("Diagram image exceeds the 5 MB limit.");
      return;
    }
    attachImageMutation.mutate({ questionId, file });
  }

  return (
    <PageReveal className="space-y-6">
      <header className="border-b border-[var(--color-border-hairline)] pb-5">
        <p className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-accent-ink)]">
          Media & question lookup
        </p>
        <h1 className="font-display mt-1 text-3xl font-medium tracking-tight text-[var(--color-text-primary)]">
          Questions & diagrams
        </h1>
        <p className="mt-1.5 max-w-2xl text-sm text-[var(--color-text-secondary)]">
          Search questions by exam reference or text stem, then attach, replace,
          or detach Cloudinary diagram images (up to 5 MB).
        </p>
      </header>

      {/* Search Form */}
      <form
        onSubmit={handleSearch}
        className="grid grid-cols-1 gap-4 rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 sm:grid-cols-12 sm:items-end"
      >
        <div className="sm:col-span-4">
          <Input
            label="Exam reference"
            placeholder="e.g. JAMB 2021 Q14"
            value={examRefInput}
            onChange={(e) => setExamRefInput(e.target.value)}
          />
        </div>
        <div className="sm:col-span-5">
          <Input
            label="Question text contains"
            placeholder="e.g. projectile, circuit, osmosis"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
          />
        </div>
        <div className="sm:col-span-3">
          <Button type="submit" className="w-full" disabled={lookupQuery.isFetching}>
            <MagnifyingGlass size={16} weight="regular" />
            <span>{lookupQuery.isFetching ? "Searching..." : "Lookup"}</span>
          </Button>
        </div>
      </form>

      {notice ? (
        <div
          role="status"
          className="flex items-center justify-between gap-2 rounded-[var(--radius-control)] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] px-4 py-3 text-sm text-[var(--color-status-pass)]"
        >
          <span className="inline-flex items-center gap-2">
            <CheckCircle size={18} weight="regular" />
            <span>{notice}</span>
          </span>
          <button
            type="button"
            onClick={() => setNotice(null)}
            className="text-xs underline"
          >
            Dismiss
          </button>
        </div>
      ) : null}

      {actionError ? (
        <div
          role="alert"
          className="flex items-center gap-2 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-4 py-3 text-sm text-[var(--color-status-fail)]"
        >
          <WarningCircle size={18} weight="regular" className="shrink-0" />
          <span>{actionError}</span>
        </div>
      ) : null}

      {/* Results */}
      {!submittedFilters ? (
        <EmptyState
          title="Search the question bank"
          description="Enter an exam reference (like JAMB 2021) or a keyword from the question stem to inspect and attach diagrams."
        />
      ) : lookupQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-28 w-full" />
          <SkeletonBlock className="h-28 w-full" />
          <SkeletonBlock className="h-28 w-full" />
        </div>
      ) : lookupQuery.isError ? (
        <ErrorState
          title="Lookup failed"
          message={
            lookupQuery.error instanceof ApiError
              ? lookupQuery.error.detail
              : "Could not query questions."
          }
          onRetry={() => lookupQuery.refetch()}
        />
      ) : (lookupQuery.data?.length ?? 0) === 0 ? (
        <EmptyState
          title="No matching questions"
          description="Try broadening your search text or checking the exam reference format."
        />
      ) : (
        <div className="space-y-3">
          <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
            Showing {lookupQuery.data!.length} matching question
            {lookupQuery.data!.length === 1 ? "" : "s"}
          </p>
          {lookupQuery.data!.map((q) => {
            const isUploadingThis =
              attachImageMutation.isPending &&
              attachImageMutation.variables?.questionId === q.id;
            const isDetachingThis =
              detachImageMutation.isPending &&
              detachImageMutation.variables === q.id;

            return (
              <article
                key={q.id}
                className="flex flex-col gap-4 rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:flex-row lg:items-start lg:justify-between"
              >
                <div className="min-w-0 flex-1 space-y-2">
                  <div className="flex flex-wrap items-center gap-2 text-xs">
                    <span className="font-mono-tabular rounded-[3px] bg-[var(--color-surface-subtle)] px-2 py-0.5 font-medium text-[var(--color-text-primary)]">
                      #{q.id}
                    </span>
                    <span className="font-medium text-[var(--color-accent-ink)]">
                      {q.subject}
                    </span>
                    <span className="text-[var(--color-text-muted)]">·</span>
                    <span className="text-[var(--color-text-secondary)]">
                      {q.topic}
                    </span>
                    {q.examReference ? (
                      <>
                        <span className="text-[var(--color-text-muted)]">·</span>
                        <span className="font-mono-tabular text-[var(--color-text-muted)]">
                          {q.examReference}
                        </span>
                      </>
                    ) : null}
                    {q.hasDiagram ? (
                      <span className="rounded-[3px] bg-[var(--color-status-warn-bg)] px-1.5 py-0.5 text-[11px] font-medium text-[var(--color-status-warn)]">
                        Needs diagram
                      </span>
                    ) : null}
                  </div>

                  <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
                    {q.questionText}
                  </p>
                </div>

                {/* Diagram preview & actions */}
                <div className="flex shrink-0 flex-col gap-2 sm:flex-row sm:items-center lg:w-[280px] lg:flex-col lg:items-end">
                  {q.imageUrl ? (
                    <a
                      href={q.imageUrl}
                      target="_blank"
                      rel="noreferrer"
                      className="block overflow-hidden rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-1"
                    >
                      {/* eslint-disable-next-line @next/next/no-img-element */}
                      <img
                        src={q.imageUrl}
                        alt={`Diagram for question ${q.id}`}
                        className="h-24 w-44 object-contain"
                      />
                    </a>
                  ) : (
                    <div className="flex h-16 w-44 items-center justify-center gap-1.5 rounded-[4px] border border-dashed border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] text-xs text-[var(--color-text-muted)]">
                      <ImageSquare size={15} weight="regular" />
                      <span>No diagram</span>
                    </div>
                  )}

                  <div className="flex items-center gap-2">
                    <label className="inline-flex h-8 cursor-pointer items-center gap-1.5 rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-xs font-medium text-[var(--color-text-primary)] transition-colors hover:bg-[var(--color-surface-subtle)]">
                      {isUploadingThis ? (
                        <SpinnerGap size={14} className="animate-spin" />
                      ) : (
                        <UploadSimple size={14} weight="regular" />
                      )}
                      <span>{q.imageUrl ? "Replace" : "Attach"}</span>
                      <input
                        type="file"
                        accept="image/*"
                        disabled={isUploadingThis || isDetachingThis}
                        onChange={(e) => {
                          handleDiagramFile(q.id, e.target.files?.[0] ?? null);
                          e.target.value = "";
                        }}
                        className="sr-only"
                      />
                    </label>

                    {q.imageUrl ? (
                      <Button
                        type="button"
                        variant="ghost"
                        size="sm"
                        disabled={isUploadingThis || isDetachingThis}
                        onClick={() => detachImageMutation.mutate(q.id)}
                        className="h-8 px-2.5 text-xs text-[var(--color-status-fail)] hover:bg-[var(--color-status-fail-bg)]"
                      >
                        {isDetachingThis ? (
                          <SpinnerGap size={14} className="animate-spin" />
                        ) : (
                          <Trash size={14} weight="regular" />
                        )}
                        <span>Detach</span>
                      </Button>
                    ) : null}
                  </div>
                </div>
              </article>
            );
          })}
        </div>
      )}
    </PageReveal>
  );
}
