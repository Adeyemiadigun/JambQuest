export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

/* === AUTH === */
export interface RegisterRequest {
  email: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  refreshToken: string;
  email: string;
  userId: number;
  expiresAt: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface UserProfileDto {
  id: number;
  email: string;
  role: string;
  isActive: boolean;
  createdAt: string;
}

/* === SYLLABUS & QUESTIONS === */
export interface TopicDto {
  id: number;
  name: string;
  orderIndex: number;
  questionCount: number;
  hasPublishedStudyNote: boolean;
}

export interface SubjectDto {
  id: number;
  name: string;
  code: string;
  orderIndex: number;
  questionCount: number;
  topics: TopicDto[];
}

export interface QuestionOptionDto {
  id: number;
  optionLetter: string;
  optionText: string;
}

export interface QuestionDto {
  id: number;
  questionText: string;
  explanation: string | null;
  imageUrl: string | null;
  difficulty: string;
  year: number | null;
  examReference: string | null;
  hasDiagram: boolean;
  diagramDescription: string | null;
  options: QuestionOptionDto[];
}

export interface QuestionPoolAvailabilityDto {
  subjectId: number;
  topicId: number | null;
  totalQuestions: number;
  previouslyAnsweredQuestions: number;
  unseenQuestions: number;
  allQuestionsAnswered: boolean;
}

/* === ATTEMPTS & DIAGNOSTICS === */
export interface StartAttemptRequest {
  subjectId: number;
  topicId: number | null;
  timeLimitMinutes: number;
  questionCount?: number | null;
  attemptAll?: boolean;
  includePreviouslyAttempted?: boolean;
}

export interface StartAttemptResponse {
  attemptId: number;
  totalQuestions: number;
  timeLimitMinutes: number;
}

export interface SubmitAnswer {
  questionId: number;
  selectedOptionId: number | null;
  timeTakenSeconds: number;
}

export interface QuestionResult {
  questionId: number;
  questionText: string;
  selectedOptionId: number | null;
  correctOptionId: number;
  isCorrect: boolean;
  explanation: string | null;
  topicName: string;
  timeTakenSeconds: number;
  speedAccuracyDiagnosis: string | null;
  practiceAction: string | null;
}

export interface AttemptTimingSummaryDto {
  category: string;
  questionCount: number;
  diagnosis: string;
  practiceAction: string;
}

export interface TopStudyActionDto {
  rank: number;
  topicId: number;
  topicName: string;
  masteryScore: number;
  topicRecurrenceRate: number;
  yearsSinceLastAppearance: number;
  priorityScore: number;
  teacherAdvice: string;
}

export interface QuestionSkillMetricDto {
  skillType: string;
  questionsAnswered: number;
  correctAnswers: number;
  accuracy: number;
  practiceAction: string;
}

export interface SubmitAttemptResponse {
  attemptId: number;
  score: number;
  totalQuestions: number;
  percentage: number;
  passed: boolean;
  results: QuestionResult[];
  weakTopics: string[];
  timingDiagnostics: AttemptTimingSummaryDto[];
  topStudyActions: TopStudyActionDto[];
  questionTypeMetrics: QuestionSkillMetricDto[];
  recommendSmartRetake: boolean;
  newMistakesCount: number;
  updatedMistakesCount: number;
  resolvedMistakesCount: number;
  mockSummary: UtmeMockSummaryDto | null;
}

export interface AttemptDetail {
  id: number;
  score: number;
  totalQuestions: number;
  percentage: number;
  passed: boolean;
  startedAt: string;
  completedAt: string | null;
  results: QuestionResult[];
}

export interface AttemptHistoryItemDto {
  attemptId: number;
  subjectId: number;
  subjectName: string;
  topicId: number | null;
  topicName: string | null;
  scope: string;
  score: number;
  totalQuestions: number;
  percentage: number;
  startedAt: string;
  completedAt: string | null;
  timeSpentSeconds: number;
}

export interface MasteryItem {
  topicId: number;
  topicName: string;
  bestScore: number;
  attempts: number;
  mastered: boolean;
}

export interface SubjectMetricDto {
  subjectId: number | null;
  subjectName: string;
  completedAttempts: number;
  averageScore: number;
}

export interface TopicMetricDto {
  topicId: number;
  topicName: string;
  completedAttempts: number;
  questionsAnswered: number;
  correctAnswers: number;
  accuracy: number;
  bestScore: number;
  mastered: boolean;
}

export interface DashboardDto {
  currentStreak: number;
  longestStreak: number;
  totalAttempts: number;
  averageScore: number;
  masteries: MasteryItem[];
  weakTopics: string[];
  subjects: SubjectMetricDto[];
  topics: TopicMetricDto[];
  topStudyActions: TopStudyActionDto[];
  questionTypeMetrics: QuestionSkillMetricDto[];
  weakFoundations: WeakFoundationDto[] | null;
  errorTaxonomy: ErrorTaxonomyDto | null;
}

/* === TIER 2: MISTAKE BANK & SMART RETAKE === */
export type MistakeStatusFilter = "active" | "resolved" | "all";

export interface MistakeBankItemDto {
  id: number;
  questionId: number;
  questionText: string;
  topicId: number;
  topicName: string;
  status: string;
  consecutiveCorrect: number;
  timesMissed: number;
  relapseCount: number;
  firstMissedAt: string;
  lastMissedAt: string;
  lastCorrectAt: string | null;
  resolvedAt: string | null;
}

export interface MistakeBankCountsDto {
  activeCount: number;
  resolvedCount: number;
  relapseCount: number;
}

export interface CreateSmartRetakeRequest {
  sourceAttemptId: number;
  subjectId: number;
  topicId?: number | null;
  questionCount?: number;
  timeLimitMinutes?: number;
}

export interface SmartRetakeItemDto {
  questionId: number;
  role: "missed" | "sibling" | "fallback" | string;
  sourceMistakeEntryId: number | null;
  variationType: string | null;
}

export interface SmartRetakeResponse {
  attemptId: number;
  totalQuestions: number;
  timeLimitMinutes: number;
  items: SmartRetakeItemDto[];
}

/* === TIER 3: UTME MOCKS, PREREQUISITES & ERROR TAXONOMY === */
export interface StartUtmeMockRequest {
  subjectIds: number[];
  targetCutoff?: number | null;
  /** Omit to let the server derive the clock from the assembled paper size. */
  timeLimitMinutes?: number | null;
  seed?: number | null;
}

export interface MockSubjectCountDto {
  subjectId: number;
  subjectName: string;
  questionCount: number;
}

export interface StartUtmeMockResponse {
  attemptId: number;
  totalQuestions: number;
  timeLimitMinutes: number;
  subjectCounts: MockSubjectCountDto[];
  targetCutoff: number | null;
  isFullMock: boolean;
}

export interface UtmeMockSubjectBreakdownDto {
  subjectId: number;
  subjectName: string;
  correct: number;
  total: number;
  percentage: number;
  projectedContribution: number;
}

export interface UtmeMockSummaryDto {
  attemptId: number;
  targetCutoff: number | null;
  projectedScore: number;
  gapToCutoff: number;
  cutoffStatus: "on_track" | "at_risk" | "below_target" | "not_set" | string;
  first30Accuracy: number | null;
  last30Accuracy: number | null;
  accuracyDrop: number | null;
  fatigueLevel: "none" | "mild" | "moderate" | "severe" | string;
  timedAnswerCount: number;
  subjectBreakdown: UtmeMockSubjectBreakdownDto[];
  completedAt: string | null;
  diagnosis: string;
  isFullMock: boolean;
}

export interface TopicPrerequisiteDto {
  topicId: number;
  topicName: string;
  prerequisiteTopicId: number;
  prerequisiteTopicName: string;
  strength: number;
}

export interface WeakFoundationDto {
  topicId: number;
  topicName: string;
  bestScore: number;
  prerequisiteTopicId: number;
  prerequisiteTopicName: string;
  prerequisiteBestScore: number;
  strength: number;
  advice: string;
}

export type ErrorCategory =
  | "forgot_formula"
  | "unit_conversion_arithmetic"
  | "misread_question"
  | "did_not_understand_concept";

export interface TagAnswerErrorRequest {
  category: ErrorCategory;
}

export interface AnswerErrorTagDto {
  attemptId: number;
  questionId: number;
  category: ErrorCategory;
  taggedAt: string;
}

export interface ErrorCategoryShareDto {
  category: ErrorCategory | string;
  label: string;
  taggedMisses: number;
  share: number;
  advice: string;
}

export interface ErrorTaxonomyDto {
  totalTaggedMisses: number;
  hasSufficientData: boolean;
  topCategory: ErrorCategoryShareDto | null;
  categories: ErrorCategoryShareDto[];
}

/* === STUDY NOTES, ANALYTICS & REPORTS === */
export interface StudyNoteDto {
  topicId: number;
  title: string;
  content: string;
  keyConcepts: string | null;
  keyFormulas: string | null;
  workedExample: string | null;
  videoUrl: string | null;
  status?: string;
  aiGrade?: number | null;
  aiGradeBreakdownJson?: string | null;
  suggestedVideosJson?: string | null;
  suggestedSearchQuery?: string | null;
  isAiGenerated?: boolean;
}

export interface StudentStudyNoteDto {
  id: number;
  userId: number;
  topicId: number;
  title: string;
  content: string;
  keyConcepts: string | null;
  keyFormulas: string | null;
  workedExample: string | null;
  videoUrl: string | null;
  suggestedVideosJson: string | null;
  suggestedSearchQuery: string | null;
  status: string;
  aiGrade: number | null;
  errorMessage: string | null;
  createdAtUtc: string;
  completedAtUtc: string | null;
  requestFocus?: string | null;
}

export interface StudyNoteJobDto {
  jobId: string;
  kind: string;
  topicId: number;
  studentStudyNoteId: number | null;
  requestedByUserId: number;
  status: string;
  attemptCount: number;
  finalScore: number | null;
  error: string | null;
  enqueuedAtUtc: string;
  startedAtUtc: string | null;
  completedAtUtc: string | null;
}

/** Body returned with 202 by POST /study-notes/topic/{topicId}/generate. */
export type StudyNoteGenerationJobStatus = StudyNoteJobDto;

export interface StudyNoteReviewItemDto {
  topicId: number;
  topicName: string;
  subjectName: string;
  status: string;
  aiGrade: number | null;
  aiGradeBreakdownJson: string | null;
  suggestedVideosJson: string | null;
  title: string;
}

export interface RevisionLibraryItemDto {
  kind: string;
  topicId: number;
  topicName: string;
  subjectName: string;
  noteId: number | null;
  title: string;
  status: string;
  updatedAtUtc: string;
  requestFocus?: string | null;
}

export type StudyNoteReviewAction = "approve" | "reject";

export interface ReviewStudyNoteRequest {
  action: StudyNoteReviewAction;
}

export interface YearlyTrendDto {
  year: number;
  questionCount: number;
  recurrenceRate: number;
}

export interface TopicTrendDto {
  topicId: number;
  topicName: string;
  yearlyTrends: YearlyTrendDto[];
}

export interface HotTopicDto {
  topicId: number;
  topicName: string;
  totalQuestions: number;
  recurrenceRate: number;
  lastYearSeen: number;
}

export interface OverdueTopicDto {
  topicId: number;
  topicName: string;
  totalQuestions: number;
  yearsSinceLastAppearance: number;
}

export interface QuestionModelDto {
  id: number;
  modelName: string;
  description: string | null;
  totalOccurrences: number;
  firstYearSeen: number;
  lastYearSeen: number;
  avgYearsBetween: number;
  difficultyProfile: string | null;
}

export interface ReportQuestionRequest {
  reason: string;
  description?: string | null;
}

/* === STUDENT METRIC GRAPHS === */
export type MetricGranularity = "day" | "week" | "month";
export type MetricAttemptType = "practice" | "mock" | "all";
export type MetricOutcome = "passed" | "failed" | "all";

export interface StudentMetricFilters {
  subjectId?: number | null;
  topicId?: number | null;
  fromUtc?: string | null;
  toUtc?: string | null;
  granularity?: MetricGranularity;
  attemptType?: MetricAttemptType;
  outcome?: MetricOutcome;
}

export interface MetricTrendResponse<T> {
  granularity: MetricGranularity;
  fromUtc: string;
  toUtc: string;
  buckets: T[];
}

export interface ScoreTrendBucket {
  period: string;
  averageScore: number;
  attemptCount: number;
  questionCount: number;
}

export interface AttemptVolumeBucket {
  period: string;
  totalAttempts: number;
  passed: number;
  failed: number;
}

export interface AccuracyTrendBucket {
  period: string;
  accuracy: number;
  questionsAnswered: number;
  correctAnswers: number;
}

export interface StudyTimeBucket {
  period: string;
  totalSeconds: number;
  questionCount: number;
}

export interface MasteryByTopicItem {
  topicId: number;
  topicName: string;
  bestScore: number;
  attempts: number;
  mastered: boolean;
}

export interface MasteryByTopicResponse {
  topics: MasteryByTopicItem[];
}

/* === ADMIN PORTAL === */
export interface QuestionModelJobStatus {
  jobId: string;
  subjectId: number;
  similarityThreshold: number;
  status: "queued" | "running" | "completed" | "failed" | "cancelled" | string;
  computedModels: number | null;
  error: string | null;
  enqueuedAtUtc: string;
  startedAtUtc: string | null;
  completedAtUtc: string | null;
}

export interface AdminQuestionSummaryDto {
  id: number;
  questionText: string;
  examReference: string;
  year: number | null;
  hasDiagram: boolean;
  imageUrl: string | null;
  subject: string;
  topic: string;
}

export interface QuestionReportDto {
  id: number;
  questionId: number;
  questionText: string;
  userId: number | null;
  reason: string;
  description: string | null;
  status: string;
  createdAt: string;
}

export type ResolveReportAction = "reviewed" | "dismissed" | "reopen";

export interface CreateTopicPrerequisiteRequest {
  topicId: number;
  prerequisiteTopicId: number;
  strength?: number;
}

export interface UpsertStudyNoteRequest {
  title: string;
  content: string;
  keyConcepts?: string | null;
  keyFormulas?: string | null;
  workedExample?: string | null;
  videoUrl?: string | null;
}

export interface QuestionBankQuestionDto {
  question_number: number;
  exam_reference: string;
  question: string;
  has_diagram: boolean;
  options: Record<string, string>;
  correct_answer: string;
  explanation: string;
  diagram_description?: string | null;
  image_url?: string | null;
}

export interface QuestionBankChapterDto {
  chapter: number;
  title: string;
  questions: QuestionBankQuestionDto[];
}

export interface QuestionBankImportDto {
  book: string;
  author: string;
  part: number;
  part_title: string;
  chapters: QuestionBankChapterDto[];
  bonus_section?: QuestionBankChapterDto | null;
}

/* === ADMIN STUDENT ANALYTICS === */
export type StudentActivityStatus =
  | "all"
  | "active"
  | "idle"
  | "dormant"
  | "never_active";

export type AdminStudentSort =
  | "lastActive"
  | "joined"
  | "attempts"
  | "studyMinutes"
  | "avgScore"
  | "streak";

export interface AdminStudentRowDto {
  userId: number;
  email: string;
  joinedAt: string;
  lastActiveAt: string | null;
  lastAttemptAt: string | null;
  isActive: boolean;
  status: Exclude<StudentActivityStatus, "all">;
  attemptCount: number;
  practiceCount: number;
  mockCount: number;
  studyMinutes: number;
  averageScorePercentage: number;
  passRate: number;
  currentStreak: number;
  longestStreak: number;
}

export interface AdminStudentProfileDto {
  userId: number;
  email: string;
  joinedAt: string;
  lastActiveAt: string | null;
  isActive: boolean;
  status: Exclude<StudentActivityStatus, "all">;
  currentStreak: number;
  longestStreak: number;
}

export interface AdminStudentTotalsDto {
  attemptCount: number;
  studyMinutes: number;
  averageScorePercentage: number;
  passRate: number;
  questionsAnswered: number;
  accuracy: number;
  mocksCompleted: number;
}

export interface AdminStudentSubjectDto {
  subjectId: number;
  subjectName: string;
  attemptCount: number;
  questionsAnswered: number;
  accuracy: number;
  averageScorePercentage: number;
  masteredTopics: number;
  totalTopics: number;
}

export interface AdminStudentAttemptDto {
  attemptId: number;
  completedAt: string | null;
  attemptType: string;
  subjectName: string | null;
  topicName: string | null;
  score: number;
  totalQuestions: number;
  percentage: number;
  passed: boolean;
  timeSpentSeconds: number;
}

export interface AdminStudentMockDto {
  attemptId: number;
  completedAt: string | null;
  projectedScore: number;
  targetCutoff: number | null;
  cutoffStatus: string;
  fatigueLevel: string;
}

export interface AdminStudentSummaryDto {
  profile: AdminStudentProfileDto;
  totals: AdminStudentTotalsDto;
  subjects: AdminStudentSubjectDto[];
  recentAttempts: AdminStudentAttemptDto[];
  mocks: AdminStudentMockDto[];
  errorTaxonomy: ErrorTaxonomyDto;
  // AdminStudentSummaryDto sends bare lists (List<ScoreTrendDto> /
  // List<StudyTimeDto>), not the MetricTrendResponse wrapper used by /analytics.
  scoreTrend: ScoreTrendBucket[];
  studyTime: StudyTimeBucket[];
  fromUtc: string;
  toUtc: string;
}

export interface AdminStudentEngagementDayDto {
  date: string;
  attemptingStudents: number;
  attempts: number;
  studyMinutes: number;
}

export interface AdminStudentEngagementDto {
  days: number;
  generatedAtUtc: string;
  totalStudents: number;
  activeToday: number;
  activeLast7: number;
  activeLast30: number;
  newLast7: number;
  newLast30: number;
  attemptsLast7: number;
  studyMinutesLast7: number;
  medianStudyMinutesPerActiveStudent: number;
  inactiveOver7Days: number;
  neverActive: number;
  daily: AdminStudentEngagementDayDto[];
}

export interface AdminStudentRosterParams {
  search?: string | null;
  status?: StudentActivityStatus;
  sort?: AdminStudentSort;
  direction?: "asc" | "desc";
  page?: number;
  pageSize?: number;
}
