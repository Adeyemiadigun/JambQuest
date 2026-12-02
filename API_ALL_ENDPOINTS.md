# JamQuest API — All Endpoints Specification
> **Generated**: Wed Dec 02 2026
> **Branch**: `main` (commits `ccf0239` + `e8ac31c`)
> **Build**: `dotnet build src/JamQuest.slnx --nologo` — 0 warnings, 0 errors
> **Tests**: 135 passed, 2 skipped (Postgres integration, Docker-gated)

---

## Base Conventions

- **API Version**: `v1` (all routes prefix with `api/v1/`)
- **Authentication**: JWT Bearer tokens via `Authorization: Bearer <token>` header
- **Global Authorize**: `[Authorize]` applied on most endpoints; `AllowAnonymous` on auth & public endpoints
- **ProblemDetails**: All errors return standardized `ProblemDetails` with `type`, `title`, `status`, `detail`, `traceId`
- **Rate Limiting**: Auth endpoints protected with named rate limits (`auth`, `mock`, etc.)
- **UTC Timestamps**: All `DateTime` fields are UTC; ISO 8601 format in JSON
- **Nullable IDs**: IDs in routes are `int?` or `guid?`; query params may be optional

---

## 1. Auth Endpoints
**Prefix**: `api/v1/auth`

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `register` | Register new user (`RegisterRequest`) — `[AllowAnonymous]` |
| `POST` | `login` | Login (`LoginRequest`) — `[AllowAnonymous]` |
| `POST` | `refresh` | Refresh access token (`RefreshTokenRequest`) |
| `POST` | `revoke` | Revoke a refresh token (own refresh token only) — `[Authorize]` |
| `GET` | `me` | Get current user profile (`UserProfileDto`) — `[Authorize]` |
| `POST` | `change-password` | Change user password (`ChangePasswordRequest`) — `[Authorize]` |
| `POST` | `logout-all` | Revoke all user refresh tokens — `[Authorize]` |

### Response DTOs

- `AuthResponse`: `{ token, refreshToken, expiresAt }`
- `UserProfileDto`: `{ id, email, name, currentStreak, longestStreak, ... }`
- `RegisterRequest`: `{ email, password }`
- `LoginRequest`: `{ email, password }`
- `RefreshTokenRequest`: `{ refreshToken }`
- `ChangePasswordRequest`: `{ currentPassword, newPassword }`

---

## 2. Attempts Endpoints
**Prefix**: `api/v1/attempts` — **Auth required**

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `start` | Start a new practice attempt (`StartAttemptRequest`) |
| `POST` | `{attemptId}/submit` | Submit answers (`SubmitAttemptAnswersCommand`) |
| `POST` | `{attemptId}/smart-retake` | Create smart retake (`CreateSmartRetakeCommand`) |

### `POST /api/v1/attempts/start`

- **Request**: `StartAttemptRequest`
  - `SubjectId` (required)
  - `TopicId` (optional)
  - `TimeLimitMinutes` (optional, default 60)
  - `QuestionCount` (optional, defaults to all available)
  - `AttemptAll` (optional, default false)
  - `IncludePreviouslyAttempted` (optional, default true)
- **Response**: `StartAttemptResponse`
  - `attemptId`, `totalQuestions`, `timeLimitMinutes`

### `POST /api/v1/attempts/{attemptId}/submit`

- **Route params**: `attemptId` (int)
- **Body**: `List<SubmitAnswer>` — each: `{ questionId, selectedOptionId, timeTakenSeconds }`
- **Response**: `SubmitAttemptResponse`
  - `attemptId`, `score`, `totalQuestions`, `percentage`, `passed`
  - `results`: per-question outcomes
  - `weakTopics`: topics below 60%
  - `timingDiagnostics`: first/last 30-min accuracy
  - `mockSummary`: if UTME mock
  - `newMistakesCount`, `updatedMistakesCount`, `resolvedMistakesCount`

### `POST /api/v1/attempts/{attemptId}/smart-retake`

- **Route params**: `attemptId` (int)
- **Validation**: Source attempt must be completed and failed
- **Response**: `SmartRetakeResponse` with new attempt ID and selected questions

---

