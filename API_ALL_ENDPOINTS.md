# JamQuest API — Complete Endpoint Specification

> **Scope**: every HTTP endpoint exposed by `src/JamQuest.API` (64 controller routes).
> **Verified against**: controllers in `src/JamQuest.API/Controllers/`, DTOs in `src/JamQuest.Application/DTOs/`, and `Program.cs`.
> **JSON casing**: camelCase (System.Text.Json default for ASP.NET Core).
> **Date/time**: every `DateTime` is UTC and serialized as ISO 8601 (`"2026-12-02T10:30:00Z"`).

---

## Base Conventions

| Concern | Behaviour |
|---|---|
| Base path | `api/v1/...` |
| Auth | JWT Bearer: `Authorization: Bearer <accessToken>` |
| Errors | RFC 7807 `application/problem+json` with `type`, `title`, `status`, `detail`, `instance`, `traceId` |
| Validation errors | `ValidationProblemDetails` with `errors: { field: [messages] }` |
| Pagination | `PagedResult<T>` = `{ items, page, pageSize, totalCount, totalPages }` |
| Rate limits | Global 120 req/min per partition; `auth` 15/min sliding per IP; `admin-compute` 5/min; `admin-upload` 30/min. `429` includes `Retry-After` seconds. |
| Correlation | Responses carry `X-Correlation-ID`; ProblemDetails carries `traceId`. |
| Timestamps | UTC only. |
| Answer safety | `QuestionDto.explanation` is always `null` before submission; `QuestionOptionDto` never contains `isCorrect`. |

### Endpoint inventory

| # | Group | Prefix | Auth |
|---|---|---|---|
| 1 | Auth | `api/v1/auth` | mixed (`AllowAnonymous` on register/login/refresh) |
| 2 | Syllabus | `api/v1/syllabus` | user |
| 3 | Questions | `api/v1/questions` | user |
| 4 | Attempts | `api/v1/attempts` | user |
| 5 | Mocks | `api/v1/mocks` | user |
| 6 | Mistakes | `api/v1/mistakes` | user |
| 7 | Study notes | `api/v1/study-notes` | user / admin |
| 8 | Topic prerequisites | `api/v1/topic-prerequisites` | user |
| 9 | Analytics | `api/v1/analytics` | user |
| 10 | Reports | `api/v1/reports` | user |
| 11 | Admin analytics | `api/v1/admin/analytics` | admin |
| 12 | Admin question bank | `api/v1/admin/question-bank` | admin (`CanUploadQuestions`) |
| 13 | Admin questions | `api/v1/admin/questions` | admin |
| 14 | Admin reports | `api/v1/admin/reports` | admin (`CanViewReports`) |
| 15 | Admin topic prerequisites | `api/v1/admin/topic-prerequisites` | admin |
| 16 | Admin students | `api/v1/admin/students` | admin |

Admin policies (`Program.cs`): `Admin`, `CanUploadQuestions`, `CanViewReports` all require role `Admin`.

---

## 1. Auth — `api/v1/auth`

| Method | Route | Auth / limit | Request | Success | Errors |
|---|---|---|---|---|---|
| `POST` | `/register` | anonymous, `auth` | `RegisterRequest` | `201 AuthResponse` | 400, 409 |
| `POST` | `/login` | anonymous, `auth` | `LoginRequest` | `200 AuthResponse` | 401 |
| `POST` | `/refresh` | anonymous, `auth` | `RefreshTokenRequest` | `200 AuthResponse` | 401 |
| `POST` | `/revoke` | user | `RefreshTokenRequest` | `204` | 403 |
| `GET` | `/me` | user | — | `200 UserProfileDto` | 401 |
| `POST` | `/change-password` | user, `auth` | `ChangePasswordRequest` | `204` | 400, 401 |
| `POST` | `/logout-all` | user | — | `204` | — |

```jsonc
// AuthResponse
{ "token": "...", "refreshToken": "...", "email": "a@b.com", "userId": 7, "expiresAt": "2026-12-02T10:30:00Z" }

// UserProfileDto
{ "id": 7, "email": "a@b.com", "role": "Student", "isActive": true, "createdAt": "2026-01-04T09:00:00Z" }

// RegisterRequest / LoginRequest
{ "email": "a@b.com", "password": "••••••••" }

// RefreshTokenRequest
{ "refreshToken": "..." }

// ChangePasswordRequest
{ "currentPassword": "••••••••", "newPassword": "••••••••" }
```

Notes:
- `register` returns `201` with a `Location` header pointing at `GET /api/v1/auth/me`.
- Refresh tokens rotate on every `/refresh`; `/revoke` only revokes a token owned by the caller.
- `/logout-all` revokes every active refresh token for the user.

---

## 2. Syllabus — `api/v1/syllabus`

| Method | Route | Auth | Success | Errors |
|---|---|---|---|---|
| `GET` | `/` | user | `200 List<SubjectDto>` | 401 |

`SubjectDto` includes its topics; this is the only syllabus endpoint (there is no `/syllabus/{subjectCode}`).

```jsonc
[
  {
    "id": 1,
    "name": "English Language",
    "code": "ENG",
    "orderIndex": 1,
    "questionCount": 620,
    "topics": [
      { "id": 11, "name": "Synonyms", "orderIndex": 1, "questionCount": 90 }
    ]
  }
]
```

---

## 3. Questions — `api/v1/questions`

| Method | Route | Auth | Query | Success | Errors |
|---|---|---|---|---|---|
| `GET` | `/topic/{topicId:int}` | user | `page=1`, `pageSize=50` | `200 PagedResult<QuestionDto>` | 400, 401 |
| `GET` | `/availability` | user | `subjectId` (required), `topicId?` | `200 QuestionPoolAvailabilityDto` | 400, 401 |

There is **no** `GET /questions/{topicId}`, no single-question GET, and no question `count` endpoint.

```jsonc
// QuestionDto (delivery shape)
{
  "id": 101,
  "questionText": "A body moves ...",
  "explanation": null,            // always null before submit
  "imageUrl": null,
  "difficulty": "medium",
  "year": 2023,
  "examReference": "JAMB/PHY/2023/12",
  "hasDiagram": false,
  "diagramDescription": null,
  "options": [
    { "id": 9001, "optionLetter": "A", "optionText": "..." },
    { "id": 9002, "optionLetter": "B", "optionText": "..." }
  ]
}

// QuestionPoolAvailabilityDto
{
  "subjectId": 2, "topicId": 21,
  "totalQuestions": 120, "previouslyAnsweredQuestions": 40,
  "unseenQuestions": 80, "allQuestionsAnswered": false
}
```

