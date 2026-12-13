import type { MistakeStatusFilter } from "@/types/api";

export const queryKeys = {
  authMe: ["auth", "me"] as const,
  syllabus: ["syllabus"] as const,
  availability: (subjectId: number, topicId?: number | null) =>
    ["questions", "availability", subjectId, topicId ?? null] as const,
  dashboard: (subjectId?: number | null, topicId?: number | null) =>
    ["dashboard", subjectId ?? null, topicId ?? null] as const,
  attemptHistory: (params: {
    subjectId?: number | null;
    topicId?: number | null;
    page: number;
    pageSize: number;
  }) => ["attempts", "history", params] as const,
  attemptDetail: (attemptId: number) => ["attempts", "detail", attemptId] as const,
  mistakes: (status: MistakeStatusFilter, page: number, pageSize: number) =>
    ["mistakes", "list", status, page, pageSize] as const,
  mistakeCounts: ["mistakes", "count"] as const,
  mockHistory: (page: number, pageSize: number) =>
    ["mocks", "history", page, pageSize] as const,
  mockSummary: (attemptId: number) => ["mocks", "summary", attemptId] as const,
  studyNote: (topicId: number) => ["study-notes", topicId] as const,
  myStudyNotes: (page: number) =>
    ["study-notes", "mine", "list", page] as const,
  myStudyNote: (id: number) =>
    ["study-notes", "mine", "detail", id] as const,
  studyNoteLibrary: ["study-notes", "library"] as const,
  studyNoteJobs: (topicId?: number | null) =>
    ["study-notes", "admin", "jobs", topicId ?? null] as const,
  studyNoteReview: (page: number) =>
    ["study-notes", "admin", "review", page] as const,
  topicPrerequisites: (topicId: number) =>
    ["prerequisites", "topic", topicId] as const,
  weakFoundations: ["prerequisites", "weak-foundations"] as const,
  errorTaxonomy: ["analytics", "error-taxonomy"] as const,
  subjectAnalytics: (subjectId: number, kind: string, extra?: unknown) =>
    ["analytics", "subject", subjectId, kind, extra ?? null] as const,
  studentMetric: (kind: string, filters: Record<string, unknown>) =>
    ["analytics", "metrics", kind, filters] as const,
  adminReports: (page: number, pageSize: number) =>
    ["admin", "reports", page, pageSize] as const,
  adminQuestionLookup: (params: {
    examReference?: string;
    search?: string;
    limit?: number;
  }) => ["admin", "questions", "lookup", params] as const,
  adminJobStatus: (jobId: string) => ["admin", "jobs", jobId] as const,
  adminStudents: (params: Record<string, unknown>) =>
    ["admin", "students", "roster", params] as const,
  adminStudentSummary: (userId: number, range: Record<string, unknown>) =>
    ["admin", "students", "summary", userId, range] as const,
  adminStudentEngagement: (days: number) =>
    ["admin", "students", "engagement", days] as const,
};
