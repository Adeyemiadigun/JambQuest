"use client";

import { useEffect, useState } from "react";
import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { ATELIER_EASE } from "@/components/shared/motion";

const SPLASH_STORAGE_KEY = "jamquest:splash_seen";

export function SplashScreen() {
  const reduceMotion = useReducedMotion();
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    if (reduceMotion) return;

    try {
      if (window.sessionStorage.getItem(SPLASH_STORAGE_KEY) === "1") {
        return;
      }
      window.sessionStorage.setItem(SPLASH_STORAGE_KEY, "1");
    } catch {
      // Ignore privacy-mode storage errors.
    }

    setVisible(true);
    const timer = window.setTimeout(() => {
      setVisible(false);
    }, 1250);

    return () => window.clearTimeout(timer);
  }, [reduceMotion]);

  return (
    <AnimatePresence>
      {visible ? (
        <motion.div
          key="jamquest-splash"
          aria-label="Loading JamQuest"
          role="status"
          initial={{ opacity: 1 }}
          exit={{ opacity: 0, y: -10 }}
          transition={{ duration: 0.36, ease: ATELIER_EASE }}
          className="aurora-hero-wash fixed inset-0 z-[60] flex flex-col items-center justify-center bg-[var(--color-surface-canvas)] px-6"
        >
          {/* Faint drafting grid layer */}
          <div className="drafting-grid pointer-events-none absolute inset-0 opacity-50" />

          <div className="relative flex flex-col items-center gap-5">
            {/* Animated bespoke geometric SVG emblem */}
            <svg
              width={64}
              height={64}
              viewBox="0 0 32 32"
              fill="none"
              xmlns="http://www.w3.org/2000/svg"
              aria-hidden="true"
            >
              <motion.rect
                x="2"
                y="2"
                width="28"
                height="28"
                rx="7.5"
                fill="#FFFFFF"
                stroke="#0D1117"
                strokeOpacity="0.16"
                strokeWidth="1.25"
                initial={{ opacity: 0, scale: 0.92 }}
                animate={{ opacity: 1, scale: 1 }}
                transition={{ duration: 0.32, ease: ATELIER_EASE }}
                style={{ transformOrigin: "16px 16px" }}
              />
              <motion.path
                d="M6.5 9V6.5H9M23 6.5H25.5V9M25.5 23V25.5H23M9 25.5H6.5V23"
                stroke="#0D1117"
                strokeOpacity="0.24"
                strokeWidth="1.1"
                strokeLinecap="round"
                strokeLinejoin="round"
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                transition={{ duration: 0.3, delay: 0.12, ease: ATELIER_EASE }}
              />
              <circle
                cx="15.5"
                cy="15.5"
                r="7.25"
                stroke="#0D1117"
                strokeOpacity="0.12"
                strokeWidth="1.75"
              />
              <motion.path
                d="M15.5 8.25 A 7.25 7.25 0 1 1 9.63 19.76"
                stroke="#0F766E"
                strokeWidth="2.1"
                strokeLinecap="round"
                initial={{ pathLength: 0, opacity: 0.4 }}
                animate={{ pathLength: 1, opacity: 1 }}
                transition={{ duration: 0.56, delay: 0.14, ease: ATELIER_EASE }}
              />
              <motion.path
                d="M18.2 18.2L23.5 23.5"
                stroke="#0D1117"
                strokeWidth="2.1"
                strokeLinecap="round"
                initial={{ pathLength: 0, opacity: 0 }}
                animate={{ pathLength: 1, opacity: 1 }}
                transition={{ duration: 0.28, delay: 0.42, ease: ATELIER_EASE }}
              />
              <motion.circle
                cx="15.5"
                cy="15.5"
                r="2"
                fill="#0F766E"
                initial={{ scale: 0, opacity: 0 }}
                animate={{ scale: 1, opacity: 1 }}
                transition={{ duration: 0.24, delay: 0.48, ease: ATELIER_EASE }}
                style={{ transformOrigin: "15.5px 15.5px" }}
              />
            </svg>

            {/* Luxury editorial wordmark + subtle drafting calibration line */}
            <motion.div
              initial={{ opacity: 0, y: 8 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.38, delay: 0.22, ease: ATELIER_EASE }}
              className="flex flex-col items-center gap-2 text-center"
            >
              <span className="font-display text-3xl font-medium tracking-[-0.015em] text-[var(--color-text-primary)]">
                JamQuest
              </span>
              <span className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                UTME · Topic · Timing · Recall
              </span>
            </motion.div>

            {/* Single hairline calibration progress rule */}
            <div className="h-[2px] w-36 overflow-hidden rounded-full bg-[var(--color-surface-subtle)]">
              <motion.div
                initial={{ scaleX: 0 }}
                animate={{ scaleX: 1 }}
                transition={{ duration: 0.95, delay: 0.15, ease: ATELIER_EASE }}
                style={{ transformOrigin: "left" }}
                className="h-full w-full bg-[var(--color-accent)]"
              />
            </div>
          </div>
        </motion.div>
      ) : null}
    </AnimatePresence>
  );
}
