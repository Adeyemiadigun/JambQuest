# Student Metrics Graphs with Filtering — Implementation Plan

**Goal:** Add time-series and filtered metric graph endpoints so students can visualize their performance over time, filtered by subject, topic, time frame, granularity, and other dimensions.

**Status:** Complete

**Scope:** Backend API endpoints + frontend graph components + filter controls.

**Architecture:** Clean Architecture (API → Application ← Domain ← Infrastructure). No business logic in controllers. No generic repositories. ProblemDetails error contract. UTC timestamps. CancellationToken propagation.

---

## Dimensions (Filter Axes)

Every graph endpoint accepts these optional filters, all user-scoped:

| Dimension | Type | Semantics |
|-----------|------|-----------|
| `subjectId` | int? | One subject or all |
| `topicId` | int? | Must belong to selected subject (validated) |
| `from` | DateTime? (UTC) | Window start on `CompletedAt` |
| `to` | DateTime? (UTC) | Window end on `CompletedAt` |
| `granularity` | `day\|week\|month` | Bucket width for time-series |
| `attemptType` | `practice\|mock\|all` | Filter `AttemptType != "utme_mock"` or include only mocks |
| `outcome` | `passed\|failed\|all` | `Percentage >= 60` threshold |

Default time frame: last 30 days. Default granularity: `day`. Empty buckets are zero-filled so frontend can draw continuous lines.

---

## Graph Data Shapes (New Endpoints)

All paths under `/api/v1/analytics/metrics/`, require authentication.

### 1. Score Trend (Line Graph)
`GET /api/v1/analytics/metrics/score-trend`

Response:
```jsonc
{
  "buckets": [
    { "period": "2026-11-01", "averageScore": 68.4, "attemptCount": 4, "questionCount": 80 }
  ]
}
```

### 2. Attempt Volume (Bar Graph)
`GET /api/v1/analytics/metrics/attempt-volume`

Response:
```jsonc
{
  "buckets": [
    { "period": "2026-11-01", "totalAttempts": 6, "passed": 4, "failed": 2 }
  ]
}
```

### 3. Accuracy Trend (Line Graph)
`GET /api/v1/analytics/metrics/accuracy-trend`

Response:
```jsonc
{
  "buckets": [
    { "period": "2026-11-01", "accuracy": 72.0, "questionsAnswered": 120, "correctAnswers": 86 }
  ]
}
```

### 4. Study Time Trend (Line Graph)
`GET /api/v1/analytics/metrics/study-time`

Response:
```jsonc
{
  "buckets": [
    { "period": "2026-11-01", "totalSeconds": 3600, "questionCount": 50 }
  ]
}
```

### 5. Mastery by Topic (Bar Graph with 60% threshold line)
`GET /api/v1/analytics/metrics/mastery-by-topic`

Response:
```jsonc
{
  "topics": [
    { "topicId": 21, "topicName": "Projectile Motion", "bestScore": 80, "attempts": 3, "mastered": true }
  ]
}
```

---

## File Map

### Backend DTOs
- `JamQuest.Application/DTOs/MetricDto.cs` — `MetricBucketDto`, `ScoreTrendDto`, `AttemptVolumeDto`, `AccuracyTrendDto`, `StudyTimeDto`, `MasteryByTopicDto`, `MetricTrendResponse<T>`

### Backend Queries
- `JamQuest.Application/Features/Analytics/Queries/GetScoreTrendQuery.cs`
- `JamQuest.Application/Features/Analytics/Queries/GetAttemptVolumeQuery.cs`
- `JamQuest.Application/Features/Analytics/Queries/GetAccuracyTrendQuery.cs`
- `JamQuest.Application/Features/Analytics/Queries/GetStudyTimeQuery.cs`
- `JamQuest.Application/Features/Analytics/Queries/GetMasteryByTopicQuery.cs`

### Backend Validators
- `JamQuest.Application/Features/Analytics/Validators/GetScoreTrendQueryValidator.cs`
- `JamQuest.Application/Features/Analytics/Validators/GetAttemptVolumeQueryValidator.cs`
- `JamQuest.Application/Features/Analytics/Validators/GetAccuracyTrendQueryValidator.cs`
- `JamQuest.Application/Features/Analytics/Validators/GetStudyTimeQueryValidator.cs`
- `JamQuest.Application/Features/Analytics/Validators/GetMasteryByTopicQueryValidator.cs`

### Backend Handlers
- Handlers colocated with each query file (following existing `GetTopicTrendQuery` pattern)

### Backend Repository
- `JamQuest.Infrastructure/Repositories/AttemptRepository.cs` — add `GetScoreTrendAsync`, `GetAttemptVolumeAsync`, `GetAccuracyTrendAsync`, `GetStudyTimeAsync`, `GetMasteryByTopicAsync`

