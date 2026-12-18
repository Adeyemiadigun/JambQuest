import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ReactNode } from "react";
import RevisionPage from "@/app/(app)/revision/page";
import TopicStudyNotePage from "@/app/(app)/syllabus/topics/[topicId]/page";
import { StudyNoteArticle } from "@/components/shared/study-note-article";
import { ApiError } from "@/lib/api/client";

vi.mock("next/navigation", () => ({
  useParams: () => ({ topicId: "21" }),
  useSearchParams: () => new URLSearchParams(""),
}));

vi.mock("@/lib/api/learning", () => ({
  studyNotesApi: {
    getByTopic: vi.fn(),
    getLibrary: vi.fn(),
    save: vi.fn(),
    unsave: vi.fn(),
    requestPersonal: vi.fn(),
    getMineById: vi.fn(),
    getMine: vi.fn(),
  },
  prerequisitesApi: {
    getForTopic: vi.fn(),
  },
}));

import { prerequisitesApi, studyNotesApi } from "@/lib/api/learning";

const api = studyNotesApi as unknown as {
  getByTopic: ReturnType<typeof vi.fn>;
  getLibrary: ReturnType<typeof vi.fn>;
  save: ReturnType<typeof vi.fn>;
  unsave: ReturnType<typeof vi.fn>;
  requestPersonal: ReturnType<typeof vi.fn>;
  getMineById: ReturnType<typeof vi.fn>;
  getMine: ReturnType<typeof vi.fn>;
};

const prereqApi = prerequisitesApi as unknown as {
  getForTopic: ReturnType<typeof vi.fn>;
};

const publishedNote = {
  topicId: 21,
  title: "Projectile Motion",
  content: "A projectile follows a parabolic path under gravity.",
  keyConcepts: "Range, maximum height, angle of projection",
  keyFormulas: "R = v^2 sin(2θ) / g",
  workedExample: "A ball launched at 20 m/s at 30 degrees…",
  videoUrl: "https://www.youtube.com/watch?v=primary",
  suggestedVideosJson: JSON.stringify([
    {
      title: "Suggested walkthrough",
      url: "https://www.youtube.com/watch?v=suggested1",
      channel: "Physics Channel",
      relevanceScore: 82,
    },
  ]),
  suggestedSearchQuery: "projectile motion tutorial",
  status: "published",
  aiGrade: 90,
  isAiGenerated: true,
};

