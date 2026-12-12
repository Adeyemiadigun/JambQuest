# AI Study Notes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Generate verifier-graded AI study notes per topic (shared, admin-reviewed) and personal per-student versions saved to a revision library, with real YouTube video suggestions.

**Architecture:** A DB-backed generation job (mirroring the existing `QuestionModelJob` queue/worker pattern) runs grounding → Gemini generation → YouTube search → second-model verification → one revision pass → threshold routing. Shared notes publish/queue/draft by grade; personal notes deliver or fail by grade. All provider access sits behind interfaces (`IStudyNoteAiService`, `IYoutubeSearchService`) so tests fake them and the provider is swappable.

**Tech Stack:** C# 13 / .NET 11, ASP.NET Core, EF Core + PostgreSQL, MediatR, FluentValidation, Gemini API (JSON mode) via typed `HttpClient`, YouTube Data API v3, Next.js/TypeScript/React Query, xUnit + Vitest.

## Global Constraints

- Spec: `docs/superpowers/specs/2026-12-12-ai-study-notes-design.md` — thresholds are configuration, defaults: pass ≥ 75 publishes, 60–74 `needs_review`, < 60 `draft`; personal delivery ≥ 60.
- Personal cooldown 24h per student+topic; max 5 personal generations/day/student; global cap 200 generations/day; YouTube search cap 100/day; grounding sample 12 questions.
- Response codes/job statuses follow existing conventions: job `queued|running|completed|failed|cancelled` (as `QuestionModelJob`), note status `draft|published|needs_review`, personal note status `processing|ready|failed`.
- UTC timestamps everywhere; `CancellationToken` propagated; ProblemDetails for errors; no business logic in controllers (MediatR only); no hardcoded secrets (env `GEMINI_API_KEY`, `YOUTUBE_API_KEY`); feature defaults **disabled** (`AiStudyNotes:Enabled=false`) and manual notes must keep working when disabled.
- Generated content must respect existing `StudyNote` length limits: Title 200, Content 10000, KeyConcepts 4000, KeyFormulas 2000, WorkedExample 4000, VideoUrl 500.
- Tests: backend `dotnet test src/JamQuest.slnx --filter "FullyQualifiedName!~PostgresIntegrationTests&FullyQualifiedName!~StudentMetricGraphTests&FullyQualifiedName!~AdminStudentRepositoryIntegrationTests"`; frontend `npm run test`, `npm run typecheck`, `npm run build` in `frontend/`.
- Never stage with `git add -A`; stage explicit files per task commit.

---

## File structure

**Create (backend):**
- `src/JamQuest.Domain/Services/StudyNoteWorkflow.cs` — status constant classes: `StudyNoteStatus`, `StudentStudyNoteStatus`, `StudyNoteJobStatus`, `GenerationKind`.
- `src/JamQuest.Domain/Entities/StudentStudyNote.cs`, `src/JamQuest.Domain/Entities/StudyNoteGenerationJob.cs`, `src/JamQuest.Domain/Entities/StudentSavedStudyNote.cs`
- `src/JamQuest.Infrastructure/Data/Configurations/StudentStudyNoteConfiguration.cs`, `…/StudyNoteGenerationJobConfiguration.cs`, `…/StudentSavedStudyNoteConfiguration.cs`
- Migration `AddAiStudyNotes` under `src/JamQuest.Infrastructure/Data/Migrations/`
- `src/JamQuest.Application/Options/AiStudyNotesOptions.cs`
- `src/JamQuest.Application/Interfaces/IStudyNoteAiService.cs` (records `GeneratedStudyNote`, `StudyNoteGrade`, `VideoCandidate`, `StudyNoteGenerationContext`, `SampleQuestion`, `PersonalStudyContext` + `IStudyNoteAiService` + `IYoutubeSearchService`)
- `src/JamQuest.Infrastructure/Services/GeminiStudyNoteAiService.cs`, `src/JamQuest.Infrastructure/Services/YouTubeSearchService.cs`
- `src/JamQuest.Infrastructure/Services/StudyNoteGenerationJobQueue.cs` (queue + worker, mirroring `QuestionModelJobWorker.cs`)
- `src/JamQuest.Application/DTOs/StudyNoteGenerationDto.cs`
- `src/JamQuest.Application/Features/StudyNotes/Commands/ProcessStudyNoteGenerationJobCommand.cs` (pipeline), `GenerateStudyNoteCommand.cs`, `ReviewStudyNoteCommand.cs`, `RequestPersonalStudyNoteCommand.cs`, `SaveStudyNoteCommand.cs`
- `src/JamQuest.Application/Features/StudyNotes/Queries/GetAdminStudyNoteQuery.cs`, `GetMyStudyNotesQuery.cs`, `GetMyStudyNoteQuery.cs`, `GetStudyNoteLibraryQuery.cs`, `GetStudyNoteReviewQueueQuery.cs`, `GetStudyNoteJobsQuery.cs`
- `src/JamQuest.Infrastructure/Repositories/StudentStudyNoteRepository.cs`, `src/JamQuest.Infrastructure/Repositories/StudyNoteGenerationJobRepository.cs`
- Tests: `src/JamQuest.Tests/StudyNoteGenerationTests.cs`, `src/JamQuest.Tests/StudyNoteAiServicesTests.cs`

**Create (frontend):**
- `frontend/src/app/(app)/revision/page.tsx`
- `frontend/src/components/shared/study-note-article.tsx` (shared reader extracted from topic page)
- `frontend/tests/unit/study-note-pages.test.tsx`, `frontend/tests/unit/admin-study-notes.test.tsx`

