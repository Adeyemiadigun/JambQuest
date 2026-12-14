import { apiRequest } from "./client";
import type {
  AccuracyTrendBucket,
  AttemptVolumeBucket,
  ErrorTaxonomyDto,
  HotTopicDto,
  MasteryByTopicResponse,
  MetricAttemptType,
  MetricGranularity,
  MetricOutcome,
  MetricTrendResponse,
  MistakeBankCountsDto,
  MistakeBankItemDto,
  MistakeStatusFilter,
  OverdueTopicDto,
  PagedResult,
  QuestionModelDto,
  RevisionLibraryItemDto,
  ScoreTrendBucket,
  StartUtmeMockRequest,
  StartUtmeMockResponse,
  StudentStudyNoteDto,
  StudyNoteDto,
  StudyTimeBucket,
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

  requestPersonal: (topicId: number, focusText?: string) => {
    const trimmedFocus = focusText?.trim() ?? "";
    return apiRequest<StudentStudyNoteDto>(
      `/study-notes/topic/${topicId}/request-personal`,
      trimmedFocus
        ? { method: "POST", body: { focusText: trimmedFocus } }
        : { method: "POST" }
    );
  },

  getMine: (page = 1, pageSize = 20) =>
    apiRequest<PagedResult<StudentStudyNoteDto>>("/study-notes/mine", {
      method: "GET",
      query: { page, pageSize },
    }),

  getMineById: (noteId: number) =>
    apiRequest<StudentStudyNoteDto>(`/study-notes/mine/${noteId}`, {
      method: "GET",
    }),

  save: (topicId: number) =>
    apiRequest<void>(`/study-notes/topic/${topicId}/save`, {
      method: "POST",
    }),

  unsave: (topicId: number) =>
    apiRequest<void>(`/study-notes/topic/${topicId}/save`, {
      method: "DELETE",
    }),

  getLibrary: () =>
    apiRequest<RevisionLibraryItemDto[]>("/study-notes/library", {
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

interface MetricQuery {
  subjectId?: number | null;
  topicId?: number | null;
  fromUtc?: string | null;
  toUtc?: string | null;
  granularity?: MetricGranularity;
  attemptType?: MetricAttemptType;
  outcome?: MetricOutcome;
}

function toMetricQuery(filters: MetricQuery) {
  return {
    subjectId: filters.subjectId ?? undefined,
    topicId: filters.topicId ?? undefined,
    fromUtc: filters.fromUtc ?? undefined,
    toUtc: filters.toUtc ?? undefined,
    granularity: filters.granularity ?? "day",
    attemptType: filters.attemptType ?? "practice",
  };
}

export const metricsApi = {
  getScoreTrend: (filters: MetricQuery = {}) =>
    apiRequest<MetricTrendResponse<ScoreTrendBucket>>(
      "/analytics/metrics/score-trend",
      {
        method: "GET",
        query: {
          ...toMetricQuery(filters),
          outcome: filters.outcome ?? "all",
        },
      }
    ),

  getAttemptVolume: (filters: MetricQuery = {}) =>
    apiRequest<MetricTrendResponse<AttemptVolumeBucket>>(
      "/analytics/metrics/attempt-volume",
      {
        method: "GET",
        query: toMetricQuery(filters),
      }
    ),

  getAccuracyTrend: (filters: MetricQuery = {}) =>
    apiRequest<MetricTrendResponse<AccuracyTrendBucket>>(
      "/analytics/metrics/accuracy-trend",
      {
        method: "GET",
        query: toMetricQuery(filters),
      }
    ),

  getStudyTime: (filters: MetricQuery = {}) =>
    apiRequest<MetricTrendResponse<StudyTimeBucket>>(
      "/analytics/metrics/study-time",
      {
        method: "GET",
        query: toMetricQuery(filters),
      }
    ),

  getMasteryByTopic: (filters: {
    subjectId?: number | null;
    fromUtc?: string | null;
    toUtc?: string | null;
  } = {}) =>
    apiRequest<MasteryByTopicResponse>("/analytics/metrics/mastery-by-topic", {
      method: "GET",
      query: {
        subjectId: filters.subjectId ?? undefined,
        fromUtc: filters.fromUtc ?? undefined,
        toUtc: filters.toUtc ?? undefined,
      },
    }),
};