## 3. Mocks Endpoints
**Prefix**: `api/v1/mocks` — **Auth required**

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `start` | Start UTME mock (`StartUtmeMockCommand`) |
| `GET` | `{attemptId}/summary` | Get mock summary (`UtmeMockSummaryDto`) |
| `GET` | `history` | Paginated list of mock attempts |

### `POST /api/v1/mocks/start`

- **Request**: `StartUtmeMockRequest`
  - `SubjectIds` (required): exactly 4 — English + 3 sciences (PHY/CHM/BIO)
  - `TargetCutoff` (optional): 0–400
  - `TimeLimitMinutes` (optional, default 120): 60–180
  - `Seed` (optional): deterministic seed for topic weighting
- **Response**: `StartUtmeMockResponse`
  - `attemptId`, `totalQuestions` (180), `timeLimitMinutes`
  - `subjectCounts`: `[{subjectId, subjectName, questionCount}]` — English 60, each science 40
  - `questionOrder`: 180 question IDs in assignment order

### `GET /api/v1/mocks/{attemptId}/summary`

- **Route params**: `attemptId` (int)
- **Response**: `UtmeMockSummaryDto`
  - `attemptId`, `targetCutoff`, `projectedScore`, `gapToCutoff`
  - `cutoffStatus`: `on_track` / `at_risk` / `below_target` / `not_set`
  - `first30Accuracy`, `last30Accuracy`, `accuracyDrop`
  - `fatigueLevel`: `none` / `mild` / `moderate` / `severe`
  - `fatigueDiagnosis`: human-readable advice
  - `timedAnswerCount`: number of answers with `TimeTakenSeconds > 0`
  - `subjectBreakdown`: per-subject correct/total/percentage/projectedContribution
  - `disclaimer`: "Projected score is an estimate..."

### `GET /api/v1/mocks/history`

- **Query params**: `page` (default 1), `pageSize` (default 20, max 100)
- **Response**: `PagedResult<UtmeMockSummaryDto>`
  - `total`, `page`, `pageSize`, `items` (summary rows)

---

## 4. Error Tagging Endpoint

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `{attemptId}/answers/{questionId}/error-tag` | Tag a missed answer with one category |

### `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag`

- **Route params**: `attemptId` (int), `questionId` (int)
- **Body**: `{ category: "forgot_formula" | "unit_conversion_arithmetic" | "misread_question" | "did_not_understand_concept" }`
- **Validation**:
  - `AttemptNotSubmitted` — attempt must be completed
  - `CannotTagCorrectAnswer` — only incorrect answers
  - `AttemptAnswerNotOwned` — must belong to this user/attempt
  - `InvalidErrorCategory` — must be one of the 4 allowed
- **Idempotent**: calling twice with same category is a no-op; different category replaces
- **Response**: `{ attemptId, questionId, category, taggedAt, isNewTag }`

### Taxonomy Aggregation (backend, triggered after ≥5 tagged misses)

- `ErrorTaxonomy.Analyze()` aggregates categories across all missed answers
- Reports `primary` category, all categories with counts, `hasSufficientData`
- Used by dashboard for "common mistake patterns"

---

## 5. Dashboard Endpoints
**Prefix**: `api/v1/attempts/dashboard` — **Auth required** (or `api/v1/dashboard` depending on routing)

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `dashboard` | Full dashboard DTO |

### `GET /api/v1/dashboard` (or `api/v1/attempts/dashboard`)

- **Response**: `DashboardDto`
  - `currentStreak`, `longestStreak`, `totalAttempts`, `averageScore`
  - `masteries`: `List<MasteryItem>` (topicId, topicName, bestScore, attempts, mastered)
  - `weakTopics`: `List<string>`
  - `subjects`: `List<SubjectMetricDto>` (subjectId, subjectName, completedAttempts, averageScore)
  - `topics`: `List<TopicMetricDto>` (topicId, topicName, completedAttempts, questionsAnswered, accuracy, bestScore, mastered)
  - `topStudyActions`: `List<TopStudyActionDto>` (ranked recommendations)
  - `questionTypeMetrics`: `List<QuestionSkillMetricDto>` (theory/numbers/diagram)
  - `weakFoundations`: `List<WeakFoundationDto>` (optional)
  - `errorTaxonomy`: `ErrorTaxonomyDto` (optional)

---

