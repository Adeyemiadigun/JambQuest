import { fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ReactNode } from "react";
import AdminStudentsPage from "@/app/(admin)/admin/students/page";

vi.mock("@/lib/api/admin", () => ({
  adminStudentApi: {
    getEngagement: vi.fn(),
    getRoster: vi.fn(),
    getSummary: vi.fn(),
  },
}));

import { adminStudentApi } from "@/lib/api/admin";

const api = adminStudentApi as unknown as {
  getEngagement: ReturnType<typeof vi.fn>;
  getRoster: ReturnType<typeof vi.fn>;
  getSummary: ReturnType<typeof vi.fn>;
};

// The real GET /admin/students/{id}/summary payload sends scoreTrend and
// studyTime as bare arrays (AdminStudentSummaryDto.ScoreTrend is a
// List<ScoreTrendDto>), NOT MetricTrendResponse wrappers with .buckets.
const summaryPayload = {
  profile: {
    userId: 4,
    email: "student@example.com",
    joinedAt: "2026-11-01T10:00:00Z",
    lastActiveAt: "2026-12-01T10:00:00Z",
    isActive: true,
    status: "active",
    currentStreak: 3,
    longestStreak: 5,
  },
  totals: {
    attemptCount: 2,
    studyMinutes: 40,
    averageScorePercentage: 55,
    passRate: 0,
    questionsAnswered: 20,
    accuracy: 55,
    mocksCompleted: 0,
  },
  subjects: [],
  recentAttempts: [],
  mocks: [],
  errorTaxonomy: {
    totalTaggedMisses: 0,
    hasSufficientData: false,
    topCategory: null,
    categories: [],
  },
  scoreTrend: [
    { period: "W46-2026", averageScore: 55, attemptCount: 2, questionCount: 20 },
  ],
  studyTime: [
    { period: "W46-2026", totalSeconds: 2400, questionCount: 20 },
  ],
  fromUtc: "2026-11-12T00:00:00Z",
  toUtc: "2026-12-12T00:00:00Z",
};

function renderPage() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return render(<AdminStudentsPage />, { wrapper });
}

describe("AdminStudentsPage student detail", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    // jsdom has no ResizeObserver; recharts' ResponsiveContainer needs one.
    vi.stubGlobal(
      "ResizeObserver",
      class {
        observe() {}
        unobserve() {}
        disconnect() {}
      }
    );

    api.getEngagement.mockResolvedValue({
      days: 30,
      generatedAtUtc: "2026-12-12T00:00:00Z",
      totalStudents: 3,
      activeToday: 1,
      activeLast7: 2,
      activeLast30: 3,
      newLast7: 0,
      newLast30: 1,
      attemptsLast7: 4,
      studyMinutesLast7: 80,
      medianStudyMinutesPerActiveStudent: 20,
      inactiveOver7Days: 1,
      neverActive: 0,
      daily: [],
    });
    api.getRoster.mockResolvedValue({
      items: [
        {
          userId: 4,
          email: "student@example.com",
          joinedAt: "2026-11-01T10:00:00Z",
          lastActiveAt: "2026-12-01T10:00:00Z",
          lastAttemptAt: "2026-12-01T09:00:00Z",
          isActive: true,
          status: "active",
          attemptCount: 2,
          practiceCount: 2,
          mockCount: 0,
          studyMinutes: 40,
          averageScorePercentage: 55,
          passRate: 0,
          currentStreak: 3,
          longestStreak: 5,
        },
      ],
      page: 1,
      pageSize: 25,
      totalCount: 1,
      totalPages: 1,
    });
    api.getSummary.mockResolvedValue(summaryPayload);
  });

  it("pins the mobile layout classes on FluidTabs, pagination, roster card and status pill", async () => {
    renderPage();

    await screen.findAllByText("student@example.com");

    const tablist = screen.getByRole("tablist", {
      name: /Filter students by activity/i,
    });
    const tablistClasses = tablist.className.split(/\s+/);
    expect(tablistClasses).toContain("w-full");
    expect(tablistClasses).toContain("min-w-0");
    expect(tablistClasses).toContain("max-w-full");

    const previous = screen.getByRole("button", { name: /previous/i });
    const paginationRow = previous.parentElement;
    if (!paginationRow) throw new Error("pagination button row did not render");
    const paginationClasses = paginationRow.className.split(/\s+/);
    expect(paginationClasses).toContain("w-full");
    expect(paginationClasses).toContain("sm:w-auto");
    expect(paginationClasses).toContain("sm:justify-end");
    const previousClasses = previous.className.split(/\s+/);
    expect(previousClasses).toContain("flex-1");
    expect(previousClasses).toContain("sm:flex-none");

    const metaRow = screen.getByText("2 attempts").parentElement;
    if (!metaRow) throw new Error("roster card meta row did not render");
    const metaClasses = metaRow.className.split(/\s+/);
    expect(metaClasses).toContain("flex-wrap");
    expect(metaClasses).toContain("gap-x-4");
    expect(metaClasses).not.toContain("grid-cols-3");

    // The FluidTabs strip also renders an "Active" label span; the status
    // pills are the uppercase spans.
    const pills = screen
      .getAllByText("Active")
      .filter((el) => el.className.split(/\s+/).includes("uppercase"));
    expect(pills.length).toBeGreaterThan(0);
    for (const pill of pills) {
      const pillClasses = pill.className.split(/\s+/);
      expect(pillClasses).toContain("shrink-0");
      expect(pillClasses).toContain("whitespace-nowrap");
    }
  });

  it("opens a student detail whose scoreTrend is a bare array without crashing", async () => {
    renderPage();

    const emailButtons = await screen.findAllByText("student@example.com");
    const firstEmail = emailButtons[0];
    if (!firstEmail) throw new Error("roster row did not render");
    fireEvent.click(firstEmail);

    // The score-trend section only renders when buckets have attempts; reaching
    // it proves the detail rendered instead of throwing on `.some`.
    expect(await screen.findByText("Score trend")).toBeInTheDocument();
  });
});
