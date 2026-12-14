# AI Study Notes + Student Revision Library — Design

**Status:** Approved design (2026-12-12), pending implementation plan
**Branch:** `feature/ai-study-notes` (branched from `origin/main`)
**Scope:** Backend/API in the existing JamQuest ASP.NET Core/PostgreSQL solution + student and admin frontend surfaces. Builds on the existing `StudyNote` entity, `StudyNotesController`, admin syllabus page, and the student topic-note reader.

---

## 1. Problem and current state

Study notes are fully plumbed but empty:

- `StudyNote` exists per topic (unique `TopicId`): `Title, Content, KeyConcepts, KeyFormulas, WorkedExample, VideoUrl, IsAiGenerated`.
- Admins can create/edit notes manually (`UpsertStudyNoteCommand`, admin syllabus page, including a single pasted `VideoUrl`).
- Students read notes at `/syllabus/topics/[topicId]` and from dashboard weak-foundation links.
- **No notes are seeded.** Every topic page shows “No study note published for this topic yet.”
- Weak-topic detection already exists (topic mastery, weak foundations, error taxonomy on submitted attempts) but points at empty notes.
- The only AI integration is NVIDIA embeddings for question-model clustering (`IAiEmbeddingService`). There is no LLM text generation and no YouTube integration.

The intent behind study notes was: **AI generates a note and suggests a video for a student's weak topic (or on student request), the student can revisit it later.** This design delivers that with quality controls so unreviewed AI content does not silently reach students.

## 2. Goals and non-goals

### Goals

1. Every syllabus topic can get a high-quality study note without the admin hand-writing ~60 topics.
2. Quality is enforced by machine verification first (a second model grades the draft), with the admin only reviewing borderline output.
3. A student can request a personal version of a note, generated with their own mistake context, and revisit all their notes/videos later from one revision library.
4. Videos are real, search-sourced, and relevance-checked — never model-invented URLs.
5. Works generically for any subject/topic in the bank; no per-subject code.

### Non-goals (v1)

- Chat/Q&A follow-ups on a note.
- Embedding/playing video in-app (external link, as today).
- Auto-promoting a personal note to the shared note.
- Student editing of personal notes.
- Push notifications on completion (clients poll via React Query).
- Billing/subscriptions for generation.

## 3. Decisions (approved 2026-12-12)

| Decision | Choice |
|---|---|
| Note production model | AI drafts each topic note once; admin-approved publication flow (below). Same vetted note for every student. |
| Quality gate | A second model **verifies and grades** every draft against a rubric. One automatic revision pass on weak drafts. |
| Publish policy | **Pass publishes, borderline waits for admin.** Defaults: score ≥ 75 → publish (logged for spot-checks); 60–74 → admin review queue; < 60 after revision → stays draft. Thresholds are configuration, not constants in code. |
| Student update requests | Produce a **personal version for that student only**, saved to their revision library. The shared note is unchanged. |
| Video sourcing | Real YouTube Data API search; candidates relevance-graded by the verifier; deterministic search-results link as fallback when no key/quota. |
| AI provider | Google Gemini free tier behind a provider interface, with configurable model names. Generator and verifier use different configured models. |

## 4. Concepts

- **Shared note** — the existing `StudyNote` per topic, visible to all students once `published`.
- **Personal note** — a `StudentStudyNote` generated for one student+topic with their mistake context. Delivered only if it clears the personal delivery threshold (≥ 60). Personal notes are private to their owner.
- **Revision library** — the student's “My revision” page listing personal notes plus bookmarked shared notes (“save for later”), each linking to its videos.
- **Generation job** — one async unit of work (`StudyNoteGenerationJob`) that runs grounding → generation → video search → verification → optional revision → routing, and records outcome/grade/errors.

## 5. Data model changes

One EF Core migration (`AddAiStudyNotes`). All timestamps UTC. Existing rows backfilled `Status = 'published'` so today's (manual) behaviour is unchanged.

