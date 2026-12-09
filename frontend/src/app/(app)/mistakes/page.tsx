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
import {
  EditorialHeader,
  FluidTabs,
  MetricStrip,
} from "@/components/shared/atelier-ui";
import { PageReveal } from "@/components/shared/motion";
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
    <PageReveal className="space-y-7">
      <EditorialHeader
        eyebrow="05 / Spaced Transfer Queue"
        title="Mistake bank"
        description="Missed questions stay active until you answer the original stem or a linked sibling correctly on two separate UTC calendar days."
      />

      {/* Ruled 3-Column Metric Strip */}
      <MetricStrip
        items={[
          {
            label: "Active queue",
            value: countsQuery.data?.activeCount ?? 0,
            meta: "Needs 2-day UTC pass",
            tone: (countsQuery.data?.activeCount ?? 0) > 0 ? "warn" : "pass",
          },
          {
            label: "Resolved",
            value: countsQuery.data?.resolvedCount ?? 0,
            meta: "Transfer verified",
            tone: "accent",
          },
          {
            label: "Relapses",
            value: countsQuery.data?.relapseCount ?? 0,
            meta: "Missed again after clear",
          },
        ]}
      />

      {/* Spring-Animated Status Tabs */}
      <FluidTabs
        items={STATUS_TABS.map((t) => ({
          value: t.value,
          label: t.label,
          count:
            t.value === "active"
              ? countsQuery.data?.activeCount
              : t.value === "resolved"
                ? countsQuery.data?.resolvedCount
                : undefined,
        }))}
        value={status}
        onChange={(next) => updateParams(next, 1)}
        layoutId="mistakes-status-tabs"
        ariaLabel="Filter mistake queue"
      />

      {/* Mistake Ledger */}
      {listQuery.isLoading ? (
        <div className="space-y-3">
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
        </div>
      ) : listQuery.isError ? (
        <ErrorState
          message="Could not load your mistake bank."
          onRetry={() => listQuery.refetch()}
        />
      ) : (listQuery.data?.items.length ?? 0) === 0 ? (
        <EmptyState
          title={
            status === "active"
              ? "Active mistake queue is clear"
              : "No entries in this view"
          }
          description={
            status === "active"
              ? "Every missed question has been resolved across two UTC days, or you have not missed any questions yet."
              : "Switch tabs or finish more practice drills to populate this record."
          }
          action={
            <Button asChild size="sm">
              <Link href="/practice/new">Start practice drill</Link>
            </Button>
          }
        />
      ) : (
        <>
          <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
            {listQuery.data!.items.map((item) => {
              const passes = Math.min(2, item.consecutiveCorrect);
              const isResolved = item.status.toLowerCase() === "resolved";

              return (
                <article
                  key={item.id}
                  className="flex flex-col gap-4 p-4 transition-colors hover:bg-[var(--color-surface-canvas)] sm:flex-row sm:items-start sm:justify-between sm:p-5"
                >
                  <div className="min-w-0 flex-1 space-y-2">
                    <div className="flex flex-wrap items-center gap-2 text-xs">
                      <span className="font-medium text-[var(--color-accent-ink)]">
                        {item.topicName}
                      </span>
                      <span className="text-[var(--color-text-muted)]">·</span>
                      <span className="font-mono-tabular text-[var(--color-text-muted)]">
                        Missed {item.timesMissed}×
                      </span>
                      {item.relapseCount > 0 ? (
                        <span className="rounded-[3px] bg-[var(--color-status-warn-bg)] px-1.5 py-0.5 font-mono-tabular text-[10px] font-medium text-[var(--color-status-warn)]">
                          {item.relapseCount} relapse{item.relapseCount === 1 ? "" : "s"}
                        </span>
                      ) : null}
                      <span className="font-mono-tabular text-[var(--color-text-muted)]">
                        · Last {formatUtcDate(item.lastMissedAt)}
                      </span>
                    </div>

                    <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
                      {item.questionText}
                    </p>

                    {/* 2-Day UTC Transfer Stepper */}
                    <div className="flex items-center gap-3 pt-1">
                      <div className="flex items-center gap-1.5">
                        {[1, 2].map((step) => {
                          const done = isResolved || passes >= step;
                          return (
                            <span
                              key={step}
                              className={cn(
                                "inline-flex h-5 w-5 items-center justify-center rounded-full border font-mono-tabular text-[10px]",
                                done
                                  ? "border-[var(--color-accent)] bg-[var(--color-accent)] text-white"
                                  : "border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] text-[var(--color-text-muted)]"
                              )}
                            >
                              {done ? <Check size={11} weight="bold" /> : step}
                            </span>
                          );
                        })}
                      </div>
                      <span className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                        {isResolved
                          ? "Resolved · 2/2 UTC days verified"
                          : `${passes}/2 separate UTC days passed`}
                      </span>
                    </div>
                  </div>

                  <div className="flex shrink-0 items-center gap-2">
                    <Button asChild variant="secondary" size="sm">
                      <Link href={`/practice/new?topicId=${item.topicId}`}>
                        <PlayCircle size={15} weight="regular" />
                        <span>Drill topic</span>
                      </Link>
                    </Button>
                  </div>
                </article>
              );
            })}
          </div>

          {listQuery.data && listQuery.data.totalPages > 1 ? (
            <div className="flex items-center justify-between pt-2 text-xs">
              <span className="font-mono-tabular text-[var(--color-text-muted)]">
                Page {listQuery.data.page} of {listQuery.data.totalPages}
              </span>
              <div className="flex gap-2">
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  disabled={page <= 1}
                  onClick={() => updateParams(status, Math.max(1, page - 1))}
                >
                  Previous
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  disabled={page >= listQuery.data.totalPages}
                  onClick={() => updateParams(status, page + 1)}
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

export default function MistakesPage() {
  return (
    <Suspense>
      <MistakeBankContent />
    </Suspense>
  );
}