---

## 4. Attempts — `api/v1/attempts`

| Method | Route | Request / query | Success | Errors |
|---|---|---|---|---|
| `POST` | `/start` | `StartAttemptRequest` | `201 StartAttemptResponse` | 400, 404 |
| `POST` | `/{attemptId:int}/submit` | `List<SubmitAnswer>` | `200 SubmitAttemptResponse` | 400, 403, 404, 409 |
| `GET` | `/{attemptId:int}` | — | `200 AttemptDetail` | 403, 404 |
| `GET` | `/{attemptId:int}/questions` | `page=1`, `pageSize=50` | `200 PagedResult<QuestionDto>` | 403, 404 |
| `POST` | `/smart-retake` | `CreateSmartRetakeRequest` | `201 SmartRetakeResponse` | 400, 409 |
| `POST` | `/{attemptId:int}/answers/{questionId:int}/error-tag` | `TagAnswerErrorRequest` | `200 AnswerErrorTagDto` | 400, 403, 404 |
| `GET` | `/history` | `subjectId?`, `topicId?`, `page=1`, `pageSize=20` | `200 PagedResult<AttemptHistoryItemDto>` | 401 |
| `GET` | `/dashboard` | `subjectId?`, `topicId?` | `200 DashboardDto` | 401 |

> `/history` and `/dashboard` exclude UTME mock attempts (`attemptType != "utme_mock"`). Mock history lives under `/api/v1/mocks/history`.

### 4.1 Start attempt

```jsonc
// StartAttemptRequest
{
  "subjectId": 2,
  "topicId": 21,                  // null => whole-subject random pool
  "timeLimitMinutes": 30,
  "questionCount": 20,            // ignored when attemptAll = true
  "attemptAll": false,            // true => use the entire available pool
  "includePreviouslyAttempted": true
}
```

Selection semantics:
- `attemptAll = true` → the full eligible pool is used; `questionCount` **must be omitted/null** (sending both is a `400` validation error: "AttemptAll and QuestionCount are mutually exclusive").
- `attemptAll = false` → `questionCount ?? 20` questions are drawn (`questionCount` must be 1..200).
- `timeLimitMinutes` must be 1..240.
- `includePreviouslyAttempted = false` → only unseen questions are eligible; if none remain, `NoUnattemptedQuestions`.
- `topicId` must belong to `subjectId`, otherwise `InvalidTopic`.

Business rules: `NoQuestionsAvailable`, `NoUnattemptedQuestions`, `InvalidTopic`.

```jsonc
// StartAttemptResponse
{ "attemptId": 500, "totalQuestions": 20, "timeLimitMinutes": 30 }
```

### 4.2 Submit attempt

Body is a JSON **array** (may be empty):

```jsonc
[
  { "questionId": 101, "selectedOptionId": 9002, "timeTakenSeconds": 42 },
  { "questionId": 102, "selectedOptionId": null, "timeTakenSeconds": 0 }
]
```

```jsonc
// SubmitAttemptResponse
{
  "attemptId": 500,
  "score": 14,
  "totalQuestions": 20,
  "percentage": 70.0,
  "passed": true,
  "results": [
    {
      "questionId": 101,
      "questionText": "...",
      "selectedOptionId": 9002,
      "correctOptionId": 9001,
      "isCorrect": false,
      "explanation": "Because ...",
      "topicName": "Projectile Motion",
      "timeTakenSeconds": 42,
      "speedAccuracyDiagnosis": "rushed",
      "practiceAction": "Review ..."
    }
  ],
  "weakTopics": ["Projectile Motion"],
  "timingDiagnostics": [
    { "category": "fast_wrong", "questionCount": 3, "diagnosis": "...", "practiceAction": "..." }
  ],
  "topStudyActions": [ /* TopStudyActionDto */ ],
  "questionTypeMetrics": [ /* QuestionSkillMetricDto */ ],
  "recommendSmartRetake": true,
  "newMistakesCount": 4,
  "updatedMistakesCount": 2,
  "resolvedMistakesCount": 1,
  "mockSummary": null
}
```

`mockSummary` is populated only when the submitted attempt is a UTME mock.

### 4.3 Attempt detail

```jsonc
// AttemptDetail — explanations are available after submission
{
  "id": 500,
  "score": 14,
  "totalQuestions": 20,
  "percentage": 70.0,
  "passed": true,
  "startedAt": "2026-12-02T09:00:00Z",
  "completedAt": "2026-12-02T09:24:00Z",
  "results": [ /* QuestionResult[] */ ]
}
```

### 4.4 Attempt questions

Returns the attempt's assigned questions in order, with `explanation: null`. Ownership is enforced (`403` for another user's attempt, `404` if missing).

### 4.5 Smart retake

```jsonc
// CreateSmartRetakeRequest
{
  "sourceAttemptId": 500,
  "subjectId": 2,
  "topicId": 21,          // optional
  "questionCount": 10,    // 5..40
  "timeLimitMinutes": 30  // 1..240
}
```

Pool order: missed questions → unseen `QuestionModel` siblings → topic fallback. Each item is tagged with `role` = `missed | sibling | fallback`.

```jsonc
// SmartRetakeResponse
{
  "attemptId": 501,
  "totalQuestions": 10,
  "timeLimitMinutes": 30,
  "items": [
    { "questionId": 101, "role": "missed", "sourceMistakeEntryId": 44, "variationType": null }
  ]
}
```

Rules: `SourceAttemptNotCompleted`, `SourceAttemptNotFailed`, `InvalidQuestionCount`, `InvalidTimeLimit`, `InvalidSmartRetakeScope`, `NoSmartRetakeQuestions`.

### 4.6 Error tagging

```jsonc
// TagAnswerErrorRequest
{ "category": "forgot_formula" }
```

Allowed categories: `forgot_formula`, `unit_conversion_arithmetic`, `misread_question`, `did_not_understand_concept`.

```jsonc
// AnswerErrorTagDto
{ "attemptId": 500, "questionId": 101, "category": "forgot_formula", "taggedAt": "2026-12-02T09:30:00Z" }
```

Rules: only submitted attempts, only owned answers, only incorrect answers. Re-tagging replaces the category (upsert).

### 4.7 Attempt history

`AttemptHistoryItemDto`:

```jsonc
{
  "attemptId": 500, "subjectId": 2, "subjectName": "Physics",
  "topicId": 21, "topicName": "Projectile Motion",
  "scope": "topic",
  "score": 14, "totalQuestions": 20, "percentage": 70.0,
  "startedAt": "2026-12-02T09:00:00Z", "completedAt": "2026-12-02T09:24:00Z",
  "timeSpentSeconds": 1440
}
```