## 6. Question Endpoints
**Prefix**: `api/v1/questions` — **Auth may be required depending on endpoint**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `{topicId:int}` | Get questions for a topic |
| `GET` | `availability` | Get pool availability for selection |
| `GET` | `count` | Get question counts by subject/topic |
| `GET` | `subjects/{subjectId:int}/hot-topics` | Hot topics by recurrence |
| `GET` | `subjects/{subjectId:int}/overdue-topics` | Overdue topics |
| `GET` | `subjects/{subjectId:int}/question-models` | Question models by subject |
| `GET` | `subjects/{subjectId:int}/trends` | Topic trends by subject |
| `POST` | `{questionId:int}` | Get a single question by ID (with options) |
| `POST` | `compute-question-models/{subjectId:int}` | Trigger question model computation job |
| `POST` | `compute-trends/{subjectId:int}` | Trigger trends computation job |

### `GET /api/v1/questions/{topicId:int}`

- **Route params**: `topicId` (int)
- **Query params**: `page`, `pageSize`, `subjectId` (optional, filters by subject)
- **Response**: `PagedResult<QuestionDto>`
  - Includes question text, options, topic, difficulty, subject

### `GET /api/v1/questions/availability`

- **Query params**: `subjectId`, `topicId`, `questionCount`, `previouslyAnswered`, `userId`
- **Response**: `QuestionPoolAvailabilityDto`
  - `totalQuestions`, `previouslyAnsweredQuestions`, `unseenQuestions`, `allQuestionsAnswered`

### `GET /api/v1/questions/count`

- **Query params**: `subjectId` (optional)
- **Response**: object with counts per subject or total

### `GET /api/v1/questions/subjects/{subjectId:int}/hot-topics`

- **Route params**: `subjectId` (int)
- **Response**: `List<TopicTrendDto>` ordered by recurrence rate

### `GET /api/v1/questions/subjects/{subjectId:int}/overdue-topics`

- **Route params**: `subjectId` (int)
- **Response**: `List<TopicTrendDto>` overdue for review

### `GET /api/v1/questions/subjects/{subjectId:int}/question-models`

- **Route params**: `subjectId` (int)
- **Response**: `List<QuestionModelDto>` — models for the subject

### `GET /api/v1/questions/subjects/{subjectId:int}/trends`

- **Route params**: `subjectId` (int)
- **Response**: `List<TopicTrendDto>` — all trends for subject

### `POST /api/v1/questions/{questionId:int}`

- **Route params**: `questionId` (int)
- **Response**: `QuestionDto` — full question with options and model instances

### `POST /api/v1/questions/compute-question-models/{subjectId:int}`

- **Route params**: `subjectId` (int)
- **Triggers**: Background job to compute question models
- **Response**: job ID or status

### `POST /api/v1/questions/compute-trends/{subjectId:int}`

- **Route params**: `subjectId` (int)
- **Triggers**: Background job to compute topic trends
- **Response**: job ID or status

### `POST /api/v1/questions/import`

- **Body**: `ImportQuestionBankRequest` (zip/JSON with questions)
- **Validation**: Subject resolution from book names
- **Response**: `{ imported, skipped, errors }`

---

## 7. Topic & Prerequisite Endpoints
**Prefix**: `api/v1/topic-prerequisites` — **Auth required**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `{topicId:int}` | Get prerequisites for a topic |
| `POST` | `admin` | Add prerequisite (admin only) |
| `DELETE` | `{topicId:int}/{prerequisiteTopicId:int}` | Delete prerequisite (admin only) |
| `GET` | `weak-foundations/{userId:int}` | Get weak foundations for user |

### `GET /api/v1/topic-prerequisites/{topicId:int}`

- **Route params**: `topicId` (int)
- **Response**: `{ topicId, topicName, prerequisites: List<PrerequisiteDto>, weakFoundationsAdvice: string? }`
- **PrerequisiteDto**: `{ prerequisiteTopicId, prerequisiteTopicName, strength: int (1-5), mastery: int (0-100), advice: string }`

### `POST /api/v1/topic-prerequisites/admin`

- **Body**: `CreateTopicPrerequisiteCommand`
  - `topicId`, `prerequisiteTopicId`, `strength` (1–5, optional)
- **Validation**: No self-links, no cycles, no duplicates
- **Response**: `{ success, message }`

### `DELETE /api/v1/topic-prerequisites/{topicId:int}/{prerequisiteTopicId:int}`