**Modify:**
- `src/JamQuest.Domain/Entities/StudyNote.cs` (status/grade/video fields + transitions)
- `src/JamQuest.Infrastructure/Data/Configurations/StudyNoteConfiguration.cs`
- `src/JamQuest.Infrastructure/Data/AppDbContext.cs` (3 new DbSets)
- `src/JamQuest.Application/Interfaces/IStudyNoteRepository.cs` + `src/JamQuest.Infrastructure/Repositories/StudyNoteRepository.cs` (published/admin reads, context builder, saves/library reads)
- `src/JamQuest.Application/DTOs/AttemptDto.cs:65` (`StudyNoteDto` extension)
- `src/JamQuest.Application/Features/StudyNotes/Queries/GetStudyNoteQuery.cs` (published only), `…/Commands/UpsertStudyNoteCommand.cs` (manual save publishes)
- `src/JamQuest.API/Controllers/StudyNotesController.cs` (new routes)
- `src/JamQuest.Infrastructure/DependencyInjection.cs` (options, HttpClients, repositories, queue, worker)
- `src/JamQuest.API/appsettings.json`, `src/JamQuest.API/appsettings.Development.json.example`
- `frontend/src/types/api.ts`, `frontend/src/lib/api/learning.ts`, `frontend/src/lib/api/admin.ts`, `frontend/src/lib/query-keys.ts`
- `frontend/src/app/(app)/syllabus/topics/[topicId]/page.tsx`, `frontend/src/components/layout/app-shell.tsx`, `frontend/src/app/(admin)/admin/syllabus/page.tsx`
- `API_ALL_ENDPOINTS.md`, `README.md` (env/config section)

---

### Task 1: Domain — statuses, entity changes, migration

**Files:**
- Create: `src/JamQuest.Domain/Services/StudyNoteWorkflow.cs`, `src/JamQuest.Domain/Entities/StudentStudyNote.cs`, `src/JamQuest.Domain/Entities/StudyNoteGenerationJob.cs`, `src/JamQuest.Domain/Entities/StudentSavedStudyNote.cs`, three configuration files above
- Modify: `src/JamQuest.Domain/Entities/StudyNote.cs`, `src/JamQuest.Infrastructure/Data/Configurations/StudyNoteConfiguration.cs`, `src/JamQuest.Infrastructure/Data/AppDbContext.cs`
- Test: append to `src/JamQuest.Tests/DomainRuleTests.cs`

**Interfaces:**
- Produces: `StudyNoteStatus.{Draft,Published,NeedsReview}`, `StudentStudyNoteStatus.{Processing,Ready,Failed}`, `StudyNoteJobStatus.{Queued,Running,Completed,Failed,Cancelled}`, `GenerationKind.{Shared,Personal}` (all `public const string`).
- `StudyNote` new properties: `Status`, `AiGrade (int?)`, `AiGradeBreakdownJson`, `PromptVersion`, `GeneratorModel`, `VerifierModel`, `GeneratedAtUtc`, `PublishedAtUtc`, `SuggestedSearchQuery`, `SuggestedVideosJson`; methods `ApplyAiDraft(SharedNoteDraft draft, string status, int grade, string? breakdownJson, string promptVersion, string generatorModel, string verifierModel, string? searchQuery, string? videosJson, DateTime utcNow)`, `Publish(DateTime utcNow)`, `MarkNeedsReview()`, `MarkDraft()`. Manual ctor sets `Status=Published`, `PublishedAtUtc=CreatedAt`. Define the parameter record in the same file: `public sealed record SharedNoteDraft(string Title, string Content, string? KeyConcepts, string? KeyFormulas, string? WorkedExample, string? VideoUrl);` (Domain layer defines it; Application maps `GeneratedStudyNote` → `SharedNoteDraft` in Task 5).
- `StudentStudyNote(int userId, int topicId, DateTime utcNow)`; `Complete(title, content, keyConcepts, keyFormulas, workedExample, videoUrl, suggestedVideosJson, suggestedSearchQuery, grade, breakdownJson, promptVersion, generatorModel, verifierModel, utcNow)`; `Fail(string error, DateTime utcNow)`.
- `StudyNoteGenerationJob(Guid)` pattern identical to `QuestionModelJob` (ctor `(string kind, int topicId, int requestedByUserId, int? studentStudyNoteId, DateTime enqueuedAtUtc)`, `MarkRunning`, `MarkCompleted(int? finalScore, int attemptCount, utcNow)`, `MarkFailed`, `MarkCancelled`, properties `Kind, TopicId, StudentStudyNoteId, RequestedByUserId, Status, AttemptCount, FinalScore, Error, EnqueuedAtUtc, StartedAtUtc, CompletedAtUtc`).
- `StudentSavedStudyNote(int userId, int topicId, DateTime utcNow)` with `CreatedAtUtc`.

- [ ] **Step 1: Write failing domain tests** — append tests asserting: new `StudyNote` defaults `Published`; `ApplyAiDraft(..., NeedsReview, ...)` sets status/grade/`IsAiGenerated=true`/`GeneratedAtUtc`; `Publish` sets `PublishedAtUtc` and requires UTC kind; `StudentStudyNote` starts `processing`, `Complete` → `ready`, `Fail` → `failed`; job transitions queued→running→completed store score/attempts; non-UTC timestamps throw `ArgumentException` (mirror `QuestionModelJob` tests style in `DomainRuleTests.cs`).
- [ ] **Step 2: Run to verify failure**

Run: `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter "FullyQualifiedName~DomainRuleTests" 2>&1 | Select-Object -Last 5`
Expected: FAIL (compile errors — types do not exist).

