"use client";

import type { UtmeMockSummaryDto } from "@/types/api";
import { cn, formatPercent } from "@/lib/utils";
import { DoubleBezel } from "@/components/shared/surfaces";

const PROJECTION_DISCLAIMER =
  "Projected score is an estimate from mock performance, not an official JAMB UTME score.";

function cutoffBadge(status: string) {
  switch (status) {
    case "on_track":
      return {
        label: "On track",
        cls: "bg-[var(--color-status-pass-bg)] text-[var(--color-status-pass)]",
      };
    case "at_risk":
      return {
        label: "At risk",
        cls: "bg-[var(--color-status-warn-bg)] text-[var(--color-status-warn)]",
      };
    case "below_target":
      return {
        label: "Below target",
        cls: "bg-[var(--color-status-fail-bg)] text-[var(--color-status-fail)]",
      };
    default:
      return {
        label: "No cutoff set",
        cls: "bg-[var(--color-surface-subtle)] text-[var(--color-text-secondary)]",
      };
  }
}

export function MockSummaryPanel({ summary }: { summary: UtmeMockSummaryDto }) {
  const badge = cutoffBadge(summary.cutoffStatus);

  return (
    <DoubleBezel innerClassName="aurora-milestone-wash space-y-6 p-5 sm:p-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div className="space-y-1">
          <p className="text-xs text-[var(--color-text-muted)]">
            UTME projected score
          </p>
          <p className="font-display text-5xl font-medium leading-none text-[var(--color-text-primary)]">
            <span className="font-mono-tabular">
              {Math.round(summary.projectedScore)}
            </span>{" "}
            <span className="text-2xl text-[var(--color-text-muted)]">
              / 400
            </span>
          </p>
          <p className="max-w-[56ch] pt-1 text-xs text-[var(--color-text-muted)]">
            {PROJECTION_DISCLAIMER}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <span
            className={cn(
              "rounded-[var(--radius-keycap)] px-2.5 py-1 text-xs font-medium",
              badge.cls
            )}
          >
            {badge.label}
          </span>
          {summary.targetCutoff !== null ? (
            <span className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
              Target: {summary.targetCutoff} (
              {summary.gapToCutoff <= 0
                ? `+${Math.abs(Math.round(summary.gapToCutoff))}`
                : `-${Math.round(summary.gapToCutoff)}`}
              )
            </span>
          ) : null}
        </div>
      </div>

      {/* Subject Breakdown */}
      <div className="space-y-2 border-t border-[var(--color-border-hairline)] pt-5">
        <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
          Subject breakdown
        </h2>
        <div className="divide-y divide-[var(--color-border-hairline)] rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
          {summary.subjectBreakdown.map((subj) => (
            <div
              key={subj.subjectId}
              className="flex items-center justify-between gap-3 px-3.5 py-3 text-sm"
            >
              <div>
                <p className="font-medium text-[var(--color-text-primary)]">
                  {subj.subjectName}
                </p>
                <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                  {subj.correct} / {subj.total} · {formatPercent(subj.percentage)}
                </p>
              </div>
              <span className="font-mono-tabular text-sm font-medium text-[var(--color-accent-ink)]">
                +{subj.projectedContribution.toFixed(1)}
              </span>
            </div>
          ))}
        </div>
      </div>

      {/* Exam Fatigue Analysis (First 30 min vs Last 30 min) */}
      <div className="space-y-3 border-t border-[var(--color-border-hairline)] pt-5">
        <div className="flex items-center justify-between gap-2">
          <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
            Exam endurance & fatigue
          </h2>
          <span className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
            Level: {summary.fatigueLevel}
          </span>
        </div>

        {summary.first30Accuracy !== null && summary.last30Accuracy !== null ? (
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3.5">
              <div className="flex items-center justify-between text-xs">
                <span className="text-[var(--color-text-secondary)]">
                  First 30 minutes
                </span>
                <span className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
                  {formatPercent(summary.first30Accuracy)}
                </span>
              </div>
              <div className="mt-2 h-2 w-full rounded-full bg-[var(--color-surface-subtle)]">
                <div
                  className="h-2 rounded-full bg-[var(--color-accent)]"
                  style={{ width: `${Math.min(100, summary.first30Accuracy)}%` }}
                />
              </div>
            </div>

            <div className="rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3.5">
              <div className="flex items-center justify-between text-xs">
                <span className="text-[var(--color-text-secondary)]">
                  Last 30 minutes
                </span>
                <span className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
                  {formatPercent(summary.last30Accuracy)}
                </span>
              </div>
              <div className="mt-2 h-2 w-full rounded-full bg-[var(--color-surface-subtle)]">
                <div
                  className={cn(
                    "h-2 rounded-full",
                    summary.fatigueLevel === "severe" ||
                      summary.fatigueLevel === "moderate"
                      ? "bg-[var(--color-status-warn)]"
                      : "bg-[var(--color-accent)]"
                  )}
                  style={{ width: `${Math.min(100, summary.last30Accuracy)}%` }}
                />
              </div>
            </div>
          </div>
        ) : null}

        {summary.diagnosis ? (
          <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
            {summary.diagnosis}
          </p>
        ) : null}
      </div>
    </DoubleBezel>
  );
}
