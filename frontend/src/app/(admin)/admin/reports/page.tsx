"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Check,
  CheckCircle,
  SpinnerGap,
  WarningCircle,
  X,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { ApiError } from "@/lib/api/client";
import { queryKeys } from "@/lib/query-keys";
import type { ResolveReportAction } from "@/types/api";
import { Button } from "@/components/ui/button";
import { PageReveal } from "@/components/shared/motion";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

const PAGE_SIZE = 20;

function formatUtcDate(iso: string): string {
  return (
    new Date(iso).toLocaleString("en-GB", {
      day: "2-digit",
      month: "short",
      year: "numeric",
      hour: "2-digit",
      minute: "2-digit",
      timeZone: "UTC",
    }) + " UTC"
  );
}

export default function AdminReportsPage() {
  const queryClient = useQueryClient();
  const [page, setPage] = useState(1);
  const [notice, setNotice] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const reportsQuery = useQuery({
    queryKey: queryKeys.adminReports(page, PAGE_SIZE),
    queryFn: () => adminApi.getOpenReports(page, PAGE_SIZE),
  });

  const resolveMutation = useMutation({
    mutationFn: ({
      reportId,
      action,
    }: {
      reportId: number;
      action: ResolveReportAction;
    }) => adminApi.resolveReport(reportId, action),
    onSuccess: (_data, variables) => {
      setActionError(null);
      setNotice(
        `Report #${variables.reportId} marked as ${variables.action}.`
      );
      queryClient.invalidateQueries({ queryKey: ["admin", "reports"] });
    },
    onError: (err) => {
      setNotice(null);
      setActionError(
        err instanceof ApiError ? err.detail : "Could not update report status."
      );
    },
  });

  const data = reportsQuery.data;
  const items = data?.items ?? [];

  return (
    <PageReveal className="space-y-6">
      <header className="flex flex-col gap-2 border-b border-[var(--color-border-hairline)] pb-5 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <p className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-accent-ink)]">
            Quality assurance
          </p>
          <h1 className="font-display mt-1 text-3xl font-medium tracking-tight text-[var(--color-text-primary)]">
            Open question reports
          </h1>
          <p className="mt-1.5 max-w-2xl text-sm text-[var(--color-text-secondary)]">
            Review student-flagged typos, wrong answer keys, or missing
            diagrams. Resolved items leave the open queue immediately.
          </p>
        </div>
        {data ? (
          <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
            {data.totalCount} open report{data.totalCount === 1 ? "" : "s"}
          </p>
        ) : null}
      </header>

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

      {reportsQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-28 w-full" />
          <SkeletonBlock className="h-28 w-full" />
          <SkeletonBlock className="h-28 w-full" />
        </div>
      ) : reportsQuery.isError ? (
        <ErrorState
          title="Could not load open reports"
          message={
            reportsQuery.error instanceof ApiError
              ? reportsQuery.error.detail
              : "Verify your admin session and retry."
          }
          onRetry={() => reportsQuery.refetch()}
        />
      ) : items.length === 0 ? (
        <EmptyState
          title="No open reports"
          description="Every student-flagged question has been reviewed or dismissed."
        />
      ) : (
        <>
          <div className="space-y-3">
            {items.map((report) => {
              const isUpdating =
                resolveMutation.isPending &&
                resolveMutation.variables?.reportId === report.id;

              return (
                <article
                  key={report.id}
                  className="flex flex-col gap-4 rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5 lg:flex-row lg:items-start lg:justify-between"
                >
                  <div className="min-w-0 flex-1 space-y-2">
                    <div className="flex flex-wrap items-center gap-2 text-xs">
                      <span className="font-mono-tabular rounded-[3px] bg-[var(--color-surface-subtle)] px-2 py-0.5 font-medium text-[var(--color-text-primary)]">
                        Report #{report.id}
                      </span>
                      <span className="font-mono-tabular text-[var(--color-text-muted)]">
                        Question #{report.questionId}
                      </span>
                      <span className="rounded-[3px] bg-[var(--color-status-warn-bg)] px-2 py-0.5 font-medium text-[var(--color-status-warn)]">
                        {report.reason}
                      </span>
                      <span className="font-mono-tabular text-[var(--color-text-muted)]">
                        {formatUtcDate(report.createdAt)}
                      </span>
                    </div>

                    <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
                      {report.questionText || "Question text unavailable."}
                    </p>

                    {report.description ? (
                      <p className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-3 py-2 text-xs text-[var(--color-text-secondary)]">
                        <span className="font-medium text-[var(--color-text-primary)]">
                          Student note:{" "}
                        </span>
                        {report.description}
                      </p>
                    ) : null}
                  </div>

                  <div className="flex shrink-0 items-center gap-2">
                    <Button
                      type="button"
                      size="sm"
                      disabled={isUpdating}
                      onClick={() =>
                        resolveMutation.mutate({
                          reportId: report.id,
                          action: "reviewed",
                        })
                      }
                    >
                      {isUpdating &&
                      resolveMutation.variables?.action === "reviewed" ? (
                        <SpinnerGap size={15} className="animate-spin" />
                      ) : (
                        <Check size={15} weight="regular" />
                      )}
                      <span>Mark reviewed</span>
                    </Button>
                    <Button
                      type="button"
                      variant="secondary"
                      size="sm"
                      disabled={isUpdating}
                      onClick={() =>
                        resolveMutation.mutate({
                          reportId: report.id,
                          action: "dismissed",
                        })
                      }
                    >
                      {isUpdating &&
                      resolveMutation.variables?.action === "dismissed" ? (
                        <SpinnerGap size={15} className="animate-spin" />
                      ) : (
                        <X size={15} weight="regular" />
                      )}
                      <span>Dismiss</span>
                    </Button>
                  </div>
                </article>
              );
            })}
          </div>

          {/* Pagination */}
          {data && data.totalPages > 1 ? (
            <div className="flex items-center justify-between border-t border-[var(--color-border-hairline)] pt-4 text-xs">
              <span className="font-mono-tabular text-[var(--color-text-muted)]">
                Page {data.page} of {data.totalPages}
              </span>
              <div className="flex gap-2">
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  Previous
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  disabled={page >= data.totalPages}
                  onClick={() => setPage((p) => Math.min(data.totalPages, p + 1))}
                >
                  Next
                </Button>
              </div>
            </div>
          ) : null}
        </>
      )}
    </PageReveal>
  );
}