### Backend Controller
- `JamQuest.API/Controllers/AnalyticsController.cs` — add 5 GET metric routes

### Frontend Types
- `frontend/src/types/api.ts` — add metric DTO interfaces

### Frontend API Client
- `frontend/src/lib/api/learning.ts` — add `metricsApi` object with 5 methods

### Frontend Query Keys
- `frontend/src/lib/query-keys.ts` — add `studentMetric` keys

### Frontend UI
- `frontend/src/app/(app)/analytics/page.tsx` — add filter controls + graph sections

---

## Acceptance Criteria

1. Student can view score trend line graph over configurable time frame
2. Student can view attempt volume bar graph (passed/failed split)
3. Student can view accuracy trend line graph
4. Student can view study time trend line graph
5. Student can view mastery by topic bar graph with 60% threshold reference
6. All graph endpoints support subject/topic/time-frame/granularity filters
7. Topic filter validates subject membership
8. Empty buckets return zero values (not omitted)
9. All endpoints return `401` for unauthenticated, `400` for invalid filters
10. Rate-limited by global 120 req/min (no new rate-limit policy needed)
11. Build succeeds with 0 warnings/0 errors
12. All non-Docker unit tests pass

---

## Progress Tracker

| Task | Status | Notes |
|------|--------|-------|
| Write plan document | DONE | This file |
| Backend DTOs (`MetricDto.cs`) | DONE | Trend + mastery response DTOs |
| Backend query + validator + handler (score trend) | DONE | `GetScoreTrendQuery` |
| Backend query + validator + handler (attempt volume) | DONE | `GetAttemptVolumeQuery` |
| Backend query + validator + handler (accuracy trend) | DONE | `GetAccuracyTrendQuery` |
| Backend query + validator + handler (study time) | DONE | `GetStudyTimeQuery` |
| Backend query + validator + handler (mastery by topic) | DONE | `GetMasteryByTopicQuery` |
| Backend repository methods | DONE | 5 methods + bucket fill helpers in `AttemptRepository` |
| Backend controller routes | DONE | 5 GET routes under `api/v1/analytics/metrics` |
| `dotnet build` | DONE | 0 warnings / 0 errors |
| `dotnet test` | DONE | 163 passed, 4 Docker-gated skipped |
| Frontend types (`types/api.ts`) | DONE | Metric filter + bucket interfaces |
| Frontend API client (`learning.ts`) | DONE | `metricsApi` with 5 methods |
| Frontend query keys (`query-keys.ts`) | DONE | `studentMetric(kind, filters)` |
| Frontend UI (analytics page graphs + filters) | DONE | 5 Recharts graphs + filter bar |
| `npm run typecheck` | DONE | Clean |
| `npm run build` | DONE | Compiles, `/analytics` route built |
| `npm test` | DONE | 5 tests passed |
| API doc update (`API_ALL_ENDPOINTS.md`) | DONE | Metric endpoints documented |
| Regression fix: subject recurrence panels always render | DONE | They were nested inside the student-metric gate, so an empty attempt window hid topic recurrence, hot/overdue topics and question models. Now independently gated. |

## Semantics Decisions

- **Time frame anchoring:** `fromUtc` inclusive at `00:00:00Z`; `toUtc` expanded to end-of-day (`toUtc + 1 day - 1 tick`) so a date-only `to` includes the whole day.
- **Default window:** last 30 days when neither bound is supplied; `toUtc` defaults to `DateTime.UtcNow.Date` (midnight UTC).
- **Empty buckets:** always zero-filled across the requested range so charts draw continuous lines. `EnumerateBuckets` walks day/week/month steps from `from` to `to`.
- **Week bucket key:** ISO week + ISO year (`W05-2026`) via `ISOWeek.GetWeekOfYear`, so week labels never collide across year boundaries.
- **Month bucket key:** `yyyy-MM`. Day bucket key: `yyyy-MM-dd`.
- **UTC only:** filters are UTC `DateTime` query params (`fromUtc`, `toUtc`); the frontend converts date inputs to ISO UTC strings and the API echoes resolved bounds back in `fromUtc` / `toUtc`.
- **User scoping:** every handler passes `CurrentUserId`; no cross-student reads are possible.
- **Mock inclusion:** `attemptType=practice` (default) excludes `utme_mock`; `mock` selects only mocks; `all` includes both.
- **Pass threshold:** 60% (`score / totalQuestions * 100 >= 60`), consistent with `TopicMastery.IsMastered`.
- **Outcome filter:** applies to the score trend only (`passed` / `failed` / `all`); volume charts always show both splits.
- **Topic filter semantics:** matches dedicated topic attempts and subject-wide attempts whose locked question set contains that topic (same rule as attempt history).
- **Caching:** no server cache added; TanStack Query keys include the full filter object so each filter combination caches independently.
- **Pagination:** not applied — graph payloads are bounded by the time range and bucket count.
