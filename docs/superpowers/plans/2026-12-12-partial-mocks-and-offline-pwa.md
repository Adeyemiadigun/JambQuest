# Partial UTME Mocks + Real Offline Support

**Goal:** Two gaps found in the docs-vs-implementation audit.

1. **Mocks only work on paper.** `StartUtmeMockCommand` demanded exactly four subjects (English 60 + three sciences at 40 = 180 questions) and the hard-coded 120-minute clock. The bank ships Physics and Chemistry only, so a fresh environment can never start a mock even though the feature is marked "Implemented". The fix is to build the mock from whatever subjects the bank actually has, scale the clock to the question count, and tell the student plainly that they are sitting a reduced mock.
2. **The service worker was never registered.** `frontend/public/sw.js` had a complete cache strategy but nothing called `navigator.serviceWorker.register`, so the app was not offline-capable at all — a reload while offline dropped the student out of an in-progress exam even though their answers were still in `sessionStorage`.

**Status:** Implemented on `feature/partial-mocks-and-offline-pwa` — awaiting PR

**Branch:** `feature/partial-mocks-and-offline-pwa` (branched from `origin/main` at `b76273a`)

**Delivery:** one PR covering the domain/application/infrastructure change, the API contract change, the student and admin frontend surfaces it touches, the service worker, and this plan.

**Architecture:** no schema change and no migration. `UtmeMockSummary` already stores the subject breakdown, so the "partial mock" flag is derived from the stored breakdown rather than persisted. The mock question planner moves into `UtmeMockScoring` so the API, the repository, and the frontend all agree on one rule.

---

## Part 1 — Partial mocks

### Rules

| Subject | Nominal questions |
|---|---|
| English (`ENG` / name contains "English") | 60 |
| Any other active subject | 40 |

- `SubjectIds` must be **1–4 distinct** active subjects (was: exactly 4).
- **At most one** English subject (was: exactly one required).
- Any subject code is allowed — no longer restricted to `PHY`/`CHM`/`BIO`, so adding Biology, English, Government or Economics later just works.
- Per subject, the planner takes `min(nominal, distinct questions in the topic bank)`. A short bank therefore yields a shorter section instead of a hard failure, provided it clears `MinimumQuestionsPerSubject` (10). Below that the request fails with `MockInsufficientQuestions` naming the subject.
- **Time limit** is derived, not guessed: `ceil(totalQuestions × 120 / 180)`, floored at 30 minutes. 180 → 120 min, 140 → 94 min, 80 → 54 min.
- A caller may pass an explicit `TimeLimitMinutes` (so the existing 90-minute option survives), but it must fall inside `[30, recommended]`. `null` means "use the recommended value".

`IsFullMock` is `true` only when the attempt has four subjects **and** 180 questions.

### Code

| Layer | Change |
|---|---|
| `Domain/Services/UtmeMockScoring.cs` | `RecommendedTimeLimitMinutes(int totalQuestions)`, `MinimumMockTimeLimitMinutes`, `MinimumQuestionsPerSubject`; `Project` weights contributions by the *actual* total in the set instead of the 180 constant |
| `Application/DTOs/UtmeMockDto.cs` | `StartUtmeMockRequest.TimeLimitMinutes` becomes `int?`; `StartUtmeMockResponse` gains `IsFullMock` |
| `Application/Interfaces/IUtmeMockRepository.cs` | `SelectWeightedMockQuestionsAsync` returns `MockQuestionSelection` (questions + the per-subject planned counts) so the handler no longer re-derives them |
| `Application/Features/Mocks/Commands/StartUtmeMockCommand.cs` | New validation + derived clock |
| `Application/Features/Mocks/Validators/StartUtmeMockCommandValidator.cs` | 1–4 distinct subjects; time limit optional |
| `Infrastructure/Repositories/UtmeMockRepository.cs` | Planner honours bank size; returns planned counts |
| `Application/DTOs/UtmeMockDto.cs` (`UtmeMockSummaryDto`) | `IsFullMock` derived from the stored breakdown |

