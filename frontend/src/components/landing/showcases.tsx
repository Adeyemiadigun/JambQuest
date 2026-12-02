"use client";

import { useState } from "react";
import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { ArrowDownRight, BookOpenText, Check, Target } from "@phosphor-icons/react";
import { cn } from "@/lib/utils";
import { ATELIER_EASE, AnimatedBar } from "@/components/shared/motion";

/* === 1. DIAGNOSTICS: HAIRLINE LEDGER WITH SCROLL-REPLAY & HOVER INTERACTIVITY === */
export function DiagnosticsShowcase() {
  const reduce = useReducedMotion();
  const [selectedNode, setSelectedNode] = useState<
    "vectors" | "projectiles" | "electricity"
  >("projectiles");
  const [hoverPulse, setHoverPulse] = useState<Record<string, number>>({});

  const nodes = {
    vectors: {
      index: "01",
      tag: "Foundation",
      title: "Vectors & Scalars",
      score: 45,
      status: "Foundation gap",
      formula: "vₓ = u cos θ  ·  vᵧ = u sin θ",
      advice:
        "Resolve horizontal and vertical components before solving 2D projectile motion.",
    },
    projectiles: {
      index: "02",
      tag: "Dependent",
      title: "Projectile Motion",
      score: 35,
      status: "Blocked by Vectors",
      formula: "R = u · √(2h / g)   |   T = 2u sin θ / g",
      advice:
        "You scored 35% on Projectiles. Raise Vectors above 60% first so the kinematics transfer cleanly.",
    },
    electricity: {
      index: "03",
      tag: "Mastered",
      title: "Current Electricity",
      score: 78,
      status: "Mastered (≥ 60%)",
      formula: "V = IR   |   P = I²R = V² / R",
      advice:
        "Mastery threshold cleared. Keep speed sharp with mixed timed drills.",
    },
  } as const;

  const active = nodes[selectedNode];

  return (
    <div className="border-y border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)]">
      <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] px-4 py-3 text-xs sm:px-6">
        <span className="font-medium text-[var(--color-text-primary)]">
          Physics prerequisite ledger
        </span>
        <span className="font-mono-tabular text-[var(--color-text-muted)]">
          60% mastery line
        </span>
      </div>

      <div className="divide-y divide-[var(--color-border-hairline)]">
        {(["vectors", "projectiles", "electricity"] as const).map((id) => {
          const item = nodes[id];
          const isSelected = selectedNode === id;
          const mastered = item.score >= 60;

          return (
            <button
              key={id}
              type="button"
              onClick={() => setSelectedNode(id)}
              onMouseEnter={() => {
                setSelectedNode(id);
                setHoverPulse((prev) => ({ ...prev, [id]: (prev[id] ?? 0) + 1 }));
              }}
              className={cn(
                "relative grid w-full grid-cols-12 items-center gap-3 px-4 py-4 text-left transition-colors duration-150 sm:px-6",
                isSelected
                  ? "bg-[var(--color-accent-tint)]/75"
                  : "hover:bg-[var(--color-surface-canvas)]"
              )}
            >
              {isSelected ? (
                <motion.span
                  layoutId="diagnostics-active-rail"
                  transition={{ duration: 0.22, ease: ATELIER_EASE }}
                  className="absolute inset-y-0 left-0 w-[3px] bg-[var(--color-accent)]"
                />
              ) : null}

              <div className="col-span-6 flex items-baseline gap-3 sm:col-span-5">
                <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                  {item.index}
                </span>
                <div>
                  <p className="text-sm font-medium text-[var(--color-text-primary)]">
                    {item.title}
                  </p>
                  <p className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                    {item.tag}
                  </p>
                </div>
              </div>

              <div className="col-span-4 sm:col-span-5">
                <div className="relative h-1.5 w-full rounded-full bg-[var(--color-surface-subtle)]">
                  <AnimatedBar
                    percent={item.score}
                    replayOnScroll
                    replayKey={hoverPulse[id] ?? 0}
                    className={
                      mastered
                        ? "bg-[var(--color-accent)]"
                        : "bg-[var(--color-status-fail)]/75"
                    }
                  />
                  <span
                    aria-hidden="true"
                    className="absolute -top-1 left-[60%] h-3.5 w-px bg-[var(--color-text-primary)]/45"
                  />
                </div>
              </div>

              <div className="col-span-2 text-right font-mono-tabular text-sm font-medium">
                <span
                  className={
                    mastered
                      ? "text-[var(--color-accent-ink)]"
                      : "text-[var(--color-status-fail)]"
                  }
                >
                  {item.score}%
                </span>
              </div>
            </button>
          );
        })}
      </div>

      {/* Animated Diagnostic Strip */}
      <div className="drafting-grid border-t border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-4 py-5 sm:px-6">
        <AnimatePresence mode="wait">
          <motion.div
            key={selectedNode}
            initial={reduce ? false : { opacity: 0, y: 6 }}
            animate={{ opacity: 1, y: 0 }}
            exit={reduce ? undefined : { opacity: 0, y: -4 }}
            transition={{ duration: 0.2, ease: ATELIER_EASE }}
            className="grid grid-cols-1 gap-4 sm:grid-cols-12"
          >
            <div className="space-y-1 sm:col-span-7">
              <div className="flex items-center gap-1.5 text-xs font-medium text-[var(--color-accent-ink)]">
                <ArrowDownRight size={14} weight="regular" />
                <span>{active.status}</span>
              </div>
              <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
                {active.advice}
              </p>
            </div>

            <div className="flex flex-col justify-center border-t border-[var(--color-border-hairline)] pt-3 sm:col-span-5 sm:border-l sm:border-t-0 sm:pl-5 sm:pt-0">
              <span className="inline-flex items-center gap-1.5 text-[11px] text-[var(--color-text-muted)]">
                <BookOpenText size={13} weight="regular" />
                Paired study formula
              </span>
              <p className="mt-1 font-mono-tabular text-xs font-medium text-[var(--color-text-primary)]">
                {active.formula}
              </p>
            </div>
          </motion.div>
        </AnimatePresence>
      </div>
    </div>
  );
}

