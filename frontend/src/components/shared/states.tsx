"use client";

import * as React from "react";
import { ArrowClockwise, WarningCircle } from "@phosphor-icons/react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export function EmptyState({
  title,
  description,
  action,
  className,
}: {
  title: string;
  description: string;
  action?: React.ReactNode;
  className?: string;
}) {
  return (
    <div
      role="status"
      className={cn(
        "flex flex-col items-start gap-3.5 rounded-[4px] border border-dashed border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] p-6 sm:p-8",
        className
      )}
    >
      <div className="space-y-1.5">
        <h3 className="font-display text-xl font-medium text-[var(--color-text-primary)]">
          {title}
        </h3>
        <p className="max-w-[54ch] text-sm leading-relaxed text-[var(--color-text-secondary)]">
          {description}
        </p>
      </div>
      {action ? <div className="pt-1">{action}</div> : null}
    </div>
  );
}

export function ErrorState({
  title = "Unable to load data",
  message,
  onRetry,
  className,
}: {
  title?: string;
  message: string;
  onRetry?: () => void;
  className?: string;
}) {
  return (
    <div
      role="alert"
      className={cn(
        "flex flex-col items-start gap-3 rounded-[4px] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] p-4 sm:p-5",
        className
      )}
    >
      <div className="flex items-start gap-2.5">
        <WarningCircle
          size={18}
          weight="regular"
          className="mt-0.5 shrink-0 text-[var(--color-status-fail)]"
        />
        <div className="space-y-1">
          <h3 className="text-sm font-medium text-[var(--color-status-fail)]">
            {title}
          </h3>
          <p className="text-sm text-[var(--color-text-secondary)]">{message}</p>
        </div>
      </div>
      {onRetry ? (
        <Button variant="secondary" size="sm" onClick={onRetry}>
          <ArrowClockwise size={16} weight="regular" />
          Retry
        </Button>
      ) : null}
    </div>
  );
}

export function SkeletonBlock({ className }: { className?: string }) {
  return (
    <div
      aria-hidden="true"
      className={cn(
        "animate-pulse rounded-[4px] bg-[var(--color-surface-subtle)]",
        className
      )}
    />
  );
}