- [ ] **Step 3: Implement** the four files above following `QuestionModelJob.cs`/`StudyNote.cs` patterns exactly (private EF ctor, guarded setters, `DateTime.UtcNow` inside entity transitions where the existing entities do so, UTC-kind guards on injected stamps). Configurations mirror `StudyNoteConfiguration.cs` (table names `StudentStudyNotes`, `StudyNoteGenerationJobs`, `StudentSavedStudyNotes`; unique index `(UserId,TopicId)` on saves; indexes per spec §5.2/5.3; `StudyNotes` new columns with lengths from Global Constraints, `Status` required max 20, `HasDefaultValue(StudyNoteStatus.Published)` for backfill). Add DbSets to `AppDbContext.cs`.
- [ ] **Step 4: Generate migration**

Run: `dotnet ef migrations add AddAiStudyNotes --project src/JamQuest.Infrastructure --startup-project src/JamQuest.API`
Expected: migration created; inspect generated `Up` for backfill `Status='published'` on existing `StudyNotes` rows.
- [ ] **Step 5: Run tests + build**

Run: `dotnet build src/JamQuest.slnx --nologo -v q` then the DomainRuleTests filter. Expected: build clean, tests pass.
- [ ] **Step 6: Commit**

```bash
git add src/JamQuest.Domain src/JamQuest.Infrastructure/Data
git commit -m "feat(study-notes): domain model for AI notes, jobs and saves"
```

### Task 2: Options + AI service interfaces + Gemini generator/verifier

**Files:**
- Create: `src/JamQuest.Application/Options/AiStudyNotesOptions.cs`, `src/JamQuest.Application/Interfaces/IStudyNoteAiService.cs`, `src/JamQuest.Infrastructure/Services/GeminiStudyNoteAiService.cs`
- Modify: `src/JamQuest.Infrastructure/DependencyInjection.cs`
- Test: `src/JamQuest.Tests/StudyNoteAiServicesTests.cs`

**Interfaces:**
- `AiStudyNotesOptions`: `Enabled=false`, `GeminiApiKey`, `GeneratorModel`, `VerifierModel`, `PassThreshold=75`, `BorderlineThreshold=60`, `PersonalDeliveryThreshold=60`, `PersonalCooldownHours=24`, `MaxPersonalGenerationsPerDayPerStudent=5`, `MaxGenerationsPerDay=200`, `MaxYouTubeSearchesPerDay=100`, `SampleQuestionCount=12`; `SectionName="AiStudyNotes"`; `IsConfigured => Enabled && !string.IsNullOrWhiteSpace(GeminiApiKey) && both models set`.
- Records in `IStudyNoteAiService.cs`:
  `SampleQuestion(string QuestionText, string CorrectAnswerText, string? Explanation, string? DiagramDescription)`;
  `PersonalStudyContext(double? BestScorePercentage, int AttemptsInTopic, IReadOnlyList<string> TopErrorCategories, IReadOnlyList<string> RecentMissedStems)`;
  `StudyNoteGenerationContext(int TopicId, int SubjectId, string SubjectName, string TopicName, IReadOnlyList<string> PrerequisiteNames, IReadOnlyList<SampleQuestion> SampleQuestions, PersonalStudyContext? Personal)`;
  `GeneratedStudyNote(string Title, string Content, string? KeyConcepts, string? KeyFormulas, string? WorkedExample, string VideoSearchQuery)`;
  `VideoCandidate(string Title, string Url, string Channel, int? DurationSeconds)`;
  `StudyNoteGrade(int Score, IReadOnlyDictionary<string,int> Breakdown, IReadOnlyList<string> Criticisms, IReadOnlyDictionary<string,int> VideoRelevanceByUrl)`.
- `IStudyNoteAiService`: `Task<GeneratedStudyNote> GenerateAsync(StudyNoteGenerationContext ctx, IReadOnlyList<string>? revisionCriticisms, CancellationToken ct = default);` and `Task<StudyNoteGrade> GradeAsync(StudyNoteGenerationContext ctx, GeneratedStudyNote draft, IReadOnlyList<VideoCandidate> videos, CancellationToken ct = default);` (personal variant selected internally by `ctx.Personal is not null` using template `study-note-personal-v1`); `GeneratedStudyNote` carries `string PromptVersion` so callers persist exactly which template produced the draft.

- [ ] **Step 1: Write failing tests** in `StudyNoteAiServicesTests.cs` using a fake `HttpMessageHandler` (pattern: construct `GeminiStudyNoteAiService` with `new HttpClient(fakeHandler)`, `Options.Create(options)`, `NullLogger<>.Instance`):
  1. `GenerateAsync` sends model=`GeneratorModel`, parses JSON response into `GeneratedStudyNote`, and the captured request body contains subject/topic names and a sample question stem (grounding), and — for personal context — an error category string but **not** any user email (context record carries none; assert request contains the category).
  2. Malformed JSON response → throws `InvalidOperationException` with message containing `invalid JSON`.
  3. Overlong `Content` (>10000 chars) in response → throws `InvalidOperationException` containing `exceeds`.
  4. `GradeAsync` parses `{score, breakdown, criticisms, videoRelevance}` and uses `VerifierModel` in the request.
  5. Missing API key → `GenerateAsync` throws `InvalidOperationException` containing `not configured`.