`scope` is `subject` when `topicId` is null, otherwise `topic`.

### 4.8 Dashboard

```jsonc
// DashboardDto
{
  "currentStreak": 4,
  "longestStreak": 11,
  "totalAttempts": 37,
  "averageScore": 63.4,
  "masteries": [
    { "topicId": 21, "topicName": "Projectile Motion", "bestScore": 80, "attempts": 3, "mastered": true }
  ],
  "weakTopics": ["Thermodynamics"],
  "subjects": [
    { "subjectId": 2, "subjectName": "Physics", "completedAttempts": 12, "averageScore": 61.2 }
  ],
  "topics": [
    {
      "topicId": 21, "topicName": "Projectile Motion",
      "completedAttempts": 3, "questionsAnswered": 60, "correctAnswers": 45,
      "accuracy": 75.0, "bestScore": 80, "mastered": true
    }
  ],
  "topStudyActions": [ /* TopStudyActionDto */ ],
  "questionTypeMetrics": [ /* QuestionSkillMetricDto */ ],
  "weakFoundations": [ /* WeakFoundationDto */ ],
  "errorTaxonomy": { /* ErrorTaxonomyDto */ }
}
```

`mastered` = best score ≥ 60. `weakFoundations` and `errorTaxonomy` may be `null` when there is not enough data.

---

## 5. Mocks — `api/v1/mocks`

| Method | Route | Request / query | Success | Errors |
|---|---|---|---|---|
| `POST` | `/start` | `StartUtmeMockRequest` | `201 StartUtmeMockResponse` | 400, 409 |
| `GET` | `/{attemptId:int}/summary` | — | `200 UtmeMockSummaryDto` | 403, 404 |
| `GET` | `/history` | `page=1`, `pageSize=20` | `200 PagedResult<UtmeMockSummaryDto>` | 401 |

### 5.1 Start mock

```jsonc
// StartUtmeMockRequest
{
  "subjectIds": [1, 2, 3, 4],
  "targetCutoff": 240,       // optional, 0..400
  "timeLimitMinutes": 120,   // optional; see derived-clock rule below
  "seed": 1234               // optional, deterministic topic weighting
}
```

Rules:
- Between 1 and 4 distinct active subjects. Any subject code is allowed — English is no longer compulsory and the set is no longer restricted to `PHY`/`CHM`/`BIO`.
- At most one English subject (`ENG` code, or a name containing "English").
- `targetCutoff` 0..400 when supplied.
- Nominal distribution: English 60, every other subject 40. Each section is capped at the distinct questions the bank actually holds for that subject, so a short bank yields a shorter section rather than a failed start — provided the subject still has at least 10 distinct questions (`MinimumQuestionsPerSubject`), otherwise `MockInsufficientQuestions` names the subject.
- `timeLimitMinutes` is derived from the assembled paper size: `ceil(totalQuestions × 120 / 180)`, floored at 30 minutes (180 → 120, 140 → 94, 80 → 54). Omit it (or send `null`) to use the derived value; an explicit value must fall inside `[30, derived]`.
- `isFullMock` is `true` only for the canonical paper: 4 subjects and 180 questions. Reduced mocks return `isFullMock: false`.
- Topic selection is recurrence-weighted (`TopicTrend.RecurrenceRate`).
- Failure: `InvalidMockSubjectSet`, `InvalidTargetCutoff`, `InvalidMockTimeLimit`, `MockInsufficientQuestions`.

```jsonc
// StartUtmeMockResponse
{
  "attemptId": 900,
  "totalQuestions": 180,
  "timeLimitMinutes": 120,
  "subjectCounts": [
    { "subjectId": 1, "subjectName": "English Language", "questionCount": 60 },
    { "subjectId": 2, "subjectName": "Physics", "questionCount": 40 }
  ],
  "targetCutoff": 240,
  "isFullMock": true
}
```

A reduced mock on a bank with only Physics and Chemistry instead returns
`totalQuestions: 80`, `timeLimitMinutes: 54`, two `subjectCounts` rows of 40,
and `"isFullMock": false`.

### 5.2 Mock summary

```jsonc
// UtmeMockSummaryDto
{
  "attemptId": 900,
  "targetCutoff": 240,
  "projectedScore": 226.7,
  "gapToCutoff": 13.3,
  "cutoffStatus": "at_risk",        // on_track | at_risk | below_target | not_set
  "first30Accuracy": 72.5,
  "last30Accuracy": 55.0,
  "accuracyDrop": 17.5,
  "fatigueLevel": "moderate",        // none | mild | moderate | severe
  "timedAnswerCount": 178,
  "subjectBreakdown": [
    {
      "subjectId": 1, "subjectName": "English Language",
      "correct": 40, "total": 60, "percentage": 66.7, "projectedContribution": 80.0
    }
  ],
  "completedAt": "2026-12-02T11:58:00Z",
  "diagnosis": "Accuracy dropped in the final 30 minutes.",
  "isFullMock": true
}
```

- `projectedScore` = `totalCorrect / totalQuestions × 100 × 4`, rounded to 1 dp (max 400).
- Per-subject weight: each subject's total divided by the actual total questions in the paper (full mock: English 60/180, each other subject 40/180), so contributions always sum into /400 even for a reduced mock.
- `isFullMock` is derived from the stored subject breakdown: `true` only when it has 4 subjects totalling 180 questions.
- `cutoffStatus`: `on_track` when projected ≥ cutoff; `at_risk` when gap ≤ 20; else `below_target`; `not_set` when no cutoff.
- `fatigueLevel` uses timed answers only, comparing first vs last 30 minutes: `none` < 5, `mild` 5–10, `moderate` 10–20, `severe` > 20. No timed answers → `MockTimingUnavailable`.
- The projection disclaimer is a **static constant** (`UtmeMockSummaryDto.ProjectionDisclaimer`), not part of the JSON body.

### 5.3 Mock history

`PagedResult<UtmeMockSummaryDto>` — same summary shape per row.

---

## 6. Mistakes — `api/v1/mistakes`

| Method | Route | Query | Success |
|---|---|---|---|
| `GET` | `/` | `status=active\|resolved\|all`, `page=1`, `pageSize=20` | `200 PagedResult<MistakeBankItemDto>` |
| `GET` | `/count` | — | `200 MistakeBankCountsDto` |

