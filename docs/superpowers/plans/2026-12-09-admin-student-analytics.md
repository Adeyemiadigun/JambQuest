# Admin Student Analytics — Implementation Plan

**Goal:** Give the platform operator per-student usage and performance visibility: who is active, how much they study, how they are trending, and who is at risk of dropping off.

**Status:** Planned — not started

**Branch:** `feature/admin-student-analytics` (branched from `feature/student-metrics-graphs` so the metric DTOs and repository methods are reused rather than duplicated).

**Delivery:** one PR at the end. No commit is made until the backend, frontend, and docs for this plan are all in place.

**Architecture:** Clean Architecture (API → Application ← Domain ← Infrastructure). No business logic in controllers. No generic repositories — a read-only `IAdminStudentRepository` protects the cross-aggregate read projections. ProblemDetails errors. UTC timestamps. CancellationToken propagation. Admin policy on every route.

---

## Scope decision (locked with user)

**"Attempt data + last-seen heartbeat".** Per-student metrics are built from existing `Attempt`, `AttemptAnswer`, `TopicMastery`, `UserStreak`, `UtmeMockSummary`, `RefreshToken` and `User` rows. True last-seen is added via a nullable `User.LastActiveAt` written by an authenticated heartbeat.

**Explicitly out of scope:** page-view telemetry, dwell time per screen, drop-off funnels, session tables, frontend beacons. The platform therefore cannot measure time spent outside an attempt (browsing syllabus, reading notes). That limitation is stated on the admin page, not papered over.

### What "active time" means in this feature

| Term | Definition | Source |
|------|-----------|--------|
| Study time | Sum of `Attempt.TimeSpentSeconds` | `Attempt` |
| Attempt time | Same, split by `AttemptType` | `Attempt` |
| Last seen | `User.LastActiveAt` (heartbeat) | `User` + middleware |
| Session | Not modelled. `RefreshToken.CreatedAt` is a login proxy only | `RefreshToken` |

---

## Data model change (the only migration)

`User` gains:

```csharp
public DateTime? LastActiveAt { get; private set; }

public void RecordActivity(DateTime utcNow) // throws unless utcNow.Kind == Utc
{
    if (LastActiveAt is null || utcNow > LastActiveAt.Value)
        LastActiveAt = utcNow;
}
```

- Nullable: existing rows stay valid, no backfill, no default.
- Monotonic: a delayed request cannot move the marker backwards.
- Migration: `AddUserLastActiveAt` (nullable `timestamp with time zone`).
- Index: partial index on `LastActiveAt` where not null, to keep DAU/WAU counts cheap as the user table grows.

### Heartbeat write policy

A database write per request is unacceptable at any real traffic level. Policy:

1. `LastSeenMiddleware` sits after authentication, before routing.
2. It resolves the user id from the same claims `JamQuestControllerBase.CurrentUserId` uses.
3. It checks `IMemoryCache` for key `lastseen:{userId}` with a 5-minute sliding TTL.
4. On cache miss it executes a single guarded `UPDATE` (`SET "LastActiveAt" = @now WHERE "Id" = @id AND ("LastActiveAt" IS NULL OR "LastActiveAt" < @now)`) and repopulates the cache.
5. Unauthenticated requests are skipped. `[AllowAnonymous]` routes are skipped.
6. The middleware runs the update in a scope-scoped DbContext with `CancellationToken` from `HttpContext.RequestAborted`, and never blocks the response on failure — a failed heartbeat is logged at Debug and swallowed.

Result: at most one write per user per 5 minutes, independent of request volume. DAU granularity is minutes, not seconds, which is sufficient for the reporting it feeds.

---

## Backend endpoints

All under `api/v1/admin/students`, `[Authorize(Policy = "Admin")]`, read-only.

### 1. Roster (paged, sortable, filterable)

`GET /api/v1/admin/students?page=1&pageSize=25&search=&status=all&sort=lastActive&direction=desc`

| Filter | Values | Semantics |
|--------|--------|-----------|
| `search` | string? | Email contains (case-insensitive) |
| `status` | `all\|active\|idle\|dormant\|never_active` | Buckets below |
| `sort` | `lastActive\|joined\|attempts\|studyMinutes\|avgScore\|streak` | Server-side order |
| `direction` | `asc\|desc` | Default `desc` |

