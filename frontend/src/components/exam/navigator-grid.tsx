"use client";

import { Flag, X } from "@phosphor-icons/react";
import type { QuestionDto } from "@/types/api";
import { cn } from "@/lib/utils";

interface NavigatorGridProps {
  questions: QuestionDto[];
  answers: Record<number, number | null>;
  flaggedIds: number[];
  activeIndex: number;
  onSelectIndex: (index: number) => void;
  onCloseMobile?: () => void;
}

export function NavigatorGridContent({
  questions,
  answers,
  flaggedIds,
  activeIndex,
  onSelectIndex,
  onCloseMobile,
}: NavigatorGridProps) {
  const answeredCount = questions.filter((q) => answers[q.id] != null).length;

  return (
    <div className="flex h-full flex-col">
      <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
        <div>
          <p className="text-sm font-medium text-[var(--color-text-primary)]">
            Question navigator
          </p>
          <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
            {answeredCount} / {questions.length} answered · {flaggedIds.length}{" "}
            flagged
          </p>
        </div>
        {onCloseMobile ? (
          <button
            type="button"
            onClick={onCloseMobile}
            aria-label="Close navigator"
            className="inline-flex h-10 w-10 items-center justify-center rounded-[var(--radius-control)] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)]"
          >
            <X size={18} weight="regular" />
          </button>
        ) : null}
      </div>

      <div className="grid grid-cols-6 gap-2 overflow-y-auto py-4 sm:grid-cols-8 lg:grid-cols-5">
        {questions.map((q, index) => {
          const isCurrent = index === activeIndex;
          const isAnswered = answers[q.id] != null;
          const isFlagged = flaggedIds.includes(q.id);

          return (
            <button
              key={q.id}
              type="button"
              onClick={() => {
                onSelectIndex(index);
                onCloseMobile?.();
              }}
              aria-label={`Question ${index + 1}${isAnswered ? ", answered" : ""}${isFlagged ? ", flagged" : ""}`}
              aria-current={isCurrent ? "step" : undefined}
              className={cn(
                "relative flex h-11 items-center justify-center rounded-[var(--radius-keycap)] border font-mono-tabular text-xs font-medium transition-[background-color,border-color,color] duration-150",
                isAnswered
                  ? "border-[var(--color-accent)] bg-[var(--color-accent)] text-white"
                  : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-secondary)]",
                isCurrent && "ring-2 ring-[var(--color-text-primary)] ring-offset-1"
              )}
            >
              {index + 1}
              {isFlagged ? (
                <span
                  aria-hidden="true"
                  className="absolute right-0.5 top-0.5 h-2 w-2 rounded-full bg-[var(--color-status-warn)]"
                />
              ) : null}
            </button>
          );
        })}
      </div>

      <div className="mt-auto flex flex-wrap gap-3 border-t border-[var(--color-border-hairline)] pt-3 text-[11px] text-[var(--color-text-muted)]">
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded-[3px] bg-[var(--color-accent)]" />
          Answered
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3 w-3 rounded-[3px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)]" />
          Unanswered
        </span>
        <span className="inline-flex items-center gap-1.5">
          <Flag size={12} weight="regular" className="text-[var(--color-status-warn)]" />
          Flagged
        </span>
      </div>
    </div>
  );
}
