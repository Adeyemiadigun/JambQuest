import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = {
  title: "Offline",
  description: "JamQuest is offline. Your in-progress exam answers are still on this device.",
  robots: { index: false, follow: false },
};

/**
 * Static fallback served by the service worker when a navigation request fails
 * while offline. It must not fetch anything, because nothing can be fetched.
 */
export default function OfflinePage() {
  return (
    <main className="mx-auto flex min-h-[100dvh] w-full max-w-[620px] flex-col justify-center gap-6 px-6 py-12">
      <p className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-[var(--color-text-muted)]">
        Connection lost
      </p>

      <h1 className="font-display text-3xl font-medium leading-tight text-[var(--color-text-primary)] sm:text-4xl">
        You are offline
      </h1>

      <p className="text-sm leading-relaxed text-[var(--color-text-secondary)]">
        JamQuest needs a connection to load questions, score answers and sync
        your mastery history. Nothing has been lost.
      </p>

      <section className="space-y-3 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-5">
        <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
          What still works
        </h2>
        <ul className="space-y-2 text-xs leading-relaxed text-[var(--color-text-secondary)]">
          <li>
            <strong className="text-[var(--color-text-primary)]">
              An exam already in progress
            </strong>{" "}
            keeps your answers, flags and per-question timing in this tab&apos;s
            storage. Return to the exam tab and submit once you reconnect.
          </li>
          <li>
            <strong className="text-[var(--color-text-primary)]">
              This page and the app shell
            </strong>{" "}
            are cached, so reloading no longer drops you to a browser error.
          </li>
          <li>
            <strong className="text-[var(--color-text-primary)]">
              Nothing is submitted twice.
            </strong>{" "}
            Retry the submit button when the connection returns; the API rejects
            duplicate submissions of the same attempt.
          </li>
        </ul>
      </section>

      <div className="flex flex-col gap-2 sm:flex-row">
        <Link
          href="/dashboard"
          className="inline-flex h-11 items-center justify-center rounded-[4px] bg-[var(--color-accent)] px-5 text-sm font-medium text-white transition-colors hover:bg-[var(--color-accent-ink)]"
        >
          Try the dashboard again
        </Link>
        <Link
          href="/"
          className="inline-flex h-11 items-center justify-center rounded-[4px] border border-[var(--color-border-hairline)] px-5 text-sm font-medium text-[var(--color-text-secondary)] transition-colors hover:border-[var(--color-border-strong)]"
        >
          Back to the start page
        </Link>
      </div>
    </main>
  );
}
