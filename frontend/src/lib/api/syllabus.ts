import { apiRequest } from "./client";
import type {
  PagedResult,
  QuestionDto,
  QuestionPoolAvailabilityDto,
  SubjectDto,
} from "@/types/api";

export const syllabusApi = {
  getSyllabus: () => apiRequest<SubjectDto[]>("/syllabus", { method: "GET" }),

  getPoolAvailability: (subjectId: number, topicId?: number | null) =>
    apiRequest<QuestionPoolAvailabilityDto>("/questions/availability", {
      method: "GET",
      query: { subjectId, topicId },
    }),

  getQuestionsForTopic: (topicId: number, page = 1, pageSize = 50) =>
    apiRequest<PagedResult<QuestionDto>>(`/questions/topic/${topicId}`, {
      method: "GET",
      query: { page, pageSize },
    }),
};