- [ ] **Step 2: Run to verify failure** — `dotnet test … --filter "FullyQualifiedName~StudyNoteAiServicesTests"` Expected: FAIL (compile).
- [ ] **Step 3: Implement.**
  - `AiStudyNotesOptions` in Application (plain class, defaults above).
  - `GeminiStudyNoteAiService` in Infrastructure: typed-HttpClient service like `NvidiaEmbeddingService` (env fallback `GEMINI_API_KEY`, retry 429/5xx up to 3 attempts with exponential backoff + jitter, `CancellationToken` propagated). Endpoint: `POST https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` with `x-goog-api-key` header, body `{systemInstruction:{parts:[{text}]}, contents:[{parts:[{text}]}], generationConfig:{responseMimeType:"application/json", temperature:0.4}}` (0.2 for grading). Prompt templates exactly per spec §7/§8 (system prompt constant string in the service file; user prompt built from context: subject/topic/prereqs, numbered sample questions with correct answer + explanation, personal block when present, revision criticisms block when present). Parse `candidates[0].content.parts[0].text` as JSON via `JsonDocument`; validate required fields and length limits (Global Constraints); video relevance keys are candidate URLs.
  - DI in `DependencyInjection.cs`: `services.AddOptions<AiStudyNotesOptions>().Bind(configuration.GetSection(AiStudyNotesOptions.SectionName));` `services.AddHttpClient<IStudyNoteAiService, GeminiStudyNoteAiService>(...)` mirroring the NVIDIA registration (timeout 120s).
- [ ] **Step 4: Run tests** — filter `StudyNoteAiServicesTests`. Expected: PASS.
- [ ] **Step 5: Commit** files explicitly.

### Task 3: YouTube search service

**Files:**
- Create: `src/JamQuest.Infrastructure/Services/YouTubeSearchService.cs` (implements `IYoutubeSearchService` — declare this interface in `IStudyNoteAiService.cs` file from Task 2)
- Modify: `src/JamQuest.Infrastructure/DependencyInjection.cs`, `src/JamQuest.Application/Options/AiStudyNotesOptions.cs` (add `YouTubeApiKey`, env fallback in service)
- Test: append to `StudyNoteAiServicesTests.cs`

**Interfaces:**
- `IYoutubeSearchService.SearchAsync(string query, CancellationToken ct = default) → IReadOnlyList<VideoCandidate>` (max 3, duration 180–1800s preferred, never throws for missing key — returns `[]`).

- [ ] **Step 1: Failing tests** with fake handler: (a) search response (items with videoId) + videos response (duration ISO8601 `PT12M30S`, channelTitle) → candidates with `https://www.youtube.com/watch?v={id}`, parsed duration 750; Shorts/live filtered (items without `liveStreamingDetails`, duration ≥ 60s kept, <60s dropped); (b) no API key → empty list, zero HTTP calls; (c) HTTP 403 → empty list (fallback semantics), no throw.
- [ ] **Step 2: Run to verify failure.**
- [ ] **Step 3: Implement** `YouTubeSearchService`: `GET https://www.googleapis.com/youtube/v3/search?part=snippet&type=video&maxResults=8&q={query}&key=…` then `videos?part=contentDetails,snippet&id=…` for duration/channel; ISO8601 duration parse (`System.Xml.XmlConvert.ToTimeSpan`); filter live + duration < 60s; order by duration-in-range first then relevance; take 3. Typed HttpClient in DI.
- [ ] **Step 4: Run tests** PASS. **Step 5: Commit.**

### Task 4: Grounding context + repository reads

**Files:**
- Modify: `src/JamQuest.Application/Interfaces/IStudyNoteRepository.cs`, `src/JamQuest.Infrastructure/Repositories/StudyNoteRepository.cs`
- Test: `src/JamQuest.Tests/StudyNoteGenerationTests.cs` — pipeline tests (Task 5) mock this builder; builder SQL itself gets one Docker integration test `BuildGenerationContext_ReturnsSampleQuestionsWithCorrectAnswers` using the same Testcontainers fixture pattern as `src/JamQuest.Tests/AdminStudentRepositoryIntegrationTests.cs` (seed subject+topic+questions with options/explanations, assert context subject/topic names, correct-answer texts, sample cap; personal variant asserts error categories from seeded tags). Docker suites are excluded from the standard local filter, consistent with existing suites.

**Interfaces (add to `IStudyNoteRepository`):**
- `Task<StudyNote?> GetPublishedByTopicIdAsync(int topicId, CancellationToken ct = default);` (any-status `GetByTopicIdAsync` unchanged)
- `Task<StudyNoteGenerationContext?> BuildGenerationContextAsync(int topicId, int? userId, int sampleCount, CancellationToken ct = default);` returns null when topic missing/inactive topic? (topics have no IsActive — null only when topic absent)
- `Task<bool> IsSavedAsync(int userId, int topicId, CancellationToken ct = default);`
- `Task SaveAsync(StudentSavedStudyNote save, CancellationToken ct = default);`
- `Task RemoveSaveAsync(int userId, int topicId, CancellationToken ct = default);`
- `Task<IReadOnlyList<(int TopicId, string TopicName, string SubjectName)>> GetSavedTopicsAsync(int userId, CancellationToken ct = default);` (published only)

- [ ] **Step 1: Implement** in `StudyNoteRepository` (single `_db` queries, `AsNoTracking` for reads):
  - Context: topic + subject names via `Topics.Include(t=>t.Subject)`; prerequisite names via `TopicPrerequisites` where `TopicId == topicId`; sample questions: `Questions.Where(q => q.TopicId == topicId)` ordered by explanations-present desc then `Id`, take `sampleCount`, correct answer text from `Options.First(o => o.IsCorrect).OptionText`, include `Explanation` and `DiagramDescription`. Personal (when `userId != null`): attempts in topic → `BestScorePercentage` from `TopicMasteries.BestScore` for (user, topic); attempts count completed in topic; top error categories via `AttemptAnswerErrorTags` joined through attempts of that topic grouped by `Category` take 3; recent missed stems: last 5 incorrect `AttemptAnswers` joined questions in topic, `QuestionText` trimmed to 300 chars.
- [ ] **Step 2: Build + existing tests** (`dotnet build`, filter `FullyQualifiedName!~Postgres…` quick subset `StudyNote`). Expected: clean.
- [ ] **Step 3: Commit.**

