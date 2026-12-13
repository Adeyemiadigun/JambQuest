"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  BookOpen,
  BookmarkSimple,
  ChartLineUp,
  ClockCounterClockwise,
  DotsThreeOutline,
  Exam,
  Flame,
  GearSix,
  House,
  PlayCircle,
  ShieldCheck,
  SignOut,
  WarningDiamond,
  X,
} from "@phosphor-icons/react";
import { authApi } from "@/lib/api/auth";
import { attemptsApi } from "@/lib/api/attempts";
import { mistakesApi } from "@/lib/api/learning";
import { queryKeys } from "@/lib/query-keys";
import { useAuthStore } from "@/stores/auth-store";
import { cn } from "@/lib/utils";
import { BrandLogo } from "@/components/shared/brand-logo";
import { BottomSheetMotion } from "@/components/shared/motion";
import { OfflineBanner } from "./offline-banner";

const PRIMARY_NAV = [
  { href: "/dashboard", label: "Overview", icon: House },
  { href: "/syllabus", label: "Syllabus", icon: BookOpen },
  { href: "/practice/new", label: "Practice", icon: PlayCircle },
  { href: "/mocks", label: "UTME Mock", icon: Exam },
  { href: "/mistakes", label: "Mistake bank", icon: WarningDiamond },
  { href: "/revision", label: "My revision", icon: BookmarkSimple },
] as const;

const SECONDARY_NAV = [
  { href: "/history", label: "History", icon: ClockCounterClockwise },
  { href: "/analytics", label: "Exam trends", icon: ChartLineUp },
  { href: "/settings", label: "Settings", icon: GearSix },
] as const;

const MOBILE_TABS = [
  { href: "/dashboard", label: "Overview", icon: House },
  { href: "/practice/new", label: "Practice", icon: PlayCircle },
  { href: "/mocks", label: "Mock", icon: Exam },
  { href: "/mistakes", label: "Mistakes", icon: WarningDiamond },
] as const;

function BrandMark() {
  return <BrandLogo href="/dashboard" size="md" />;
}