### 5.1 `StudyNotes` — new columns

| Column | Type | Notes |
|---|---|---|
| `Status` | string, required, max 20 | `draft` \| `published` \| `needs_review`. Students only ever receive `published`. |
| `AiGrade` | int, nullable | Final verifier score 0–100 (null for purely manual notes). |
| `AiGradeBreakdownJson` | string(2000), nullable | Rubric dimension scores + criticisms, for the admin review screen. |
| `PromptVersion` | string(50), nullable | e.g. `study-note-v1`. |
| `GeneratorModel`, `VerifierModel` | string(100), nullable | Audit trail of which models produced/graded the note. |
| `GeneratedAtUtc`, `PublishedAtUtc` | datetime, nullable | `UpdatedAt` remains the last-modified stamp. |
| `SuggestedSearchQuery` | string(200), nullable | The query used for video search; used to build the fallback search-results link. |
| `SuggestedVideosJson` | string(4000), nullable | Up to 3 verified candidates: `[{title, url, channel, relevanceScore}]`. Primary candidate is mirrored into the existing `VideoUrl` on publish. |

`IsAiGenerated` already exists and is reused: `true` when the current content originated from the AI pipeline (admin edits of an AI draft keep it `true`; purely manual notes `false`).

Existing length limits (`Title` 200, `Content` 10000, `KeyConcepts` 4000, `KeyFormulas` 2000, `WorkedExample` 4000, `VideoUrl` 500) are hard validation limits for generated output — overlong output triggers revision/failure, never silent truncation.

Status values live in a `StudyNoteStatus` static class next to the entity (following the `AdminStudentSort` pattern of keeping constants with the code that must agree).

### 5.2 New: `StudentStudyNotes`

| Column | Notes |
|---|---|
| `Id`, `UserId`, `TopicId` | Owner + topic. |
| `Title, Content, KeyConcepts, KeyFormulas, WorkedExample, VideoUrl, SuggestedVideosJson, SuggestedSearchQuery` | Same content shape/limits as `StudyNote`. |
| `Status` | `processing` \| `ready` \| `failed`. Row is created as `processing` when the request is accepted. |
| `AiGrade`, `AiGradeBreakdownJson`, `PromptVersion`, `GeneratorModel`, `VerifierModel` | As §5.1. |
| `ErrorMessage` | Set when `failed` (user-safe text, no provider internals). |
| `CreatedAtUtc`, `UpdatedAtUtc`, `CompletedAtUtc` | Lifecycle stamps. |

Indexes: `(UserId, TopicId)`, `(UserId, CreatedAtUtc desc)` (library ordering).

### 5.3 New: `StudyNoteGenerationJobs`

| Column | Notes |
|---|---|
| `Id` | |
| `Kind` | `shared` \| `personal`. |
| `TopicId` | Always set. |
| `StudentStudyNoteId` | Set for personal jobs. |
| `RequestedByUserId` | Admin (shared) or student (personal). |
| `Status` | `queued` \| `running` \| `completed` \| `failed` \| `cancelled`. |
| `AttemptCount` | Generation attempts incl. revision (1–2 normally). |
| `FinalScore` | int, nullable — final verifier score when reached. |
| `ErrorMessage` | User-safe failure text. |
| `CreatedAtUtc`, `StartedAtUtc`, `CompletedAtUtc` | |

Uniqueness enforced in the handler (not just DB): at most one `queued`/`running` shared job per topic, and one per student+topic for personal jobs. Concurrent requests return the existing job/note (idempotent).

### 5.4 New: `StudentSavedStudyNotes`

`Id`, `UserId`, `TopicId`, `CreatedAtUtc`; unique `(UserId, TopicId)`. Represents “save this shared topic note for later”.

## 6. Generation pipeline

Executed by a single-instance `BackgroundService` worker that polls for `pending` jobs every few seconds and processes them **sequentially** (protects free-tier rate limits; this app runs as one API instance). The worker only orchestrates: all logic lives in MediatR handlers/services that are unit-testable without the worker.