```jsonc
// MistakeBankItemDto
{
  "id": 44, "questionId": 101, "questionText": "...",
  "topicId": 21, "topicName": "Projectile Motion",
  "status": "active", "consecutiveCorrect": 1,
  "timesMissed": 2, "relapseCount": 0,
  "firstMissedAt": "2026-11-01T08:00:00Z",
  "lastMissedAt": "2026-11-20T18:00:00Z",
  "lastCorrectAt": "2026-11-25T19:00:00Z",
  "resolvedAt": null
}

// MistakeBankCountsDto
{ "activeCount": 18, "resolvedCount": 9, "relapseCount": 3 }
```

Resolution rule: an active mistake resolves after `ConsecutiveCorrect >= 2` on a later UTC date. Any wrong answer resets the counter to 0 and increments `TimesMissed`.

---

## 7. Study notes — `api/v1/study-notes`

Shared notes are one per topic. Students read only the `published` shared note and manage their own personal notes and saves; admins upsert manually, trigger AI generation, and review AI drafts. AI generation is disabled by default (`AiStudyNotes:Enabled=false`); manual read/upsert keeps working while disabled, and the generation endpoints fail with `400` when AI is not configured.

| Method | Route | Auth | Request | Success | Errors |
|---|---|---|---|---|---|
| `GET` | `/topic/{topicId:int}` | user | — | `200 StudyNoteDto` (published only) | 404 |
| `PUT` | `/topic/{topicId:int}` | **admin** | `UpsertStudyNoteRequest` | `200 StudyNoteDto` | 400, 403 |
| `POST` | `/topic/{topicId:int}/generate` | **admin** | — | `202 StudyNoteGenerationJobStatus` | 400, 403 |
| `GET` | `/admin/topic/{topicId:int}` | **admin** | — | `200 StudyNoteDto` (any status) | 404 |
| `GET` | `/admin/review` | **admin** | `page=1`, `pageSize=20` | `200 PagedResult<StudyNoteReviewItemDto>` | — |
| `GET` | `/admin/jobs` | **admin** | `topicId?`, `status?`, `page=1`, `pageSize=20` | `200 PagedResult<StudyNoteJobDto>` | — |
| `POST` | `/admin/topic/{topicId:int}/review` | **admin** | `ReviewStudyNoteRequest` | `204` (no body) | 400, 403, 404 |
| `POST` | `/topic/{topicId:int}/request-personal` | user | — | `202 StudentStudyNoteDto` | 400 |
| `GET` | `/mine` | user | `page=1`, `pageSize=20` | `200 PagedResult<StudentStudyNoteDto>` | — |
| `GET` | `/mine/{noteId:int}` | user | — | `200 StudentStudyNoteDto` | 404 |
| `POST` | `/topic/{topicId:int}/save` | user | — | `204` (no body) | 400 |
| `DELETE` | `/topic/{topicId:int}/save` | user | — | `204` (no body) | 400 |
| `GET` | `/library` | user | — | `200 IReadOnlyList<RevisionLibraryItemDto>` | — |

Generation is asynchronous: `generate` and `request-personal` return `202` with a job/personal-note snapshot while a background job runs (grounding → Gemini draft → verifier grade → one revision pass → threshold routing). Poll `GET /mine` / `GET /library` for personal notes and `GET /admin/jobs` for shared jobs.

Grade routing (configurable via `AiStudyNotes`, defaults shown): shared notes publish at `aiGrade >= PassThreshold` (75), enter `needs_review` at `>= BorderlineThreshold` (60) but below the pass threshold, otherwise stay `draft`; personal notes become `ready` at `>= PersonalDeliveryThreshold` (60), otherwise `failed`. Job `status` is `queued|running|completed|failed|cancelled`; shared note `status` is `draft|published|needs_review`; personal note `status` is `processing|ready|failed`. Review `action` is `approve` (publishes) or `reject` (returns to `draft`); editing reviewed content stays on the manual `PUT` upsert.

```jsonc
// StudyNoteDto
{
  "topicId": 21, "title": "Projectile Motion",
  "content": "Markdown body ...",
  "keyConcepts": "...", "keyFormulas": "...",
  "workedExample": "...", "videoUrl": "https://...",
  "status": "published", "aiGrade": 88, "aiGradeBreakdownJson": "{...}",
  "suggestedVideosJson": "[...]", "suggestedSearchQuery": "...",
  "isAiGenerated": true
}

// UpsertStudyNoteRequest
{
  "title": "Projectile Motion", "content": "Markdown body ...",
  "keyConcepts": null, "keyFormulas": null,
  "workedExample": null, "videoUrl": null
}

// StudyNoteGenerationJobStatus (202 body from POST /topic/{topicId}/generate)
{
  "jobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6", "kind": "shared",
  "topicId": 21, "studentStudyNoteId": null, "requestedByUserId": 7,
  "status": "queued", "attemptCount": 0, "finalScore": null, "error": null,
  "enqueuedAtUtc": "2026-12-12T10:30:00Z", "startedAtUtc": null, "completedAtUtc": null
}

// StudyNoteJobDto: same fields as StudyNoteGenerationJobStatus
// StudyNoteReviewItemDto
{
  "topicId": 21, "topicName": "Projectile Motion", "subjectName": "Physics",
  "status": "needs_review", "aiGrade": 68, "aiGradeBreakdownJson": "{...}",
  "suggestedVideosJson": "[...]", "title": "Projectile Motion"
}

// ReviewStudyNoteRequest
{ "action": "approve" }   // or "reject"

// StudentStudyNoteDto (202 body from POST /topic/{topicId}/request-personal)
{
  "id": 5, "userId": 42, "topicId": 21, "title": "...", "content": "...",
  "keyConcepts": "...", "keyFormulas": "...", "workedExample": "...",
  "videoUrl": "https://...", "suggestedVideosJson": "[...]",
  "suggestedSearchQuery": "...", "status": "processing", "aiGrade": null,
  "errorMessage": null, "createdAtUtc": "2026-12-12T10:30:00Z", "completedAtUtc": null
}

// RevisionLibraryItemDto (kind: "personal" with noteId set, or "saved" with noteId null)
{
  "kind": "personal", "topicId": 21, "topicName": "Projectile Motion",
  "subjectName": "Physics", "noteId": 5, "title": "...",
  "status": "ready", "updatedAtUtc": "2026-12-12T10:35:00Z"
}
```

There is no create/delete shared-note endpoint beyond the topic upsert; shared notes are one-per-topic and upserted by admins.

---

## 8. Topic prerequisites — `api/v1/topic-prerequisites`

