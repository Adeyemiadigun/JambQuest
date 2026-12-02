"use client";

import { useState } from "react";
import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { Plus } from "@phosphor-icons/react";
import { ATELIER_EASE } from "@/components/shared/motion";
import { cn } from "@/lib/utils";

export interface FaqItem {
  readonly question: string;
  readonly answer: string;
}

export function FaqAccordion({ items }: { items: readonly FaqItem[] }) {
  const [openIndex, setOpenIndex] = useState<number | null>(0);
  const reduce = useReducedMotion();

  return (
    <div className="divide-y divide-[var(--color-border-strong)] border-y border-[var(--color-border-strong)]">
      {items.map((item, index) => {
        const isOpen = openIndex === index;
        return (
          <div key={item.question}>
            <button
              type="button"
              aria-expanded={isOpen}
              onClick={() => setOpenIndex(isOpen ? null : index)}
              className="flex min-h-[60px] w-full items-center justify-between gap-4 py-5 text-left transition-colors duration-150 hover:text-[var(--color-accent-ink)]"
            >
              <span className="flex items-baseline gap-4">
                <span className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                  0{index + 1}
                </span>
                <span className="text-base font-medium text-[var(--color-text-primary)] sm:text-[17px]">
                  {item.question}
                </span>
              </span>

              <span
                aria-hidden="true"
                className={cn(
                  "flex h-8 w-8 shrink-0 items-center justify-center rounded-full border border-[var(--color-border-strong)] text-[var(--color-text-secondary)] transition-transform duration-200 ease-[var(--ease-atelier)]",
                  isOpen &&
                    "rotate-45 border-[var(--color-accent)] bg-[var(--color-accent-tint)] text-[var(--color-accent-ink)]"
                )}
              >
                <Plus size={15} weight="regular" />
              </span>
            </button>

            <AnimatePresence initial={false}>
              {isOpen ? (
                <motion.div
                  initial={reduce ? false : { opacity: 0, height: 0 }}
                  animate={{ opacity: 1, height: "auto" }}
                  exit={reduce ? undefined : { opacity: 0, height: 0 }}
                  transition={{ duration: 0.24, ease: ATELIER_EASE }}
                  className="overflow-hidden"
                >
                  <p className="max-w-[64ch] pb-6 pl-8 text-sm leading-[1.7] text-[var(--color-text-secondary)]">
                    {item.answer}
                  </p>
                </motion.div>
              ) : null}
            </AnimatePresence>
          </div>
        );
      })}
    </div>
  );
}