### Task 5: Pipeline command (generate → search → grade → revise → route)

**Files:**
- Create: `src/JamQuest.Application/Features/StudyNotes/Commands/ProcessStudyNoteGenerationJobCommand.cs`
- Modify: `src/JamQuest.Application/Interfaces/IStudyNoteRepository.cs` (+ `AddAsync` exists; add `Task UpdateAsync(StudyNote note, CancellationToken ct = default)` or rely on tracked entities + `IUnitOfWork.SaveChangesAsync` — **use tracked pattern**: handlers load tracked note via `GetTrackedByTopicIdAsync`, mutate, `unitOfWork.CommitAsync(ct)` as in `UpsertStudyNoteCommandHandler`), `src/JamQuest.Application/Interfaces/IStudentStudyNoteRepository.cs` (new), `src/JamQuest.Application/Interfaces/IStudyNoteGenerationJobRepository.cs` (new)
- Create: `src/JamQuest.Infrastructure/Repositories/StudentStudyNoteRepository.cs`, `src/JamQuest.Infrastructure/Repositories/StudyNoteGenerationJobRepository.cs`
- Modify: `src/JamQuest.Infrastructure/DependencyInjection.cs` (register both repos)
- Test: `src/JamQuest.Tests/StudyNoteGenerationTests.cs`

**Interfaces:**
- `ProcessStudyNoteGenerationJobCommand(Guid JobId) : IRequest<ProcessStudyNoteGenerationResult>`; `record ProcessStudyNoteGenerationResult(Guid JobId, string FinalStatus, int? FinalScore, int Attempts)`.
- `IStudentStudyNoteRepository`: `AddAsync(StudentStudyNote, ct)`, `GetTrackedByIdAsync(int id, ct)`, `GetByIdAsync(int id, int userId, ct)` (owner), `GetMineAsync(int userId, int page, int pageSize, ct) → PagedResult<StudentStudyNote>` (reuse `PagedResult<T>`), `GetLatestForTopicAsync(int userId, int topicId, ct)`, `CountCreatedSinceAsync(int userId, DateTime fromUtc, ct)`.
- `IStudyNoteGenerationJobRepository`: `GetTrackedByIdAsync(Guid, ct)`, `GetActiveAsync(string kind, int topicId, int? userId, ct)` (queued/running), `CountCreatedSinceAsync(DateTime fromUtc, ct)`, `GetRecentAsync(int? topicId, string? status, int page, int pageSize, ct) → PagedResult<StudyNoteGenerationJob>`, `AddAsync(job, ct)`.
- Handler deps: `IStudyNoteGenerationJobRepository`, `IStudyNoteRepository`, `IStudentStudyNoteRepository`, `IStudyNoteAiService`, `IYoutubeSearchService`, `AiStudyNotesOptions`, `IUnitOfWork`. Injecting `AiStudyNotesOptions` directly is the one deliberate exception (config contract defined in Application per Task 2) — DI binds it in Infrastructure.

Pipeline (exact):
1. Load job tracked; if not `queued` → return result with current status (idempotent no-op).
2. `MarkRunning(UtcNow)`, commit.
3. `ctx = BuildGenerationContextAsync(topicId, personal? job.RequestedByUserId : null, options.SampleQuestionCount)`; null → fail job (`MarkFailed("Topic not found.")`, personal note `Fail(...)` if linked), commit, return.
4. Attempt loop (max 2): `draft = GenerateAsync(ctx, criticisms)`. Videos: only search on attempt 1 (reuse for revision unless query changed): `videos = youtube.SearchAsync(draft.VideoSearchQuery)` wrapped in try/catch → `[]` on any exception (log not available in handler; swallow per spec fallback). `grade = GradeAsync(ctx, draft, videos)`. If `grade.Score >= PassThreshold` (shared) / `>= PersonalDeliveryThreshold` (personal) break; else if attempt==1 set `criticisms = grade.Criticisms` and loop; else break with final grade.
5. Primary video: candidate with max relevance ≥ 60 → `videoUrl`; `SuggestedVideosJson` = serialized top-3 with relevance scores (camelCase `title,url,channel,relevanceScore`).
6. Route shared: load tracked note; none → `new StudyNote(...)` with placeholder-valid title/content replaced by draft via `ApplyAiDraft`; status by score (≥Pass→Published+`Publish` stamp, ≥Borderline→NeedsReview, else Draft). Persist job attempts/score/status=`completed` via job entity methods in same commit.
7. Route personal: load tracked personal note; score ≥ PersonalDelivery → `Complete(...)`; else `Fail($"This explanation didn't pass our quality check (score {score}/100). Please try again later.", now)`. Job `completed` with score/attempts either way. Provider exceptions anywhere → job `MarkFailed(userSafe)` + personal `Fail(...)` (catch `InvalidOperationException` + `HttpRequestException`), commit, rethrow nothing (return result) so worker marks nothing further — worker only marks failed on unhandled exceptions escaping the handler.

- [ ] **Step 1: Write failing pipeline tests** (mocked repos/services/settings, `EntityTestHelpers.SetId` for notes as in `Tier3ExamReadinessTests`):
  1. Shared score 90 → note `published`, `AiGrade=90`, job completed attempts=1, primary video set from relevance≥60 candidate.
  2. Shared scores 70 then 82 → published, attempts=2, generator received criticisms on 2nd call.
  3. Shared scores 70,70 → `needs_review`, grade persisted.
  4. Shared scores 40,40 → `draft`.
  5. Personal score 65 → ready (below shared pass, above personal threshold).
  6. Personal scores 50,50 → note `failed`, job completed score 50.
  7. Generator throws `InvalidOperationException("Gemini API key is not configured…")` → job `failed`, personal note `failed`, no note published.
  8. YouTube throws → still publishes on grade 90 with empty `VideoUrl` and `SuggestedSearchQuery` set.
  9. Job already running → no-op, generator not called.
