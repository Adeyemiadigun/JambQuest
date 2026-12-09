"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { CheckCircle, ShieldCheck, WarningCircle } from "@phosphor-icons/react";
import { authApi } from "@/lib/api/auth";
import { ApiError } from "@/lib/api/client";
import { useAuthStore } from "@/stores/auth-store";
import { formatUtcDate } from "@/lib/utils";
import { Button, KineticLabel } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  EditorialHeader,
  HoldConfirmButton,
} from "@/components/shared/atelier-ui";
import { PageReveal } from "@/components/shared/motion";

const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, "Current password is required"),
    newPassword: z
      .string()
      .min(8, "New password must be at least 8 characters")
      .max(72, "New password must not exceed 72 characters"),
    confirmPassword: z.string(),
  })
  .refine((data) => data.newPassword === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
  });

type ChangePasswordValues = z.infer<typeof changePasswordSchema>;

export default function SettingsPage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const profile = useAuthStore((s) => s.profile);
  const email = useAuthStore((s) => s.email);
  const clearSession = useAuthStore((s) => s.clearSession);

  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [loggingOutAll, setLoggingOutAll] = useState(false);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<ChangePasswordValues>({
    resolver: zodResolver(changePasswordSchema),
  });

  async function onSubmit(values: ChangePasswordValues) {
    setStatusMessage(null);
    setErrorMessage(null);
    try {
      await authApi.changePassword({
        currentPassword: values.currentPassword,
        newPassword: values.newPassword,
      });
      reset();
      setStatusMessage("Password updated cleanly.");
    } catch (error) {
      setErrorMessage(
        error instanceof ApiError
          ? error.detail
          : "Unable to update password right now."
      );
    }
  }

  async function handleLogoutAll() {
    setLoggingOutAll(true);
    setErrorMessage(null);
    try {
      await authApi.logoutAll();
      clearSession();
      queryClient.clear();
      router.replace("/login");
    } catch (error) {
      setLoggingOutAll(false);
      setErrorMessage(
        error instanceof ApiError
          ? error.detail
          : "Could not revoke active sessions."
      );
    }
  }

  return (
    <PageReveal className="space-y-8">
      <EditorialHeader
        eyebrow="08 / Account & Security"
        title="Settings"
        description="Manage your JamQuest credentials and active session tokens across phone and desktop."
      />

      {statusMessage ? (
        <div
          role="status"
          className="flex items-center gap-2.5 rounded-[4px] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] px-4 py-3 text-sm text-[var(--color-status-pass)]"
        >
          <CheckCircle size={18} weight="regular" className="shrink-0" />
          <span>{statusMessage}</span>
        </div>
      ) : null}

      {errorMessage ? (
        <div
          role="alert"
          className="flex items-center gap-2.5 rounded-[4px] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-4 py-3 text-sm text-[var(--color-status-fail)]"
        >
          <WarningCircle size={18} weight="regular" className="shrink-0" />
          <span>{errorMessage}</span>
        </div>
      ) : null}

      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12 lg:items-start">
        {/* Left: Account Dossier */}
        <section className="space-y-5 lg:col-span-5">
          <div className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-6">
            <div className="flex items-center justify-between border-b border-[var(--color-border-hairline)] pb-4">
              <div>
                <p className="font-mono-tabular text-[11px] uppercase tracking-wider text-[var(--color-text-muted)]">
                  Candidate dossier
                </p>
                <h2 className="font-display mt-1 text-2xl font-medium text-[var(--color-text-primary)]">
                  Account record
                </h2>
              </div>
              <ShieldCheck
                size={20}
                weight="regular"
                className="text-[var(--color-accent-ink)]"
              />
            </div>

            <dl className="mt-4 divide-y divide-[var(--color-border-hairline)] text-sm">
              <div className="flex items-center justify-between gap-3 py-3">
                <dt className="text-[var(--color-text-muted)]">Email</dt>
                <dd className="truncate font-medium text-[var(--color-text-primary)]">
                  {profile?.email ?? email ?? "—"}
                </dd>
              </div>
              <div className="flex items-center justify-between gap-3 py-3">
                <dt className="text-[var(--color-text-muted)]">Role</dt>
                <dd className="rounded-[3px] bg-[var(--color-accent-tint)] px-2 py-0.5 font-mono-tabular text-xs font-medium text-[var(--color-accent-ink)]">
                  {profile?.role ?? "Student"}
                </dd>
              </div>
              <div className="flex items-center justify-between gap-3 py-3">
                <dt className="text-[var(--color-text-muted)]">Member since</dt>
                <dd className="font-mono-tabular text-xs text-[var(--color-text-secondary)]">
                  {profile?.createdAt ? formatUtcDate(profile.createdAt) : "—"}
                </dd>
              </div>
            </dl>
          </div>

          {/* Kokonut Hold-to-Confirm Session Revocation */}
          <div className="space-y-3 rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-6">
            <h3 className="text-sm font-medium text-[var(--color-text-primary)]">
              Revoke all active sessions
            </h3>
            <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
              Signs you out of every phone and browser immediately by revoking
              all rotating refresh tokens.
            </p>
            <HoldConfirmButton
              label={
                loggingOutAll
                  ? "Signing out everywhere..."
                  : "Hold to sign out of all devices"
              }
              holdingLabel="Keep holding to revoke sessions..."
              disabled={loggingOutAll}
              onConfirm={handleLogoutAll}
              className="w-full"
            />
          </div>
        </section>

        {/* Right: Password Form */}
        <section className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)] p-6 lg:col-span-7">
          <div className="border-b border-[var(--color-border-hairline)] pb-4">
            <p className="font-mono-tabular text-[11px] uppercase tracking-wider text-[var(--color-text-muted)]">
              Credentials
            </p>
            <h2 className="font-display mt-1 text-2xl font-medium text-[var(--color-text-primary)]">
              Change password
            </h2>
          </div>

          <form
            onSubmit={handleSubmit(onSubmit)}
            className="mt-5 space-y-5"
            noValidate
          >
            <Input
              label="Current password"
              type="password"
              autoComplete="current-password"
              error={errors.currentPassword?.message}
              {...register("currentPassword")}
            />
            <Input
              label="New password"
              type="password"
              autoComplete="new-password"
              error={errors.newPassword?.message}
              {...register("newPassword")}
            />
            <Input
              label="Confirm new password"
              type="password"
              autoComplete="new-password"
              error={errors.confirmPassword?.message}
              {...register("confirmPassword")}
            />

            <div className="pt-2">
              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting ? (
                  "Updating password..."
                ) : (
                  <KineticLabel
                    text="Update password"
                    hoverText="Save credentials →"
                  />
                )}
              </Button>
            </div>
          </form>
        </section>
      </div>
    </PageReveal>
  );
}
