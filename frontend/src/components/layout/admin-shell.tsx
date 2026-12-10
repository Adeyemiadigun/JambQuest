"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowSquareOut,
  FileArrowUp,
  Flag,
  GitBranch,
  ImageSquare,
  ShieldCheck,
  SignOut,
  SquaresFour,
  UsersThree,
} from "@phosphor-icons/react";
import { adminApi } from "@/lib/api/admin";
import { authApi } from "@/lib/api/auth";
import { queryKeys } from "@/lib/query-keys";
import { useAuthStore } from "@/stores/auth-store";
import { cn } from "@/lib/utils";
import { BrandLogo } from "@/components/shared/brand-logo";
import { OfflineBanner } from "./offline-banner";

const ADMIN_NAV = [
  { href: "/admin", label: "Overview", mobileLabel: "Overview", icon: SquaresFour },
  {
    href: "/admin/question-bank",
    label: "Question bank",
    mobileLabel: "Import",
    icon: FileArrowUp,
  },
  {
    href: "/admin/questions",
    label: "Questions & diagrams",
    mobileLabel: "Diagrams",
    icon: ImageSquare,
  },
  {
    href: "/admin/syllabus",
    label: "Prerequisites & notes",
    mobileLabel: "Syllabus",
    icon: GitBranch,
  },
  { href: "/admin/reports", label: "Reports queue", mobileLabel: "Reports", icon: Flag },
  {
    href: "/admin/students",
    label: "Students",
    mobileLabel: "Students",
    icon: UsersThree,
  },
] as const;