Row shape:

```jsonc
{
  "items": [{
    "userId": 12,
    "email": "student@example.com",
    "joinedAt": "2026-11-02T09:14:00Z",
    "lastActiveAt": "2026-12-08T21:03:00Z",
    "lastAttemptAt": "2026-12-08T20:40:00Z",
    "isActive": true,
    "status": "active",
    "attemptCount": 34,
    "practiceCount": 31,
    "mockCount": 3,
    "studyMinutes": 412,
    "averageScorePercentage": 61.4,
    "passRate": 0.58,
    "currentStreak": 6,
    "longestStreak": 11
  }],
  "page": 1, "pageSize": 25, "totalItems": 340, "totalPages": 14
}
```

Status buckets: `active` = seen within 7 days, `idle` = 8–30 days, `dormant` = over 30 days or last seen never but has data, `never_active` = signed up, no activity at all.

### 2. Per-student summary

`GET /api/v1/admin/students/{userId}/summary?fromUtc=&toUtc=`

```jsonc
{
  "profile": { "userId": 12, "email": "…", "joinedAt": "…", "lastActiveAt": "…", "isActive": true, "currentStreak": 6, "longestStreak": 11 },
  "totals": { "attemptCount": 34, "studyMinutes": 412, "averageScorePercentage": 61.4, "passRate": 0.58, "questionsAnswered": 1280, "accuracy": 63.2 },
  "subjects": [{ "subjectId": 1, "subjectName": "Physics", "attemptCount": 12, "accuracy": 58.1, "masteredTopics": 4, "totalTopics": 18 }],
  "recentAttempts": [{ "attemptId": 91, "completedAt": "…", "attemptType": "normal", "subjectName": "Physics", "topicName": null, "score": 24, "totalQuestions": 40, "percentage": 60, "passed": true }],
  "mocks": [{ "attemptId": 77, "completedAt": "…", "projectedScore": 232, "targetCutoff": 250, "cutoffStatus": "at_risk", "fatigueLevel": "mild" }],
  "errorTaxonomy": { "totalTaggedMisses": 22, "topCategory": { "category": "conceptual", "count": 9, "share": 0.41 }, "categories": [] }
}
```

Reuse rather than rebuild:

- Score/accuracy/volume/study-time series: the existing `IAttemptRepository` metric methods already take a `userId` parameter, so the admin drill-down calls them with the **target** user id. No duplicated SQL.
- Mock history: existing `IUtmeMockRepository.GetHistoryAsync(userId, …)`.
- Error taxonomy: existing `ErrorTaxonomy.Analyze` over the target user's tags.

### 3. Cohort engagement

`GET /api/v1/admin/students/engagement?days=30`

```jsonc
{
  "totalStudents": 340,
  "activeToday": 41,
  "activeLast7": 118,
  "activeLast30": 203,
  "newLast7": 12,
  "newLast30": 47,
  "attemptsLast7": 610,
  "studyMinutesLast7": 8420,
  "medianStudyMinutesPerActiveStudent": 38,
  "inactiveOver7Days": 222,
  "neverActive": 31,
  "daily": [{ "date": "2026-11-10", "activeStudents": 44, "attempts": 71, "studyMinutes": 940 }]
}
```

`daily` is zero-filled for the full window so the chart draws a continuous line (same rule as the student metric buckets).

---

## Frontend

New admin route `/admin/students`, added to `ADMIN_NAV` in `components/layout/admin-shell.tsx`.

- **Roster table** — sortable columns, search box, status filter pills, pagination, row click opens the drill-down. Mobile collapses to a card list.
- **Cohort strip** — DAU / WAU / MAU / new signups / inactive count as small stat tiles above the table.
- **Engagement chart** — one Recharts line chart (active students per day) plus one bar chart (attempts per day) for the selected window.
- **Drill-down sheet** — profile header, totals, per-subject accuracy bars, recent attempts table, mock history with cutoff badge, error taxonomy breakdown. Reuses the metric bucket DTOs already in `types/api.ts`.
- Every panel shows an explicit "Study time counts time inside attempts only" note.

Files:

