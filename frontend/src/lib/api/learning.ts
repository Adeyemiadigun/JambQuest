import { apiRequest } from "./client";
import type {
  ErrorTaxonomyDto,
  HotTopicDto,
  MistakeBankCountsDto,
  MistakeBankItemDto,
  MistakeStatusFilter,
  OverdueTopicDto,
  PagedResult,
  QuestionModelDto,
  StartUtmeMockRequest,
  StartUtmeMockResponse,
  StudyNoteDto,
  TopicPrerequisiteDto,
  TopicTrendDto,
  UtmeMockSummaryDto,
  WeakFoundationDto,
} from "@/types/api";

export const mocksApi = {
  start: (payload: StartUtmeMockRequest) =>
    apiRequest<StartUtmeMockResponse>("/mocks/start", {
      method: "POST",
      body: payload,
    }),

  getSummary: (attemptId: number) =>
    apiRequest<UtmeMockSummaryDto>(`/mocks/${attemptId}/summary`, {
      method: "GET",
    }),

  getHistory: (page = 1, pageSize = 20) =>
    apiRequest<PagedResult<UtmeMockSummaryDto>>("/mocks/history", {
      method: "GET",
      query: { page, pageSize },
    }),
};

export const mistakesApi = {
  list: (status: MistakeStatusFilter = "active", page = 1, pageSize = 20) =>
    apiRequest<PagedResult<MistakeBankItemDto>>("/mistakes", {
      method: "GET",
      query: { status, page, pageSize },
    }),

  counts: () =>
    apiRequest<MistakeBankCountsDto>("/mistakes/count", { method: "GET" }),
};

export const studyNotesApi = {
  getByTopic: (topicId: number) =>
    apiRequest<StudyNoteDto>(`/study-notes/topic/${topicId}`, {
      method: "GET",
    }),
};

export const prerequisitesApi = {
  getWeakFoundations: () =>
    apiRequest<WeakFoundationDto[]>("/topic-prerequisites/weak-foundations", {
      method: "GET",
    }),

  getForTopic: (topicId: number) =>
    apiRequest<TopicPrerequisiteDto[]>(`/topic-prerequisites/${topicId}`, {
      method: "GET",
    }),
};

export const analyticsApi = {
  getErrorTaxonomy: () =>
    apiRequest<ErrorTaxonomyDto>("/analytics/error-taxonomy", { method: "GET" }),

  getSubjectTrends: (subjectId: number) =>
    apiRequest<TopicTrendDto[]>(`/analytics/subjects/${subjectId}/trends`, {
      method: "GET",
    }),

  getHotTopics: (subjectId: number, limit = 10) =>
    apiRequest<HotTopicDto[]>(`/analytics/subjects/${subjectId}/hot-topics`, {
      method: "GET",
      query: { limit },
    }),

  getOverdueTopics: (subjectId: number, limit = 10) =>
    apiRequest<OverdueTopicDto[]>(
      `/analytics/subjects/${subjectId}/overdue-topics`,
      {
        method: "GET",
        query: { limit },
      }
    ),

  getQuestionModels: (subjectId: number, page = 1, pageSize = 20) =>
    apiRequest<PagedResult<QuestionModelDto>>(
      `/analytics/subjects/${subjectId}/question-models`,
      {
        method: "GET",
        query: { page, pageSize },
      }
    ),
};