### Frontend

`frontend/src/app/(app)/mocks/page.tsx`:
- English becomes optional and is only offered when present.
- Science selection is "up to 3", defaulting to everything available.
- The ticket, the header, the button label and the submit payload all use the computed totals.
- A **partial-mock notice** states the available subjects, the missing ones, the reduced question count, and the exact reduced clock — only shown when the set is incomplete.
- The exam HUD shows the same notice so a student is never surprised mid-mock.

## Part 2 — Offline shell

| File | Change |
|---|---|
| `frontend/public/sw.js` | v3 strategy: precache the shell + `/offline`; navigation requests are network-first with cache then `/offline` fallback; `/_next/static/*` is cache-first (immutable, content-hashed); other same-origin GET is stale-while-revalidate; `/api/*` and cross-origin are never touched; `SKIP_WAITING` message handler |
| `frontend/src/components/shared/service-worker-registrar.tsx` | New client component; registers `/sw.js` on load, logs a single line on failure, never throws |
| `frontend/src/app/layout.tsx` | Mounts the registrar |
| `frontend/src/app/offline/page.tsx` | New offline fallback page explaining what still works (route `/offline`) |
| `frontend/src/components/layout/offline-banner.tsx` | Copy now matches the real behaviour: answers persist in `sessionStorage` on this device, the shell keeps loading, and submission retries when the connection returns |

The banner previously said answers "remain saved on this device" — which was true (`exam-store.ts` persists on every mutation) but unreachable, because a reload offline failed to load the app shell. Registering the worker is what makes the promise keepable.

---

## Verification

- `dotnet build src/JamQuest.slnx` — succeeds, 0 warnings, 0 errors.
- `dotnet test` excluding the Docker-only suites (`PostgresIntegrationTests`, `StudentMetricGraphTests`, `AdminStudentRepositoryIntegrationTests`) — 266 passed, 0 failed.
- Frontend: `npm run typecheck` clean, `npm run test` (5 passed), `npm run build` succeeds (24 routes, including `/offline`). `npm run lint` is the deprecated interactive `next lint` prompt under Next 16 and was not run non-interactively.
- Manual (API, bank with only Physics + Chemistry): `POST /mocks/start` with `[PHY, CHM]` and no time limit returned 80 questions, 54 minutes, `isFullMock: false`; submitting it populated `mockSummary` with `isFullMock: false` and history agreed. 120 minutes on that paper, an empty set, and duplicate subjects were all rejected with ProblemDetails. The `/mocks` page and exam HUD render the reduced-mock notice from the same computed values.
- Manual (offline): the production build serves `/sw.js` (v3 strategy) and `/offline` with HTTP 200. Registration happens client-side in production builds only, so a real browser offline-reload check remains a manual step on a deployed build.

## Tracker

| # | Task | Status |
|---|---|---|
| 1 | Plan doc | DONE |
| 2 | `UtmeMockScoring` planner rules | DONE |
| 3 | Mock DTOs and request contract | DONE |
| 4 | Repository planner + `MockQuestionSelection` | DONE |
| 5 | `StartUtmeMockCommand` + validator | DONE |
| 6 | Summary DTO `IsFullMock` | DONE |
| 7 | Backend unit tests | DONE |
| 8 | `/mocks` page: partial selection, reduced clock, notice | DONE |
| 9 | Exam HUD partial-mock notice | DONE |
| 10 | Service worker registration | DONE |
| 11 | `sw.js` v3 + `/offline` page | DONE |
| 12 | Offline banner copy | DONE |
| 13 | Docs (API endpoints + spec amendments; README has no mock contract to update) | DONE |
| 14 | Build, typecheck, tests | DONE |
| 15 | Commit, push, PR | DONE (PR opened by user from the compare URL — `gh` is not installed) |