| Method | Route | Success | Errors |
|---|---|---|---|
| `GET` | `/weak-foundations` | `200 List<WeakFoundationDto>` | 401 |
| `GET` | `/{topicId:int}` | `200 List<TopicPrerequisiteDto>` | 404 |

```jsonc
// TopicPrerequisiteDto
{
  "topicId": 21, "topicName": "Projectile Motion",
  "prerequisiteTopicId": 14, "prerequisiteTopicName": "Vectors",
  "strength": 4
}

// WeakFoundationDto
{
  "topicId": 21, "topicName": "Projectile Motion", "bestScore": 48,
  "prerequisiteTopicId": 14, "prerequisiteTopicName": "Vectors",
  "prerequisiteBestScore": 40, "strength": 4,
  "advice": "Revise Vectors before retrying Projectile Motion."
}
```

Diagnostics: a topic is weak when `BestScore < 60`; a weak foundation is surfaced when the prerequisite mastery is also `< 60`. Results are sorted by prerequisite strength descending, then prerequisite mastery ascending.

---

## 9. Analytics — `api/v1/analytics`

| Method | Route | Query | Success |
|---|---|---|---|
| `GET` | `/error-taxonomy` | — | `200 ErrorTaxonomyDto` |
| `GET` | `/subjects/{subjectId:int}/trends` | — | `200 List<TopicTrendDto>` |
| `GET` | `/subjects/{subjectId:int}/hot-topics` | `limit=10` | `200 List<HotTopicDto>` |
| `GET` | `/subjects/{subjectId:int}/overdue-topics` | `limit=10` | `200 List<OverdueTopicDto>` |
| `GET` | `/subjects/{subjectId:int}/question-models` | `page=1`, `pageSize=20` | `200 PagedResult<QuestionModelDto>` |
| `GET` | `/metrics/score-trend` | see 9.1 | `200 MetricTrendResponse<ScoreTrendDto>` |
| `GET` | `/metrics/attempt-volume` | see 9.1 | `200 MetricTrendResponse<AttemptVolumeDto>` |
| `GET` | `/metrics/accuracy-trend` | see 9.1 | `200 MetricTrendResponse<AccuracyTrendDto>` |
| `GET` | `/metrics/study-time` | see 9.1 | `200 MetricTrendResponse<StudyTimeDto>` |
| `GET` | `/metrics/mastery-by-topic` | `subjectId?`, `fromUtc?`, `toUtc?` | `200 MasteryByTopicResponse` |

```jsonc
// ErrorTaxonomyDto
{
  "totalTaggedMisses": 12,
  "hasSufficientData": true,          // requires >= 5 tagged misses
  "topCategory": {
    "category": "forgot_formula", "label": "Forgot formula",
    "taggedMisses": 6, "share": 50.0,
    "advice": "Build a formula sheet and drill it daily."
  },
  "categories": [ /* ErrorCategoryShareDto[] */ ]
}

// TopicTrendDto
{
  "topicId": 21, "topicName": "Projectile Motion",
  "yearlyTrends": [ { "year": 2023, "questionCount": 4, "recurrenceRate": 50.0 } ]
}

// HotTopicDto
{ "topicId": 21, "topicName": "Projectile Motion", "totalQuestions": 24, "recurrenceRate": 75.0, "lastYearSeen": 2024 }

// OverdueTopicDto
{ "topicId": 31, "topicName": "Waves", "totalQuestions": 18, "yearsSinceLastAppearance": 3 }

// QuestionModelDto
{
  "id": 8, "modelName": "Projectile launched horizontally",
  "description": "...", "totalOccurrences": 5,
  "firstYearSeen": 2019, "lastYearSeen": 2024,
  "avgYearsBetween": 1.25, "difficultyProfile": "medium"
}
```

Note: analytics are **read-only** for students. Computation jobs live under `/api/v1/admin/analytics`.

### 9.1 Student metric graphs

All five metric routes are user-scoped (`CurrentUserId`), return `400` `BusinessRuleViolationException` on bad filters, and never expose another student's data.

Shared query parameters:

| Param | Type | Default | Rules |
|---|---|---|---|
| `subjectId` | int? | null | Must be > 0 when supplied |
| `topicId` | int? | null | Requires `subjectId`; topic must belong to that subject (`InvalidTopic`) |
| `fromUtc` | DateTime? | `toUtc - 30 days` | Must be ≤ `toUtc` (validator `FromUtc`) |
| `toUtc` | DateTime? | `DateTime.UtcNow.Date` | Expanded to end-of-day, so a date-only value includes the whole day |
| `granularity` | `day\|week\|month` | `day` | Anything else → `InvalidGranularity` |
| `attemptType` | `practice\|mock\|all` | `practice` | `practice` excludes `utme_mock`; anything else → `InvalidAttemptType` |
| `outcome` | `passed\|failed\|all` | `all` | Score trend only; anything else → `InvalidOutcome` |

Bucket keys: day = `yyyy-MM-dd`, week = ISO week + ISO year (`W05-2026`), month = `yyyy-MM`. Empty buckets are zero-filled across the whole requested range so charts render continuous lines. Pass threshold is 60% everywhere.

```jsonc
// MetricTrendResponse<T>
{ "granularity": "week", "fromUtc": "2026-11-03T00:00:00Z", "toUtc": "2026-12-03T00:00:00Z", "buckets": [ /* T[] */ ] }

// ScoreTrendDto  (GET /metrics/score-trend, honours `outcome`)
{ "period": "W45-2026", "averageScore": 68.4, "attemptCount": 4, "questionCount": 80 }

// AttemptVolumeDto  (GET /metrics/attempt-volume)
{ "period": "W45-2026", "totalAttempts": 6, "passed": 4, "failed": 2 }

// AccuracyTrendDto  (GET /metrics/accuracy-trend, submitted answers only)
{ "period": "W45-2026", "accuracy": 72.0, "questionsAnswered": 120, "correctAnswers": 86 }

// StudyTimeDto  (GET /metrics/study-time, attempts with TimeSpentSeconds > 0)
{ "period": "W45-2026", "totalSeconds": 3600, "questionCount": 50 }

// MasteryByTopicResponse  (GET /metrics/mastery-by-topic, best score desc)
{
  "topics": [
    { "topicId": 21, "topicName": "Projectile Motion", "bestScore": 80, "attempts": 3, "mastered": true }
  ]
}
```

Topic filtering matches dedicated topic attempts **and** subject-wide attempts whose locked question set contains that topic — the same rule used by attempt history. `mastery-by-topic` accepts only `subjectId`, `fromUtc`, and `toUtc`, and returns `404` when the subject does not exist.

---