function personalNote(overrides: Record<string, unknown> = {}) {
  return {
    id: 5,
    userId: 42,
    topicId: 21,
    title: "My projectile notes",
    content: "Personal content",
    keyConcepts: null,
    keyFormulas: null,
    workedExample: null,
    videoUrl: null,
    suggestedVideosJson: null,
    suggestedSearchQuery: null,
    status: "processing",
    aiGrade: null,
    errorMessage: null,
    createdAtUtc: "2026-12-13T10:00:00Z",
    completedAtUtc: null,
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
  return render(<TopicStudyNotePage />, { wrapper });
}

describe("TopicStudyNotePage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.getByTopic.mockResolvedValue(publishedNote);
    api.getLibrary.mockResolvedValue([]);
    prereqApi.getForTopic.mockResolvedValue([]);
    api.getMineById.mockResolvedValue(personalNote());
    api.requestPersonal.mockResolvedValue(personalNote());
    api.save.mockResolvedValue(undefined);
    api.unsave.mockResolvedValue(undefined);
  });

  it("renders the published note with Save and Make my version controls", async () => {
    renderPage();

    expect(await screen.findByText("Projectile Motion")).toBeInTheDocument();
    expect(screen.getByText("A projectile follows a parabolic path under gravity.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /save note/i })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /make my version/i })).toBeInTheDocument();

    // Primary video first, then the parsed suggested videos.
    const primary = screen.getByRole("link", { name: /watch walkthrough video/i });
    expect(primary).toHaveAttribute("href", "https://www.youtube.com/watch?v=primary");
    expect(screen.getByText(/Suggested walkthrough/)).toBeInTheDocument();
    expect(screen.getByText(/Physics Channel/)).toBeInTheDocument();
  });

  it("shows the practice CTA and a request button when no note is published (404)", async () => {
    api.getByTopic.mockRejectedValue(
      new ApiError({ status: 404, title: "Not Found", detail: "No published study note for this topic." })
    );

    renderPage();

    expect(await screen.findByText("No study note published for this topic yet")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /practice this topic/i })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /make my version/i })).toBeInTheDocument();
  });

  it("requests a personal version with the topic id and then shows processing poll text", async () => {
    renderPage();
    await screen.findByText("Projectile Motion");

    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    await waitFor(() => expect(api.requestPersonal).toHaveBeenCalledWith(21));
    expect(await screen.findByText(/Preparing your version/i)).toBeInTheDocument();
    await waitFor(() => expect(api.getMineById).toHaveBeenCalledWith(5));
  });

  it("links to the revision library when the personal version is ready", async () => {
    api.getMineById.mockResolvedValue(personalNote({ status: "ready", completedAtUtc: "2026-12-13T10:05:00Z" }));

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    const link = await screen.findByRole("link", { name: /revision library/i });
    expect(link).toHaveAttribute("href", "/revision");
  });

  it("surfaces the personal note error when generation fails", async () => {
    api.getMineById.mockResolvedValue(
      personalNote({ status: "failed", errorMessage: "Generation failed for this topic." })
    );

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    expect(await screen.findByText(/Generation failed for this topic\./)).toBeInTheDocument();
  });

  it("surfaces cooldown/API error detail when the request is rejected", async () => {
    api.requestPersonal.mockRejectedValue(
      new ApiError({ status: 429, title: "Too Many Requests", detail: "You can request another version in 23 hours." })
    );

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    expect(await screen.findByText(/You can request another version in 23 hours\./)).toBeInTheDocument();
  });

  it("toggles save state from library membership", async () => {
    api.getLibrary.mockResolvedValue([
      {
        kind: "saved",
        topicId: 21,
        topicName: "Projectile Motion",
        subjectName: "Physics",
        noteId: null,
        title: "Projectile Motion",
        status: "published",
        updatedAtUtc: "2026-12-13T09:00:00Z",
      },
    ]);

    renderPage();
    await screen.findByText("Projectile Motion");

    const savedButton = await screen.findByRole("button", { name: /^saved$/i });
    fireEvent.click(savedButton);

    await waitFor(() => expect(api.unsave).toHaveBeenCalledWith(21));
  });

  it("saves the note when Save is clicked and not already saved", async () => {
    renderPage();
    await screen.findByText("Projectile Motion");

    fireEvent.click(screen.getByRole("button", { name: /save note/i }));

    await waitFor(() => expect(api.save).toHaveBeenCalledWith(21));
  });

  it("surfaces the ApiError detail when a poll errors on the first fetch and re-enables the button", async () => {
    api.getMineById.mockRejectedValue(
      new ApiError({ status: 500, title: "Server Error", detail: "Your version status could not be loaded." })
    );

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    expect(await screen.findByText(/Your version status could not be loaded\./)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /make my version/i })).not.toBeDisabled();
    expect(screen.queryByText(/Preparing your version/i)).not.toBeInTheDocument();
  });

  it("resumes processing after a retry following a poll error", async () => {
    api.getMineById
      .mockRejectedValueOnce(
        new ApiError({ status: 500, title: "Server Error", detail: "Your version status could not be loaded." })
      )
      .mockResolvedValue(personalNote({ status: "processing" }));

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));
    expect(await screen.findByText(/Your version status could not be loaded\./)).toBeInTheDocument();

    // Retry: requestPersonal returns the same processing note (id 5), so the
    // personal-note query must refetch and resume the processing state.
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    expect(await screen.findByText(/Preparing your version/i)).toBeInTheDocument();
    expect(screen.queryByText(/Your version status could not be loaded\./)).not.toBeInTheDocument();
    await waitFor(() => expect(api.getMineById.mock.calls.length).toBeGreaterThanOrEqual(2));
  });

  it("stops polling and re-enables the button when a poll errors after a successful poll", async () => {
    vi.useFakeTimers();
    try {
      api.getMineById
        .mockResolvedValueOnce(personalNote({ status: "processing" }))
        .mockRejectedValue(
          new ApiError({ status: 500, title: "Server Error", detail: "Polling failed while checking your version." })
        );

      renderPage();
      await act(async () => {
        await vi.advanceTimersByTimeAsync(0);
      });
      expect(screen.getByText("Projectile Motion")).toBeInTheDocument();

      fireEvent.click(screen.getByRole("button", { name: /make my version/i }));
      await act(async () => {
        await vi.advanceTimersByTimeAsync(0);
      });
      expect(api.getMineById).toHaveBeenCalledWith(5);
      expect(screen.getByText(/Preparing your version/i)).toBeInTheDocument();
      expect(screen.getByRole("button", { name: /preparing/i })).toBeDisabled();

      // First interval tick triggers the failing poll.
      await act(async () => {
        await vi.advanceTimersByTimeAsync(6000);
      });

      expect(screen.getByText(/Polling failed while checking your version\./)).toBeInTheDocument();
      expect(screen.queryByText(/Preparing your version/i)).not.toBeInTheDocument();
      expect(screen.getByRole("button", { name: /make my version/i })).not.toBeDisabled();

      const callsAfterError = api.getMineById.mock.calls.length;
      await act(async () => {
        await vi.advanceTimersByTimeAsync(15000);
      });
      expect(api.getMineById.mock.calls.length).toBe(callsAfterError);
    } finally {
      vi.useRealTimers();
    }
  });

  it("does not stack a stale failed message with a new request error", async () => {
    api.getMineById.mockResolvedValue(
      personalNote({ status: "failed", errorMessage: "Generation failed for this topic." })
    );

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));
    expect(await screen.findByText(/Generation failed for this topic\./)).toBeInTheDocument();

    api.requestPersonal.mockRejectedValue(
      new ApiError({ status: 429, title: "Too Many Requests", detail: "You can request another version in 23 hours." })
    );
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    expect(await screen.findByText(/You can request another version in 23 hours\./)).toBeInTheDocument();
    expect(screen.queryByText(/Generation failed for this topic\./)).not.toBeInTheDocument();
  });

  it("surfaces the ApiError detail when saving fails", async () => {
    api.save.mockRejectedValue(
      new ApiError({ status: 500, title: "Server Error", detail: "Could not save this note." })
    );

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(screen.getByRole("button", { name: /save note/i }));

    expect(await screen.findByText(/Could not save this note\./)).toBeInTheDocument();
    expect(screen.getByRole("alert")).toHaveTextContent(/Could not save this note\./);
  });

  it("hides Save and shows the revision link immediately when a ready personal version exists in the library", async () => {
    api.getLibrary.mockResolvedValue([
      {
        kind: "personal",
        topicId: 21,
        topicName: "Projectile Motion",
        subjectName: "Physics",
        noteId: 5,
        title: "My projectile notes",
        status: "ready",
        updatedAtUtc: "2026-12-13T10:05:00Z",
        requestFocus: null,
      },
    ]);

    renderPage();
    await screen.findByText("Projectile Motion");

    const link = await screen.findByRole("link", { name: /revision library/i });
    expect(link).toHaveAttribute("href", "/revision");
    expect(screen.queryByRole("button", { name: /save note/i })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^saved$/i })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /make my version/i })).not.toBeInTheDocument();
    expect(api.getMineById).not.toHaveBeenCalled();
  });

  it("resumes polling on load when a processing personal version exists in the library", async () => {
    api.getLibrary.mockResolvedValue([
      {
        kind: "personal",
        topicId: 21,
        topicName: "Projectile Motion",
        subjectName: "Physics",
        noteId: 7,
        title: "My projectile notes",
        status: "processing",
        updatedAtUtc: "2026-12-13T10:05:00Z",
        requestFocus: null,
      },
    ]);
    api.getMineById.mockResolvedValue(personalNote({ id: 7, status: "processing" }));

    renderPage();
    await screen.findByText("Projectile Motion");

    expect(await screen.findByText(/Preparing your version/i)).toBeInTheDocument();
    await waitFor(() => expect(api.getMineById).toHaveBeenCalledWith(7));
    expect(screen.getByRole("button", { name: /preparing/i })).toBeDisabled();
    expect(
      screen.queryByLabelText(/What should your version focus on/i)
    ).not.toBeInTheDocument();
  });

  it("starts idle with the focus field when the library personal version failed", async () => {
    api.getLibrary.mockResolvedValue([
      {
        kind: "personal",
        topicId: 21,
        topicName: "Projectile Motion",
        subjectName: "Physics",
        noteId: 5,
        title: "My projectile notes",
        status: "failed",
        updatedAtUtc: "2026-12-13T10:05:00Z",
        requestFocus: null,
      },
    ]);

    renderPage();
    await screen.findByText("Projectile Motion");

    expect(
      await screen.findByLabelText(/What should your version focus on\? \(optional\)/i)
    ).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /make my version/i })).toBeEnabled();
    expect(screen.queryByRole("link", { name: /revision library/i })).not.toBeInTheDocument();
    expect(api.getMineById).not.toHaveBeenCalled();
  });

  it("submits the trimmed focus text with the personal request and counts characters live", async () => {
    renderPage();
    await screen.findByText("Projectile Motion");

    const textarea = await screen.findByLabelText(
      /What should your version focus on\? \(optional\)/i
    );
    expect(textarea).toHaveAttribute(
      "placeholder",
      "e.g. More practice on vernier calliper readings; less on SI units"
    );
    expect((textarea as HTMLTextAreaElement).maxLength).toBe(500);

    fireEvent.change(textarea, { target: { value: "  vernier calliper readings  " } });
    expect(screen.getByText("29/500")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    await waitFor(() =>
      expect(api.requestPersonal).toHaveBeenCalledWith(21, "vernier calliper readings")
    );
  });

  it("retains the focus text when the personal request is rejected", async () => {
    api.requestPersonal.mockRejectedValue(
      new ApiError({ status: 429, title: "Too Many Requests", detail: "You can request another version in 23 hours." })
    );

    renderPage();
    await screen.findByText("Projectile Motion");

    const textarea = await screen.findByLabelText(
      /What should your version focus on\? \(optional\)/i
    );
    fireEvent.change(textarea, { target: { value: "vernier calliper readings" } });
    fireEvent.click(screen.getByRole("button", { name: /make my version/i }));

    expect(await screen.findByText(/You can request another version in 23 hours\./)).toBeInTheDocument();
    expect(
      screen.getByLabelText(/What should your version focus on\? \(optional\)/i)
    ).toHaveValue("vernier calliper readings");
    expect(screen.getByRole("button", { name: /make my version/i })).toBeEnabled();
  });

  it("invalidates the library query after a successful save so the toggle refetches", async () => {
    const savedItem = {
      kind: "saved",
      topicId: 21,
      topicName: "Projectile Motion",
      subjectName: "Physics",
      noteId: null,
      title: "Projectile Motion",
      status: "published",
      updatedAtUtc: "2026-12-13T09:00:00Z",
    };
    api.getLibrary.mockResolvedValueOnce([]).mockResolvedValue([savedItem]);

    renderPage();
    await screen.findByText("Projectile Motion");
    fireEvent.click(await screen.findByRole("button", { name: /save note/i }));

    await waitFor(() => expect(api.getLibrary.mock.calls.length).toBeGreaterThanOrEqual(2));
    expect(await screen.findByRole("button", { name: /^saved$/i })).toBeInTheDocument();
  });
});