export function AdminShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const queryClient = useQueryClient();

  const email = useAuthStore((s) => s.email);
  const refreshToken = useAuthStore((s) => s.refreshToken);
  const clearSession = useAuthStore((s) => s.clearSession);

  const openReportsQuery = useQuery({
    queryKey: queryKeys.adminReports(1, 1),
    queryFn: () => adminApi.getOpenReports(1, 1),
    staleTime: 60_000,
  });

  const openReportsCount = openReportsQuery.data?.totalCount ?? 0;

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
    router.replace("/login");
  }

  return (
    <div className="flex min-h-[100dvh] flex-col bg-[var(--color-surface-canvas)] lg:flex-row">
      {/* Desktop Admin Sidebar */}
      <aside className="hidden lg:fixed lg:inset-y-0 lg:left-0 lg:flex lg:w-[256px] lg:flex-col lg:border-r lg:border-[var(--color-border-hairline)] lg:bg-[var(--color-surface-elevated)]">
        <div className="flex h-16 items-center justify-between px-5">
          <BrandLogo href="/admin" size="md" />
          <span className="inline-flex items-center gap-1 rounded-[4px] border border-[var(--color-accent)]/25 bg-[var(--color-accent-tint)] px-2 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-accent-ink)]">
            <ShieldCheck size={12} weight="regular" />
            Admin
          </span>
        </div>

        <nav
          aria-label="Admin navigation"
          className="flex flex-1 flex-col px-3 py-2"
        >
          <p className="px-3 pb-2 text-xs text-[var(--color-text-muted)]">
            Operations
          </p>
          <ul className="space-y-1">
            {ADMIN_NAV.map((item) => {
              const Icon = item.icon;
              const active =
                pathname === item.href ||
                (item.href !== "/admin" && pathname.startsWith(item.href));
              return (
                <li key={item.href}>
                  <Link
                    href={item.href}
                    className={cn(
                      "flex h-9 items-center justify-between rounded-[var(--radius-control)] px-3 text-sm transition-[background-color,color] duration-150",
                      active
                        ? "bg-[var(--color-accent-tint)] font-medium text-[var(--color-accent-ink)]"
                        : "text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
                    )}
                  >
                    <span className="flex items-center gap-2.5">
                      <Icon size={18} weight="regular" className="shrink-0" />
                      <span>{item.label}</span>
                    </span>
                    {item.href === "/admin/reports" && openReportsCount > 0 ? (
                      <span className="rounded-[4px] bg-[var(--color-status-warn-bg)] px-1.5 py-0.5 font-mono-tabular text-[11px] font-medium text-[var(--color-status-warn)]">
                        {openReportsCount}
                      </span>
                    ) : null}
                  </Link>
                </li>
              );
            })}
          </ul>
        </nav>

        <div className="border-t border-[var(--color-border-hairline)] p-4">
          <Link
            href="/dashboard"
            className="mb-3 flex h-9 items-center justify-between rounded-[4px] border border-[var(--color-border-strong)] bg-[var(--color-surface-canvas)] px-3 text-xs font-medium text-[var(--color-text-primary)] transition-colors hover:bg-[var(--color-surface-subtle)]"
          >
            <span>Student view</span>
            <ArrowSquareOut size={15} weight="regular" />
          </Link>
          <div className="flex items-center justify-between gap-2">
            <span className="truncate text-xs text-[var(--color-text-muted)]">
              {email ?? "Administrator"}
            </span>
            <button
              type="button"
              onClick={handleSignOut}
              aria-label="Sign out"
              className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-[var(--radius-control)] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]"
            >
              <SignOut size={16} weight="regular" />
            </button>
          </div>
        </div>
      </aside>

      {/* Mobile Admin Top Bar */}
      <header className="sticky top-0 z-30 flex h-[52px] items-center justify-between border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]/95 px-4 backdrop-blur-md lg:hidden">
        <div className="flex items-center gap-2">
          <BrandLogo href="/admin" size="sm" />
          <span className="rounded-[4px] border border-[var(--color-accent)]/25 bg-[var(--color-accent-tint)] px-1.5 py-0.5 font-mono-tabular text-[10px] font-medium text-[var(--color-accent-ink)]">
            Admin
          </span>
        </div>
        <div className="flex items-center gap-2">
          <Link
            href="/dashboard"
            className="inline-flex h-8 items-center gap-1 rounded-[4px] border border-[var(--color-border-strong)] px-2.5 text-xs font-medium text-[var(--color-text-primary)]"
          >
            <span>Student</span>
            <ArrowSquareOut size={13} weight="regular" />
          </Link>
          <button
            type="button"
            onClick={handleSignOut}
            aria-label="Sign out"
            className="inline-flex h-8 w-8 items-center justify-center rounded-[4px] text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)]"
          >
            <SignOut size={16} weight="regular" />
          </button>
        </div>
      </header>

      {/* Main Fluid Content */}
      <div className="flex min-w-0 flex-1 flex-col lg:pl-[256px]">
        <OfflineBanner />
        <main className="mx-auto w-full max-w-[1440px] flex-1 px-4 pb-24 pt-5 sm:px-6 lg:px-8 lg:pb-10 lg:pt-8">
          {children}
        </main>
      </div>

      {/* Mobile Fixed Bottom Tab Bar */}
      <nav
        aria-label="Mobile admin navigation"
        className="fixed inset-x-0 bottom-0 z-30 border-t border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]/95 pb-[env(safe-area-inset-bottom)] backdrop-blur-md lg:hidden"
      >
        {/* Column count follows the nav so adding a destination cannot overflow the bar. */}
        <div
          className="grid h-14"
          style={{
            gridTemplateColumns: `repeat(${ADMIN_NAV.length}, minmax(0, 1fr))`,
          }}
        >
          {ADMIN_NAV.map((item) => {
            const Icon = item.icon;
            const active =
              pathname === item.href ||
              (item.href !== "/admin" && pathname.startsWith(item.href));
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
                <span className="relative">
                  <Icon size={20} weight="regular" />
                  {item.href === "/admin/reports" && openReportsCount > 0 ? (
                    <span className="absolute -right-3 -top-1 rounded-full bg-[var(--color-status-warn)] px-1 font-mono-tabular text-[10px] leading-4 text-white">
                      {openReportsCount > 99 ? "99" : openReportsCount}
                    </span>
                  ) : null}
                </span>
                <span>{item.mobileLabel}</span>
              </Link>
            );
          })}
        </div>
      </nav>
    </div>
  );
}