## 10. Reports — `api/v1/reports`

| Method | Route | Request | Success | Errors |
|---|---|---|---|---|
| `POST` | `/questions/{questionId:int}` | `ReportQuestionRequest` | `204` | 400, 404 |

```jsonc
// ReportQuestionRequest
{ "reason": "wrong_answer", "description": "The key says B but the working gives C." }
```

---

## 11. Admin analytics — `api/v1/admin/analytics`

Admin policy. Rate limit `admin-compute` on the two compute routes.

| Method | Route | Query | Success | Errors |
|---|---|---|---|---|
| `POST` | `/compute-trends/{subjectId:int}` | — | `200 { "computed": <int> }` | 400 |
| `POST` | `/compute-question-models/{subjectId:int}` | `similarityThreshold=0.82` | `202 QuestionModelJobStatus` | 400 |
| `GET` | `/jobs/{jobId:guid}` | — | `200 QuestionModelJobStatus` | 404 |

```jsonc
// QuestionModelJobStatus
{
  "jobId": "3f1c...-...",
  "subjectId": 2,
  "similarityThreshold": 0.82,
  "status": "queued",              // queued | running | completed | failed | cancelled
  "computedModels": null,
  "error": null,
  "enqueuedAtUtc": "2026-12-02T10:00:00Z",
  "startedAtUtc": null,
  "completedAtUtc": null
}
```

---

## 12. Admin question bank — `api/v1/admin/question-bank`

Policy `CanUploadQuestions`; rate limit `admin-upload`; 10 MB request cap.

| Method | Route | Content type | Success | Errors |
|---|---|---|---|---|
| `POST` | `/import` | `application/json` | `200 { "imported": <int> }` | 400 |
| `POST` | `/upload` | `multipart/form-data` field `file` (`.json`) | `200 { "imported": <int> }` | 400 |

```jsonc
// QuestionBankImportDto (snake_case keys on the wire)
{
  "book": "Comprehensive Physics",
  "author": "…",
  "part": 1,
  "part_title": "Mechanics",
  "chapters": [
    {
      "chapter": 1,
      "title": "Motion",
      "questions": [
        {
          "question_number": 1,
          "exam_reference": "JAMB/PHY/2023/12",
          "question": "…",
          "has_diagram": false,
          "options": { "A": "…", "B": "…", "C": "…", "D": "…" },
          "correct_answer": "B",
          "explanation": "…",
          "diagram_description": null,
          "image_url": null
        }
      ]
    }
  ],
  "bonus_section": null
}
```

`/upload` rejects non-`.json` files and unparseable JSON with `400`.

---

## 13. Admin questions — `api/v1/admin/questions`

Admin policy; rate limit `admin-upload`.

| Method | Route | Query / form | Success | Errors |
|---|---|---|---|---|
| `GET` | `/lookup` | `examReference?`, `search?`, `limit=20` | `200 List<AdminQuestionSummaryDto>` | 400 |
| `POST` | `/{questionId:int}/image` | multipart field `file` | `200 { "imageUrl": "..." }` | 400, 404 |
| `DELETE` | `/{questionId:int}/image` | — | `204` | 404 |

```jsonc
// AdminQuestionSummaryDto
{
  "id": 101, "questionText": "…", "examReference": "JAMB/PHY/2023/12",
  "year": 2023, "hasDiagram": true, "imageUrl": "https://res.cloudinary.com/…",
  "subject": "Physics", "topic": "Projectile Motion"
}
```

Image upload replaces any existing image; delete clears the reference but leaves the stored asset.

---

## 14. Admin reports — `api/v1/admin/reports`

Policy `CanViewReports`.

| Method | Route | Query / path | Success | Errors |
|---|---|---|---|---|
| `GET` | `/` | `page=1`, `pageSize=20` | `200 PagedResult<QuestionReportDto>` | 401/403 |
| `POST` | `/{reportId:int}/{actionName}` | `actionName` = `reviewed\|dismissed\|reopen` | `204` | 400, 404 |

```jsonc
// QuestionReportDto
{
  "id": 12, "questionId": 101, "questionText": "…",
  "userId": 7, "reason": "wrong_answer",
  "description": "…", "status": "open",
  "createdAt": "2026-12-01T14:00:00Z"
}
```

`actionName` also accepts `review` and `dismiss` aliases; anything else → `InvalidReportAction` (400).

---

## 15. Admin topic prerequisites — `api/v1/admin/topic-prerequisites`

Admin policy.

| Method | Route | Request | Success | Errors |
|---|---|---|---|---|
| `POST` | `/` | `CreateTopicPrerequisiteRequest` | `201 TopicPrerequisiteDto` | 400, 404, 409 |
| `DELETE` | `/{topicId:int}/{prerequisiteTopicId:int}` | — | `204` | 404 |

```jsonc
// CreateTopicPrerequisiteRequest
{ "topicId": 21, "prerequisiteTopicId": 14, "strength": 3 }
```

Rules: no self-links, no cycles, no duplicates (`409 Conflict` on duplicate).

---

## 16. Admin students — `api/v1/admin/students`

Admin policy. Read-only cohort view of student usage and performance. Aggregates are computed over **completed** attempts only; `studyMinutes` is time spent inside submitted attempts, not total app dwell time.

| Method | Route | Request | Success | Errors |
|---|---|---|---|---|
| `GET` | `/` | `search?`, `status?`, `sort?`, `direction?`, `page?`, `pageSize?` | `200 PagedResult<AdminStudentRowDto>` | 400, 401, 403 |
| `GET` | `/engagement` | `days?` (7–90, default 30) | `200 AdminStudentEngagementDto` | 400, 401, 403 |
| `GET` | `/{userId:int}/summary` | `fromUtc?`, `toUtc?` (default last 30 days) | `200 AdminStudentSummaryDto` | 400, 401, 403, 404 |

Roster parameters:

- `status`: `all` (default), `active` (last seen ≤7d), `idle` (8–30d), `dormant` (>30d or no heartbeat but has attempts), `never_active` (signed up, no activity).
- `sort`: `lastActive` (default), `joined`, `attempts`, `studyMinutes`, `avgScore`, `streak`.
- `direction`: `desc` (default) or `asc`. `pageSize` is clamped to 1–100.

