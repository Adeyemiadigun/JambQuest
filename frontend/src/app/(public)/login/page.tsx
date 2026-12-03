"use client";

import { Suspense, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { Eye, EyeSlash } from "@phosphor-icons/react";
import { authApi } from "@/lib/api/auth";
import { ApiError } from "@/lib/api/client";
import { useAuthStore } from "@/stores/auth-store";
import { Button, KineticLabel } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { AuthSplitShell } from "@/components/auth/auth-split-shell";

const loginSchema = z.object({
  email: z.string().trim().email("Enter a valid email address"),
  password: z.string().min(1, "Password is required"),
});

type LoginFormValues = z.infer<typeof loginSchema>;

function LoginForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const setSession = useAuthStore((s) => s.setSession);
  const setProfile = useAuthStore((s) => s.setProfile);

  const [showPassword, setShowPassword] = useState(false);
  const [serverError, setServerError] = useState<string | null>(null);
  const [retryAfter, setRetryAfter] = useState<number | null>(null);

  const sessionExpired = searchParams.get("reason") === "session_expired";

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
  });

  async function onSubmit(values: LoginFormValues) {
    setServerError(null);
    setRetryAfter(null);

    try {
      const response = await authApi.login(values);
      setSession(response);

      let defaultRoute = "/dashboard";
      try {
        const profile = await authApi.me();
        setProfile(profile);
        if (profile.role.toLowerCase() === "admin") {
          defaultRoute = "/admin";
        }
      } catch {
        // Fallback to student dashboard if profile fetch fails transiently.
      }

      const next = searchParams.get("next");
      const safeNext =
        next && next.startsWith("/") && !next.startsWith("//")
          ? next
          : defaultRoute;
      router.replace(safeNext);
    } catch (error) {
      if (error instanceof ApiError) {
        if (error.status === 429 && error.retryAfterSeconds) {
          setRetryAfter(error.retryAfterSeconds);
        }
        const emailErrors = error.fieldErrors.email ?? error.fieldErrors.Email;
        if (emailErrors?.[0]) {
          setError("email", { message: emailErrors[0] });
        }
        const passwordErrors =
          error.fieldErrors.password ?? error.fieldErrors.Password;
        if (passwordErrors?.[0]) {
          setError("password", { message: passwordErrors[0] });
        }
        setServerError(error.detail);
      } else {
        setServerError("Unable to sign in right now. Check your connection.");
      }
    }
  }

  return (
    <AuthSplitShell
      mode="login"
      title="Sign in"
      subtitle="Return to your topic mastery record, mistake bank, and timed mocks."
      dossierHeadline="Pick up where your last drill left off."
      dossierNote="Your active mistake queue, 60% mastery bars, and 180-question mock history stay synced across phone and desktop."
    >
      {sessionExpired ? (
        <div
          role="status"
          className="mb-5 rounded-[var(--radius-control)] border border-[var(--color-status-warn)]/25 bg-[var(--color-status-warn-bg)] px-3.5 py-2.5 text-xs text-[var(--color-status-warn)]"
        >
          Your session expired. Sign in again to continue.
        </div>
      ) : null}

      {serverError ? (
        <div
          role="alert"
          className="mb-5 rounded-[var(--radius-control)] border border-[var(--color-status-fail)]/25 bg-[var(--color-status-fail-bg)] px-3.5 py-2.5 text-xs text-[var(--color-status-fail)]"
        >
          {serverError}
          {retryAfter ? ` Try again in ${retryAfter}s.` : ""}
        </div>
      ) : null}

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-5" noValidate>
        <Input
          label="Email"
          type="email"
          autoComplete="email"
          error={errors.email?.message}
          {...register("email")}
        />

        <div className="relative">
          <Input
            label="Password"
            type={showPassword ? "text" : "password"}
            autoComplete="current-password"
            className="pr-11"
            error={errors.password?.message}
            {...register("password")}
          />
          <button
            type="button"
            aria-label={showPassword ? "Hide password" : "Show password"}
            onClick={() => setShowPassword((prev) => !prev)}
            className="absolute right-1.5 top-[27px] inline-flex h-9 w-9 items-center justify-center rounded-[4px] text-[var(--color-text-muted)] hover:text-[var(--color-text-primary)]"
          >
            {showPassword ? (
              <EyeSlash size={18} weight="regular" />
            ) : (
              <Eye size={18} weight="regular" />
            )}
          </button>
        </div>

        <Button
          type="submit"
          size="lg"
          className="mt-2 w-full"
          disabled={isSubmitting}
        >
          {isSubmitting ? (
            "Signing in..."
          ) : (
            <KineticLabel text="Sign in" hoverText="Open study overview →" />
          )}
        </Button>
      </form>
    </AuthSplitShell>
  );
}

export default function LoginPage() {
  return (
    <Suspense>
      <LoginForm />
    </Suspense>
  );
}
