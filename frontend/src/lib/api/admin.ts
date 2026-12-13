import { apiRequest } from "./client";
import type {
  AdminQuestionSummaryDto,
  AdminStudentEngagementDto,
  AdminStudentRosterParams,
  AdminStudentRowDto,
  AdminStudentSummaryDto,
  CreateTopicPrerequisiteRequest,
  PagedResult,
  QuestionBankImportDto,
  QuestionModelJobStatus,
  QuestionReportDto,
  ResolveReportAction,
  ReviewStudyNoteRequest,
  StudyNoteDto,
  StudyNoteGenerationJobStatus,
  StudyNoteJobDto,
  StudyNoteReviewItemDto,
  TopicPrerequisiteDto,
  UpsertStudyNoteRequest,
} from "@/types/api";

export const adminApi = {
  /* === ANALYTICS & COMPUTE JOBS === */
  computeTrends: (subjectId: number) =>
    apiRequest<{ computed: number }>(
      `/admin/analytics/compute-trends/${subjectId}`,
      { method: "POST" }
    ),

  enqueueQuestionModels: (subjectId: number, similarityThreshold = 0.82) =>
    apiRequest<QuestionModelJobStatus>(
      `/admin/analytics/compute-question-models/${subjectId}`,
      {
        method: "POST",
        query: { similarityThreshold },
      }
    ),

  getJobStatus: (jobId: string) =>
    apiRequest<QuestionModelJobStatus>(`/admin/analytics/jobs/${jobId}`),

  /* === QUESTION BANK IMPORT === */
  importQuestionBankJson: (payload: QuestionBankImportDto) =>
    apiRequest<{ imported: number }>("/admin/question-bank/import", {
      method: "POST",
      body: payload,
    }),

  uploadQuestionBankFile: (file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiRequest<{ imported: number }>("/admin/question-bank/upload", {
      method: "POST",
      body: formData,
    });
  },

  /* === QUESTIONS & DIAGRAMS === */
  lookupQuestions: (params: {
    examReference?: string;
    search?: string;
    limit?: number;
  }) =>
    apiRequest<AdminQuestionSummaryDto[]>("/admin/questions/lookup", {
      query: {
        examReference: params.examReference?.trim() || undefined,
        search: params.search?.trim() || undefined,
        limit: params.limit ?? 30,
      },
    }),

  attachQuestionImage: (questionId: number, file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    return apiRequest<{ imageUrl: string }>(
      `/admin/questions/${questionId}/image`,
      {
        method: "POST",
        body: formData,
      }
    );
  },

  detachQuestionImage: (questionId: number) =>
    apiRequest<void>(`/admin/questions/${questionId}/image`, {
      method: "DELETE",
    }),

  /* === TOPIC PREREQUISITES === */
  createPrerequisite: (payload: CreateTopicPrerequisiteRequest) =>
    apiRequest<TopicPrerequisiteDto>("/admin/topic-prerequisites", {
      method: "POST",
      body: payload,
    }),

  deletePrerequisite: (topicId: number, prerequisiteTopicId: number) =>
    apiRequest<void>(
      `/admin/topic-prerequisites/${topicId}/${prerequisiteTopicId}`,
      { method: "DELETE" }
    ),

  /* === STUDY NOTES === */
  upsertStudyNote: (topicId: number, payload: UpsertStudyNoteRequest) =>
    apiRequest<StudyNoteDto>(`/study-notes/topic/${topicId}`, {
      method: "PUT",
      body: payload,
    }),

  generateStudyNote: (topicId: number) =>
    apiRequest<StudyNoteGenerationJobStatus>(
      `/study-notes/topic/${topicId}/generate`,
      { method: "POST" }
    ),

  getAdminStudyNote: (topicId: number) =>
    apiRequest<StudyNoteDto>(`/study-notes/admin/topic/${topicId}`, {
      method: "GET",
    }),

  getStudyNoteJobs: (params: {
    topicId?: number | null;
    status?: string | null;
    page?: number;
    pageSize?: number;
  } = {}) =>
    apiRequest<PagedResult<StudyNoteJobDto>>("/study-notes/admin/jobs", {
      method: "GET",
      query: {
        topicId: params.topicId ?? undefined,
        status: params.status ?? undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 20,
      },
    }),

  getStudyNoteReviewQueue: (page = 1, pageSize = 20) =>
    apiRequest<PagedResult<StudyNoteReviewItemDto>>(
      "/study-notes/admin/review",
      {
        method: "GET",
        query: { page, pageSize },
      }
    ),

  reviewStudyNote: (topicId: number, payload: ReviewStudyNoteRequest) =>
    apiRequest<void>(`/study-notes/admin/topic/${topicId}/review`, {
      method: "POST",
      body: payload,
    }),

  /* === REPORTS TRIAGE === */
  getOpenReports: (page = 1, pageSize = 20) =>
    apiRequest<PagedResult<QuestionReportDto>>("/admin/reports", {
      query: { page, pageSize },
    }),

  resolveReport: (reportId: number, action: ResolveReportAction) =>
    apiRequest<void>(`/admin/reports/${reportId}/${action}`, {
      method: "POST",
    }),
};

export const adminStudentApi = {
  getRoster: (params: AdminStudentRosterParams = {}) =>
    apiRequest<PagedResult<AdminStudentRowDto>>("/admin/students", {
      query: {
        search: params.search?.trim() || undefined,
        status: params.status,
        sort: params.sort,
        direction: params.direction,
        page: params.page,
        pageSize: params.pageSize,
      },
    }),

  getEngagement: (days = 30) =>
    apiRequest<AdminStudentEngagementDto>("/admin/students/engagement", {
      query: { days },
    }),

  getSummary: (
    userId: number,
    range: { fromUtc?: string | null; toUtc?: string | null } = {}
  ) =>
    apiRequest<AdminStudentSummaryDto>(
      `/admin/students/${userId}/summary`,
      {
        query: {
          fromUtc: range.fromUtc || undefined,
          toUtc: range.toUtc || undefined,
        },
      }
    ),
};
