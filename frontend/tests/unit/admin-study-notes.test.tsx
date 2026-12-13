import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ReactNode } from "react";
import AdminSyllabusPage from "@/app/(admin)/admin/syllabus/page";
import { ApiError } from "@/lib/api/client";

vi.mock("@/lib/api/admin", () => ({
  adminApi: {
    createPrerequisite: vi.fn(),
    deletePrerequisite: vi.fn(),
    upsertStudyNote: vi.fn(),
    generateStudyNote: vi.fn(),
    getAdminStudyNote: vi.fn(),
    getStudyNoteJobs: vi.fn(),
    getStudyNoteReviewQueue: vi.fn(),
    reviewStudyNote: vi.fn(),
  },
}));

vi.mock("@/lib/api/learning", () => ({
  studyNotesApi: {
    getByTopic: vi.fn(),
  },
  prerequisitesApi: {
    getForTopic: vi.fn(),
  },
}));

vi.mock("@/lib/api/syllabus", () => ({
  syllabusApi: {
    getSyllabus: vi.fn(),
  },
}));

import { adminApi } from "@/lib/api/admin";
import { prerequisitesApi, studyNotesApi } from "@/lib/api/learning";
import { syllabusApi } from "@/lib/api/syllabus";

const api = adminApi as unknown as {
  createPrerequisite: ReturnType<typeof vi.fn>;
  deletePrerequisite: ReturnType<typeof vi.fn>;
  upsertStudyNote: ReturnType<typeof vi.fn>;
  generateStudyNote: ReturnType<typeof vi.fn>;
  getAdminStudyNote: ReturnType<typeof vi.fn>;
  getStudyNoteJobs: ReturnType<typeof vi.fn>;
  getStudyNoteReviewQueue: ReturnType<typeof vi.fn>;
  reviewStudyNote: ReturnType<typeof vi.fn>;
};

const prereqApi = prerequisitesApi as unknown as {
  getForTopic: ReturnType<typeof vi.fn>;
};

const studentNotesApi = studyNotesApi as unknown as {
  getByTopic: ReturnType<typeof vi.fn>;
};

const syllabus = [
  {
    id: 1,
    name: "Physics",
    code: "PHY",
    orderIndex: 1,
    questionCount: 18,
    topics: [
      {
        id: 7,
        name: "Mechanics",
        orderIndex: 1,
        questionCount: 10,
        hasPublishedStudyNote: false,
      },
      {
        id: 42,
        name: "Waves",
        orderIndex: 2,
        questionCount: 8,
        hasPublishedStudyNote: false,
      },
    ],
  },
];

function paged<T>(items: T[]) {
  return {
    items,
    page: 1,
    pageSize: 20,
    totalCount: items.length,
    totalPages: 1,
  };
}

function notFound(topicId: number) {
  return new ApiError({
    status: 404,
    title: "Not Found",
    detail: `Study note for topic ${topicId} was not found.`,
  });
}

function reviewItem(overrides: Record<string, unknown> = {}) {
  return {
    topicId: 42,
    topicName: "Waves",
    subjectName: "Physics",
    status: "needs_review",
    aiGrade: 68,
    aiGradeBreakdownJson: JSON.stringify({ accuracy: 30, clarity: 38 }),
    suggestedVideosJson: JSON.stringify([
      {
        title: "Wave basics walkthrough",
        url: "https://www.youtube.com/watch?v=wave1",
        channel: "Physics Channel",
        relevanceScore: 80,
      },
    ]),
    title: "Wave Basics",
    ...overrides,
  };
}

function adminNote(overrides: Record<string, unknown> = {}) {
  return {
    topicId: 42,
    title: "Wave Basics",
    content: "Waves transfer energy without transferring matter.",
    keyConcepts: "Amplitude, wavelength, frequency",
    keyFormulas: "v = f x wavelength",
    workedExample: "A wave of wavelength 2 m at 5 Hz moves at 10 m/s.",
    videoUrl: "https://www.youtube.com/watch?v=wave1",
    status: "needs_review",
    aiGrade: 68,
    suggestedVideosJson: null,
    suggestedSearchQuery: "waves tutorial",
    isAiGenerated: true,
    ...overrides,
  };
}