- `frontend/src/types/api.ts` — admin student DTOs
- `frontend/src/lib/api/admin.ts` — `adminStudentApi` (3 methods)
- `frontend/src/lib/query-keys.ts` — `adminStudents.*`
- `frontend/src/app/(admin)/admin/students/page.tsx` — roster + cohort
- `frontend/src/components/admin/student-drilldown.tsx` — detail sheet

---

## Acceptance criteria

1. Admin can list students with search, status filter, sort, and pagination.
2. Roster returns attempts, study minutes, average score, pass rate, streak and last-seen per student.
3. Status buckets (`active` / `idle` / `dormant` / `never_active`) match their documented day ranges.
4. Admin can open one student and see per-subject accuracy, recent attempts, mock history and error taxonomy.
5. Cohort endpoint returns DAU, WAU, MAU, new signups, inactive count, and a zero-filled daily series.
6. `User.LastActiveAt` is written by an authenticated request at most once per user per 5 minutes.
7. Heartbeat failure never fails the originating request.
8. All routes return `401` unauthenticated and `403` for a Student-role token.
9. No controller contains business logic; all reads go through a handler and a repository.
10. `dotnet build` 0 warnings / 0 errors; `dotnet test` green; `npm run typecheck` and `npm run build` clean.
11. `API_ALL_ENDPOINTS.md` documents the three new routes.
12. Migration `AddUserLastActiveAt` is reversible and adds no default value or backfill.

---

## Progress Tracker

| Task | Status | Notes |
|------|--------|-------|
| Write plan document | DONE | This file |
| Confirm scope with user (heartbeat tier, new branch) | DONE | Attempt data + last-seen heartbeat |
| `User.LastActiveAt` + `RecordActivity` | DONE | Domain only, monotonic forward |
| EF configuration + index | DONE | `IX_Users_LastActiveAt`, filtered non-null |
| Migration `AddUserLastActiveAt` | DONE | `20261209174948_AddUserLastActiveAt` |
| `LastSeenMiddleware` + `IMemoryCache` throttle | DONE | After `UseAuthentication`, 5-minute policy |
| Admin student DTOs | DONE | `AdminStudentDto.cs` |
| `IAdminStudentRepository` | DONE | Read-only, 3 projections |
| Roster query + validator + handler | DONE | Paging, sort, filters |
| Student summary query + validator + handler | DONE | Reuses metric + mock + error-tag repos |
| Engagement query + validator + handler | DONE | DAU/WAU/MAU + daily series |
| `AdminStudentsController` | DONE | 3 GET routes, Admin policy |
| Backend unit tests | DONE | 41 tests in `AdminStudentAnalyticsTests.cs` |
| Admin UI: roster + cohort | DONE | `/admin/students` |
| Admin UI: drill-down sheet | DONE | Reuses metric DTOs |
| Admin nav entry | DONE | `admin-shell.tsx` |
| `API_ALL_ENDPOINTS.md` | DONE | Section 16, 3 routes |
| `dotnet build` / `dotnet test` | DONE | 0 warnings / 0 errors; full suite green |
| `npm run typecheck` / `npm run build` / `npm test` | DONE | typecheck + build clean, tests pass |
| PR opened | TODO | After everything above |
| Roster sort-after-projection translation bug | DONE | Sort on `User`, project last; Docker-gated regression tests added |

---

## Risks and decisions

- **Privacy:** the roster exposes student emails to admins by design. Endpoints are Admin-policy only and never expose password hashes, refresh tokens, or individual answers. No export endpoint in this iteration.
- **Cost of count queries:** roster and engagement both need aggregates. Each is a single grouped projection query per endpoint — no per-student N+1. `pageSize` is clamped to 1–100.
- **Timezone:** all stored and returned timestamps are UTC; the UI renders local time via the existing date helpers. Day buckets are UTC days, consistent with the student metric endpoints.
- **Heartbeat in tests:** the middleware is skipped when no `HttpContext.User` identity is present, so existing integration tests stay unaffected.
- **Denormalisation:** no rollup/pre-aggregation table in this iteration. If the roster query becomes slow past roughly 100k users, the next step is a nightly `StudentDailyStat` rollup — explicitly not built now.
- **X-Admin impersonation:** not supported. The summary endpoint reads a target user id from the route; it never changes the caller's identity.
