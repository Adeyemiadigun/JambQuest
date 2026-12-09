"use client";

import * as React from "react";
import { AnimatePresence, motion } from "motion/react";
import {
  CaretDown,
  Check,
  MagnifyingGlass,
  Stack,
  X,
} from "@phosphor-icons/react";
import { cn, formatTopicName } from "@/lib/utils";

export interface TopicOption {
  id: number;
  name: string;
  questionCount?: number;
}

interface TopicPickerProps {
  topics: TopicOption[];
  value: number | null;
  onChange: (topicId: number | null) => void;
  allowAll?: boolean;
  allLabel?: string;
  placeholder?: string;
  label?: string;
  disabled?: boolean;
  className?: string;
}

export function TopicPicker({
  topics,
  value,
  onChange,
  allowAll = true,
  allLabel = "All topics",
  placeholder = "Choose a topic...",
  label,
  disabled = false,
  className,
}: TopicPickerProps) {
  const [open, setOpen] = React.useState(false);
  const [query, setQuery] = React.useState("");
  const containerRef = React.useRef<HTMLDivElement>(null);
  const searchInputRef = React.useRef<HTMLInputElement>(null);

  const selectedTopic = React.useMemo(
    () => topics.find((t) => t.id === value) ?? null,
    [topics, value]
  );

  const filteredTopics = React.useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return topics;
    return topics.filter((t) => {
      const raw = t.name.toLowerCase();
      const formatted = formatTopicName(t.name).toLowerCase();
      return raw.includes(q) || formatted.includes(q);
    });
  }, [topics, query]);

  React.useEffect(() => {
    if (!open) {
      setQuery("");
      return;
    }
    const frame = window.requestAnimationFrame(() => {
      searchInputRef.current?.focus();
    });
    return () => window.cancelAnimationFrame(frame);
  }, [open]);

  React.useEffect(() => {
    if (!open) return;
    function handleOutside(event: MouseEvent) {
      if (
        containerRef.current &&
        !containerRef.current.contains(event.target as Node)
      ) {
        setOpen(false);
      }
    }
    function handleKey(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
      }
    }
    document.addEventListener("mousedown", handleOutside);
    document.addEventListener("keydown", handleKey);
    return () => {
      document.removeEventListener("mousedown", handleOutside);
      document.removeEventListener("keydown", handleKey);
    };
  }, [open]);

  const displayLabel = selectedTopic
    ? formatTopicName(selectedTopic.name)
    : allowAll
      ? allLabel
      : placeholder;

  return (
    <div ref={containerRef} className={cn("relative", className)}>
      {label ? (
        <span className="mb-1.5 block font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
          {label}
        </span>
      ) : null}

      <div className="relative flex items-center">
        <button
          type="button"
          disabled={disabled}
          aria-haspopup="listbox"
          aria-expanded={open}
          onClick={() => setOpen((prev) => !prev)}
          className={cn(
            "flex h-10 w-full items-center justify-between gap-2 rounded-[4px] border bg-[var(--color-surface-elevated)] px-3 text-left text-sm transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--color-accent)] disabled:cursor-not-allowed disabled:opacity-50",
            open
              ? "border-[var(--color-accent)]"
              : selectedTopic
                ? "border-[var(--color-accent)]/45 bg-[var(--color-accent-tint)]/40"
                : "border-[var(--color-border-strong)] hover:border-[var(--color-text-primary)]/40"
          )}
        >
          <span className="flex min-w-0 items-center gap-2">
            <Stack
              size={15}
              weight="regular"
              className={cn(
                "shrink-0",
                selectedTopic
                  ? "text-[var(--color-accent-ink)]"
                  : "text-[var(--color-text-muted)]"
              )}
            />
            <span
              className={cn(
                "truncate",
                selectedTopic
                  ? "font-medium text-[var(--color-text-primary)]"
                  : "text-[var(--color-text-secondary)]"
              )}
            >
              {displayLabel}
            </span>
          </span>

          <span className="flex shrink-0 items-center gap-1.5">
            {selectedTopic?.questionCount !== undefined ? (
              <span className="hidden rounded-[3px] bg-[var(--color-surface-subtle)] px-1.5 py-0.5 font-mono-tabular text-[10px] text-[var(--color-text-muted)] sm:inline">
                {selectedTopic.questionCount} Qs
              </span>
            ) : null}
            <CaretDown
              size={14}
              weight="regular"
              className={cn(
                "text-[var(--color-text-muted)] transition-transform duration-150",
                open && "rotate-180 text-[var(--color-accent-ink)]"
              )}
            />
          </span>
        </button>

        {allowAll && selectedTopic ? (
          <button
            type="button"
            aria-label="Clear selected topic"
            onClick={(e) => {
              e.stopPropagation();
              onChange(null);
            }}
            className="absolute right-8 inline-flex h-6 w-6 items-center justify-center rounded-[3px] text-[var(--color-text-muted)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
          >
            <X size={12} weight="bold" />
          </button>
        ) : null}
      </div>

      <AnimatePresence>
        {open ? (
          <motion.div
            initial={{ opacity: 0, y: -4, scale: 0.99 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: -4, scale: 0.99 }}
            transition={{ duration: 0.14, ease: [0.22, 1, 0.36, 1] }}
            className="absolute left-0 right-0 z-50 mt-1.5 min-w-[280px] overflow-hidden rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)] shadow-[var(--shadow-floating)]"
          >
            {/* Search Bar */}
            <div className="flex items-center gap-2 border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] px-3 py-2">
              <MagnifyingGlass
                size={15}
                weight="regular"
                className="shrink-0 text-[var(--color-text-muted)]"
              />
              <input
                ref={searchInputRef}
                type="text"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder={`Search ${topics.length} topics...`}
                className="w-full bg-transparent text-sm text-[var(--color-text-primary)] placeholder:text-[var(--color-text-muted)] focus:outline-none"
              />
              {query ? (
                <button
                  type="button"
                  onClick={() => setQuery("")}
                  aria-label="Clear search"
                  className="text-[var(--color-text-muted)] hover:text-[var(--color-text-primary)]"
                >
                  <X size={13} weight="bold" />
                </button>
              ) : null}
            </div>

            {/* Options List */}
            <div
              role="listbox"
              aria-label={label ?? "Topics"}
              className="max-h-[280px] divide-y divide-[var(--color-border-hairline)]/60 overflow-y-auto p-1"
            >
              {allowAll && !query.trim() ? (
                <button
                  type="button"
                  role="option"
                  aria-selected={value === null}
                  onClick={() => {
                    onChange(null);
                    setOpen(false);
                  }}
                  className={cn(
                    "flex w-full items-center justify-between gap-3 rounded-[3px] px-2.5 py-2.5 text-left text-sm transition-colors",
                    value === null
                      ? "bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                      : "text-[var(--color-text-primary)] hover:bg-[var(--color-surface-subtle)]"
                  )}
                >
                  <span>{allLabel}</span>
                  {value === null ? (
                    <Check size={15} weight="bold" className="shrink-0" />
                  ) : null}
                </button>
              ) : null}

              {filteredTopics.length === 0 ? (
                <p className="px-3 py-6 text-center text-xs text-[var(--color-text-muted)]">
                  No topics match &ldquo;{query}&rdquo;
                </p>
              ) : (
                filteredTopics.map((topic) => {
                  const active = value === topic.id;
                  return (
                    <button
                      key={topic.id}
                      type="button"
                      role="option"
                      aria-selected={active}
                      onClick={() => {
                        onChange(topic.id);
                        setOpen(false);
                      }}
                      className={cn(
                        "flex w-full items-start justify-between gap-3 rounded-[3px] px-2.5 py-2.5 text-left text-sm transition-colors",
                        active
                          ? "bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                          : "text-[var(--color-text-primary)] hover:bg-[var(--color-surface-subtle)]"
                      )}
                    >
                      <span className="leading-snug">
                        {formatTopicName(topic.name)}
                      </span>
                      <span className="flex shrink-0 items-center gap-2 pt-0.5">
                        {topic.questionCount !== undefined ? (
                          <span className="font-mono-tabular text-[11px] text-[var(--color-text-muted)]">
                            {topic.questionCount} Qs
                          </span>
                        ) : null}
                        {active ? (
                          <Check
                            size={15}
                            weight="bold"
                            className="text-[var(--color-accent-ink)]"
                          />
                        ) : null}
                      </span>
                    </button>
                  );
                })
              )}
            </div>
          </motion.div>
        ) : null}
      </AnimatePresence>
    </div>
  );
}
