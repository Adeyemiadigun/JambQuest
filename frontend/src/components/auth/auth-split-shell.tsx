"use client";

import Link from "next/link";
import { motion, useReducedMotion } from "motion/react";
import { ArrowLeft } from "@phosphor-icons/react";
import { BrandLogo } from "@/components/shared/brand-logo";
import { ATELIER_EASE } from "@/components/shared/motion";

interface AuthSplitShellProps {
  mode: "login" | "register";
  title: string;
  subtitle: string;
  dossierHeadline: string;
  dossierNote: string;
  children: React.ReactNode;
}

export function AuthSplitShell({
  mode,
  title,
  subtitle,
  dossierHeadline,
  dossierNote,
  children,
}: AuthSplitShellProps) {
  const reduce = useReducedMotion();
  const alternateHref = mode === "login" ? "/register" : "/login";
  const alternatePrompt =
    mode === "login" ? "New to JamQuest?" : "Already have an account?";
  const alternateLabel = mode === "login" ? "Create account" : "Sign in";

  return (
    <div className="grid min-h-[100dvh] grid-cols-1 bg-[var(--color-surface-elevated)] lg:grid-cols-12">
      {/* Mobile-First Emerald-Teal Top Band (< 1024px) & Desktop Atmospheric Left Panel (>= 1024px) */}
      <aside className="relative overflow-hidden bg-gradient-to-b from-[#0F766E] to-[#0B5A54] px-5 py-6 text-white lg:col-span-5 lg:flex lg:flex-col lg:justify-between lg:px-10 lg:py-10 xl:col-span-6 xl:px-14">
        {/* Conceptual Sketch SVG arcs + subtle aurora light inside emerald panel */}
        <svg
          aria-hidden="true"
          viewBox="0 0 600 800"
          fill="none"
          preserveAspectRatio="xMidYMid slice"
          className="pointer-events-none absolute inset-0 h-full w-full opacity-90"
        >
          <defs>
            <radialGradient
              id="auth-aurora"
              cx="0"
              cy="0"
              r="1"
              gradientUnits="userSpaceOnUse"
              gradientTransform="translate(460 140) rotate(135) scale(420 260)"
            >
              <stop offset="0%" stopColor="#5EEAD4" stopOpacity="0.22" />
              <stop offset="100%" stopColor="#0F766E" stopOpacity="0" />
            </radialGradient>
          </defs>
          <rect width="600" height="800" fill="url(#auth-aurora)" />
          <g stroke="#FFFFFF" strokeOpacity="0.12" strokeWidth="1">
            <circle cx="460" cy="220" r="180" strokeDasharray="4 6" />
            <circle cx="460" cy="220" r="260" strokeOpacity="0.07" />
            <line x1="220" y1="220" x2="600" y2="220" />
            <line x1="460" y1="0" x2="460" y2="480" />
          </g>
          <motion.path
            d="M 460 40 A 180 180 0 1 1 314 326"
            stroke="#99F6E4"
            strokeOpacity="0.55"
            strokeWidth="1.75"
            strokeLinecap="round"
            initial={reduce ? false : { pathLength: 0 }}
            animate={{ pathLength: 1 }}
            transition={{ duration: 0.9, ease: ATELIER_EASE }}
          />
        </svg>

        {/* Top bar (Mobile & Desktop) */}
        <div className="relative z-10 flex items-center justify-between gap-4">
          <BrandLogo href="/" size="md" inverted />
          <Link
            href={alternateHref}
            className="text-xs font-medium text-white/90 underline-offset-4 hover:underline lg:hidden"
          >
            {alternateLabel}
          </Link>
        </div>

        {/* Desktop Editorial Thesis (hidden on compact mobile to keep form above fold) */}
        <motion.div
          initial={reduce ? false : { opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.45, delay: 0.08, ease: ATELIER_EASE }}
          className="relative z-10 hidden space-y-5 lg:my-auto lg:block lg:max-w-[440px]"
        >
          <h2 className="font-display text-4xl font-medium leading-[1.12] tracking-[-0.015em] text-white xl:text-[42px]">
            {dossierHeadline}
          </h2>
          <p className="text-sm leading-relaxed text-white/80">{dossierNote}</p>
        </motion.div>

        {/* Desktop Utilitarian Exam Calibration Footer */}
        <div className="relative z-10 hidden border-t border-white/15 pt-6 lg:block">
          <dl className="grid grid-cols-3 gap-4 text-xs">
            <div>
              <dt className="text-white/65">Mastery line</dt>
              <dd className="mt-1 font-mono-tabular text-sm font-medium text-white">
                60% / topic
              </dd>
            </div>
            <div>
              <dt className="text-white/65">Full UTME mock</dt>
              <dd className="mt-1 font-mono-tabular text-sm font-medium text-white">
                180 Qs · 120m
              </dd>
            </div>
            <div>
              <dt className="text-white/65">Mistake transfer</dt>
              <dd className="mt-1 font-mono-tabular text-sm font-medium text-white">
                2 UTC days
              </dd>
            </div>
          </dl>
        </div>
      </aside>

      {/* Right Full-Height Pure Editorial Form Canvas (Zero Floating Card Slop) */}
      <div className="flex flex-col justify-between px-5 py-8 sm:px-10 lg:col-span-7 lg:px-14 lg:py-10 xl:col-span-6">
        {/* Desktop Top Navigation Row */}
        <div className="hidden items-center justify-between text-xs lg:flex">
          <Link
            href="/"
            className="inline-flex items-center gap-1.5 text-[var(--color-text-secondary)] transition-colors duration-150 hover:text-[var(--color-text-primary)]"
          >
            <ArrowLeft size={14} weight="regular" />
            <span>Back to home</span>
          </Link>
          <div className="flex items-center gap-2 text-[var(--color-text-secondary)]">
            <span>{alternatePrompt}</span>
            <Link
              href={alternateHref}
              className="font-medium text-[var(--color-accent-ink)] hover:underline"
            >
              {alternateLabel}
            </Link>
          </div>
        </div>

        {/* Optically Centered Form Container */}
        <motion.main
          initial={reduce ? false : { opacity: 0, y: 10 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.36, ease: ATELIER_EASE }}
          className="mx-auto my-auto w-full max-w-[400px] py-4 lg:py-10"
        >
          <header className="mb-8 space-y-2">
            <h1 className="font-display text-3xl font-medium tracking-[-0.015em] text-[var(--color-text-primary)] sm:text-4xl">
              {title}
            </h1>
            <p className="text-sm leading-relaxed text-[var(--color-text-secondary)]">
              {subtitle}
            </p>
          </header>

          {children}

          <p className="mt-6 text-center text-xs text-[var(--color-text-secondary)] lg:hidden">
            {alternatePrompt}{" "}
            <Link
              href={alternateHref}
              className="font-medium text-[var(--color-accent-ink)] hover:underline"
            >
              {alternateLabel}
            </Link>
          </p>
        </motion.main>

        {/* Quiet Bottom Strip */}
        <div className="flex items-center justify-between border-t border-[var(--color-border-hairline)] pt-5 text-[11px] text-[var(--color-text-muted)]">
          <span className="font-mono-tabular">
            English · Physics · Chemistry · Biology
          </span>
          <span>UTC exam clock</span>
        </div>
      </div>
    </div>
  );
}
