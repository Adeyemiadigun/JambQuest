"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { authApi } from "@/lib/api/auth";
import { ApiError } from "@/lib/api/client";
import { useAuthStore } from "@/stores/auth-store";
import { formatUtcDate } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { DoubleBezel } from "@/components/shared/surfaces";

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
      setStatusMessage("Password updated.");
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
      setErrorMessage(
        error instanceof ApiError
          ? error.detail
          : "Unable to revoke all sessions right now."
      );
      setLoggingOutAll(false);
    }
  }

  return (
    <div className="mx-auto flex w-full max-w-[720px] flex-col gap-6">
      <header className="space-y-1">
        <h1 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
          Account settings
        </h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Manage your profile, password, and active device sessions.
        </p>
      </header>

      <DoubleBezel innerClassName="p-5">
        <h2 className="mb-4 text-sm font-medium text-[var(--color-text-primary)]">
          Profile
        </h2>
        <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <div>
            <dt className="text-xs text-[var(--color-text-muted)]">Email</dt>
            <dd className="mt-1 text-sm font-medium text-[var(--color-text-primary)]">
              {profile?.email ?? email ?? "—"}
            </dd>
          </div>
          <div>
            <dt className="text-xs text-[var(--color-text-muted)]">
              Member since
            </dt>
            <dd className="mt-1 font-mono-tabular text-sm text-[var(--color-text-primary)]">
              {formatUtcDate(profile?.createdAt)}
            </dd>
          </div>
        </dl>
      </DoubleBezel>

      <DoubleBezel innerClassName="p-5">
        <h2 className="mb-4 text-sm font-medium text-[var(--color-text-primary)]">
          Change password
        </h2>

        {statusMessage ? (
          <div
            role="status"
            className="mb-4 rounded-[var(--radius-control)] border border-[var(--color-status-pass)]/25 bg-[var(--color-status-pass-bg)] px-3.5 py-2.5 text-xs text-[var(--color-status-pass)]"
          >
            {statusMessage}
          </div>
        ) : null}

        {errorMessage ? (
          <div
            role="alert"
            className="mb-4 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-3.5 py-2.5 text-xs text-[var(--color-status-fail)]"
          >
            {errorMessage}
          </div>
        ) : null}

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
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
            helperText="Use 8 to 72 characters"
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
          <Button type="submit" disabled={isSubmitting} className="w-full sm:w-auto">
            {isSubmitting ? "Updating..." : "Update password"}
          </Button>
        </form>
      </DoubleBezel>

      <DoubleBezel innerClassName="p-5">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div className="space-y-1">
            <h2 className="text-sm font-medium text-[var(--color-text-primary)]">
              Sign out of all devices
            </h2>
            <p className="text-xs leading-relaxed text-[var(--color-text-secondary)]">
              Revoke every active refresh token across phones and browsers.
            </p>
          </div>
          <Button
            variant="danger"
            onClick={handleLogoutAll}
            disabled={loggingOutAll}
            className="w-full sm:w-auto"
          >
            {loggingOutAll ? "Revoking..." : "Sign out all devices"}
          </Button>
        </div>
      </DoubleBezel>
    </div>
  );
}