```jsonc
// AdminStudentRowDto (items)
{
  "userId": 12,
  "email": "student@example.com",
  "joinedAt": "2026-11-02T09:14:00Z",
  "lastActiveAt": "2026-12-09T11:58:00Z",
  "lastAttemptAt": "2026-12-08T20:02:00Z",
  "isActive": true,
  "status": "active",
  "attemptCount": 34,
  "practiceCount": 31,
  "mockCount": 3,
  "studyMinutes": 412,
  "averageScorePercentage": 63.4,
  "passRate": 0.58,
  "currentStreak": 5,
  "longestStreak": 11
}

// AdminStudentEngagementDto
{
  "days": 30,
  "totalStudents": 148,
  "activeToday": 21,
  "activeLast7": 67,
  "activeLast30": 112,
  "newLast7": 9,
  "newLast30": 34,
  "attemptsLast7": 402,
  "studyMinutesLast7": 3120,
  "medianStudyMinutesPerActiveStudent": 46,
  "inactiveOver7Days": 81,
  "neverActive": 12,
  "daily": [{ "date": "2026-12-09", "attemptingStudents": 21, "attempts": 63, "studyMinutes": 480 }]
}
```

`AdminStudentSummaryDto` composes the roster profile, windowed totals, per-subject rows (`masteredTopics`/`totalTopics`), the 20 most recent attempts, UTME mock history, error taxonomy, weekly score-trend and study-time buckets.

`LastActiveAt` is written by `LastSeenMiddleware`, throttled to at most one write per user per 5 minutes. It holds only the latest heartbeat, so historical daily activity comes from attempts rather than from this field.

---

## Error Contract

| Exception | HTTP | Problem `type` |
|---|---|---|
| `DomainValidationException` | 400 | `…/validation-error` |
| `BusinessRuleViolationException` | 400 | `…/business-rule-violation` |
| `JsonException` | 400 | `…/invalid-json` |
| `AuthenticationException` | 401 | `…/unauthorized` |
| `ForbiddenException` | 403 | `…/forbidden` |
| `EntityNotFoundException` | 404 | `…/not-found` |
| `ConflictException` | 409 | `…/conflict` |
| `DbUpdateConcurrencyException` | 409 | `…/concurrency-conflict` |
| Unique violation | 409 | `…/unique-conflict` |
| Rate limit | 429 | `…/rate-limit-exceeded` |
| Unhandled | 500 | `…/internal-error` |

```jsonc
{
  "type": "https://jamquest.app/problems/business-rule-violation",
  "title": "Bad request",
  "status": 400,
  "detail": "Subject Physics has only 6 distinct questions, but a mock needs at least 10.",
  "instance": "/api/v1/mocks/start",
  "traceId": "0HN7..."
}
```

### Business rule codes

| Code | Meaning |
|---|---|
| `NoQuestionsAvailable` | Selection has no questions |
| `NoUnattemptedQuestions` | Unseen pool exhausted |
| `InvalidTopic` | Topic does not belong to subject |
| `InvalidQuestionCount` | Smart retake count outside 5..40 |
| `InvalidTimeLimit` | Smart retake time outside 1..240 |
| `SourceAttemptNotCompleted` | Smart retake source not submitted |
| `SourceAttemptNotFailed` | Smart retake source passed |
| `InvalidSmartRetakeScope` | Topic not in subject |
| `NoSmartRetakeQuestions` | No missed/sibling/fallback questions |
| `InvalidErrorCategory` | Unknown error tag |
| `AttemptNotSubmitted` | Tagging a non-submitted attempt |
| `CannotTagCorrectAnswer` | Tagging a correct answer |
| `AttemptAnswerNotOwned` | Answer belongs to another user/attempt |
| `InvalidMockSubjectSet` | Wrong mock subject combination |
| `InvalidTargetCutoff` | Cutoff outside 0..400 |
| `InvalidMockTimeLimit` | Mock time outside `[30, derived for the assembled paper]` |
| `MockInsufficientQuestions` | A selected subject has fewer than 10 distinct questions |
| `MockTimingUnavailable` | No timed answers for fatigue analysis |
| `InvalidReportAction` | Unknown admin report action |

---

## DTO Quick Reference

