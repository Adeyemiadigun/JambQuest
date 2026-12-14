"use client";

import * as React from "react";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

/* === EDITORIAL PAGE HEADER === */
interface EditorialHeaderProps {
  eyebrow: string;
  title: string;
  description?: string;
  actions?: React.ReactNode;
  className?: string;
}

export function EditorialHeader({
  eyebrow,
  title,
  description,
  actions,
  className,
}: EditorialHeaderProps) {
  return (
    <header
      className={cn(
        "flex flex-col gap-4 border-b border-[var(--color-border-hairline)] pb-6 sm:flex-row sm:items-end sm:justify-between",
        className
      )}
    >
      <div className="space-y-1.5">
        <p className="font-mono-tabular text-[11px] font-medium uppercase tracking-[0.14em] text-[var(--color-accent-ink)]">
          {eyebrow}
        </p>
        <h1 className="font-display text-3xl font-medium tracking-[-0.02em] text-[var(--color-text-primary)] sm:text-[34px] sm:leading-[1.12]">
          {title}
        </h1>
        {description ? (
          <p className="max-w-[58ch] text-sm leading-relaxed text-[var(--color-text-secondary)]">
            {description}
          </p>
        ) : null}
      </div>
      {actions ? (
        <div className="flex flex-wrap items-center gap-2.5 sm:shrink-0">
          {actions}
        </div>
      ) : null}
    </header>
  );
}

/* === FLUID SPRING TABS (Watermelon Continuous Tabs / Kokonut Smooth Tab) === */
export interface FluidTabItem<T extends string | number> {
  value: T;
  label: string;
  count?: number | string;
}

interface FluidTabsProps<T extends string | number> {
  items: FluidTabItem<T>[];
  value: T;
  onChange: (value: T) => void;
  layoutId: string;
  ariaLabel: string;
  className?: string;
}

export function FluidTabs<T extends string | number>({
  items,
  value,
  onChange,
  layoutId,
  ariaLabel,
  className,
}: FluidTabsProps<T>) {
  return (
    <div
      role="tablist"
      aria-label={ariaLabel}
      className={cn(
        "no-scrollbar -mx-4 flex w-full min-w-0 max-w-full snap-x items-center gap-1 overflow-x-auto px-4 pb-1 sm:mx-0 sm:px-0",
        className
      )}
    >
      <div className="inline-flex items-center gap-1 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-subtle)] p-1">
        {items.map((item) => {
          const active = item.value === value;
          return (
            <button
              key={String(item.value)}
              type="button"
              role="tab"
              aria-selected={active}
              onClick={() => onChange(item.value)}
              className={cn(
                "relative inline-flex min-h-[38px] shrink-0 snap-start items-center gap-2 rounded-[3px] px-3.5 text-sm font-medium transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--color-accent)]",
                active
                  ? "text-[var(--color-text-primary)]"
                  : "text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]"
              )}
            >
              {active ? (
                <motion.span
                  layoutId={layoutId}
                  transition={{ type: "spring", stiffness: 460, damping: 34 }}
                  className="absolute inset-0 rounded-[3px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] shadow-[var(--shadow-subtle)]"
                />
              ) : null}
              <span className="relative z-10">{item.label}</span>
              {item.count !== undefined ? (
                <span
                  className={cn(
                    "relative z-10 font-mono-tabular text-[11px]",
                    active
                      ? "text-[var(--color-accent-ink)]"
                      : "text-[var(--color-text-muted)]"
                  )}
                >
                  {item.count}
                </span>
              ) : null}
            </button>
          );
        })}
      </div>
    </div>
  );
}

/* === MASTERY RING (Kokonut Activity Ring inspired, 60% UTME calibration) === */
interface MasteryRingProps {
  value: number; // 0-100
  size?: number;
  strokeWidth?: number;
  label?: string;
  sublabel?: string;
  inverted?: boolean;
  className?: string;
}

export function MasteryRing({
  value,
  size = 92,
  strokeWidth = 6,
  label,
  sublabel,
  inverted = false,
  className,
}: MasteryRingProps) {
  const clamped = Math.max(0, Math.min(100, Math.round(value)));
  const radius = (size - strokeWidth) / 2;
  const circumference = 2 * Math.PI * radius;
  const offset = circumference - (clamped / 100) * circumference;

  const trackColor = inverted
    ? "rgba(255, 255, 255, 0.16)"
    : "var(--color-surface-active)";
  const strokeColor = inverted
    ? "#FFFFFF"
    : clamped >= 60
      ? "var(--color-accent)"
      : "var(--color-status-warn)";

  return (
    <div
      className={cn("relative inline-flex items-center justify-center", className)}
      style={{ width: size, height: size }}
    >
      <svg
        width={size}
        height={size}
        viewBox={`0 0 ${size} ${size}`}
        className="-rotate-90"
        aria-hidden="true"
      >
        <circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          fill="none"
          stroke={trackColor}
          strokeWidth={strokeWidth}
        />
        <motion.circle
          cx={size / 2}
          cy={size / 2}
          r={radius}
          fill="none"
          stroke={strokeColor}
          strokeWidth={strokeWidth}
          strokeLinecap="butt"
          strokeDasharray={circumference}
          initial={{ strokeDashoffset: circumference }}
          animate={{ strokeDashoffset: offset }}
          transition={{ duration: 0.75, ease: [0.22, 1, 0.36, 1] }}
        />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center text-center">
        <span
          className={cn(
            "font-mono-tabular text-lg font-semibold leading-none",
            inverted ? "text-white" : "text-[var(--color-text-primary)]"
          )}
        >
          {label ?? `${clamped}%`}
        </span>
        {sublabel ? (
          <span
            className={cn(
              "mt-1 font-mono-tabular text-[10px] uppercase tracking-wider",
              inverted ? "text-white/70" : "text-[var(--color-text-muted)]"
            )}
          >
            {sublabel}
          </span>
        ) : null}
      </div>
    </div>
  );
}