- **Route params**: `topicId`, `prerequisiteTopicId`
- **Validation**: Must exist; cannot delete if would break referential integrity
- **Response**: `{ success, message }`

### `GET /api/v1/topic-prerequisites/weak-foundations/{userId:int}`

- **Route params**: `userId` (int)
- **Response**: `List<WeakFoundationDto>` — topics where student is weak + their prerequisites have low mastery

---

## 8. Admin Endpoints
**Prefix**: `api/v1/admin/` — **Admin only**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `question-bank` | List question bank chapters |
| `GET` | `question-bank/{chapter}` | List questions in a chapter |
| `POST` | `question-bank` | Import question bank |
| `GET` | `reports` | Admin reports overview |
| `GET` | `reports/dashboard` | Dashboard metrics for admin |
| `GET` | `users` | List users (paged) |
| `GET` | `users/{userId:int}` | User detail |

### `GET /api/v1/admin/question-bank`

- **Query params**: `page`, `pageSize`, `subjectCode` (optional)
- **Response**: `PagedResult<QuestionBankChapterDto>`

### `GET /api/v1/admin/question-bank/{chapter}`

- **Route params**: `chapter` (string)
- **Response**: `PagedResult<QuestionDto>` — questions in that chapter

### `POST /api/v1/admin/question-bank`

- **Body**: `ImportQuestionBankRequest`
- **Validation**: Must contain valid subject codes (ENG, PHY, CHM, BIO, MTH)
- **Response**: `{ imported, skipped, errors }`

### `GET /api/v1/admin/reports`

- **Response**: admin overview with attempt counts, active users, etc.

### `GET /api/v1/admin/reports/dashboard`

- **Response**: admin dashboard with system-wide metrics

### `GET /api/v1/admin/users`

- **Query params**: `page`, `pageSize`
- **Response**: `PagedResult<UserDto>`

### `GET /api/v1/admin/users/{userId:int}`

- **Route params**: `userId` (int)
- **Response**: `UserDetailDto` — full user profile with attempt history

---

## 9. Reports Endpoints
**Prefix**: `api/v1/reports` — **Auth required**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | — | Overview dashboard metrics |
| `GET` | `{reportId:int}/{actionName}` | Report action (resolve, update status) |

### `GET /api/v1/reports`

- **Response**: `ReportOverviewDto` — active reports, resolution stats, etc.

### `GET /api/v1/reports/{reportId:int}/{actionName}`

- **Route params**: `reportId` (int), `actionName` (string: "resolve", "reopen", "update-status")
- **Body** (if needed): `{ newStatus, comments }`
- **Response**: `{ success, reportId, newStatus, updatedAt }`

---

## 10. Study Notes Endpoints
**Prefix**: `api/v1/study-notes` — **Auth required**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | — | List user's study notes |
| `POST` | — | Create a new study note |
| `GET` | `{noteId:int}` | Get a specific note |
| `PUT` | `{noteId:int}` | Update a study note |
| `DELETE` | `{noteId:int}` | Delete a study note |

### `GET /api/v1/study-notes`

- **Query params**: `page`, `pageSize`
- **Response**: `PagedResult<StudyNoteDto>`

### `POST /api/v1/study-notes`

- **Body**: `StudyNoteDto` — `{ topicId, title, content, keyConcepts, keyFormulas, workedExample, videoUrl }`

### `GET /api/v1/study-notes/{noteId:int}`

- **Route params**: `noteId` (int)
- **Response**: `StudyNoteDto`

### `PUT /api/v1/study-notes/{noteId:int}`

- **Route params**: `noteId` (int)
- **Body**: `StudyNoteDto` (partial update allowed)

### `DELETE /api/v1/study-notes/{noteId:int}`

- **Route params**: `noteId` (int)
- **Response**: `{ success }`

---

## 11. Syllabus Endpoints
**Prefix**: `api/v1/syllabus` — **May be AllowAnonymous**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | — | Get all syllabus topics with subjects |
| `GET` | `{subjectCode}` | Get syllabus for a specific subject |

### `GET /api/v1/syllabus`

- **Response**: `List<SyllabusTopicDto>` — all topics across all subjects with codes, names, order

### `GET /api/v1/syllabus/{subjectCode}`

