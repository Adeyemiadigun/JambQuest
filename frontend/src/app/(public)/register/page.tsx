"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { Eye, EyeSlash } from "@phosphor-icons/react";
import { authApi } from "@/lib/api/auth";
import { ApiError } from "@/lib/api/client";
import { useAuthStore } from "@/stores/auth-store";
import { cn } from "@/lib/utils";
import { Button, KineticLabel } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { AuthSplitShell } from "@/components/auth/auth-split-shell";

const registerSchema = z
  .object({
    email: z
      .string()
      .trim()
      .max(255, "Email must not exceed 255 characters")
      .email("Enter a valid email address"),
    password: z
      .string()
      .min(8, "Password must be at least 8 characters")
      .max(72, "Password must not exceed 72 characters"),
    confirmPassword: z.string(),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
  });

type RegisterFormValues = z.infer<typeof registerSchema>;

function passwordStrengthScore(value: string): number {
  if (!value) return 0;
  let score = 0;
  if (value.length >= 8) score += 1;
  if (value.length >= 12) score += 1;
  if (/[A-Z]/.test(value) && /[a-z]/.test(value)) score += 1;
  if (/[0-9]/.test(value) || /[^A-Za-z0-9]/.test(value)) score += 1;
  return score;
}

export default function RegisterPage() {
  const router = useRouter();
  const setSession = useAuthStore((s) => s.setSession);

  const [showPassword, setShowPassword] = useState(false);
  const [serverError, setServerError] = useState<string | null>(null);
  const [retryAfter, setRetryAfter] = useState<number | null>(null);

  const {
    register,
    watch,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
  });

  const passwordValue = watch("password") ?? "";
  const strength = passwordStrengthScore(passwordValue);

  async function onSubmit(values: RegisterFormValues) {
    setServerError(null);
    setRetryAfter(null);

    try {
      const response = await authApi.register({
        email: values.email,
        password: values.password,
      });
      setSession(response);
      router.replace("/dashboard");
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
        setServerError("Unable to create account right now. Check your connection.");
      }
    }
  }

  return (
    <AuthSplitShell
      mode="register"
      title="Create account"
      subtitle="Start tracking topic mastery, mistakes, and 180-question UTME mocks."
      dossierHeadline="Build 60% mastery across every UTME science topic."
      dossierNote="Practice Use of English, Physics, Chemistry, and Biology with prerequisite diagnostics and real two-hour exam timing."
    >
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

        <div className="space-y-2">
          <div className="relative">
            <Input
              label="Password"
              type={showPassword ? "text" : "password"}
              autoComplete="new-password"
              helperText="Use 8 to 72 characters"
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

          {passwordValue.length > 0 ? (
            <div className="grid grid-cols-4 gap-1.5 pt-0.5" aria-hidden="true">
              {[1, 2, 3, 4].map((segment) => (
                <span
                  key={segment}
                  className={cn(
                    "h-1 rounded-full transition-colors duration-150",
                    strength >= segment
                      ? "bg-[var(--color-accent)]"
                      : "bg-[var(--color-surface-subtle)]"
                  )}
                />
              ))}
            </div>
          ) : null}
        </div>

        <Input
          label="Confirm password"
          type={showPassword ? "text" : "password"}
          autoComplete="new-password"
          error={errors.confirmPassword?.message}
          {...register("confirmPassword")}
        />

        <Button
          type="submit"
          size="lg"
          className="mt-2 w-full"
          disabled={isSubmitting}
        >
          {isSubmitting ? (
            "Creating account..."
          ) : (
            <KineticLabel
              text="Start free practice"
              hoverText="Create student account →"
            />
          )}
        </Button>
      </form>
    </AuthSplitShell>
  );
}