- [ ] **Step 2: Run to verify failure.**
- [ ] **Step 3: Implement** repos + DTO file records (`StudentStudyNoteDto(int Id,int UserId,int TopicId,string Title,string Content,string? KeyConcepts,string? KeyFormulas,string? WorkedExample,string? VideoUrl,string? SuggestedVideosJson,string? SuggestedSearchQuery,string Status,int? AiGrade,string? ErrorMessage,DateTime CreatedAtUtc,DateTime? CompletedAtUtc)`, `StudyNoteJobDto(Guid JobId,string Kind,int TopicId,int? StudentStudyNoteId,int RequestedByUserId,string Status,int AttemptCount,int? FinalScore,string? Error,DateTime EnqueuedAtUtc,DateTime? StartedAtUtc,DateTime? CompletedAtUtc)`) in `StudyNoteGenerationDto.cs`, extend `StudyNoteDto` in `AttemptDto.cs` with `(string Status, int? AiGrade, string? SuggestedVideosJson, string? SuggestedSearchQuery, bool IsAiGenerated)` and fix existing constructions (`GetStudyNoteQuery`, `GetAdminStudyNoteQuery` Task 7, `UpsertStudyNoteCommandHandler.ToDto`).
- [ ] **Step 4: Run pipeline tests** PASS. **Step 5: Commit.**

### Task 6: Job queue + worker + DI

**Files:**
- Create: `src/JamQuest.Application/Interfaces/IStudyNoteGenerationJobQueue.cs` (`StudyNoteJobStatus` record + interface `EnqueueAsync(string kind,int topicId,int requestedByUserId,int? studentStudyNoteId,CancellationToken)`, `GetStatusAsync(Guid,CancellationToken)`)
- Create: `src/JamQuest.Infrastructure/Services/StudyNoteGenerationJobQueue.cs` (queue + worker adapted from `QuestionModelJobWorker.cs`: semaphore signal, `FOR UPDATE SKIP LOCKED` claim on `"StudyNoteGenerationJobs"`, stale sweep 30 min, `Process…` sends `ProcessStudyNoteGenerationJobCommand`, marks cancelled on shutdown)
- Modify: `src/JamQuest.Infrastructure/DependencyInjection.cs` (singleton queue + hosted service, mirroring lines 84–86)

