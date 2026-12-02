import * as React from "react";
import { cn } from "@/lib/utils";

interface DoubleBezelProps {
  children: React.ReactNode;
  className?: string;
  innerClassName?: string;
}

export function DoubleBezel({
  children,
  className,
  innerClassName,
}: DoubleBezelProps) {
  return (
    <div
      className={cn(
        "rounded-[var(--radius-shell)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-subtle)] p-1.5",
        className
      )}
    >
      <div
        className={cn(
          "rounded-[var(--radius-core)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] shadow-[var(--shadow-subtle)]",
          innerClassName
        )}
      >
        {children}
      </div>
    </div>
  );
}

export function SketchUnderline({
  children,
  className,
}: {
  children: React.ReactNode;
  className?: string;
}) {
  return (
    <span className={cn("relative inline-block", className)}>
      {children}
      <svg
        aria-hidden="true"
        viewBox="0 0 180 10"
        preserveAspectRatio="none"
        className="pointer-events-none absolute -bottom-1 left-0 h-2 w-full text-[var(--color-accent)]"
      >
        <path
          d="M2 7.5 C 48 2.5, 132 3.2, 178 6.8"
          fill="none"
          stroke="currentColor"
          strokeWidth="1.5"
          strokeLinecap="round"
        />
      </svg>
    </span>
  );
}