export function AppShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const queryClient = useQueryClient();
  const [moreOpen, setMoreOpen] = useState(false);

  const email = useAuthStore((s) => s.email);
  const profile = useAuthStore((s) => s.profile);
  const refreshToken = useAuthStore((s) => s.refreshToken);
  const clearSession = useAuthStore((s) => s.clearSession);
  const isAdmin = profile?.role?.toLowerCase() === "admin";

  const mistakesCountQuery = useQuery({
    queryKey: queryKeys.mistakeCounts,
    queryFn: () => mistakesApi.counts(),
    staleTime: 60_000,
  });

  const dashboardQuery = useQuery({
    queryKey: queryKeys.dashboard(null, null),
    queryFn: () => attemptsApi.getDashboard(),
    staleTime: 60_000,
  });

  const activeMistakes = mistakesCountQuery.data?.activeCount ?? 0;
  const currentStreak = dashboardQuery.data?.currentStreak ?? 0;
  const longestStreak = dashboardQuery.data?.longestStreak ?? 0;

  async function handleSignOut() {
    if (refreshToken) {
      try {
        await authApi.revoke({ refreshToken });
      } catch {
        // Proceed with local sign-out even if revoke fails.
      }
    }
    clearSession();
    queryClient.clear();
    setMoreOpen(false);
    router.replace("/login");
  }

  return (
    <div className="flex min-h-[100dvh] flex-col bg-[var(--color-surface-canvas)] lg:flex-row">
      {/* Desktop Editorial Sidebar */}
      <aside className="hidden lg:fixed lg:inset-y-0 lg:left-0 lg:flex lg:w-[252px] lg:flex-col lg:border-r lg:border-[var(--color-border-hairline)] lg:bg-[var(--color-surface-elevated)]">
        <div className="flex h-16 items-center border-b border-[var(--color-border-hairline)] px-5">
          <BrandMark />
        </div>

        <nav
          aria-label="Primary navigation"
          className="flex flex-1 flex-col px-3 py-4"
        >
          <p className="px-3 pb-2 font-mono-tabular text-[10px] font-medium uppercase tracking-[0.14em] text-[var(--color-text-muted)]">
            Workspace
          </p>
          <ul className="space-y-0.5">
            {PRIMARY_NAV.map((item) => {
              const Icon = item.icon;
              const active =
                pathname === item.href ||
                (item.href !== "/dashboard" && pathname.startsWith(item.href));
              return (
                <li key={item.href}>
                  <Link
                    href={item.href}
                    className={cn(
                      "relative flex h-9 items-center justify-between rounded-[4px] px-3 text-sm transition-[background-color,color] duration-150",
                      active
                        ? "bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                        : "text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
                    )}
                  >
                    {active ? (
                      <span
                        aria-hidden="true"
                        className="absolute inset-y-1.5 left-0 w-[2.5px] bg-[var(--color-accent)]"
                      />
                    ) : null}
                    <span className="flex items-center gap-2.5">
                      <Icon size={17} weight="regular" className="shrink-0" />
                      <span>{item.label}</span>
                    </span>
                    {item.href === "/mistakes" && activeMistakes > 0 ? (
                      <span className="rounded-[3px] bg-[var(--color-status-warn-bg)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-status-warn)]">
                        {activeMistakes}
                      </span>
                    ) : null}
                  </Link>
                </li>
              );
            })}
          </ul>

          <div className="mt-6">
            <p className="px-3 pb-2 font-mono-tabular text-[10px] font-medium uppercase tracking-[0.14em] text-[var(--color-text-muted)]">
              Records
            </p>
            <ul className="space-y-0.5">
              {SECONDARY_NAV.map((item) => {
                const Icon = item.icon;
                const active = pathname.startsWith(item.href);
                return (
                  <li key={item.href}>
                    <Link
                      href={item.href}
                      className={cn(
                        "relative flex h-9 items-center gap-2.5 rounded-[4px] px-3 text-sm transition-[background-color,color] duration-150",
                        active
                          ? "bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                          : "text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
                      )}
                    >
                      {active ? (
                        <span
                          aria-hidden="true"
                          className="absolute inset-y-1.5 left-0 w-[2.5px] bg-[var(--color-accent)]"
                        />
                      ) : null}
                      <Icon size={17} weight="regular" className="shrink-0" />
                      <span>{item.label}</span>
                    </Link>
                  </li>
                );
              })}
            </ul>
          </div>
        </nav>

        <div className="space-y-3 border-t border-[var(--color-border-hairline)] p-4">
          {isAdmin ? (
            <Link
              href="/admin"
              className="flex h-9 items-center justify-between rounded-[4px] border border-[var(--color-accent)]/25 bg-[var(--color-accent-tint)] px-3 text-xs font-medium text-[var(--color-accent-ink)] transition-colors hover:bg-[var(--color-accent)] hover:text-white"
            >
              <span className="inline-flex items-center gap-2">
                <ShieldCheck size={15} weight="regular" />
                <span>Admin portal</span>
              </span>
              <span aria-hidden="true">→</span>
            </Link>
          ) : null}

          {/* Deep Emerald-Teal Streak Dossier */}
          <div className="rounded-[4px] bg-[var(--color-accent)] px-3.5 py-3 text-white">
            <div className="flex items-center justify-between">
              <span className="inline-flex items-center gap-1.5 font-mono-tabular text-[11px] uppercase tracking-wider text-white/75">
                <Flame size={14} weight="regular" />
                <span>Daily streak</span>
              </span>
              <span className="font-mono-tabular text-[11px] text-white/65">
                Best {longestStreak}d
              </span>
            </div>
            <p className="mt-1 font-mono-tabular text-xl font-medium tracking-tight">
              {currentStreak} day{currentStreak === 1 ? "" : "s"}
            </p>
          </div>

          <div className="flex items-center justify-between gap-2 pt-1">
            <span className="truncate text-xs text-[var(--color-text-muted)]">
              {email ?? "Student account"}
            </span>
            <button
              type="button"
              onClick={handleSignOut}
              aria-label="Sign out"
              className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-[4px] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
            >
              <SignOut size={16} weight="regular" />
            </button>
          </div>
        </div>
      </aside>

      {/* Mobile Primary Top Bar (< 1024px) */}
      <header className="sticky top-0 z-30 flex h-[54px] items-center justify-between border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]/95 px-4 backdrop-blur-md lg:hidden">
        <BrandMark />
        <div className="inline-flex items-center gap-1.5 rounded-[4px] bg-[var(--color-accent)] px-2.5 py-1 text-xs text-white">
          <Flame size={14} weight="regular" />
          <span className="font-mono-tabular font-medium">
            {currentStreak}d
          </span>
        </div>
      </header>

      {/* Main Fluid Content */}
      <div className="flex min-w-0 flex-1 flex-col lg:pl-[252px]">
        <OfflineBanner />
        <main className="mx-auto w-full max-w-[1360px] flex-1 px-4 pb-24 pt-5 sm:px-6 lg:px-10 lg:pb-12 lg:pt-8">
          {children}
        </main>
      </div>

      {/* Mobile Primary Fixed Bottom Tab Bar (< 1024px) */}
      <nav
        aria-label="Mobile navigation"
        className="fixed inset-x-0 bottom-0 z-30 border-t border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]/95 pb-[env(safe-area-inset-bottom)] backdrop-blur-md lg:hidden"
      >
        <div className="grid h-14 grid-cols-5">
          {MOBILE_TABS.map((item) => {
            const Icon = item.icon;
            const active =
              pathname === item.href ||
              (item.href !== "/dashboard" && pathname.startsWith(item.href));
            return (
              <Link
                key={item.href}
                href={item.href}
                className={cn(
                  "relative flex flex-col items-center justify-center gap-0.5 text-[11px] font-medium transition-colors duration-150",
                  active
                    ? "text-[var(--color-accent-ink)]"
                    : "text-[var(--color-text-muted)]"
                )}
              >
                {active ? (
                  <span
                    aria-hidden="true"
                    className="absolute inset-x-4 top-0 h-[2px] bg-[var(--color-accent)]"
                  />
                ) : null}
                <span className="relative">
                  <Icon size={20} weight="regular" />
                  {item.href === "/mistakes" && activeMistakes > 0 ? (
                    <span className="absolute -right-3 -top-1 rounded-[3px] bg-[var(--color-accent)] px-1 font-mono-tabular text-[10px] leading-4 text-white">
                      {activeMistakes > 99 ? "99" : activeMistakes}
                    </span>
                  ) : null}
                </span>
                <span>{item.label}</span>
              </Link>
            );
          })}

          <button
            type="button"
            onClick={() => setMoreOpen(true)}
            className={cn(
              "flex flex-col items-center justify-center gap-0.5 text-[11px] font-medium transition-colors duration-150",
              moreOpen
                ? "text-[var(--color-accent-ink)]"
                : "text-[var(--color-text-muted)]"
            )}
          >
            <DotsThreeOutline size={20} weight="regular" />
            <span>More</span>
          </button>
        </div>
      </nav>

      {/* Mobile "More" Bottom Sheet */}
      <BottomSheetMotion
        open={moreOpen}
        onClose={() => setMoreOpen(false)}
        ariaLabel="More navigation"
        className="lg:hidden"
      >
        <div className="mb-3 flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-3">
          <span className="font-mono-tabular text-xs uppercase tracking-wider text-[var(--color-text-muted)]">
            More workspace
          </span>
          <button
            type="button"
            onClick={() => setMoreOpen(false)}
            aria-label="Close menu"
            className="inline-flex h-9 w-9 items-center justify-center rounded-[4px] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)]"
          >
            <X size={18} weight="regular" />
          </button>
        </div>

        <div className="space-y-1">
          {isAdmin ? (
            <Link
              href="/admin"
              onClick={() => setMoreOpen(false)}
              className="mb-2 flex min-h-[44px] items-center justify-between rounded-[4px] border border-[var(--color-accent)]/25 bg-[var(--color-accent-tint)] px-3 text-sm font-medium text-[var(--color-accent-ink)]"
            >
              <span className="inline-flex items-center gap-3">
                <ShieldCheck size={18} weight="regular" />
                <span>Admin portal</span>
              </span>
              <span aria-hidden="true">→</span>
            </Link>
          ) : null}
          {[
            { href: "/syllabus", label: "Syllabus & notes", icon: BookOpen },
            { href: "/revision", label: "My revision", icon: BookmarkSimple },
            ...SECONDARY_NAV,
          ].map((item) => {
            const Icon = item.icon;
            const active = pathname.startsWith(item.href);
            return (
              <Link
                key={item.href}
                href={item.href}
                onClick={() => setMoreOpen(false)}
                className={cn(
                  "flex min-h-[44px] items-center gap-3 rounded-[4px] px-3 text-sm",
                  active
                    ? "bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                    : "text-[var(--color-text-primary)] hover:bg-[var(--color-surface-subtle)]"
                )}
              >
                <Icon size={18} weight="regular" />
                <span>{item.label}</span>
              </Link>
            );
          })}

          <button
            type="button"
            onClick={handleSignOut}
            className="mt-2 flex min-h-[44px] w-full items-center gap-3 rounded-[4px] border-t border-[var(--color-border-hairline)] px-3 pt-2 text-sm text-[var(--color-status-fail)]"
          >
            <SignOut size={18} weight="regular" />
            <span>Sign out</span>
          </button>
        </div>
      </BottomSheetMotion>
    </div>
  );
}
