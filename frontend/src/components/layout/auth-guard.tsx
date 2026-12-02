"use client";

import { useEffect } from "react";
import { usePathname, useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { authApi } from "@/lib/api/auth";
import { queryKeys } from "@/lib/query-keys";
import { useAuthStore } from "@/stores/auth-store";
import { SkeletonBlock } from "@/components/shared/states";

export function AuthGuard({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const hydrated = useAuthStore((s) => s.hydrated);
  const accessToken = useAuthStore((s) => s.accessToken);
  const refreshToken = useAuthStore((s) => s.refreshToken);
  const hydrate = useAuthStore((s) => s.hydrate);
  const setProfile = useAuthStore((s) => s.setProfile);

  useEffect(() => {
    if (!hydrated) {
      hydrate();
    }
  }, [hydrated, hydrate]);

  const hasToken = Boolean(accessToken || refreshToken);

  const meQuery = useQuery({
    queryKey: queryKeys.authMe,
    queryFn: () => authApi.me(),
    enabled: hydrated && hasToken,
    staleTime: 5 * 60_000,
  });

  useEffect(() => {
    if (meQuery.data) {
      setProfile(meQuery.data);
    }
  }, [meQuery.data, setProfile]);

  useEffect(() => {
    if (!hydrated) return;
    if (!hasToken || meQuery.isError) {
      const next = encodeURIComponent(pathname || "/dashboard");
      router.replace(`/login?next=${next}`);
    }
  }, [hydrated, hasToken, meQuery.isError, pathname, router]);

  if (!hydrated || !hasToken || (meQuery.isLoading && !meQuery.data)) {
    return (
      <div className="mx-auto flex min-h-[100dvh] w-full max-w-[1440px] flex-col gap-4 px-4 py-6 lg:px-8">
        <SkeletonBlock className="h-10 w-44" />
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
          <SkeletonBlock className="h-24 w-full" />
        </div>
        <SkeletonBlock className="h-64 w-full" />
      </div>
    );
  }

  return <>{children}</>;
}
