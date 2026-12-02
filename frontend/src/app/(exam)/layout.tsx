import { AuthGuard } from "@/components/layout/auth-guard";
import { OfflineBanner } from "@/components/layout/offline-banner";

export default function ExamLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <AuthGuard>
      <div className="flex min-h-[100dvh] flex-col bg-[var(--color-surface-canvas)]">
        <OfflineBanner />
        {children}
      </div>
    </AuthGuard>
  );
}