describe("StudyNoteArticle videos", () => {
  it("falls back to a YouTube search link when no verified video exists", () => {
    render(
      <StudyNoteArticle
        note={{
          title: "Waves",
          content: "Wave content",
          keyConcepts: null,
          keyFormulas: null,
          workedExample: null,
          videoUrl: null,
          suggestedVideosJson: null,
          suggestedSearchQuery: "waves physics tutorial",
        }}
      />
    );

    const link = screen.getByRole("link", { name: /search youtube/i });
    expect(link).toHaveAttribute(
      "href",
      `https://www.youtube.com/results?search_query=${encodeURIComponent("waves physics tutorial")}`
    );
  });

  it("ignores malformed suggestedVideosJson instead of crashing", () => {
    render(
      <StudyNoteArticle
        note={{
          title: "Waves",
          content: "Wave content",
          keyConcepts: null,
          keyFormulas: null,
          workedExample: null,
          videoUrl: null,
          suggestedVideosJson: "{not json",
          suggestedSearchQuery: "waves",
        }}
      />
    );

    expect(screen.getByText("Waves")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /search youtube/i })).toHaveAttribute(
      "href",
      `https://www.youtube.com/results?search_query=${encodeURIComponent("waves")}`
    );
  });

  it("drops suggested videos whose URL is not https", () => {
    render(
      <StudyNoteArticle
        note={{
          title: "Waves",
          content: "Wave content",
          keyConcepts: null,
          keyFormulas: null,
          workedExample: null,
          videoUrl: null,
          suggestedVideosJson: JSON.stringify([
            { title: "Script video", url: "javascript:alert(1)", channel: "C", relevanceScore: 90 },
            { title: "Plain http video", url: "http://www.youtube.com/watch?v=http1", channel: "C", relevanceScore: 80 },
            { title: "Secure video", url: "https://www.youtube.com/watch?v=secure1", channel: "C2", relevanceScore: 70 },
          ]),
          suggestedSearchQuery: "waves",
        }}
      />
    );

    expect(screen.queryByText(/Script video/)).not.toBeInTheDocument();
    expect(screen.queryByText(/Plain http video/)).not.toBeInTheDocument();
    expect(screen.getByText(/Secure video/)).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /Script video/ })).not.toBeInTheDocument();
  });

  it("does not duplicate the primary video in the suggested list", () => {
    render(
      <StudyNoteArticle
        note={{
          title: "Waves",
          content: "Wave content",
          keyConcepts: null,
          keyFormulas: null,
          workedExample: null,
          videoUrl: "https://www.youtube.com/watch?v=primary",
          suggestedVideosJson: JSON.stringify([
            { title: "Same video", url: "https://www.youtube.com/watch?v=primary", channel: "C", relevanceScore: 90 },
            { title: "Other video", url: "https://www.youtube.com/watch?v=other", channel: "C2", relevanceScore: 70 },
          ]),
          suggestedSearchQuery: "waves",
        }}
      />
    );

    expect(screen.queryByText(/Same video/)).not.toBeInTheDocument();
    expect(screen.getByText(/Other video/)).toBeInTheDocument();
  });

  it("dedupes duplicate URLs within the suggested list itself", () => {
    render(
      <StudyNoteArticle
        note={{
          title: "Waves",
          content: "Wave content",
          keyConcepts: null,
          keyFormulas: null,
          workedExample: null,
          videoUrl: "https://www.youtube.com/watch?v=primary",
          suggestedVideosJson: JSON.stringify([
            { title: "First copy", url: "https://www.youtube.com/watch?v=dup", channel: "C", relevanceScore: 90 },
            { title: "Second copy", url: "https://www.youtube.com/watch?v=dup", channel: "C", relevanceScore: 80 },
            { title: "Other video", url: "https://www.youtube.com/watch?v=other", channel: "C2", relevanceScore: 70 },
            { title: "Other duplicate", url: "https://www.youtube.com/watch?v=other", channel: "C2", relevanceScore: 60 },
          ]),
          suggestedSearchQuery: "waves",
        }}
      />
    );

    expect(screen.getByText(/First copy/)).toBeInTheDocument();
    expect(screen.queryByText(/Second copy/)).not.toBeInTheDocument();
    expect(screen.getByText(/Other video/)).toBeInTheDocument();
    expect(screen.queryByText(/Other duplicate/)).not.toBeInTheDocument();
    const dupLinks = screen
      .getAllByRole("link")
      .filter((link) => link.getAttribute("href") === "https://www.youtube.com/watch?v=dup");
    expect(dupLinks).toHaveLength(1);
  });
});

