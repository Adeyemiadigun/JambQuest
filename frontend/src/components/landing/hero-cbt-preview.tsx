"use client";

import { useEffect, useState } from "react";
import { motion, useReducedMotion } from "motion/react";
import { CheckCircle, Clock, Flag, XCircle } from "@phosphor-icons/react";
import { cn } from "@/lib/utils";
import { ATELIER_EASE } from "@/components/shared/motion";

const DEMO_OPTIONS = [
  { key: "A", text: "30 m", correct: false },
  { key: "B", text: "60 m", correct: true },
  { key: "C", text: "90 m", correct: false },
  { key: "D", text: "120 m", correct: false },
] as const;

export function HeroCbtPreview() {
  const reduce = useReducedMotion();
  const [selectedKey, setSelectedKey] = useState<string>("B");
  const [checked, setChecked] = useState(false);
  const [flagged, setFlagged] = useState(false);
  const [dwellSeconds, setDwellSeconds] = useState(34);
  const [diagramHoverKey, setDiagramHoverKey] = useState(0);

  useEffect(() => {
    if (checked) return;
    const id = window.setInterval(() => {
      setDwellSeconds((s) => (s < 59 ? s + 1 : 34));
    }, 1000);
    return () => window.clearInterval(id);
  }, [checked]);

  const selectedOption = DEMO_OPTIONS.find((o) => o.key === selectedKey);

  return (
    <div className="overflow-hidden rounded-[12px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] shadow-[0_20px_50px_rgba(13,17,23,0.06)]">
      {/* Top Utilitarian Exam Strip */}
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-4 py-3 text-xs sm:px-6">
        <div className="flex items-center gap-3">
          <span className="h-2 w-2 rounded-full bg-[var(--color-accent)]" />
          <span className="font-medium text-[var(--color-text-primary)]">
            Physics · Projectile Motion
          </span>
          <span className="font-mono-tabular text-[var(--color-text-muted)]">
            Q 14 / 40
          </span>
        </div>

        <div className="flex items-center gap-4 font-mono-tabular text-[var(--color-text-secondary)]">
          <span className="inline-flex items-center gap-1">
            <Clock size={14} weight="regular" />
            00:{String(dwellSeconds).padStart(2, "0")} dwell
          </span>
          <span className="font-medium text-[var(--color-accent-ink)]">
            01:42:18
          </span>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12">
        {/* Left: Open Exam Sheet (no nested cards) */}
        <div className="flex flex-col justify-between lg:col-span-8">
          <div className="flex flex-col gap-5 p-5 sm:flex-row sm:items-start sm:p-6">
            <p className="flex-1 text-base leading-[1.7] text-[var(--color-text-primary)]">
              A stone is projected horizontally from the top of a tower{" "}
              <span className="font-mono-tabular font-medium">45 m</span> high
              with a velocity of{" "}
              <span className="font-mono-tabular font-medium">20 m/s</span>.
              Taking{" "}
              <span className="font-mono-tabular font-medium">g = 10 m/s²</span>
              , calculate the horizontal distance from the foot of the tower
              where it hits the ground.
            </p>

            {/* Open Conceptual Trajectory Sketch (replays arc on hover/scroll) */}
            <div
              onMouseEnter={() => setDiagramHoverKey((k) => k + 1)}
              className="shrink-0 sm:w-44"
            >
              <svg
                viewBox="0 0 164 88"
                className="h-20 w-full"
                aria-label="Horizontal projectile trajectory sketch"
              >
                <line
                  x1="10"
                  y1="74"
                  x2="154"
                  y2="74"
                  stroke="#0D1117"
                  strokeOpacity="0.28"
                  strokeWidth="1.2"
                />
                <rect
                  x="16"
                  y="24"
                  width="18"
                  height="50"
                  fill="#F7F8FA"
                  stroke="#0D1117"
                  strokeOpacity="0.35"
                  strokeWidth="1.2"
                />
                <line
                  x1="34"
                  y1="24"
                  x2="66"
                  y2="24"
                  stroke="#0F766E"
                  strokeWidth="1.5"
                />
                <path
                  d="M62 21L67 24L62 27"
                  fill="none"
                  stroke="#0F766E"
                  strokeWidth="1.5"
                  strokeLinecap="round"
                />
                <motion.path
                  key={diagramHoverKey}
                  d="M34 24 Q 98 24 134 74"
                  fill="none"
                  stroke="#0F766E"
                  strokeWidth="1.75"
                  strokeDasharray="3.5 3"
                  initial={reduce ? false : { pathLength: 0 }}
                  whileInView={{ pathLength: 1 }}
                  viewport={{ once: false, amount: 0.4 }}
                  transition={{ duration: 0.75, ease: ATELIER_EASE }}
                />
                <circle cx="134" cy="74" r="3" fill="#0F766E" />
                <text x="40" y="16" fontSize="9" fontFamily="monospace" fill="#0F766E">
                  u = 20 m/s
                </text>
                <text x="38" y="54" fontSize="9" fontFamily="monospace" fill="#475467">
                  h = 45m
                </text>
                <text x="84" y="85" fontSize="9" fontFamily="monospace" fill="#0D1117">
                  R = ?
                </text>
              </svg>
            </div>
          </div>

          {/* Crisp Hairline Option Ledger (no 4 floating boxes) */}
          <div className="divide-y divide-[var(--color-border-hairline)] border-y border-[var(--color-border-hairline)]">
            {DEMO_OPTIONS.map((opt) => {
              const selected = selectedKey === opt.key;
              const showRight = checked && opt.correct;
              const showWrong = checked && selected && !opt.correct;

              return (
                <button
                  key={opt.key}
                  type="button"
                  onClick={() => {
                    setSelectedKey(opt.key);
                    setChecked(false);
                  }}
                  className={cn(
                    "relative flex min-h-[52px] w-full items-center justify-between gap-3 px-5 py-2.5 text-left text-sm transition-colors duration-150 sm:px-6",
                    showRight
                      ? "bg-[var(--color-status-pass-bg)]"
                      : showWrong
                        ? "bg-[var(--color-status-fail-bg)]"
                        : selected
                          ? "bg-[var(--color-accent-tint)]/80"
                          : "hover:bg-[var(--color-surface-canvas)]"
                  )}
                >
                  {selected ? (
                    <motion.span
                      layoutId="hero-active-option-bar"
                      transition={{ duration: 0.2, ease: ATELIER_EASE }}
                      className={cn(
                        "absolute inset-y-0 left-0 w-[3px]",
                        showWrong
                          ? "bg-[var(--color-status-fail)]"
                          : "bg-[var(--color-accent)]"
                      )}
                    />
                  ) : null}

                  <span className="flex items-center gap-3.5">
                    <span
                      className={cn(
                        "flex h-7 w-7 shrink-0 items-center justify-center rounded-[var(--radius-keycap)] font-mono-tabular text-xs font-medium transition-colors duration-150",
                        showRight
                          ? "bg-[var(--color-status-pass)] text-white"
                          : showWrong
                            ? "bg-[var(--color-status-fail)] text-white"
                            : selected
                              ? "bg-[var(--color-accent)] text-white"
                              : "border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] text-[var(--color-text-secondary)]"
                      )}
                    >
                      {opt.key}
                    </span>
                    <span className="font-mono-tabular text-sm font-medium text-[var(--color-text-primary)]">
                      {opt.text}
                    </span>
                  </span>

                  {showRight ? (
                    <CheckCircle
                      size={16}
                      weight="regular"
                      className="text-[var(--color-status-pass)]"
                    />
                  ) : showWrong ? (
                    <XCircle
                      size={16}
                      weight="regular"
                      className="text-[var(--color-status-fail)]"
                    />
                  ) : selected ? (
                    <span className="font-mono-tabular text-[11px] text-[var(--color-accent-ink)]">
                      Selected
                    </span>
                  ) : null}
                </button>
              );
            })}
          </div>

          {/* Bottom Interactive Action Strip */}
          <div className="flex flex-wrap items-center justify-between gap-2 px-5 py-3.5 sm:px-6">
            <div className="flex items-center gap-3">
              <button
                type="button"
                onClick={() => setChecked(true)}
                className="inline-flex min-h-[36px] items-center rounded-[8px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] px-3.5 text-xs font-medium text-[var(--color-text-primary)] shadow-[inset_0_-1.5px_0_rgba(13,17,23,0.06)] transition-[background-color,transform] duration-150 hover:bg-[var(--color-surface-canvas)] active:translate-y-[1px]"
              >
                Check answer
              </button>
              <button
                type="button"
                onClick={() => setFlagged((f) => !f)}
                className={cn(
                  "inline-flex min-h-[36px] items-center gap-1.5 rounded-[8px] px-2.5 text-xs transition-colors duration-150",
                  flagged
                    ? "bg-[var(--color-status-warn-bg)] font-medium text-[var(--color-status-warn)]"
                    : "text-[var(--color-text-muted)] hover:text-[var(--color-text-primary)]"
                )}
              >
                <Flag size={14} weight="regular" />
                {flagged ? "Flagged" : "Flag"}
              </button>
            </div>

            {checked ? (
              <span className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
                {selectedOption?.correct
                  ? "t = √(2×45/10) = 3s · R = 20×3 = 60 m"
                  : "Hint: t = √(2h/g) = 3s, R = u × t = 60 m"}
              </span>
            ) : (
              <span className="text-xs text-[var(--color-text-muted)]">
                Tap an option and check answer
              </span>
            )}
          </div>
        </div>

        {/* Right: Clean Vertical-Divided Telemetry Readout */}
        <div className="flex flex-col justify-between gap-6 border-t border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)]/55 p-5 sm:p-6 lg:col-span-4 lg:border-l lg:border-t-0">
          <div className="space-y-2">
            <p className="text-xs text-[var(--color-text-muted)]">
              Projected UTME estimate
            </p>
            <p className="font-display text-5xl font-medium leading-none text-[var(--color-text-primary)]">
              <span className="font-mono-tabular">284</span>{" "}
              <span className="text-2xl text-[var(--color-text-muted)]">
                / 400
              </span>
            </p>
            <p className="text-xs font-medium text-[var(--color-accent-ink)]">
              +4 pts above 280 cutoff
            </p>
          </div>

          <dl className="divide-y divide-[var(--color-border-hairline)] border-t border-[var(--color-border-hairline)] text-xs">
            <div className="flex items-center justify-between py-2.5">
              <dt className="text-[var(--color-text-secondary)]">
                First 30 min accuracy
              </dt>
              <dd className="font-mono-tabular font-medium text-[var(--color-text-primary)]">
                76%
              </dd>
            </div>
            <div className="flex items-center justify-between py-2.5">
              <dt className="text-[var(--color-text-secondary)]">
                Last 30 min accuracy
              </dt>
              <dd className="font-mono-tabular font-medium text-[var(--color-status-warn)]">
                68% (-8%)
              </dd>
            </div>
            <div className="flex items-center justify-between pt-2.5">
              <dt className="text-[var(--color-text-secondary)]">
                Speed quadrant
              </dt>
              <dd className="font-mono-tabular font-medium text-[var(--color-accent-ink)]">
                Fast right
              </dd>
            </div>
          </dl>
        </div>
      </div>
    </div>
  );
}
