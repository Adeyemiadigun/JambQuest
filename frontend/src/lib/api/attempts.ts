import { apiRequest } from "./client";
import type {
  AnswerErrorTagDto,
  AttemptDetail,
  AttemptHistoryItemDto,
  CreateSmartRetakeRequest,
  DashboardDto,
  ErrorCategory,
  PagedResult,
  QuestionDto,
  ReportQuestionRequest,
  SmartRetakeResponse,
  StartAttemptRequest,
  StartAttemptResponse,
  SubmitAnswer,
  SubmitAttemptResponse,
} from "@/types/api";

export const attemptsApi = {
  start: (payload: StartAttemptRequest) =>
    apiRequest<StartAttemptResponse>("/attempts/start", {
      method: "POST",
      body: payload,
    }),

  getQuestions: (attemptId: number, page = 1, pageSize = 100) =>
    apiRequest<PagedResult<QuestionDto>>(`/attempts/${attemptId}/questions`, {
      method: "GET",
      query: { page, pageSize },
    }),

  getAllQuestions: async (attemptId: number): Promise<QuestionDto[]> => {
    const firstPage = await attemptsApi.getQuestions(attemptId, 1, 100);
    if (firstPage.totalPages <= 1) {
      return firstPage.items;
    }

    const remainingPages = await Promise.all(
      Array.from({ length: firstPage.totalPages - 1 }, (_, index) =>
        attemptsApi.getQuestions(attemptId, index + 2, 100)
      )
    );

    return [
      ...firstPage.items,
      ...remainingPages.flatMap((page) => page.items),
    ];
  },

  submit: (attemptId: number, answers: SubmitAnswer[]) =>
    apiRequest<SubmitAttemptResponse>(`/attempts/${attemptId}/submit`, {
      method: "POST",
      body: answers,
    }),

  getDetail: (attemptId: number) =>
    apiRequest<AttemptDetail>(`/attempts/${attemptId}`, { method: "GET" }),

  createSmartRetake: (payload: CreateSmartRetakeRequest) =>
    apiRequest<SmartRetakeResponse>("/attempts/smart-retake", {
      method: "POST",
      body: payload,
    }),

  tagAnswerError: (attemptId: number, questionId: number, category: ErrorCategory) =>
    apiRequest<AnswerErrorTagDto>(
      `/attempts/${attemptId}/answers/${questionId}/error-tag`,
      {
        method: "POST",
        body: { category },
      }
    ),

  getHistory: (params: {
    subjectId?: number | null;
    topicId?: number | null;
    page?: number;
    pageSize?: number;
  }) =>
    apiRequest<PagedResult<AttemptHistoryItemDto>>("/attempts/history", {
      method: "GET",
      query: {
        subjectId: params.subjectId,
        topicId: params.topicId,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 20,
      },
    }),

  getDashboard: (subjectId?: number | null, topicId?: number | null) =>
    apiRequest<DashboardDto>("/attempts/dashboard", {
      method: "GET",
      query: { subjectId, topicId },
    }),

  reportQuestion: (questionId: number, payload: ReportQuestionRequest) =>
    apiRequest<void>(`/reports/questions/${questionId}`, {
      method: "POST",
      body: payload,
    }),
};