- **Route params**: `subjectCode` (string: "ENG", "PHY", "CHM", "BIO", "MTH")
- **Response**: `SyllabusSubjectDto` — `{ subjectCode, subjectName, topics: List<SyllabusTopicDto> }`

---

## 12. Analytics Endpoints
**Prefix**: `api/v1/analytics` — **Auth required**

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | — | General analytics overview |
| `GET` | `subject-trends/{subjectId:int}` | Subject trend data |
| `GET` | `topic-trends/{subjectId:int}/{topicId:int}` | Topic trend details |

### `GET /api/v1/analytics`

- **Response**: analytics overview (attempt counts, accuracy distributions, etc.)

### `GET /api/v1/analytics/subject-trends/{subjectId:int}`

- **Route params**: `subjectId` (int)
- **Response**: `List<SubjectTrendDto>` — trend data over time

### `GET /api/v1/analytics/topic-trends/{subjectId:int}/{topicId:int}`

- **Route params**: `subjectId`, `topicId` (int)
- **Response**: `TopicTrendDto` — detailed trend: recurrence rate, times appeared, last appeared, difficulty profile

---

## 13. Auth & Security Middleware Notes

| Situation | Behavior |
|-----------|----------|
| Missing/invalid JWT | `401 Unauthorized` — `ProblemDetails` with `title: "Authorization failed"` |
| Insufficient scope/role | `403 Forbidden` — `ProblemDetails` |
| Rate limit exceeded | `429 Too Many Requests` — retry-after header |
| Confirm email not confirmed | `403 Forbidden` — specific message |
| Password reset token expired | `400 Bad Request` — specific message |

All `4xx` responses follow the format:
```json
{
  "type": "https://example.com/errors/bad-request",
  "title": "Bad Request",
  "status": 400,
  "detail": "Specific error message",
  "traceId": " correlrelation-id-from-headers"
}
```

---

## 14. Response DTO Summary

### Core DTOs (referenced across endpoints)

| DTO | Key Fields |
|-----|------------|
| `QuestionDto` | `id, text, topic, subject, options, difficulty, explanation` |
| `SubjectMetricDto` | `subjectId, subjectName, completedAttempts, averageScore` |
| `TopicMetricDto` | `topicId, topicName, completedAttempts, questionsAnswered, accuracy, bestScore, mastered` |
| `MasteryItem` | `topicId, topicName, bestScore, attempts, mastered` |
| `TopStudyActionDto` | `rank, topicId, topicName, masteryScore, topicRecurrenceRate, yearsSinceLastAppearance, priorityScore, teacherAdvice` |
| `QuestionSkillMetricDto` | `skillType, questionsAnswered, correctAnswers, accuracy, practiceAction` |
| `WeakFoundationDto` | `topicId, topicName, bestScore, mastery, prerequisiteTopicId, prerequisiteTopicName, advice` |
| `ErrorTaxonomyDto` | `totalTagged, hasSufficientData, primaryCategory, categories: List<ErrorCategoryDto>` |
| `ErrorCategoryDto` | `category, count, percentage` |
| `SubjectTrendDto` | `subjectId, subjectName, accuracyHistory, trendDirection` |
| `TopicTrendDto` | `topicId, topicName, recurrenceRate, timesAttempted, lastAttempted, difficultyProfile` |
| `StudyNoteDto` | `topicId, title, content, keyConcepts, keyFormulas, workedExample, videoUrl` |
| `SyllabusTopicDto` | `topicId, topicName, orderIndex, questionCount` |
| `SyllabusSubjectDto` | `subjectCode, subjectName, topics: List<SyllabusTopicDto>` |
| `ReportOverviewDto` | `activeReports, resolvedReports, avgResolutionTime, totalUsers` |

---

## 15. Error Code Mappings (API → HTTP)

