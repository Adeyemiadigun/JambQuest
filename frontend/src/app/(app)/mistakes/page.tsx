"use client";

import { Suspense } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { Check, PlayCircle } from "@phosphor-icons/react";
import { mistakesApi } from "@/lib/api/learning";
import { queryKeys } from "@/lib/query-keys";
import type { MistakeStatusFilter } from "@/types/api";
import { cn, formatUtcDate } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { DoubleBezel } from "@/components/shared/surfaces";
import { EmptyState, ErrorState, SkeletonBlock } from "@/components/shared/states";

const STATUS_TABS: { value: MistakeStatusFilter; label: string }[] = [
  { value: "active", label: "Active" },
  { value: "resolved", label: "Resolved" },
  { value: "all", label: "All" },
];

function MistakeBankContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const statusParam = searchParams.get("status") as MistakeStatusFilter | null;
  const status: MistakeStatusFilter =
    statusParam === "resolved" || statusParam === "all" ? statusParam : "active";
  const page = Math.max(1, Number(searchParams.get("page")) || 1);

  const countsQuery = useQuery({
    queryKey: queryKeys.mistakeCounts,
    queryFn: () => mistakesApi.counts(),
  });

  const listQuery = useQuery({
    queryKey: queryKeys.mistakes(status, page, 20),
    queryFn: () => mistakesApi.list(status, page, 20),
  });

  function updateParams(nextStatus: MistakeStatusFilter, nextPage: number) {
    router.replace(`/mistakes?status=${nextStatus}&page=${nextPage}`);
  }

  return (
    <div className="space-y-6">
      <header className="space-y-1">
        <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
          Mistake bank
        </h1>
        <p className="max-w-[60ch] text-sm text-[var(--color-text-secondary)]">
          Answer a missed question or linked sibling correctly on two separate
          UTC days to resolve it.
        </p>
      </header>

      {/* Summary Counts */}
      <section className="grid grid-cols-3 gap-3">
        <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3.5 sm:p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Active</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-text-primary)]">
            {countsQuery.data?.activeCount ?? 0}
          </p>
        </div>
        <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3.5 sm:p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Resolved</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-accent-ink)]">
            {countsQuery.data?.resolvedCount ?? 0}
          </p>
        </div>
        <div className="rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3.5 sm:p-4">
          <p className="text-xs text-[var(--color-text-muted)]">Relapses</p>
          <p className="mt-1 font-mono-tabular text-2xl font-medium text-[var(--color-status-warn)]">
            {countsQuery.data?.relapseCount ?? 0}
          </p>
        </div>
      </section>

      {/* Status Tabs */}
      <div role="tablist" aria-label="Mistake filter" className="flex gap-2">
        {STATUS_TABS.map((tab) => (
          <button
            key={tab.value}
            type="button"
            role="tab"
            aria-selected={status === tab.value}
            onClick={() => updateParams(tab.value, 1)}
            className={cn(
              "min-h-[40px] rounded-[var(--radius-control)] border px-4 text-sm font-medium",
              status === tab.value
                ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                : "border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]"
            )}
          >
            {tab.label}
          </button>
        ))}
      </div>

      {listQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-28 w-full" />
          <SkeletonBlock className="h-28 w-full" />
        </div>
      ) : listQuery.isError ? (
        <ErrorState
          message="Could not load your mistake bank."
          onRetry={() => listQuery.refetch()}
        />
      ) : !listQuery.data || listQuery.data.items.length === 0 ? (
        <EmptyState
          title={
            status === "active"
              ? "No active mistakes"
              : "No mistakes in this view"
          }
          description="Missed questions from completed attempts appear here automatically so you can prove transfer across separate days."
          action={
            <Button asChild>
              <Link href="/practice/new">Start practice</Link>
            </Button>
          }
        />
      ) : (
        <>
          <DoubleBezel innerClassName="divide-y divide-[var(--color-border-hairline)]">
            {listQuery.data.items.map((item) => (
              <div key={item.id} className="space-y-3 p-4 sm:p-5">
                <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
                  <span className="font-medium text-[var(--color-accent-ink)]">
                    {item.topicName}
                  </span>
                  <div className="flex items-center gap-2 font-mono-tabular text-[var(--color-text-muted)]">
                    <span>Missed {item.timesMissed}×</span>
                    {item.relapseCount > 0 ? (
                      <span className="text-[var(--color-status-warn)]">
                        · {item.relapseCount} relapse
                      </span>
                    ) : null}
                    <span>· {formatUtcDate(item.lastMissedAt)}</span>
                  </div>
                </div>

                <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
                  {item.questionText}
                </p>

                <div className="flex flex-col gap-3 pt-1 sm:flex-row sm:items-center sm:justify-between">
                  {/* 2-Day UTC Consecutive-Correct Transfer Progress */}
                  <div className="flex items-center gap-2 text-xs">
                    {[1, 2].map((step) => {
                      const done = item.consecutiveCorrect >= step;
                      return (
                        <span
                          key={step}
                          className={cn(
                            "inline-flex items-center gap-1 rounded-[var(--radius-keycap)] border px-2 py-1 font-mono-tabular",
                            done
                              ? "border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                              : "border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] text-[var(--color-text-muted)]"
                          )}
                        >
                          {done ? <Check size={12} weight="regular" /> : null}
                          Day {step}
                        </span>
                      );
                    })}
                    <span className="font-mono-tabular text-[var(--color-text-muted)]">
                      {item.consecutiveCorrect} / 2
                    </span>
                  </div>

                  <Button
                    asChild
                    variant="secondary"
                    size="sm"
                    className="w-full sm:w-auto"
                  >
                    <Link href={`/practice/new?topicId=${item.topicId}`}>
                      <PlayCircle size={16} weight="regular" />
                      Practice topic
                    </Link>
                  </Button>
                </div>
              </div>
            ))}
          </DoubleBezel>

          {listQuery.data.totalPages > 1 ? (
            <div className="flex items-center justify-between">
              <Button
                variant="secondary"
                size="sm"
                disabled={page <= 1}
                onClick={() => updateParams(status, page - 1)}
              >
                Previous
              </Button>
              <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                Page {page} of {listQuery.data.totalPages}
              </span>
              <Button
                variant="secondary"
                size="sm"
                disabled={page >= listQuery.data.totalPages}
                onClick={() => updateParams(status, page + 1)}
              >
                Next
              </Button>
            </div>
          ) : null}
        </>
      )}
    </div>
  );
}

export default function MistakesPage() {
  return (
    <Suspense>
      <MistakeBankContent />
    </Suspense>
  );
}
