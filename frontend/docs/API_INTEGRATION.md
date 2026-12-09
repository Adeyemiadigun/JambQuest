# JamQuest Frontend — API Integration Contract

> **Source of Truth:** Verified directly against `src/JamQuest.API/Controllers/*.cs` and `src/JamQuest.Application/DTOs/*.cs`.

## 1. Base Configuration
- **Base URL:** `process.env.NEXT_PUBLIC_API_BASE_URL` (local dev: `http://localhost:5173`).
- **Prefix:** All routes begin with `/api/v1/`.
- **Required Headers:**
  - `Content-Type: application/json`
  - `Accept: application/json`
  - `Authorization: Bearer <accessToken>` (all protected endpoints)
  - `X-Correlation-ID: <crypto.randomUUID()>` (client-generated per request for log correlation)
- **Timestamps:** All API dates are UTC ISO 8601 (`2026-12-02T10:30:00Z`).

---

## 2. Verified Student Endpoint Matrix (32 Endpoints)

### Auth (`/api/v1/auth`)
| Method | Route | Auth | Request | Response |
|---|---|---|---|---|
| `POST` | `/auth/register` | Public | `{ email, password }` | `201` `AuthResponse` |
| `POST` | `/auth/login` | Public | `{ email, password }` | `200` `AuthResponse` |
| `POST` | `/auth/refresh` | Public | `{ refreshToken }` | `200` `AuthResponse` |
| `POST` | `/auth/revoke` | Bearer | `{ refreshToken }` | `204` |
| `GET` | `/auth/me` | Bearer | — | `200` `UserProfileDto` |
| `POST` | `/auth/change-password` | Bearer | `{ currentPassword, newPassword }` | `204` |
| `POST` | `/auth/logout-all` | Bearer | — | `204` |

### Syllabus & Questions (`/api/v1/syllabus`, `/api/v1/questions`)
| Method | Route | Request / Query | Response |
|---|---|---|---|
| `GET` | `/syllabus` | — | `SubjectDto[]` (nested `Topics` with `questionCount`) |
| `GET` | `/questions/availability` | `?subjectId=&topicId=` | `QuestionPoolAvailabilityDto` |
| `GET` | `/questions/topic/{topicId}` | `?page=1&pageSize=50` | `PagedResult<QuestionDto>` |

### Attempts, Smart Retake & Diagnostics (`/api/v1/attempts`)
| Method | Route | Request / Query | Response |
|---|---|---|---|
| `POST` | `/attempts/start` | `StartAttemptRequest` | `201` `StartAttemptResponse` |
| `GET` | `/attempts/{attemptId}/questions` | `?page=1&pageSize=100` | `PagedResult<QuestionDto>` |
| `POST` | `/attempts/{attemptId}/submit` | `SubmitAnswer[]` | `200` `SubmitAttemptResponse` |
| `GET` | `/attempts/{attemptId}` | — | `200` `AttemptDetail` |
| `POST` | `/attempts/smart-retake` | `CreateSmartRetakeRequest` | `201` `SmartRetakeResponse` |
| `POST` | `/attempts/{attemptId}/answers/{questionId}/error-tag` | `{ category }` | `200` `AnswerErrorTagDto` |
| `GET` | `/attempts/history` | `?subjectId=&topicId=&page=1&pageSize=20` | `PagedResult<AttemptHistoryItemDto>` |
| `GET` | `/attempts/dashboard` | `?subjectId=&topicId=` | `200` `DashboardDto` |

### Mistake Bank (`/api/v1/mistakes`)
| Method | Route | Request / Query | Response |
|---|---|---|---|
| `GET` | `/mistakes` | `?status=active\|resolved\|all&page=1&pageSize=20` | `PagedResult<MistakeBankItemDto>` |
| `GET` | `/mistakes/count` | — | `200` `MistakeBankCountsDto` |

### UTME Mocks (`/api/v1/mocks`)
| Method | Route | Request / Query | Response |
|---|---|---|---|
| `POST` | `/mocks/start` | `StartUtmeMockRequest` | `201` `StartUtmeMockResponse` |
| `GET` | `/mocks/{attemptId}/summary` | — | `200` `UtmeMockSummaryDto` |
| `GET` | `/mocks/history` | `?page=1&pageSize=20` | `PagedResult<UtmeMockSummaryDto>` |

### Study Notes, Prerequisites, Analytics & Reports
| Method | Route | Request / Query | Response |
|---|---|---|---|
| `GET` | `/study-notes/topic/{topicId}` | — | `200` `StudyNoteDto` (`404` if none) |
| `GET` | `/topic-prerequisites/weak-foundations` | — | `200` `WeakFoundationDto[]` |
| `GET` | `/topic-prerequisites/{topicId}` | — | `200` `TopicPrerequisiteDto[]` |
| `GET` | `/analytics/error-taxonomy` | — | `200` `ErrorTaxonomyDto` |
| `GET` | `/analytics/subjects/{subjectId}/trends` | — | `200` `TopicTrendDto[]` |
| `GET` | `/analytics/subjects/{subjectId}/hot-topics` | `?limit=10` | `200` `HotTopicDto[]` |
| `GET` | `/analytics/subjects/{subjectId}/overdue-topics` | `?limit=10` | `200` `OverdueTopicDto[]` |
| `GET` | `/analytics/subjects/{subjectId}/question-models` | `?page=1&pageSize=20` | `PagedResult<QuestionModelDto>` |
| `GET` | `/analytics/metrics/score-trend` | `MetricQuery` | `200` `MetricTrendResponse<ScoreTrendDto>` |
| `GET` | `/analytics/metrics/attempt-volume` | `MetricQuery` | `200` `MetricTrendResponse<AttemptVolumeDto>` |
| `GET` | `/analytics/metrics/accuracy-trend` | `MetricQuery` | `200` `MetricTrendResponse<AccuracyTrendDto>` |
| `GET` | `/analytics/metrics/study-time` | `MetricQuery` | `200` `MetricTrendResponse<StudyTimeDto>` |
| `GET` | `/analytics/metrics/mastery-by-topic` | `?subjectId&fromUtc&toUtc` | `200` `MasteryByTopicResponse` |
| `POST` | `/reports/questions/{questionId}` | `{ reason, description? }` | `204` |