/* === 2. MISTAKE BANK: SCROLL-REPLAY + HOVER ANIMATED SWISS GRID === */
export function MistakeBankShowcase() {
  const reduce = useReducedMotion();
  const [transferStep, setTransferStep] = useState<0 | 1 | 2>(1);
  const [poolHoverKey, setPoolHoverKey] = useState(0);

  const lineProgress = transferStep === 0 ? 0.08 : transferStep === 1 ? 0.52 : 1;

  return (
    <div className="border-y border-[var(--color-border-strong)]">
      <div className="grid grid-cols-1 divide-y divide-[var(--color-border-hairline)] lg:grid-cols-12 lg:divide-x lg:divide-y-0">
        {/* Left: Interactive 2-Day UTC Transfer Timeline */}
        <div className="space-y-6 py-8 lg:col-span-7 lg:pr-8">
          <div className="flex items-baseline justify-between gap-2">
            <h3 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
              Two-day UTC transfer recall
            </h3>
            <span className="font-mono-tabular text-xs font-medium text-[var(--color-accent-ink)]">
              {transferStep} / 2 UTC days
            </span>
          </div>

          <p className="max-w-[54ch] text-sm leading-relaxed text-[var(--color-text-secondary)]">
            Missed questions stay active until you pass the original stem or a
            linked sibling variation on two separate UTC calendar days.
          </p>

          <div className="relative pt-2">
            {/* Base hairline + animated active emerald progress connector */}
            <div
              aria-hidden="true"
              className="absolute left-4 right-4 top-6 hidden h-px bg-[var(--color-border-strong)] sm:block"
            />
            <motion.div
              aria-hidden="true"
              initial={reduce ? false : { scaleX: 0 }}
              whileInView={{ scaleX: lineProgress }}
              viewport={{ once: false, amount: 0.35 }}
              transition={{ duration: 0.45, ease: ATELIER_EASE }}
              style={{ transformOrigin: "left" }}
              className="absolute left-4 right-4 top-6 hidden h-[2px] bg-[var(--color-accent)] sm:block"
            />

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
              {[
                {
                  step: 0 as const,
                  day: "Mon · UTC",
                  title: "Missed original",
                  meta: "Wave Optics · #412",
                },
                {
                  step: 1 as const,
                  day: "Tue · UTC",
                  title: "Sibling pass",
                  meta: "Numbers variation",
                },
                {
                  step: 2 as const,
                  day: "Wed · UTC",
                  title: "Resolved",
                  meta: "Transfer verified",
                },
              ].map((item) => {
                const reached = transferStep >= item.step;
                const current = transferStep === item.step;
                return (
                  <button
                    key={item.step}
                    type="button"
                    onClick={() => setTransferStep(item.step)}
                    onMouseEnter={() => setTransferStep(item.step)}
                    className="group relative flex items-start gap-3 text-left sm:flex-col sm:gap-2.5"
                  >
                    <motion.span
                      animate={
                        reduce
                          ? undefined
                          : { scale: current ? 1.08 : 1 }
                      }
                      transition={{ duration: 0.2, ease: ATELIER_EASE }}
                      className={cn(
                        "relative z-10 flex h-8 w-8 shrink-0 items-center justify-center rounded-full border font-mono-tabular text-xs font-medium transition-colors duration-150",
                        reached
                          ? "border-[var(--color-accent)] bg-[var(--color-accent)] text-white"
                          : "border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] text-[var(--color-text-muted)]",
                        current && "ring-2 ring-[var(--color-accent)]/25 ring-offset-2"
                      )}
                    >
                      {reached && item.step > 0 ? (
                        <Check size={14} weight="regular" />
                      ) : (
                        item.step
                      )}
                    </motion.span>
                    <div>
                      <p className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                        {item.day}
                      </p>
                      <p className="text-sm font-medium text-[var(--color-text-primary)]">
                        {item.title}
                      </p>
                      <p className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                        {item.meta}
                      </p>
                    </div>
                  </button>
                );
              })}
            </div>
          </div>
        </div>

        {/* Right: Smart Retake Pool Ledger (replays on scroll & hover) */}
        <div
          onMouseEnter={() => setPoolHoverKey((k) => k + 1)}
          className="space-y-6 py-8 lg:col-span-5 lg:pl-8"
        >
          <div className="space-y-1.5">
            <h3 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
              Smart Retake pool
            </h3>
            <p className="text-sm leading-relaxed text-[var(--color-text-secondary)]">
              Score under 60% and launch a 10-question retake assembled across
              three ranked sources.
            </p>
          </div>

          <div className="divide-y divide-[var(--color-border-hairline)] border-t border-[var(--color-border-hairline)]">
            {[
              {
                role: "missed",
                label: "Missed originals",
                count: "4 Qs",
                share: 40,
                tone: "bg-[var(--color-text-primary)]",
              },
              {
                role: "sibling",
                label: "Linked model siblings",
                count: "4 Qs",
                share: 40,
                tone: "bg-[var(--color-accent)]",
              },
              {
                role: "fallback",
                label: "Unseen topic fallbacks",
                count: "2 Qs",
                share: 20,
                tone: "bg-[var(--color-text-muted)]",
              },
            ].map((pool) => (
              <div key={pool.role} className="space-y-2 py-3.5">
                <div className="flex items-center justify-between text-xs">
                  <span className="flex items-center gap-2.5">
                    <span className="font-mono-tabular text-[11px] text-[var(--color-accent-ink)]">
                      {pool.role}
                    </span>
                    <span className="font-medium text-[var(--color-text-primary)]">
                      {pool.label}
                    </span>
                  </span>
                  <span className="font-mono-tabular text-[var(--color-text-muted)]">
                    {pool.count}
                  </span>
                </div>
                <div className="h-1 w-full rounded-full bg-[var(--color-surface-subtle)]">
                  <AnimatedBar
                    percent={pool.share}
                    replayOnScroll
                    replayKey={poolHoverKey}
                    className={pool.tone}
                  />
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* Row 2: True 2×2 Coordinate Axis Matrix */}
      <div className="grid grid-cols-1 gap-8 border-t border-[var(--color-border-hairline)] py-8 lg:grid-cols-12 lg:items-center">
        <div className="space-y-2 lg:col-span-5">
          <p className="font-mono-tabular text-xs text-[var(--color-accent-ink)]">
            40-second dwell threshold
          </p>
          <h3 className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
            Separate rushed slips from concept gaps
          </h3>
          <p className="text-sm leading-relaxed text-[var(--color-text-secondary)]">
            Active dwell timing pauses if you switch apps and plots each answer
            across a 40-second speed-accuracy axis.
          </p>
        </div>

        <div className="lg:col-span-7">
          <div className="grid grid-cols-2 border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)]">
            {[
              {
                label: "Fast right",
                count: "11",
                meta: "< 40s · Exam-ready pace",
                labelCls: "text-[var(--color-accent-ink)]",
                cellCls:
                  "border-b border-r border-[var(--color-border-strong)] bg-[var(--color-accent-tint)]/70",
              },
              {
                label: "Slow right",
                count: "4",
                meta: "≥ 40s · Drill calculation speed",
                labelCls: "text-[var(--color-text-primary)]",
                cellCls: "border-b border-[var(--color-border-strong)]",
              },
              {
                label: "Fast wrong",
                count: "3",
                meta: "< 40s · Rushed misread",
                labelCls: "text-[var(--color-status-warn)]",
                cellCls: "border-r border-[var(--color-border-strong)]",
              },
              {
                label: "Slow wrong",
                count: "2",
                meta: "≥ 40s · Study concept first",
                labelCls: "text-[var(--color-status-fail)]",
                cellCls: "",
              },
            ].map((quad) => (
              <div
                key={quad.label}
                className={cn(
                  "p-4 transition-colors duration-150 hover:bg-[var(--color-surface-elevated)] sm:p-5",
                  quad.cellCls
                )}
              >
                <div className="flex items-baseline justify-between">
                  <span className={cn("text-xs font-medium", quad.labelCls)}>
                    {quad.label}
                  </span>
                  <span className="font-display text-2xl font-medium text-[var(--color-text-primary)]">
                    <span className="font-mono-tabular">{quad.count}</span>
                  </span>
                </div>
                <p className="mt-1 font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                  {quad.meta}
                </p>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}

/* === 3. UTME MOCK: SCROLL-REPLAY + HOVER ANIMATED /400 GAUGE & FATIGUE CURVE === */
export function UtmeMockShowcase() {
  const reduce = useReducedMotion();
  const [gaugeKey, setGaugeKey] = useState(0);
  const [curveKey, setCurveKey] = useState(0);

  return (
    <div className="grid grid-cols-1 divide-y divide-[var(--color-border-hairline)] border-t border-[var(--color-border-hairline)] pt-6 lg:grid-cols-12 lg:divide-x lg:divide-y-0">
      {/* Left: Radial /400 Calibration Gauge + 180-Q Proportional Bar */}
      <div
        onMouseEnter={() => setGaugeKey((k) => k + 1)}
        className="flex flex-col justify-between gap-6 pb-6 lg:col-span-6 lg:pb-0 lg:pr-8"
      >
        <div className="flex flex-col items-center gap-5 sm:flex-row sm:items-center">
          <div className="relative flex h-36 w-36 shrink-0 items-center justify-center">
            <svg viewBox="0 0 120 120" className="h-full w-full -rotate-90">
              <circle
                cx="60"
                cy="60"
                r="48"
                fill="none"
                stroke="#E2E7EE"
                strokeWidth="7"
              />
              <motion.circle
                key={gaugeKey}
                cx="60"
                cy="60"
                r="48"
                fill="none"
                stroke="#0F766E"
                strokeWidth="7"
                strokeLinecap="round"
                initial={reduce ? false : { pathLength: 0 }}
                whileInView={{ pathLength: 0.71 }}
                viewport={{ once: false, amount: 0.35 }}
                transition={{ duration: 0.85, ease: ATELIER_EASE }}
              />
            </svg>
            <div className="absolute inset-0 flex flex-col items-center justify-center text-center">
              <span className="font-mono-tabular text-3xl font-medium text-[var(--color-text-primary)]">
                284
              </span>
              <span className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                of 400
              </span>
            </div>
          </div>

          <div className="space-y-2 text-center sm:text-left">
            <span className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-accent-ink)]">
              <Target size={14} weight="regular" />
              On track · +4 pts above 280 cutoff
            </span>
            <p className="text-sm leading-relaxed text-[var(--color-text-secondary)]">
              English carries 60/180 and each science subject carries 40/180,
              weighted cleanly to your projected /400 score.
            </p>
          </div>
        </div>

        <div className="space-y-2">
          <div className="flex items-center justify-between text-xs text-[var(--color-text-muted)]">
            <span>180-question distribution</span>
            <span className="font-mono-tabular">120 min</span>
          </div>
          <motion.div
            key={`dist-${gaugeKey}`}
            initial={reduce ? false : { scaleX: 0 }}
            whileInView={{ scaleX: 1 }}
            viewport={{ once: false, amount: 0.35 }}
            transition={{ duration: 0.65, ease: ATELIER_EASE }}
            style={{ transformOrigin: "left" }}
            className="grid grid-cols-[repeat(18,minmax(0,1fr))] gap-1"
          >
            <div className="col-span-6 h-2 rounded-l-full bg-[var(--color-accent)]" />
            <div className="col-span-4 h-2 bg-[var(--color-accent)]/75" />
            <div className="col-span-4 h-2 bg-[var(--color-accent)]/50" />
            <div className="col-span-4 h-2 rounded-r-full bg-[var(--color-accent)]/30" />
          </motion.div>
          <div className="grid grid-cols-4 gap-2 pt-1 font-mono-tabular text-[11px] text-[var(--color-text-secondary)]">
            <span>ENG 60</span>
            <span>PHY 40</span>
            <span>CHM 40</span>
            <span>BIO 40</span>
          </div>
        </div>
      </div>

      {/* Right: 120-Min Exam Fatigue Curve (draws on every scroll & hover) */}
      <div
        onMouseEnter={() => setCurveKey((k) => k + 1)}
        className="flex flex-col justify-between gap-4 pt-6 lg:col-span-6 lg:pl-8 lg:pt-0"
      >
        <div className="flex items-center justify-between gap-2">
          <div>
            <p className="text-sm font-medium text-[var(--color-text-primary)]">
              120-minute endurance & fatigue curve
            </p>
            <p className="text-xs text-[var(--color-text-muted)]">
              First 30 min vs. Final 30 min accuracy drop
            </p>
          </div>
          <span className="font-mono-tabular text-xs font-medium text-[var(--color-status-warn)]">
            -8% mild drop
          </span>
        </div>

        <div className="drafting-grid border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-3">
          <svg
            viewBox="0 0 320 110"
            className="h-28 w-full"
            aria-label="Exam endurance accuracy curve over 120 minutes"
          >
            <rect
              x="236"
              y="8"
              width="76"
              height="82"
              fill="#B45309"
              fillOpacity="0.07"
            />
            <line
              x1="12"
              y1="62"
              x2="312"
              y2="62"
              stroke="#0D1117"
              strokeOpacity="0.22"
              strokeDasharray="3 3"
            />
            <motion.path
              key={curveKey}
              d="M 16 28 C 72 24, 130 30, 184 36 C 228 40, 266 48, 308 52"
              fill="none"
              stroke="#0F766E"
              strokeWidth="2.2"
              strokeLinecap="round"
              initial={reduce ? false : { pathLength: 0 }}
              whileInView={{ pathLength: 1 }}
              viewport={{ once: false, amount: 0.35 }}
              transition={{ duration: 0.85, ease: ATELIER_EASE }}
            />
            {[
              { cx: 16, cy: 28, fill: "#0F766E", delay: 0.1 },
              { cx: 96, cy: 27, fill: "#0F766E", delay: 0.28 },
              { cx: 236, cy: 43, fill: "#B45309", delay: 0.56 },
              { cx: 308, cy: 52, fill: "#B45309", delay: 0.72 },
            ].map((pt) => (
              <motion.circle
                key={`${curveKey}-${pt.cx}`}
                cx={pt.cx}
                cy={pt.cy}
                r="3.5"
                fill={pt.fill}
                initial={reduce ? false : { scale: 0, opacity: 0 }}
                whileInView={{ scale: 1, opacity: 1 }}
                viewport={{ once: false, amount: 0.35 }}
                transition={{ duration: 0.25, delay: pt.delay, ease: ATELIER_EASE }}
                style={{ transformOrigin: `${pt.cx}px ${pt.cy}px` }}
              />
            ))}
            <text x="14" y="104" fontSize="9" fontFamily="monospace" fill="#667085">
              0m
            </text>
            <text x="86" y="104" fontSize="9" fontFamily="monospace" fill="#667085">
              30m (76%)
            </text>
            <text x="236" y="104" fontSize="9" fontFamily="monospace" fill="#B45309">
              90–120m (68%)
            </text>
          </svg>
        </div>

        <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
          Pinpoints whether late-exam fatigue costs you marks in the final half
          hour so you can pace calculations and reading comprehension better.
        </p>
      </div>
    </div>
  );
}