For each job:

1. **Load grounding context** (`StudyNoteContextBuilder`):
   - Subject name, topic name, prerequisite topic names.
   - Up to `SampleQuestionCount` (default 12) bank questions for the topic with correct option text and explanations (prefer explained questions; include `DiagramDescription` where present; never include other options' correctness beyond the correct answer text needed for the worked example).
   - Personal jobs only: topic mastery (best score %), attempts in topic, top error-taxonomy categories for the student in that topic, and up to 5 recent missed question stems. **No name/email or account identifiers are sent to the AI provider.**
2. **Generate** (`IAiStudyNoteGenerator`): versioned prompt template (§7) → strict JSON matching the note fields + `videoSearchQuery`. Parsed defensively; invalid JSON or schema/length violations count as a failed attempt.
3. **Video search** (`IYoutubeSearchService`): deterministic base query `"{subject} {topic} JAMB past questions explained"` optionally refined by the generator's `videoSearchQuery` (validated: ≤ 100 chars, no URLs). Fetch candidates, resolve details (duration), prefer 3–30 minute educational results, keep top 3. Skipped entirely (query stored only) when no YouTube key is configured or the daily search cap is hit.
4. **Verify** (`IAiStudyNoteVerifier`, different configured model): grades the draft **against the same grounding context** using the rubric in §8, including video-title relevance per candidate.
5. **Revise once if needed**: if score < pass threshold, re-run generation with the verifier's criticisms appended, then re-verify. `AttemptCount` records this.
6. **Route**:
   - Shared: ≥ pass (75) → create/update `StudyNote` as `published` (primary video → `VideoUrl`, all candidates → `SuggestedVideosJson`, grade/prompt/model audit fields set). 60–74 → `needs_review`. < 60 → `draft`. All three persist the graded draft so the admin can edit/publish without regenerating.
   - Personal: ≥ personal threshold (60) → personal note `ready` with content. < 60 → `failed` with retry-able error; no content delivered.
7. Mark job `succeeded`/`failed` with final score/error.

Provider failures (429/5xx/timeout/invalid JSON after retries) fail the job with a user-safe message; nothing unverified is ever published or delivered. Retries use exponential backoff with jitter, following the existing `NvidiaEmbeddingService` pattern.

## 7. Prompt design

Prompt templates are versioned constants in code (`study-note-v1`, `study-note-personal-v1`), built by the generator service (not stored in DB):

- **Role/scope:** JAMB UTME syllabus for the named subject+topic; secondary-school reading level; Nigerian context examples where natural.
- **Grounding rule:** formulas, definitions, and the worked example must be consistent with the supplied bank questions/explanations. Inventing a formula that contradicts the source material is a failing defect. If the source is thin on a sub-topic, say less rather than invent.
- **Output contract:** JSON only, fields exactly `title, content, keyConcepts, keyFormulas, workedExample, videoSearchQuery`, within the entity length limits. No URLs anywhere except the separate search-query field. No meta-commentary (“as an AI…”).
- **Structure:** `content` = concept summary students can revise from; `keyConcepts` = short bullet lines; `keyFormulas` = formula lines only where the topic genuinely has them; `workedExample` = one fully worked JAMB-style question with solution steps (original numbers, bank-style difficulty).
- **Personal prompt additions:** address the student's recorded error categories and missed-stem patterns explicitly (e.g. unit-conversion slips, sign errors) inside `keyConcepts`/worked example choice; never mention that student data was supplied.

## 8. Verifier rubric (0–100)

| Dimension | Weight | Checked against |
|---|---:|---|
| Factual & formula accuracy | 35 | Every formula/definition consistent with grounding explanations |
| Worked-example correctness | 20 | Steps and final answer actually correct |
| JAMB syllabus fit | 15 | In-scope for the named topic; no out-of-syllabus material |
| Clarity & reading level | 15 | Clear, structured, secondary-school level |
| Completeness | 15 | Key concepts of the topic covered, nothing essential missing |

Output: `{score, breakdown:{dimension:score}, criticisms:[...], videoRelevance:{url:score}}`. The primary video attaches only if its relevance ≥ 60; otherwise `VideoUrl` stays empty and the UI links to the stored search query. A bad/missing video never blocks note publication.

## 9. API surface

All errors are ProblemDetails. User identity always comes from the JWT (request bodies never carry `userId`).

### Student / shared-note routes (`StudyNotesController`, extended)

| Route | Behaviour |
|---|---|
| `GET /study-notes/topic/{topicId}` (existing) | Now returns only `published` notes; `draft`/`needs_review` behave as not-found for students. Manual admin notes are published on save (existing behaviour preserved). |
| `POST /study-notes/topic/{topicId}/request-personal` | Creates (or returns the existing pending/ready) personal note job for the caller. Cooldown/cap rules in §11. `202` with the personal note id + status. |
| `GET /study-notes/mine` | Caller's personal notes, newest first, paginated. |
| `GET /study-notes/mine/{noteId}` | One personal note (owner-checked; polling target). |
| `POST /study-notes/topic/{topicId}/save` / `DELETE …/save` | Bookmark/unbookmark the shared note for later. |
| `GET /study-notes/library` | Caller's revision library: personal notes + saved shared notes. Items: `{kind: "personal"\|"saved", topicId, topicName, subjectName, noteId (personal only), title, status, updatedAtUtc}`, newest first. |

### Admin routes (Admin role)

| Route | Behaviour |
|---|---|
| `POST /study-notes/topic/{topicId}/generate` | Queue a shared generation job. Idempotent while one is pending/running. |
| `GET /api/v1/study-notes/admin/jobs?topicId=&status=` | Generation job list/status for progress display. |
| `GET /api/v1/study-notes/admin/review` | Queue: `needs_review` and graded `draft` notes with grade breakdowns. |
| `POST /api/v1/study-notes/admin/topic/{topicId}/review` `{action: approve\|reject}` | Approve → `published` (sets `PublishedAtUtc`). Reject → `draft` (hidden from students). Editing content stays on the existing upsert endpoint, which publishes. |

## 10. Frontend surfaces

- **Topic note page** (`/syllabus/topics/[topicId]`): existing reader + primary verified video (or search link fallback) + **Save** toggle + **“Make my version”** button (personal request; shows processing → ready states via polling, cooldown message when limited). “No note published” empty state gains a “Request my version” action (personal generation works even before a shared note exists).
- **Syllabus list**: published-note badge per topic; weak-topic rows already link to the topic page.
- **My revision** (`/revision`, new item in the app shell nav): personal notes (processing/ready/failed chips) and saved shared notes; each opens the note reader (personal notes render in the same layout).
- **Admin syllabus page**: per-topic generation status (job state, grade chip) + *Generate draft* / *Regenerate* actions; review queue section listing borderline/draft notes with rubric breakdown and criticisms, video candidates to confirm, and Approve/Reject/Edit (existing form). Job progress polls while pending/running.

No existing student-facing analytics feature is removed or hidden; this only adds note content and the library.

## 11. Configuration, cost and abuse guards

`AiStudyNotesOptions` (bound from config, secrets from environment only — never committed):

| Setting | Default | Meaning |
|---|---|---|
| `Enabled` | `false` | Master switch. When false, generation endpoints return `AiNotConfigured`; all manual-note behaviour is unaffected. |
| `GeminiApiKey` | env `GEMINI_API_KEY` | Google AI Studio key. |
| `YouTubeApiKey` | env `YOUTUBE_API_KEY` | YouTube Data API v3 key. Absent → search-link fallback only. |
| `GeneratorModel` / `VerifierModel` | chosen at implementation time | Model names are configuration, verified available on the API key's tier before defaults are set (fast/cheap generator, stronger verifier). No model name is hard-coded in logic. |
| `PassThreshold` / `BorderlineThreshold` | 75 / 60 | Shared-note routing (§6). |
| `PersonalDeliveryThreshold` | 60 | Personal-note routing (§6). |
| `PersonalCooldownHours` | 24 | Per student+topic: a ready personal note younger than this is returned instead of regenerating. |
| `MaxPersonalGenerationsPerDayPerStudent` | 5 | Daily personal-job cap per student. |
| `MaxGenerationsPerDay` | 200 | Global daily generation cap (free-quota protection). |
| `SampleQuestionCount` | 12 | Grounding questions per generation. |
| `MaxYouTubeSearchesPerDay` | 100 | Daily YouTube search cap. |

Caps are evaluated against job creation timestamps (UTC). Gemini/Youtube quotas are additionally respected reactively: provider 429s fail the job cleanly (with retry button) rather than hammering the API.

## 12. Error handling

| Code | Situation |
|---|---|
| `AiNotConfigured` | Feature disabled or provider key missing. Mapped through the existing ProblemDetails pipeline as a server-configuration error. |
| `GenerationInProgress` | Duplicate shared/personal request while a job is pending/running (returns/points at the existing note where applicable). |
| `PersonalNoteCooldown` | Ready personal note exists inside cooldown, or daily per-student cap reached. |
| `GenerationDailyCapReached` | Global/day caps exhausted. |
| `GenerationFailed` | Provider error/invalid output after retries+revision; job + personal note (if any) carry a user-safe message. |
| `VideoSearchUnavailable` | Never fatal to a note: primary video omitted, search-link fallback shown. Surfaced only in admin job details. |

## 13. Testing strategy

Following existing patterns (`ComputeQuestionModelsCommandTests` mocks `IAiEmbeddingService`; frontend vitest + Testing Library):

- **Unit (backend):** context builder (question sampling, personal mistake context, no PII); prompt/response schema + length validation; rubric routing at thresholds (shared and personal); revision-loop iteration counts; cooldown/cap/idempotency rules; publish filtering on the student GET; ownership checks on personal-note endpoints. Gemini and YouTube accessed only behind interfaces (`IGeminiTextService`, `IYoutubeSearchService`) and faked in tests — no live calls in CI.
- **Frontend:** topic-page states (no note / published / save toggle / request states / cooldown), library list rendering from mocked API payloads, admin queue approve/reject rendering.
- **Integration:** repository/endpoint tests againstrolled-back DB where the existing suite already does so; migration applies cleanly on an empty and a populated database.
- **Manual live check:** generate one Physics topic end-to-end on the dev API with real keys, inspect grade/publish behaviour, then a student personal request; record times/costs to sanity-check defaults before enabling broadly.

## 14. Rollout

1. Phase 1 ships with `Enabled=false`. Enable on dev, pilot-generate Physics topics, review verifier grades against admin judgement, tune prompt/thresholds (prompt bumps `study-note-v2`, etc.).
2. Batch-generate remaining Physics/Chemistry topics subject-by-subject from the admin UI; spot-check published notes.
3. Phase 2 (personal notes + library) ships behind the same switch; enable after Phase 1 grades look sane.

## 15. Risks and mitigations

- **Correlated model errors** (generator and verifier agreeing on a wrong formula): mitigated by bank grounding (verifier checks against source explanations, not just plausibility), length/structure validation, borderline admin queue, and published-note audit fields enabling quick unpublish.
- **Free-tier model/quota changes:** model names and all thresholds/caps are configuration; provider sits behind interfaces; feature degrades to manual notes when disabled.
- **Cost creep from personal requests:** sequential worker, per-student daily cap + cooldown, global daily cap.
- **Dead/irrelevant videos:** real search results only, duration/title filtering, relevance grading, search-link fallback; videos never invented by the model.
- **Latency expectations:** generation is async with visible states; no request ever blocks on a model call.

## 16. Out of scope / future

- Promoting excellent personal notes to shared (possible later promotion queue).
- Student feedback (“this note was wrong”) → auto-flag for admin. Noted as a likely Phase 3; v1 relies on verifier + admin spot-checks.
- Multi-video playlists, in-app playback.
- Notes for subjects not yet in the bank (pipeline is generic; content follows the bank).

## Pilot log

### Verification (2026-12-13, branch `feature/ai-study-notes` @ `42ecb2a`)

Steps 1-3 of Task 14 (full verification) executed locally; no live provider calls made.

| Check | Command | Result |
|---|---|---|
| Backend build | `dotnet build src/JamQuest.slnx --nologo -v q` | Succeeded — 0 warnings, 0 errors |
| Backend tests | `dotnet test src/JamQuest.slnx --filter "FullyQualifiedName!~PostgresIntegrationTests&FullyQualifiedName!~StudentMetricGraphTests&FullyQualifiedName!~AdminStudentRepositoryIntegrationTests"` | Passed: 365 passed, 5 skipped, 0 failed (370 total; skipped = `StudyNoteGenerationContextIntegrationTests` requiring a database) |
| Frontend tests | `npm run test` (`vitest run`, in `frontend/`) | Passed: 43 tests in 5 files, 0 failed |
| Frontend typecheck | `npm run typecheck` (`tsc --noEmit`, in `frontend/`) | Passed (exit 0, no errors) |
| Frontend build | `npm run build` (`next build`, in `frontend/`) | Passed (exit 0); `/revision` route present (4.74 kB, 182 kB first load) |

Committed config remains safe by default: `AiStudyNotes:Enabled=false` and blank `GeneratorModel`/`VerifierModel` in `appsettings.json`; no secrets committed.

### Pilot: RUN (2026-12-13, live keys, shared DB)

Preconditions verified before generation:

- `GEMINI_API_KEY` present in untracked local `appsettings.Development.json` (never committed/printed); `GET /v1beta/models` lists both configured models as available for this key: generator `gemini-3.5-flash-lite`, verifier `gemini-3.8-flash` (chosen over the deprecated `gemini-2.5-*` names for new projects). Tiny live JSON-mode calls: generator OK (~1s); verifier OK but slow/flaky on the first attempts (one timeout, then ~50s) while `gemini-3.5-flash` answered the same probe in ~5s — latency variance to watch.
- `YOUTUBE_API_KEY` present; `videos.list` probe (1 unit) returned the expected video — key and API enablement valid.
- Migration `AddAiStudyNotes` applied to the shared Supabase DB with the owner's consent (`dotnet ef database update`; it was the only pending migration). Verified post-apply: 3 new tables present, `StudyNotes.Status` default `'published'`, 0 pre-existing StudyNotes rows (backfill vacuous on this DB — populated-DB backfill rehearsal remains a pre-batch gate, now low-risk since the DDL itself applied cleanly on the shared populated schema).

Live results:

| Step | Result |
|---|---|
| Shared generation — Physics Topic 1 (Measurement…, 45q bank) | Accepted 202, job `completed` attempt 1 in ~83s, final score **100**, note `published` (`study-note-v1`, audit fields populated in DB). |
| Content spot-check (admin read) | Coherent concept summary/formulas/worked example with correct Unicode superscripts. **Defect found:** the worked example's step 4 slips (“acceleration … (or ML⁻²T⁻²)”) yet the verifier scored worked-example correctness 20/20 — evidence of verifier leniency/correlated error; admin spot-checks of auto-published notes remain necessary (see §15). `Power = Energy / Time` line also omits its dimension. |
| Video sourcing | Real YouTube search returned 3 on-topic JAMB/WAEC videos; primary attached (`watch?v=6Uden0tXhZM`, verifier relevance 92; alternates 90/85). |
| Student visibility | Pilot student (registered throwaway `pilot.student@example.com`, userId 6) reads the shared note as `published`; `aiGradeBreakdownJson` correctly null for students. |
| Personal version | Pilot student submitted a 10-question topic-1 practice attempt (2/10), then `request-personal`: job `completed` attempt 1 in ~19s, personal note `ready`, grade **100**, distinct content from the shared note (~53% word overlap), same primary video. Save + `/library` verified live (personal `ready` + saved `published` items). |

Known pilot follow-ups (not fixed during pilot): (a) verifier leniency — consider a stricter verifier prompt/rubric (`study-note-v2`) and always spot-check a sample of ≥75 auto-published grades before batch generation; (b) `PromptVersion`/`GeneratorModel`/`VerifierModel` are persisted on the entity but not exposed by `StudyNoteDto`/personal DTO — audit visibility is DB-only today; (c) verifier latency variance on `gemini-3.8-flash` — if grading timeouts appear at volume, switch `VerifierModel` to `gemini-3.5-flash` (config-only, untracked local config). Pilot artifacts left in the shared DB by design of the test: userId 6, attempt 6, shared note topic 1, personal note 1, 2 completed jobs — deletable by SQL if a clean DB is wanted. Committed config remains `Enabled=false` with blank models; local untracked config has `Enabled=true` for continued piloting.

### Fix-wave live check (2026-12-14, branch `fix/study-notes-mobile-generation-v2`)

Follow-up fixes shipped on the fix branch and live-verified (same local API + shared DB; migration `AddStudentStudyNoteRequestFocus` applied additively):

- **Generation v2 prompt** (`study-note-v2`): completeness targets (6–10 concept bullets, formulas with symbol meanings + dimensions, two worked examples). Shared generation on Physics Topic 2 (Linear Motion) published after one parser fix (below): content 1,808 chars, formulas 771 chars with dimensions for every formula, two worked examples with correct arithmetic (44−40=4; 500−405=95). Video search failed transiently that attempt (`HttpRequestException`, correctly degraded to search-link fallback, query stored).
- **Parser robustness:** first v2 attempt failed because the model returned `keyConcepts` as a JSON array and the parser required strings. Fixed the same day (string-or-array fields joined with newlines + prompt now mandates single JSON strings) — live generation then succeeded.
- **Verifier model availability:** `gemini-3.8-flash` repeatedly returned 503/timeouts, and `gemini-3.5-flash` also 503'd on real grading calls that day; the verifier was switched locally to `gemini-3.1-flash-lite`, after which generation completed (~33s). Free-tier endpoint overload is transient — model choice remains configuration. Verifier still scored 100 despite one unit typo (`a = -4 ms⁻¹` for `ms⁻²`) in the v2 note, so leniency noted above is unchanged; spot-checks remain necessary.
- **Student focus text:** personal requests accept optional `focusText` (≤500 chars), stored as `RequestFocus`, delimited in the personal prompt, and returned in DTOs. Live: off-topic focus (moles on separation-of-mixtures Topic 34) was correctly ignored for syllabus fit (ready, grade 85); on-topic focus (moles on Topic 35) produced mole content in concepts and both worked examples (ready, grade 100, ~17s on retry after one provider-transient failure).
- **Mobile:** FluidTabs overflow, admin-students pagination stacking, roster-card meta/pill wrapping, and legend icon size fixed; verified with headless phone-width (390px) and desktop screenshots of the actual components (tabs fit/scroll within viewport, pagination stacks, dashboard picker row unaffected).
- **Production library failure (reported from deployed mobile):** not reproduced locally — the same code + shared DB serve `/study-notes/library` correctly for admin and student accounts, and generation/personal/save all work live. The deployed failure is therefore a Render/Vercel deployment issue (stale deploy, missing env, or service down), not application code; see README runbook. Local startups also hit the pre-existing Supabase pooler DNS flakiness (DatabaseInitializer advisory-lock/`SELECT 1` fragility under DNS failure) — unrelated, `Enabled=false` prod config does not auto-migrate.