#### Student metric graphs (`/analytics/metrics/*`)

All five routes are user-scoped and share one filter contract (`MetricQuery` in `lib/api/learning.ts`):

| Param | Values | Default | Notes |
|---|---|---|---|
| `subjectId` | int | — | omit for all subjects |
| `topicId` | int | — | requires `subjectId`; `400 InvalidTopic` if the topic belongs to another subject |
| `fromUtc` / `toUtc` | ISO UTC | last 30 days | `toUtc` is expanded to end-of-day, so a date-only value covers the whole day |
| `granularity` | `day` \| `week` \| `month` | `day` | invalid → `400 InvalidGranularity` |
| `attemptType` | `practice` \| `mock` \| `all` | `practice` | `practice` excludes `utme_mock` |
| `outcome` | `passed` \| `failed` \| `all` | `all` | score-trend only |

- Buckets are **zero-filled** across the requested range, so Recharts always gets a continuous series. Period keys: `yyyy-MM-dd`, `W05-2026` (ISO week + ISO year), `yyyy-MM`.
- Pass mark is **60%** everywhere.
- `mastery-by-topic` accepts only `subjectId` / `fromUtc` / `toUtc`, returns best score per topic ordered descending, and `404`s for an unknown subject.
- Chart mapping on `/analytics`: score trend → line + 60% reference line, attempt volume → stacked bar (passed/failed), accuracy → line, study time → area, mastery → horizontal bars.

---

## 3. Single-Flight Refresh Token Mutex

Access tokens expire after **15 minutes**; refresh tokens last **7 days** and rotate on every use.
1. When any protected request receives `401 Unauthorized` (and is not `/auth/login`, `/auth/register`, or `/auth/refresh`), acquire a module-level `refreshPromise: Promise<string> | null`.
2. If `refreshPromise` is already in flight, `await refreshPromise` instead of issuing a second refresh call (preventing false rotation failures when parallel queries fire together).
3. On success: store the new `token` + rotated `refreshToken` in `authStore` and replay all waiting requests with the new `Authorization` header.
4. On failure: clear tokens, run `queryClient.clear()`, and redirect to `/login?reason=session_expired`.

---

## 4. RFC 7807 `ProblemDetails` & Rate-Limit Handling

All backend errors return `application/problem+json`:
```ts
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}
```
- Normalize every non-2xx response into a typed `ApiError` class with `status`, `title`, `detail`, `traceId`, `fieldErrors`, and `retryAfterSeconds`.
- **`400` Validation Errors:** Map `fieldErrors` directly to inline form field errors.
- **`409` Domain Conflicts:** Handle specifically (e.g., `NoUnattemptedQuestions` → offer one-click `"Include repeats and start"`; `MockInsufficientQuestions` → explain missing bank count).
- **`429` Rate Limit:** Read `Retry-After` response header (seconds) and render an inline countdown rather than blind retries. Auth endpoints allow `15 req/min` per IP; global API allows `120 req/min` per user.

---

## 5. TanStack Query Key Factory & Invalidation Matrix

```ts
export const queryKeys = {
  authMe: ['auth', 'me'] as const,
  syllabus: ['syllabus'] as const,
  availability: (subjectId: number, topicId?: number | null) =>
    ['questions', 'availability', subjectId, topicId ?? null] as const,
  dashboard: (subjectId?: number | null, topicId?: number | null) =>
    ['dashboard', subjectId ?? null, topicId ?? null] as const,
  attemptHistory: (params: { subjectId?: number | null; topicId?: number | null; page: number; pageSize: number }) =>
    ['attempts', 'history', params] as const,
  attemptDetail: (attemptId: number) => ['attempts', 'detail', attemptId] as const,
  mistakes: (status: 'active' | 'resolved' | 'all', page: number, pageSize: number) =>
    ['mistakes', 'list', status, page, pageSize] as const,
  mistakeCounts: ['mistakes', 'count'] as const,
  mockHistory: (page: number, pageSize: number) => ['mocks', 'history', page, pageSize] as const,
  mockSummary: (attemptId: number) => ['mocks', 'summary', attemptId] as const,
  studyNote: (topicId: number) => ['study-notes', topicId] as const,
  topicPrerequisites: (topicId: number) => ['prerequisites', 'topic', topicId] as const,
  weakFoundations: ['prerequisites', 'weak-foundations'] as const,
  errorTaxonomy: ['analytics', 'error-taxonomy'] as const,
  subjectAnalytics: (subjectId: number, kind: string, extra?: unknown) =>
    ['analytics', 'subject', subjectId, kind, extra ?? null] as const,
  studentMetric: (kind: string, filters: Record<string, unknown>) =>
    ['analytics', 'metrics', kind, filters] as const,
};
```

### Mutation Invalidation Rules
- **`submitAttempt`:** Invalidate `['dashboard']`, `['attempts', 'history']`, `['mistakes']`, `['mocks', 'history']`, `['questions', 'availability']`, `['prerequisites', 'weak-foundations']`, `['analytics', 'metrics']`.
- **`tagAnswerError`:** Invalidate `['dashboard']`, `['analytics', 'error-taxonomy']`.
- **`logout` / `logoutAll`:** `queryClient.clear()`.