function libraryItem(overrides: Record<string, unknown> = {}) {
  return {
    kind: "personal",
    topicId: 21,
    topicName: "Projectile Motion",
    subjectName: "Physics",
    noteId: 5,
    title: "My projectile notes",
    status: "ready",
    updatedAtUtc: "2026-12-13T10:05:00Z",
    ...overrides,
  };
}

function renderRevisionPage() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return render(<RevisionPage />, { wrapper });
}

describe("RevisionPage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    api.getLibrary.mockResolvedValue([]);
    api.getMineById.mockResolvedValue(
      personalNote({ status: "ready", title: "My projectile notes", content: "Personal projectile content" })
    );
  });

  it("renders a ready personal note and a saved note from the library payload", async () => {
    api.getLibrary.mockResolvedValue([
      libraryItem(),
      libraryItem({
        kind: "saved",
        topicId: 22,
        topicName: "Waves",
        noteId: null,
        title: "Wave Basics",
        status: "published",
        updatedAtUtc: "2026-12-13T09:00:00Z",
      }),
    ]);

    renderRevisionPage();

    expect(await screen.findByText("My projectile notes")).toBeInTheDocument();
    expect(screen.getByText("Wave Basics")).toBeInTheDocument();
    expect(screen.getByText("My generated notes")).toBeInTheDocument();
    expect(screen.getByText("Saved notes")).toBeInTheDocument();

    const savedLink = screen.getByRole("link", { name: /Wave Basics/i });
    expect(savedLink).toHaveAttribute("href", "/syllabus/topics/22");
  });

  it("shows Preparing… for a processing personal item", async () => {
    api.getLibrary.mockResolvedValue([libraryItem({ status: "processing", title: "Still cooking notes" })]);

    renderRevisionPage();

    expect(await screen.findByText("Still cooking notes")).toBeInTheDocument();
    expect(screen.getByText(/Preparing…/)).toBeInTheDocument();
  });

  it("expands a ready personal note via getMineById when clicked", async () => {
    api.getLibrary.mockResolvedValue([libraryItem()]);

    renderRevisionPage();
    fireEvent.click(await screen.findByRole("button", { name: /My projectile notes/i }));

    expect(await screen.findByText("Personal projectile content")).toBeInTheDocument();
    expect(api.getMineById).toHaveBeenCalledWith(5);
  });

  it("shows the generic failed message and no expand control for a failed personal item", async () => {
    api.getLibrary.mockResolvedValue([
      libraryItem({ status: "failed", title: "Failed personal notes" }),
    ]);

    renderRevisionPage();

    expect(await screen.findByText("Failed personal notes")).toBeInTheDocument();
    expect(screen.getByText("Failed")).toBeInTheDocument();
    expect(
      screen.getByText(
        /This version could not be generated\. Request a new version from the topic page\./
      )
    ).toBeInTheDocument();
    expect(
      screen.queryByRole("button", { name: /Failed personal notes/i })
    ).not.toBeInTheDocument();
  });

  it("omits the leading separator in the meta line when subject and topic names are empty", async () => {
    api.getLibrary.mockResolvedValue([
      libraryItem({ subjectName: "", topicName: "" }),
    ]);

    renderRevisionPage();

    expect(await screen.findByText("My projectile notes")).toBeInTheDocument();
    expect(screen.getByText("13 Dec 2026")).toBeInTheDocument();
    expect(screen.queryByText(/^·/)).not.toBeInTheDocument();
  });

  it("polls the personal-note detail while processing and stops polling on error", async () => {
    vi.useFakeTimers();
    try {
      api.getLibrary.mockResolvedValue([libraryItem()]);
      api.getMineById
        .mockResolvedValueOnce(personalNote({ status: "processing" }))
        .mockResolvedValueOnce(personalNote({ status: "processing" }))
        .mockRejectedValue(
          new ApiError({
            status: 500,
            title: "Server Error",
            detail: "Could not load this note detail.",
          })
        );

      renderRevisionPage();
      await act(async () => {
        await vi.advanceTimersByTimeAsync(0);
      });

      fireEvent.click(
        screen.getByRole("button", { name: /My projectile notes/i })
      );
      await act(async () => {
        await vi.advanceTimersByTimeAsync(0);
      });

      expect(api.getMineById).toHaveBeenCalledWith(5);
      expect(screen.getByText(/Preparing…/)).toBeInTheDocument();
      const callsWhileProcessing = api.getMineById.mock.calls.length;

      // While the detail is processing, the interval keeps refetching.
      await act(async () => {
        await vi.advanceTimersByTimeAsync(6000);
      });

      expect(api.getMineById.mock.calls.length).toBeGreaterThan(
        callsWhileProcessing
      );
      expect(screen.getByText(/Preparing…/)).toBeInTheDocument();

      // The next poll errors: polling must stop (error-guarded interval).
      await act(async () => {
        await vi.advanceTimersByTimeAsync(6000);
      });

      expect(
        screen.getByText(/Could not load this note detail\./)
      ).toBeInTheDocument();
      expect(screen.queryByText(/Preparing…/)).not.toBeInTheDocument();

      const callsAfterError = api.getMineById.mock.calls.length;
      await act(async () => {
        await vi.advanceTimersByTimeAsync(15000);
      });
      expect(api.getMineById.mock.calls.length).toBe(callsAfterError);
    } finally {
      vi.useRealTimers();
    }
  });

  it("shows the requested focus line for a personal item with a focus", async () => {
    api.getLibrary.mockResolvedValue([
      libraryItem({ requestFocus: "More practice on vernier calliper readings" }),
    ]);

    renderRevisionPage();

    expect(
      await screen.findByText(/Focus: More practice on vernier calliper readings/)
    ).toBeInTheDocument();
  });

  it("polls the library while an item is processing and stops once it is ready", async () => {
    vi.useFakeTimers();
    try {
      api.getLibrary
        .mockResolvedValueOnce([libraryItem({ status: "processing" })])
        .mockResolvedValue([libraryItem({ status: "ready" })]);

      renderRevisionPage();
      await act(async () => {
        await vi.advanceTimersByTimeAsync(0);
      });

      expect(screen.getByText(/Preparing…/)).toBeInTheDocument();
      const callsWhileProcessing = api.getLibrary.mock.calls.length;

      await act(async () => {
        await vi.advanceTimersByTimeAsync(6000);
      });

      expect(api.getLibrary.mock.calls.length).toBeGreaterThan(callsWhileProcessing);
      expect(screen.queryByText(/Preparing…/)).not.toBeInTheDocument();
      expect(screen.getByText("Ready")).toBeInTheDocument();

      const callsAfterReady = api.getLibrary.mock.calls.length;
      await act(async () => {
        await vi.advanceTimersByTimeAsync(15000);
      });
      expect(api.getLibrary.mock.calls.length).toBe(callsAfterReady);
    } finally {
      vi.useRealTimers();
    }
  });
});