| DTO | Fields |
|---|---|
| `AuthResponse` | `token, refreshToken, email, userId, expiresAt` |
| `UserProfileDto` | `id, email, role, isActive, createdAt` |
| `SubjectDto` | `id, name, code, orderIndex, questionCount, topics[]` |
| `TopicDto` | `id, name, orderIndex, questionCount` |
| `QuestionDto` | `id, questionText, explanation, imageUrl, difficulty, year, examReference, hasDiagram, diagramDescription, options[]` |
| `QuestionOptionDto` | `id, optionLetter, optionText` |
| `QuestionPoolAvailabilityDto` | `subjectId, topicId, totalQuestions, previouslyAnsweredQuestions, unseenQuestions, allQuestionsAnswered` |
| `StartAttemptResponse` | `attemptId, totalQuestions, timeLimitMinutes` |
| `SubmitAttemptResponse` | `attemptId, score, totalQuestions, percentage, passed, results[], weakTopics[], timingDiagnostics[], topStudyActions[], questionTypeMetrics[], recommendSmartRetake, newMistakesCount, updatedMistakesCount, resolvedMistakesCount, mockSummary?` |
| `QuestionResult` | `questionId, questionText, selectedOptionId, correctOptionId, isCorrect, explanation, topicName, timeTakenSeconds, speedAccuracyDiagnosis, practiceAction` |
| `AttemptDetail` | `id, score, totalQuestions, percentage, passed, startedAt, completedAt, results[]` |
| `AttemptHistoryItemDto` | `attemptId, subjectId, subjectName, topicId, topicName, scope, score, totalQuestions, percentage, startedAt, completedAt, timeSpentSeconds` |
| `DashboardDto` | `currentStreak, longestStreak, totalAttempts, averageScore, masteries[], weakTopics[], subjects[], topics[], topStudyActions[], questionTypeMetrics[], weakFoundations?, errorTaxonomy?` |
| `MasteryItem` | `topicId, topicName, bestScore, attempts, mastered` |
| `SubjectMetricDto` | `subjectId, subjectName, completedAttempts, averageScore` |
| `TopicMetricDto` | `topicId, topicName, completedAttempts, questionsAnswered, correctAnswers, accuracy, bestScore, mastered` |
| `TopStudyActionDto` | `rank, topicId, topicName, masteryScore, topicRecurrenceRate, yearsSinceLastAppearance, priorityScore, teacherAdvice` |
| `QuestionSkillMetricDto` | `skillType, questionsAnswered, correctAnswers, accuracy, practiceAction` |
| `AttemptTimingSummaryDto` | `category, questionCount, diagnosis, practiceAction` |
| `SmartRetakeResponse` | `attemptId, totalQuestions, timeLimitMinutes, items[]` |
| `SmartRetakeItemDto` | `questionId, role, sourceMistakeEntryId, variationType` |
| `AnswerErrorTagDto` | `attemptId, questionId, category, taggedAt` |
| `ErrorTaxonomyDto` | `totalTaggedMisses, hasSufficientData, topCategory?, categories[]` |
| `ErrorCategoryShareDto` | `category, label, taggedMisses, share, advice` |
| `StartUtmeMockResponse` | `attemptId, totalQuestions, timeLimitMinutes, subjectCounts[], targetCutoff, isFullMock` |
| `UtmeMockSummaryDto` | `attemptId, targetCutoff, projectedScore, gapToCutoff, cutoffStatus, first30Accuracy, last30Accuracy, accuracyDrop, fatigueLevel, timedAnswerCount, subjectBreakdown[], completedAt, diagnosis, isFullMock` |
| `UtmeMockSubjectBreakdownDto` | `subjectId, subjectName, correct, total, percentage, projectedContribution` |
| `MistakeBankItemDto` | `id, questionId, questionText, topicId, topicName, status, consecutiveCorrect, timesMissed, relapseCount, firstMissedAt, lastMissedAt, lastCorrectAt, resolvedAt` |
| `MistakeBankCountsDto` | `activeCount, resolvedCount, relapseCount` |
| `StudyNoteDto` | `topicId, title, content, keyConcepts, keyFormulas, workedExample, videoUrl, status, aiGrade, suggestedVideosJson, suggestedSearchQuery, isAiGenerated` |
| `StudentStudyNoteDto` | `id, userId, topicId, title, content, keyConcepts, keyFormulas, workedExample, videoUrl, suggestedVideosJson, suggestedSearchQuery, status, aiGrade, errorMessage, createdAtUtc, completedAtUtc` |
| `StudyNoteGenerationJobStatus` | `jobId, kind, topicId, studentStudyNoteId, requestedByUserId, status, attemptCount, finalScore, error, enqueuedAtUtc, startedAtUtc, completedAtUtc` |
| `StudyNoteJobDto` | `jobId, kind, topicId, studentStudyNoteId, requestedByUserId, status, attemptCount, finalScore, error, enqueuedAtUtc, startedAtUtc, completedAtUtc` |
| `StudyNoteReviewItemDto` | `topicId, topicName, subjectName, status, aiGrade, aiGradeBreakdownJson, suggestedVideosJson, title` |
| `RevisionLibraryItemDto` | `kind, topicId, topicName, subjectName, noteId, title, status, updatedAtUtc` |
| `TopicPrerequisiteDto` | `topicId, topicName, prerequisiteTopicId, prerequisiteTopicName, strength` |
| `WeakFoundationDto` | `topicId, topicName, bestScore, prerequisiteTopicId, prerequisiteTopicName, prerequisiteBestScore, strength, advice` |
| `TopicTrendDto` | `topicId, topicName, yearlyTrends[]` |
| `YearlyTrendDto` | `year, questionCount, recurrenceRate` |
| `HotTopicDto` | `topicId, topicName, totalQuestions, recurrenceRate, lastYearSeen` |
| `OverdueTopicDto` | `topicId, topicName, totalQuestions, yearsSinceLastAppearance` |
| `QuestionModelDto` | `id, modelName, description, totalOccurrences, firstYearSeen, lastYearSeen, avgYearsBetween, difficultyProfile` |
| `QuestionModelJobStatus` | `jobId, subjectId, similarityThreshold, status, computedModels, error, enqueuedAtUtc, startedAtUtc, completedAtUtc` |
| `QuestionReportDto` | `id, questionId, questionText, userId, reason, description, status, createdAt` |
| `AdminQuestionSummaryDto` | `id, questionText, examReference, year, hasDiagram, imageUrl, subject, topic` |
| `PagedResult<T>` | `items, page, pageSize, totalCount, totalPages` |

---

## Frontend Flows

### Practice
1. `GET /api/v1/syllabus` → subjects + topics.
2. `GET /api/v1/questions/availability?subjectId=&topicId=` → confirm pool.
3. `POST /api/v1/attempts/start` → `attemptId`.
4. `GET /api/v1/attempts/{attemptId}/questions?page=&pageSize=` → deliver questions (no explanations).
5. `POST /api/v1/attempts/{attemptId}/submit` → results + explanations + mistake counts.
6. `GET /api/v1/attempts/dashboard` / `GET /api/v1/attempts/history`.

### Mock
1. `POST /api/v1/mocks/start` → attempt sized to the available subjects (180 questions / 120 min only for a full 4-subject mock; otherwise a reduced paper with a proportionally scaled clock, flagged by `isFullMock: false`).
2. `GET /api/v1/attempts/{attemptId}/questions` → deliver in assignment order.
3. `POST /api/v1/attempts/{attemptId}/submit` → `mockSummary` populated.
4. `GET /api/v1/mocks/{attemptId}/summary` → projected score, fatigue, cutoff status.
5. `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag` → tag misses.
6. `GET /api/v1/mocks/history`.

### Mistakes & analytics
1. `GET /api/v1/mistakes?status=active|resolved|all`.
2. `POST /api/v1/attempts/smart-retake` → targeted retake.
3. `GET /api/v1/analytics/error-taxonomy`.
4. `GET /api/v1/analytics/subjects/{subjectId}/trends|hot-topics|overdue-topics`.

### Admin
1. `POST /api/v1/admin/question-bank/import` or `/upload`.
2. `GET /api/v1/admin/questions/lookup`.
3. `POST /api/v1/admin/questions/{questionId}/image`.
4. `POST /api/v1/admin/analytics/compute-trends/{subjectId}`.
5. `POST /api/v1/admin/analytics/compute-question-models/{subjectId}` → poll `GET /api/v1/admin/analytics/jobs/{jobId}`.
6. `GET /api/v1/admin/reports` → `POST /api/v1/admin/reports/{reportId}/reviewed|dismissed|reopen`.
7. `POST|DELETE /api/v1/admin/topic-prerequisites`.
8. `GET /api/v1/admin/students` → `GET /api/v1/admin/students/{userId}/summary`.
9. `GET /api/v1/admin/students/engagement`.

---

## Notes

- Attempts, mocks, mistakes, dashboard, history, analytics, and study notes are all user-scoped; ownership is enforced server-side.
- UTME mock attempts are excluded from practice history, dashboard metrics, and analytics.
- Topic hierarchy is Subject → Topic only; `Subtopic` does not exist.
- API errors never include stack traces; unexpected failures return a generic 500 `ProblemDetails`.