function job(overrides: Record<string, unknown> = {}) {
  return {
    jobId: "00000000-0000-0000-0000-000000000001",
    kind: "shared",
    topicId: 7,
    studentStudyNoteId: null,
    requestedByUserId: 1,
    status: "completed",
    attemptCount: 1,
    finalScore: 88,
    error: null,
    enqueuedAtUtc: "2026-12-13T10:00:00Z",
    startedAtUtc: "2026-12-13T10:00:05Z",
    completedAtUtc: "2026-12-13T10:01:00Z",
    ...overrides,
  };
}

function renderPage() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return render(<AdminSyllabusPage />, { wrapper });
}

describe("AdminSyllabusPage AI study notes", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    (syllabusApi.getSyllabus as ReturnType<typeof vi.fn>).mockResolvedValue(syllabus);
    prereqApi.getForTopic.mockResolvedValue([]);
    studentNotesApi.getByTopic.mockResolvedValue(adminNote());
    api.getAdminStudyNote.mockRejectedValue(notFound(7));
    api.getStudyNoteReviewQueue.mockResolvedValue(paged([]));
    api.getStudyNoteJobs.mockResolvedValue(paged([]));
    api.generateStudyNote.mockResolvedValue(job({ status: "queued", finalScore: null }));
    api.reviewStudyNote.mockResolvedValue(undefined);
    api.upsertStudyNote.mockResolvedValue(adminNote({ status: "published", aiGrade: 68 }));
    api.createPrerequisite.mockResolvedValue({});
    api.deletePrerequisite.mockResolvedValue(undefined);
  });

  it("renders a review queue item with grade, breakdown and video, and approves it on Approve click", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(paged([reviewItem()]));

    renderPage();

    expect(await screen.findByText("Wave Basics")).toBeInTheDocument();
    expect(screen.getByText(/AI grade: 68/)).toBeInTheDocument();
    expect(screen.getByText(/accuracy: 30/)).toBeInTheDocument();
    expect(screen.getByText(/Physics Channel/)).toBeInTheDocument();
    const video = screen.getByRole("link", { name: /Wave basics walkthrough/ });
    expect(video).toHaveAttribute("href", "https://www.youtube.com/watch?v=wave1");

    fireEvent.click(screen.getByRole("button", { name: /^approve$/i }));

    await waitFor(() =>
      expect(api.reviewStudyNote).toHaveBeenCalledWith(42, { action: "approve" })
    );
  });

  it("renders dimension scores and criticisms from the new {scores, criticisms} breakdown shape", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(
      paged([
        reviewItem({
          aiGradeBreakdownJson: JSON.stringify({
            scores: { accuracy: 30, clarity: 38 },
            criticisms: [
              "Worked example skips the unit conversion",
              "Diagram label is wrong",
            ],
          }),
        }),
      ])
    );

    renderPage();

    expect(await screen.findByText("Wave Basics")).toBeInTheDocument();
    expect(screen.getByText(/accuracy: 30/)).toBeInTheDocument();
    expect(screen.getByText(/clarity: 38/)).toBeInTheDocument();
    expect(screen.getByText("Criticisms")).toBeInTheDocument();
    expect(
      screen.getByText("Worked example skips the unit conversion")
    ).toBeInTheDocument();
    expect(screen.getByText("Diagram label is wrong")).toBeInTheDocument();
  });

  it("drops review-queue videos whose URL is not https", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(
      paged([
        reviewItem({
          suggestedVideosJson: JSON.stringify([
            { title: "Script walkthrough", url: "javascript:alert(1)", channel: "C", relevanceScore: 90 },
            { title: "Plain http walkthrough", url: "http://www.youtube.com/watch?v=http1", channel: "C", relevanceScore: 80 },
            { title: "Wave basics walkthrough", url: "https://www.youtube.com/watch?v=wave1", channel: "Physics Channel", relevanceScore: 80 },
          ]),
        }),
      ])
    );

    renderPage();

    expect(await screen.findByText("Wave Basics")).toBeInTheDocument();
    expect(screen.queryByText(/Script walkthrough/)).not.toBeInTheDocument();
    expect(screen.queryByText(/Plain http walkthrough/)).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: /Wave basics walkthrough/ })).toHaveAttribute(
      "href",
      "https://www.youtube.com/watch?v=wave1"
    );
  });

  it("still renders dimension scores from the old flat breakdown shape without a criticisms section", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(
      paged([
        reviewItem({
          aiGradeBreakdownJson: JSON.stringify({ accuracy: 25, relevance: 20 }),
        }),
      ])
    );

    renderPage();

    expect(await screen.findByText("Wave Basics")).toBeInTheDocument();
    expect(screen.getByText(/accuracy: 25/)).toBeInTheDocument();
    expect(screen.getByText(/relevance: 20/)).toBeInTheDocument();
    expect(screen.queryByText("Criticisms")).not.toBeInTheDocument();
  });

  it("shows the paged totalCount in the queue header instead of the page length", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue({
      items: [reviewItem()],
      page: 1,
      pageSize: 20,
      totalCount: 37,
      totalPages: 2,
    });

    renderPage();

    expect(await screen.findByText("37 awaiting review")).toBeInTheDocument();
    expect(screen.queryByText("1 awaiting review")).not.toBeInTheDocument();
  });

  it("rejects a review queue item on Reject click", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(paged([reviewItem()]));

    renderPage();

    await screen.findByText("Wave Basics");
    fireEvent.click(screen.getByRole("button", { name: /^reject$/i }));

    await waitFor(() =>
      expect(api.reviewStudyNote).toHaveBeenCalledWith(42, { action: "reject" })
    );
  });

  it("loads the queue note into the edit form on Edit click", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(paged([reviewItem()]));
    api.getAdminStudyNote.mockImplementation(async (topicId: number) => {
      if (topicId === 42) return adminNote();
      throw notFound(topicId);
    });

    renderPage();

    await screen.findByText("Wave Basics");
    fireEvent.click(screen.getByRole("button", { name: /^edit$/i }));

    expect(await screen.findByDisplayValue("Wave Basics")).toBeInTheDocument();
    expect(
      screen.getByLabelText(/Core explanation/)
    ).toHaveValue("Waves transfer energy without transferring matter.");
    expect(api.getAdminStudyNote).toHaveBeenCalledWith(42);
    expect(screen.getByText(/Status: needs_review/)).toBeInTheDocument();
  });

  it("loads a draft note via the admin endpoint (not the student published-only endpoint) and shows Regenerate", async () => {
    api.getAdminStudyNote.mockResolvedValue(
      adminNote({
        topicId: 7,
        title: "Mechanics Draft",
        content: "Mechanics draft content.",
        status: "draft",
        aiGrade: 45,
      })
    );

    renderPage();

    expect(await screen.findByDisplayValue("Mechanics Draft")).toBeInTheDocument();
    expect(screen.getByText(/Status: draft/)).toBeInTheDocument();
    expect(screen.getByText(/AI grade: 45/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /regenerate/i })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /generate draft/i })).not.toBeInTheDocument();
    expect(studentNotesApi.getByTopic).not.toHaveBeenCalled();
  });

  it("starts generation from Generate draft and shows the queued job status", async () => {
    api.getStudyNoteJobs
      .mockResolvedValueOnce(paged([]))
      .mockResolvedValue(paged([job({ status: "queued", finalScore: null })]));

    renderPage();

    const generateButton = await screen.findByRole("button", { name: /generate draft/i });
    await waitFor(() => expect(generateButton).not.toBeDisabled());
    fireEvent.click(generateButton);

    await waitFor(() => expect(api.generateStudyNote).toHaveBeenCalledWith(7));
    expect(
      await screen.findByText(/Generation queued\. This can take a minute\./)
    ).toBeInTheDocument();
    await waitFor(() =>
      expect(api.getStudyNoteJobs.mock.calls.length).toBeGreaterThanOrEqual(2)
    );
  });

  it("disables generation with the error detail as tooltip when AI is not configured", async () => {
    const detail =
      "AI study-note generation is not configured. Enable AiStudyNotes and configure the Gemini API key and generator/verifier models.";
    api.generateStudyNote.mockRejectedValue(
      new ApiError({ status: 400, title: "Bad request", detail })
    );

    renderPage();

    const generateButton = await screen.findByRole("button", { name: /generate draft/i });
    await waitFor(() => expect(generateButton).not.toBeDisabled());
    fireEvent.click(generateButton);

    expect(await screen.findByText(/not configured/)).toBeInTheDocument();
    await waitFor(() => expect(generateButton).toBeDisabled());
    expect(generateButton.getAttribute("title")).toMatch(/not configured/i);
  });

  it("renders a queue item with malformed breakdown and video JSON without crashing", async () => {
    api.getStudyNoteReviewQueue.mockResolvedValue(
      paged([
        reviewItem({
          aiGradeBreakdownJson: "{not json",
          suggestedVideosJson: "not-json-either",
        }),
      ])
    );

    renderPage();

    expect(await screen.findByText("Wave Basics")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^approve$/i })).toBeInTheDocument();
    expect(screen.queryByText(/Grade breakdown/)).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /walkthrough/ })).not.toBeInTheDocument();
    expect(screen.getByText("Prerequisites & study notes")).toBeInTheDocument();
  });

  it("polls jobs only while a job is running and refreshes the note when it completes", async () => {
    vi.useFakeTimers();
    try {
      api.getStudyNoteJobs
        .mockResolvedValueOnce(paged([job({ status: "running", finalScore: null })]))
        .mockResolvedValue(paged([job({ status: "completed", finalScore: 82 })]));

      renderPage();
      // The syllabus gate mounts the jobs query only after it resolves, so
      // flush several timer rounds before asserting on job status.
      for (let i = 0; i < 5; i++) {
        await act(async () => {
          await vi.advanceTimersByTimeAsync(0);
        });
      }

      await vi.waitFor(() => {
        expect(screen.getByText(/Generation in progress/)).toBeInTheDocument();
      });
      const noteCallsWhileRunning = api.getAdminStudyNote.mock.calls.length;

      await act(async () => {
        await vi.advanceTimersByTimeAsync(6000);
      });

      expect(screen.getByText(/completed/)).toBeInTheDocument();
      expect(screen.getByText(/82/)).toBeInTheDocument();
      expect(api.getAdminStudyNote.mock.calls.length).toBeGreaterThan(
        noteCallsWhileRunning
      );

      const jobCallsAfterCompletion = api.getStudyNoteJobs.mock.calls.length;
      await act(async () => {
        await vi.advanceTimersByTimeAsync(15000);
      });
      expect(api.getStudyNoteJobs.mock.calls.length).toBe(jobCallsAfterCompletion);
    } finally {
      vi.useRealTimers();
    }
  });

  it("still saves a manual note through upsertStudyNote", async () => {
    renderPage();

    await screen.findByLabelText(/Core explanation/);
    fireEvent.change(screen.getByLabelText(/Core explanation/), {
      target: { value: "Mechanical energy basics" },
    });
    fireEvent.click(screen.getByRole("button", { name: /save study note/i }));

    await waitFor(() =>
      expect(api.upsertStudyNote).toHaveBeenCalledWith(
        7,
        expect.objectContaining({
          title: "Mechanics",
          content: "Mechanical energy basics",
        })
      )
    );
  });
});