/* === RULED METRIC STRIP (Zero floating card slop) === */
export interface MetricStripItem {
  label: string;
  value: React.ReactNode;
  meta?: string;
  tone?: "default" | "accent" | "warn" | "pass";
}

export function MetricStrip({
  items,
  className,
}: {
  items: MetricStripItem[];
  className?: string;
}) {
  return (
    <section
      className={cn(
        "grid grid-cols-2 border-y border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] sm:grid-cols-4",
        items.length === 3 && "grid-cols-3 sm:grid-cols-3",
        className
      )}
    >
      {items.map((item, idx) => (
        <div
          key={item.label}
          className={cn(
            "flex flex-col justify-between px-4 py-4 sm:px-5 sm:py-5",
            idx > 0 && "border-l border-[var(--color-border-hairline)]",
            items.length === 4 &&
              idx >= 2 &&
              "border-t border-[var(--color-border-hairline)] sm:border-t-0",
            items.length === 4 && idx === 2 && "border-l-0 sm:border-l"
          )}
        >
          <p className="font-mono-tabular text-[11px] uppercase tracking-wider text-[var(--color-text-muted)]">
            {item.label}
          </p>
          <p
            className={cn(
              "mt-2 font-mono-tabular text-2xl font-medium tracking-tight sm:text-[26px]",
              item.tone === "accent"
                ? "text-[var(--color-accent-ink)]"
                : item.tone === "warn"
                  ? "text-[var(--color-status-warn)]"
                  : item.tone === "pass"
                    ? "text-[var(--color-status-pass)]"
                    : "text-[var(--color-text-primary)]"
            )}
          >
            {item.value}
          </p>
          {item.meta ? (
            <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
              {item.meta}
            </p>
          ) : null}
        </div>
      ))}
    </section>
  );
}

/* === HOLD TO CONFIRM BUTTON (Kokonut Hold Button inspired) === */
interface HoldConfirmButtonProps {
  label: string;
  holdingLabel?: string;
  confirmDurationMs?: number;
  disabled?: boolean;
  onConfirm: () => void;
  className?: string;
}

export function HoldConfirmButton({
  label,
  holdingLabel = "Keep holding to confirm...",
  confirmDurationMs = 1100,
  disabled = false,
  onConfirm,
  className,
}: HoldConfirmButtonProps) {
  const [holding, setHolding] = React.useState(false);
  const timerRef = React.useRef<number | null>(null);

  function cancelHold() {
    if (timerRef.current !== null) {
      window.clearTimeout(timerRef.current);
      timerRef.current = null;
    }
    setHolding(false);
  }

  function startHold() {
    if (disabled) return;
    setHolding(true);
    timerRef.current = window.setTimeout(() => {
      timerRef.current = null;
      setHolding(false);
      onConfirm();
    }, confirmDurationMs);
  }

  React.useEffect(() => {
    return () => {
      if (timerRef.current !== null) {
        window.clearTimeout(timerRef.current);
      }
    };
  }, []);

  return (
    <button
      type="button"
      disabled={disabled}
      onPointerDown={startHold}
      onPointerUp={cancelHold}
      onPointerLeave={cancelHold}
      onPointerCancel={cancelHold}
      onKeyDown={(e) => {
        if (e.key === " " || e.key === "Enter") {
          e.preventDefault();
          if (!holding) startHold();
        }
      }}
      onKeyUp={(e) => {
        if (e.key === " " || e.key === "Enter") {
          cancelHold();
        }
      }}
      className={cn(
        "relative inline-flex h-11 select-none items-center justify-center overflow-hidden rounded-[4px] border border-[var(--color-status-fail)]/35 bg-[var(--color-surface-elevated)] px-4 text-sm font-medium text-[var(--color-status-fail)] transition-colors hover:bg-[var(--color-status-fail-bg)] disabled:pointer-events-none disabled:opacity-50",
        className
      )}
    >
      <span
        aria-hidden="true"
        className="pointer-events-none absolute inset-y-0 left-0 bg-[var(--color-status-fail)]/15 transition-[width] ease-linear"
        style={{
          width: holding ? "100%" : "0%",
          transitionDuration: holding ? `${confirmDurationMs}ms` : "140ms",
        }}
      />
      <span className="relative z-10">
        {holding ? holdingLabel : label}
      </span>
    </button>
  );
}