- [ ] **Step 1: Implement** by adapting `QuestionModelJobQueue/Worker` (same structure; job row creation inside `EnqueueAsync` including active-job check returning the existing active job's status instead of creating a duplicate — enforce spec uniqueness here and in handlers).
- [ ] **Step 2: Build + run StudyNote tests.** Expected clean.
- [ ] **Step 3: Commit.**

### Task 7: Shared-note APIs + publish filtering

**Files:**
- Create: `…/Commands/GenerateStudyNoteCommand.cs` (admin; enqueues shared job via `IStudyNoteGenerationJobQueue`, checks `options.IsConfigured` else `BusinessRuleViolationException("AiNotConfigured", …)`, daily cap via job repo `CountCreatedSinceAsync(today) >= MaxGenerationsPerDay` → `GenerationDailyCapReached`), `…/Commands/ReviewStudyNoteCommand.cs` (`TopicId, string Action` approve/reject; approve→`Publish`, loads tracked note, 404 via `EntityNotFoundException("StudyNote", topicId)` when absent), `…/Queries/GetAdminStudyNoteQuery.cs` (any status), `…/Queries/GetStudyNoteReviewQueueQuery.cs` (notes needs_review/draft with grade, paged), `…/Queries/GetStudyNoteJobsQuery.cs` (recent jobs, optional topic/status)
- Modify: `…/Queries/GetStudyNoteQuery.cs` (use `GetPublishedByTopicIdAsync`), `…/Commands/UpsertStudyNoteCommand.cs` (manual save: new note published by ctor; existing → `UpdateContent` then `Publish(UtcNow)`), `IStudyNoteRepository` (+ `GetReviewQueueAsync(page,pageSize,ct)`), `StudyNoteRepository`, `StudyNotesController.cs`
- Modify: `src/JamQuest.Application/DTOs/StudyNoteGenerationDto.cs` (+ `StudyNoteReviewItemDto(int TopicId,string TopicName,string SubjectName,string Status,int? AiGrade,string? AiGradeBreakdownJson,string? SuggestedVideosJson,string Title)`)
- Test: append handler tests to `StudyNoteGenerationTests.cs`

**Routes (controller, existing `[Authorize]`, admin actions `[Authorize(Policy="Admin")]`):**
`POST topic/{topicId}/generate`, `GET admin/topic/{topicId}` (admin get any status), `GET admin/review`, `GET admin/jobs`, `POST admin/topic/{topicId}/review` body `{action}`. Validators: ids > 0; review action in `approve|reject`.

- [ ] **Step 1: Failing tests:** GetStudyNote returns null for needs_review note (mock published repo returns null); Generate when not configured → `AiNotConfigured`; Generate daily cap → `GenerationDailyCapReached`; Generate enqueues via queue mock once; Review approve sets published + stamp; Review reject sets draft; Review missing note → `EntityNotFoundException`.
- [ ] **Step 2: Run to verify failure.** **Step 3: Implement.** **Step 4: Run tests PASS + build.** **Step 5: Commit.**

### Task 8: Personal-note APIs, saves, library

**Files:**
- Create: `…/Commands/RequestPersonalStudyNoteCommand.cs`, `…/Commands/SaveStudyNoteCommand.cs` (`UserId, TopicId, bool Saved`), `…/Queries/GetMyStudyNotesQuery.cs`, `…/Queries/GetMyStudyNoteQuery.cs`, `…/Queries/GetStudyNoteLibraryQuery.cs`
- Modify: `IStudyNoteRepository` (+ `GetLibraryAsync` implemented via saved topics + personal list in handler instead — handler composes: `GetMineAsync` + `GetSavedTopicsAsync`), `StudyNotesController.cs`, `StudyNoteGenerationDto.cs` (+ `RevisionLibraryItemDto(string Kind,int TopicId,string TopicName,string SubjectName,int? NoteId,string Title,string Status,DateTime UpdatedAtUtc)`)
- Test: append to `StudyNoteGenerationTests.cs`

**RequestPersonal rules (handler, exact order):**
1. `!options.IsConfigured` → `AiNotConfigured`. 2. Latest personal for (user,topic): if `processing` → return it (idempotent). If `ready` and age < cooldown → return it. 3. Daily caps: per-student count today ≥ `MaxPersonalGenerationsPerDayPerStudent` → `PersonalNoteCooldown`; global ≥ `MaxGenerationsPerDay` → `GenerationDailyCapReached`. 4. Create `StudentStudyNote` + enqueue personal job (queue enqueues row; link ids), commit, return DTO (202 semantics handled by controller `Accepted`).

**Routes:** `POST topic/{topicId}/request-personal` (202), `GET mine?page&pageSize`, `GET mine/{noteId:int}`, `POST topic/{topicId}/save`, `DELETE topic/{topicId}/save`, `GET library`. Save endpoint on a topic with no published note → still records the save (library only surfaces it once published); unsave is idempotent.

- [ ] **Step 1: Failing tests** for each rule above + ownership (`GetMyStudyNote` other user's note → null → controller 404 pattern: handler returns null, query per-user filter), save/unsave idempotency, library composition (saved unpublished topic excluded).
- [ ] **Step 2–4: Implement, run, commit.**

### Task 9: Configuration + docs (backend)

**Files:** Modify `src/JamQuest.API/appsettings.json` (add non-secret section), `src/JamQuest.API/appsettings.Development.json.example`, `API_ALL_ENDPOINTS.md` (study-notes section: new routes, statuses, grades), `README.md` (env vars `GEMINI_API_KEY`/`YOUTUBE_API_KEY` + `AiStudyNotes` section under configuration).

```jsonc
"AiStudyNotes": {
  "Enabled": false,
  "GeneratorModel": "",
  "VerifierModel": "",
  "PassThreshold": 75,
  "BorderlineThreshold": 60,
  "PersonalDeliveryThreshold": 60,
  "PersonalCooldownHours": 24,
  "MaxPersonalGenerationsPerDayPerStudent": 5,
  "MaxGenerationsPerDay": 200,
  "MaxYouTubeSearchesPerDay": 100,
  "SampleQuestionCount": 12
}
```
(Model names intentionally blank until verified against the key's tier at pilot time — pilot checklist in Task 13 records the chosen values; `IsConfigured` stays false while blank.)

- [ ] **Step 1–3:** Apply config/docs edits. **Step 4:** Build. **Step 5: Commit.**

### Task 10: Frontend API layer + types

**Files:** Modify `frontend/src/types/api.ts` (extend `StudyNoteDto` with optional `status, aiGrade, suggestedVideosJson, suggestedSearchQuery, isAiGenerated`; add `StudentStudyNoteDto`, `StudyNoteJobDto`, `StudyNoteReviewItemDto`, `RevisionLibraryItemDto`), `frontend/src/lib/api/learning.ts` (extend `studyNotesApi`: `requestPersonal`, `getMine`, `getMineById`, `save`, `unsave`, `getLibrary`), `frontend/src/lib/api/admin.ts` (`generateStudyNote`, `getAdminStudyNote`, `getStudyNoteJobs`, `getStudyNoteReviewQueue`, `reviewStudyNote`), `frontend/src/lib/query-keys.ts` (`myStudyNotes(page)`, `myStudyNote(id)`, `studyNoteLibrary`, `studyNoteJobs(topicId)`, `studyNoteReview(page)`).

- [ ] **Step 1: Implement** following existing `apiRequest` patterns (check `admin.ts` upsertStudyNote + `learning.ts` mocks for method/query shapes). **Step 2:** `npm run typecheck` clean. **Step 3: Commit.**

### Task 11: Frontend topic page — save, personal request, video states

**Files:**
- Create: `frontend/src/components/shared/study-note-article.tsx` — extract the article JSX from `syllabus/topics/[topicId]/page.tsx` (sections Content/KeyConcepts/KeyFormulas/WorkedExample + videos list parsed from `suggestedVideosJson` with primary `videoUrl` first, search-link fallback from `suggestedSearchQuery` via `https://www.youtube.com/results?search_query=…`) with props `{ note: StudyNoteDto | StudentStudyNoteDto }` (structural subset type exported from the component).
- Modify: `frontend/src/app/(app)/syllabus/topics/[topicId]/page.tsx` — render `<StudyNoteArticle>`, add Save toggle (queries `isSaved` via library membership passed from a `studyNotesApi.getLibrary()` query — or simpler: local state seeded from library query, mutation invalidates `studyNoteLibrary`), add “Make my version” button with states: idle → requesting → processing (poll `getMineById` every 5s while processing, `refetchInterval`) → ready (link to `/revision`) / failed message / cooldown message from `ApiError.detail`. Empty-state (404) keeps practice CTA and adds the same request button.
- Test: `frontend/tests/unit/study-note-pages.test.tsx` (mock `@/lib/api/learning`, render topic page with published note → Save button + Make my version render; 404 payload → request button present; click request → mutation called with topicId; processing personal note → poll text shown). Follow `admin-students-page.test.tsx` patterns (QueryClientProvider, ResizeObserver stub not needed here).

- [ ] **Step 1: Write failing tests.** **Step 2: Run** `npx vitest run tests/unit/study-note-pages.test.tsx` Expected FAIL. **Step 3: Implement** extraction + page changes (preserve all existing copy/layout classes). **Step 4: Run tests + typecheck** PASS. **Step 5: Commit.**
- [ ] **Step 6 (syllabus badge, spec §10):** Backend — extend `TopicDto` with `bool HasPublishedStudyNote` (set in the syllabus query/handler from published `StudyNotes` topic ids in one query) + frontend type field; render a small “Note” badge on topic rows in `syllabus/page.tsx` when true. Backend test: extend existing syllabus handler tests (or add one in `StudyNoteGenerationTests.cs` with mocked repos) asserting the flag follows published status only. Commit separately: `feat(syllabus): badge topics with a published study note`.

### Task 12: Frontend My Revision page + nav

**Files:**
- Create: `frontend/src/app/(app)/revision/page.tsx` — `useQuery(getLibrary)`: sections “My generated notes” (from library kind=personal, status chips processing/ready/failed, click → expands `<StudyNoteArticle>` via `getMineById` query) and “Saved notes” (kind=saved → link to topic page). Loading/error/empty states via existing `SkeletonBlock/ErrorState/EmptyState`. Processing items poll (`refetchInterval: 5000` while any processing).
- Modify: `frontend/src/components/layout/app-shell.tsx` — add `{ href: "/revision", label: "My revision", icon: BookmarkSimple }` to desktop nav list (near line 33–43 array) and the mobile/more list (near line 345, label “My revision”).
- Test: extend `study-note-pages.test.tsx` — library payload with one ready personal + one saved item renders both titles; processing item shows “Preparing…”.

- [ ] Steps 1–5 as Task 11 pattern (`npm run test`, `typecheck`). Commit.

### Task 13: Frontend admin syllabus — generate + review queue

**Files:** Modify `frontend/src/app/(admin)/admin/syllabus/page.tsx`:
- Load note via new admin endpoint (`adminApi.getAdminStudyNote`) instead of student `getByTopic` for the edit form (keep student endpoint for publish-state badge if needed) — form fields also surface read-only grade/status (`AiGrade`, `Status`, breakdown criticisms parsed from `aiGradeBreakdownJson`).
- Per-topic actions: *Generate draft* button (mutation → invalidates `studyNoteJobs` + note query; disabled with tooltip when `AiNotConfigured` error detail returned), *Regenerate* when a draft exists.
- Review queue section at top of the notes panel: `getStudyNoteReviewQueue` list; each item shows topic, grade, critique lines, video candidates (title/channel/link); **Approve** / **Reject** buttons (mutations invalidating queue + note query); *Edit* loads the note into the existing form (existing save publishes).

- Test: `frontend/tests/unit/admin-study-notes.test.tsx` — queue item renders grade + Approve button; approve click calls `reviewStudyNote(topicId,"approve")` (mock `@/lib/api/admin` + `@/lib/api/learning` syllabus/prereq calls with minimal payloads; the page is large, mock `syllabusApi.getSyllabus` via `@/lib/api/syllabus` to return one subject/one topic).

- [ ] Steps 1–5 pattern. Commit.

### Task 14: Full verification + pilot checklist

**Files:** Modify as needed from findings; docs: append pilot results to spec? (add `## Pilot log` — date, models chosen, topics generated, median grade, manual spot-check verdicts, threshold adjustments) in `docs/superpowers/specs/2026-12-12-ai-study-notes-design.md`.

- [ ] **Step 1:** `dotnet build src/JamQuest.slnx --nologo -v q` Expected: 0 warnings/errors.
- [ ] **Step 2:** Backend tests (Global Constraints filter). Expected: all pass (note count ≥ previous 266 + new).
- [ ] **Step 3:** Frontend `npm run test`, `npm run typecheck`, `npm run build`. Expected: all pass, `/revision` route present.
- [ ] **Step 4: Manual pilot** (requires real keys in dev env): set `GEMINI_API_KEY`/`YOUTUBE_API_KEY`, choose+record models in `appsettings.Development.json` (untracked), `Enabled=true`; start API; admin generates one Physics topic → job completes, inspect grade/breakdown, video link works; force a borderline case if encountered; login as student, request personal version on a topic with mistakes → ready note in `/revision`; verify a draft/needs_review note is 404 for students; record model names, timings, grades in spec pilot log; revert `Enabled=false` locally if not keeping.
- [ ] **Step 5:** Apply migration locally (`dotnet ef database update --project src/JamQuest.Infrastructure --startup-project src/JamQuest.API`) against dev DB only after pilot config confirmed (DB is shared Supabase — migration is additive/backfill-safe per Task 1).
- [ ] **Step 6: Commit** any fixes + pilot log. Final: push branch, PR description includes pilot results and the two env keys required.

---

## Spec coverage

| Spec section | Tasks |
|---|---|
| §3 decisions/thresholds | 2 (options), 5 (routing), 7–8 |
| §5 data model + migration | 1 |
| §6 pipeline (grounding→generate→search→verify→revise→route) | 2, 3, 4, 5, 6 |
| §7 prompts, §8 rubric | 2 |
| §9 APIs | 7, 8, 10 |
| §10 frontend | 11, 12, 13 |
| §11 config/caps/cooldown | 2, 7, 8, 9 |
| §12 errors | 5, 7, 8 |
| §13 testing | 1–8, 11–14 |
| §14 rollout/pilot | 9, 14 |