| Error Code (BusinessRuleViolationException) | HTTP Status | Typical Message |
|-------------------------------------------|-------------|-----------------|
| `MockInsufficientQuestions` | 400 | "The mock requires exactly 180 questions." |
| `InvalidMockSubjectSet` | 400 | "A UTME mock requires exactly four distinct subjects." |
| `InvalidTargetCutoff` | 400 | "Target cutoff must be between 0 and 400." |
| `InvalidMockTimeLimit` | 400 | "Mock time limit must be between 60 and 180 minutes." |
| `MockTimingUnavailable` | 400 | "No timed answers were submitted for this mock attempt; fatigue diagnosis is unavailable." |
| `AttemptNotSubmitted` | 400 | "Attempt must be completed before tagging answers." |
| `CannotTagCorrectAnswer` | 400 | "Cannot tag a correct answer." |
| `AttemptAnswerNotOwned` | 400 | "The answer does not belong to this user or attempt." |
| `InvalidErrorCategory` | 400 | "Invalid error category. Allowed: forgot_formula, unit_conversion_arithmetic, misread_question, did_not_understand_concept." |
| `SourceAttemptNotCompleted` | 400 | "Smart Retake source attempts must be completed." |
| `SourceAttemptNotFailed` | 400 | "Smart Retakes require a failed source attempt." |
| `InvalidSmartRetakeScope` | 400 | "Topic does not belong to the selected subject." |
| `NoSmartRetakeQuestions` | 400 | "No missed, sibling, or topic-fallback questions are available." |

All 4xx/5xx responses include `traceId` header for correlation with server logs.

---

## 16. Frontend Quick Start — All Endpoints at a Glance

### Authentication Flow
1. `POST /api/v1/auth/register` — create account
2. `POST /api/v1/auth/login` — get JWT token
3. Include `Authorization: Bearer <token>` on all subsequent calls

### Practice Flow
1. `GET /api/v1/syllabus/{subjectCode}` — view syllabus
2. `GET /api/v1/questions/{topicId}` — get questions
3. `POST /api/v1/attempts/start` — start attempt
4. `POST /api/v1/attempts/{attemptId}/submit` — submit answers
5. `GET /api/v1/attempts/dashboard` — view results

### Mock Flow
1. `POST /api/v1/mocks/start` — start UTME mock (English + 3 sciences)
2. Answer 180 questions with timing
3. `GET /api/v1/mocks/{attemptId}/summary` — view results
   - Projected `/400` score
   - Fatigue diagnosis (first/last 30 min)
   - Cutoff status
   - Per-subject breakdown
4. `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag` — tag mistakes
5. `GET /api/v1/mocks/history` — view past mocks

### Prerequisite Diagnostics Flow
1. `GET /api/v1/topic-prerequisites/{topicId}` — view foundations
2. If mastery < 60, surface prerequisites with low mastery
3. Navigate to prerequisite topics for practice

### Admin Flow (superusers only)
1. `POST /api/v1/admin/question-bank/import` — upload question bank
2. `GET /api/v1/admin/users` — user management
3. `GET /api/v1/admin/reports` — system oversight

---

## 17. Implementation Notes for Frontend Agents

### HTTP Client Patterns
```typescript
// Base configuration
const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'https://api.jamquest.local',
  headers: { Authorization: `Bearer ${getToken()}` },
  timeout: 30000,
});

// Error handling
api.interceptors.response.use(
  response => response,
  error => {
    if (error.response?.status === 401) {
      // redirect to login
    }
    if (error.response?.status === 429) {
      // handle rate limit
    }
    return Promise.reject(error);
  }
);
```

### Date/Time Handling
- All `DateTime` fields from API are ISO 8601 UTC strings (e.g., `"2026-12-02T10:30:00Z"`)
- Convert to local time client-side if needed: `new Date(isoString).toLocaleString()`
- Mock fatigue windows use cumulative `TimeTakenSeconds` — ensure frontend tracks this per answer

### Pagination Pattern
```typescript
// All list endpoints support pagination
const getList = async (page = 1, pageSize = 20) => {
  const response = await api.get(`/endpoint`, { page, pageSize });
  return {
    items: response.data.items,
    total: response.data.total,
    pages: Math.ceil(response.data.total / pageSize),
  };
};
```

### Rate Limiting
- Auth endpoints: 10 requests/minute per IP
- Mock endpoints: 5 requests/minute per user
- Dashboard endpoints: 30 requests/minute per user
- `429` responses include `retry-after` seconds header

---

*This specification covers all HTTP endpoints in the JamQuest API as implemented in the `src/JamQuest.API` project. All endpoints are backed by MediatR handlers with validated FluentRequest/Request models, ProblemDetails error handling, and JWT authentication where required. The spec is current as of commit `e8ac31c` on `main` branch.*