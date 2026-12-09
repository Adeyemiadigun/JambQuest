# Subject/Topic Practice, Metrics, and Attempt History Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Deliver subject-wide and topic-specific random practice attempts, repeat controls, accurate overall/subject/topic metrics, and filterable student attempt history.

**Architecture:** Persist a stable question assignment for each attempt in an `AttemptQuestions` association and keep `AttemptAnswers` for submitted answers. Add application queries and repository projections for question availability, dashboard breakdowns, and history; expose them through the existing authenticated REST controllers.

**Tech Stack:** C# 13, .NET 11, ASP.NET Core, EF Core/Npgsql, PostgreSQL, MediatR, FluentValidation, xUnit, Moq, FluentAssertions, Testcontainers.

## Global Constraints

- **Backend + frontend:** the student frontend is present under `frontend/` (Next.js 15 App Router).
- Subject-wide attempts have `TopicId = null`; topic attempts have a `TopicId` that belongs to the selected `SubjectId`.
- The configured default sample size is **20** questions; an explicit count is capped at eligible questions; `AttemptAll` selects the entire eligible pool and cannot be combined with `QuestionCount`.
- `IncludePreviouslyAttempted` defaults to `true`; prior-attempt status is based on submitted answers in completed attempts only.
- Overall metrics are unfiltered; subject/topic breakdowns accept filters; streaks remain account-wide.
- History includes completed attempts only, is newest-first, defaults to 20 items per page, and caps page size at 100.
- Topic performance includes submitted answers from subject-wide and topic-specific attempts.
- Question delivery omits correct answers and explanations; attempt detail after completion may retain the existing review fields.
- Enforce authenticated-user ownership, validate topic/subject membership, use ProblemDetails, UTC timestamps, and propagate `CancellationToken`.
- Use TDD and preserve Clean Architecture boundaries; no business logic in controllers and no new generic repository.

---

## File map

### Domain and persistence
- Create `src/JamQuest.Domain/Entities/AttemptQuestion.cs` for a selected question and its stable order within an attempt.
- Modify `src/JamQuest.Domain/Entities/Attempt.cs` to own selected questions.
- Create `src/JamQuest.Infrastructure/Data/Configurations/AttemptQuestionConfiguration.cs`.
- Modify `src/JamQuest.Infrastructure/Data/AppDbContext.cs` to expose `AttemptQuestions` and retain current UTC mapping.
- Generate a new Npgsql EF migration and designer under `src/JamQuest.Infrastructure/Data/Migrations/`; update `AppDbContextModelSnapshot.cs` through EF tooling.

### Application contracts and handlers
- Modify `src/JamQuest.Application/DTOs/AttemptDto.cs` to add availability, assigned-question, dashboard, and history DTOs; rename `StartAttemptRequest.SubtopicId` to `TopicId`, `QuestionResult.SubtopicName` to `TopicName`, and `StudyNoteDto.SubtopicId` to `TopicId`.
- Modify `src/JamQuest.Application/DTOs/SyllabusDto.cs` to include subject question count (topic question count already exists).
- Modify `src/JamQuest.Application/Interfaces/IAttemptRepository.cs`, `IQuestionRepository.cs`, and `ISubjectRepository.cs` with domain-specific selection and read contracts.
- Modify `src/JamQuest.Application/Features/Attempts/Commands/StartAttemptCommand.cs`, its validator, and the matching controller mapping.
- Modify `src/JamQuest.Application/Features/Attempts/Commands/SubmitAttemptAnswersCommand.cs` to accept only assigned question IDs.
- Modify `src/JamQuest.Application/Features/Attempts/Queries/GetDashboardQuery.cs` for aggregate metrics and filters.
- Create `src/JamQuest.Application/Features/Attempts/Queries/GetAttemptQuestionsQuery.cs` and `GetAttemptQuestionsQueryValidator.cs`.
- Create `src/JamQuest.Application/Features/Attempts/Queries/GetAttemptHistoryQuery.cs` and `GetAttemptHistoryQueryValidator.cs`.
- Create `src/JamQuest.Application/Features/Attempts/Queries/GetDashboardQueryValidator.cs`.
- Create `src/JamQuest.Application/Features/Questions/Queries/GetQuestionPoolAvailabilityQuery.cs` and `GetQuestionPoolAvailabilityQueryValidator.cs`.

### Infrastructure and API
- Modify `src/JamQuest.Infrastructure/Repositories/AttemptRepository.cs`, `QuestionRepository.cs`, and `SubjectRepository.cs` to implement selection, availability, metrics, history, and syllabus counts.
- Create `src/JamQuest.Application/Interfaces/IPracticeSettings.cs` and `src/JamQuest.Infrastructure/Options/PracticeSettings.cs`; bind and validate `Practice:DefaultQuestionCount` in `src/JamQuest.Infrastructure/DependencyInjection.cs` and set it to `20` in API appsettings.
- Modify `src/JamQuest.API/Controllers/AttemptsController.cs` with attempt-question and history routes and query filters.
- Modify `src/JamQuest.API/Controllers/QuestionsController.cs` with availability route.

### Tests and docs
- Add/extend tests in `src/JamQuest.Tests/AnalyticsAndAttemptsTests.cs`, `QuestionDeliveryTests.cs`, `SubmitAttemptAnswersCommandTests.cs`, and `PostgresIntegrationTests.cs`.
- Update `docs/PROJECT_SPEC.md`, `docs/PLAN.md`, `docs/ARCHITECTURE.md`, and `docs/API_STANDARDS.md` to document the implemented contract and repeat behavior.

---

## Task 1: Configure default practice size and expose subject question counts

**Files:**
- Create: `src/JamQuest.Application/Interfaces/IPracticeSettings.cs`
- Create: `src/JamQuest.Infrastructure/Options/PracticeSettings.cs`
- Modify: `src/JamQuest.Infrastructure/DependencyInjection.cs`
- Modify: `src/JamQuest.API/appsettings.json`
- Modify: `src/JamQuest.Application/DTOs/SyllabusDto.cs`
- Modify: `src/JamQuest.Infrastructure/Repositories/SubjectRepository.cs`
- Test: `src/JamQuest.Tests/QuestionDeliveryTests.cs`

**Interfaces:**
- Produces `IPracticeSettings.DefaultQuestionCount`; Infrastructure binds `Practice:DefaultQuestionCount` and validates it as positive.
- Produces `SubjectDto.QuestionCount`; existing `TopicDto.QuestionCount` remains unchanged.

- [ ] **Step 1: Add a failing syllabus count test.** Assert each subject count equals the sum of its topic counts, and that topics preserve their individual counts.
- [ ] **Step 2: Run the focused test.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~QuestionDeliveryTests --nologo`; expected: the new assertion fails because `SubjectDto` has no question count.
- [ ] **Step 3: Add the application setting contract and infrastructure binding.** Define `public interface IPracticeSettings { int DefaultQuestionCount { get; } }` in Application. Implement it in Infrastructure as `PracticeSettings` reading `configuration.GetValue<int?>("Practice:DefaultQuestionCount") ?? 20`; throw during DI registration when the configured value is outside `1..200`, and register the singleton as `IPracticeSettings`. The Application handler depends only on `IPracticeSettings`, never on Infrastructure options.
- [ ] **Step 4: Add API configuration.** Add `"Practice": { "DefaultQuestionCount": 20 }` to `src/JamQuest.API/appsettings.json` without adding secrets.
- [ ] **Step 5: Project the subject count.** Add `int QuestionCount` to `SubjectDto`; in `GetActiveSyllabusAsync`, project `s.Topics.Sum(t => t.Questions.Count)` while retaining the existing per-topic `t.Questions.Count` projection.
- [ ] **Step 6: Run the focused test again.** Expected: PASS; verify empty subjects produce count zero.

---

## Task 2: Persist stable attempt question assignments

**Files:**
- Create: `src/JamQuest.Domain/Entities/AttemptQuestion.cs`
- Modify: `src/JamQuest.Domain/Entities/Attempt.cs`
- Create: `src/JamQuest.Infrastructure/Data/Configurations/AttemptQuestionConfiguration.cs`
- Modify: `src/JamQuest.Infrastructure/Data/AppDbContext.cs`
- Create: generated migration files under `src/JamQuest.Infrastructure/Data/Migrations/`
- Test: `src/JamQuest.Tests/DomainRuleTests.cs`
- Test: `src/JamQuest.Tests/PostgresIntegrationTests.cs`

**Interfaces:**
- `AttemptQuestion(int questionId, int orderIndex)` stores `QuestionId`, `OrderIndex`, and `AttemptId` with navigations to `Attempt` and `Question`.
- `Attempt.SelectedQuestions` is the aggregate collection used by start, delivery, and submission.

- [ ] **Step 1: Write a failing domain test.** Add a selected question to an attempt and assert its question ID and order are retained; assert a negative order index is rejected.
- [ ] **Step 2: Run the focused domain test.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~DomainRuleTests --nologo`; expected: FAIL because `AttemptQuestion` is not defined.
- [ ] **Step 3: Add the assignment entity and navigation.** Implement `AttemptQuestion(int questionId, int orderIndex)` with a private EF constructor, reject `questionId <= 0` and `orderIndex < 0`, and add `Attempt.AddSelectedQuestions(IEnumerable<int> questionIds)` to assign distinct IDs in their supplied order only while the attempt is incomplete. Keep the aggregate collection private-set. Do not model an assigned question as an unanswered `AttemptAnswer`.
- [ ] **Step 4: Configure PostgreSQL mapping.** Map `AttemptQuestions` with composite key `(AttemptId, QuestionId)`, required `OrderIndex`, cascading FK from attempt, restrictive FK from question, and index `(AttemptId, OrderIndex)`.
- [ ] **Step 5: Add the DbSet and create the migration.** Add `DbSet<AttemptQuestion>` and run `dotnet ef migrations add PersistAttemptQuestionAssignments --project src/JamQuest.Infrastructure --startup-project src/JamQuest.API`. Inspect generated SQL/provider types before accepting it.
- [ ] **Step 6: Backfill historical assignments.** In migration `Up`, run PostgreSQL SQL equivalent to `INSERT INTO "AttemptQuestions" ("AttemptId", "QuestionId", "OrderIndex") SELECT "AttemptId", "QuestionId", (ROW_NUMBER() OVER (PARTITION BY "AttemptId" ORDER BY "Id") - 1)::integer FROM "AttemptAnswers" ON CONFLICT ("AttemptId", "QuestionId") DO NOTHING;`. Keep the migration reversible for the new table; dropping the join table in `Down` is sufficient because the backfill is derived from retained answer rows.
- [ ] **Step 7: Extend PostgreSQL integration coverage.** In the fresh-database migration test, assert `AttemptQuestions` exists; seed an attempt with answers, migrate from the prior schema where practical, and assert backfill preserves assigned question membership.
- [ ] **Step 8: Run focused tests.** Expected: domain tests PASS; Docker-gated integration test PASS when Testcontainers is available and otherwise reports its existing Docker-gated skip.

---

## Task 3: Add user-specific question availability and random start selection

**Files:**
- Modify: `src/JamQuest.Application/DTOs/AttemptDto.cs`
- Modify: `src/JamQuest.Application/Interfaces/IQuestionRepository.cs`
- Modify: `src/JamQuest.Application/Interfaces/IAttemptRepository.cs`
- Modify: `src/JamQuest.Application/Features/Attempts/Commands/StartAttemptCommand.cs`
- Modify: `src/JamQuest.Application/Features/Attempts/Validators/StartAttemptCommandValidator.cs`
- Create: `src/JamQuest.Application/Features/Questions/Queries/GetQuestionPoolAvailabilityQuery.cs`
- Modify: `src/JamQuest.Infrastructure/Repositories/QuestionRepository.cs`
- Modify: `src/JamQuest.Infrastructure/Repositories/AttemptRepository.cs`
- Modify: `src/JamQuest.API/Controllers/AttemptsController.cs`
- Modify: `src/JamQuest.API/Controllers/QuestionsController.cs`
- Test: `src/JamQuest.Tests/AnalyticsAndAttemptsTests.cs`
- Test: `src/JamQuest.Tests/QuestionDeliveryTests.cs`

**Interfaces:**
- Start request: `StartAttemptRequest(int SubjectId, int? TopicId, int TimeLimitMinutes, int? QuestionCount = null, bool AttemptAll = false, bool IncludePreviouslyAttempted = true)`.
- Availability: `QuestionPoolAvailabilityDto(int SubjectId, int? TopicId, int TotalQuestions, int PreviouslyAnsweredQuestions, int UnseenQuestions, bool AllQuestionsAnswered)`.
- Repository selection accepts user, subject, optional topic, repeat policy, and desired count; it returns distinct question entities selected from the eligible pool.

- [ ] **Step 1: Add failing start-handler tests.** Cover subject-wide selection, topic-only selection, explicit count, configured default of 20, `AttemptAll`, repeat inclusion, repeat exclusion, count capped to eligible questions, and no unseen questions causing `NoUnattemptedQuestions` without creating an attempt.
- [ ] **Step 2: Run the focused tests.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~StartAttempt --nologo`; expected: new cases fail against the current handler.
- [ ] **Step 3: Fix request contract and validation.** Rename request property to `TopicId`; add `AttemptAll` and `IncludePreviouslyAttempted`; reject `AttemptAll` with a non-null count; retain positive count/time validation and topic/subject ownership validation.
- [ ] **Step 4: Implement eligibility counts.** Count bank questions in the selected scope and deduplicated questions with submitted answers in the student's completed attempts. Define `AllQuestionsAnswered` as `TotalQuestions > 0 && UnseenQuestions == 0`; empty bank remains a no-questions condition.
- [ ] **Step 5: Implement bounded random selection.** Select from subject-wide questions when topic is null, otherwise from the validated topic. If repeats are disabled, exclude questions answered in completed attempts. Use requested count or `IPracticeSettings.DefaultQuestionCount`; if `AttemptAll`, select every eligible question; cap ordinary count at eligible count. Randomize and persist stable `OrderIndex`.
- [ ] **Step 6: Save atomically.** Stage the attempt and its `AttemptQuestion` rows and call `CommitAsync` once. If eligible count is zero, throw `NoQuestionsAvailable` for an empty bank or `NoUnattemptedQuestions` for an exhausted unseen-only pool, before adding an attempt.
- [ ] **Step 7: Add availability API.** Implement `GET /api/v1/questions/availability?subjectId={id}&topicId={optional}`; validate subject/topic relationship and return availability counts plus the all-answered flag.
- [ ] **Step 8: Add focused tests and run them.** Expected: availability tests verify deduplication, completed-only history, subject/topic isolation, and the all-answered/empty-pool distinction; start-handler tests PASS.

---

## Task 4: Deliver only assigned questions and constrain submission

**Files:**
- Modify: `src/JamQuest.Application/DTOs/AttemptDto.cs`
- Modify: `src/JamQuest.Application/Interfaces/IAttemptRepository.cs`
- Create: `src/JamQuest.Application/Features/Attempts/Queries/GetAttemptQuestionsQuery.cs`
- Modify: `src/JamQuest.Application/Features/Attempts/Commands/SubmitAttemptAnswersCommand.cs`
- Modify: `src/JamQuest.Infrastructure/Repositories/AttemptRepository.cs`
- Modify: `src/JamQuest.API/Controllers/AttemptsController.cs`
- Test: `src/JamQuest.Tests/QuestionDeliveryTests.cs`
- Test: `src/JamQuest.Tests/SubmitAttemptAnswersCommandTests.cs`

**Interfaces:**
- `GetAttemptQuestionsQuery(int UserId, int AttemptId, int Page, int PageSize)` returns `PagedResult<QuestionDto>`.
- New repository reads load assigned question IDs ordered by `OrderIndex`; detail includes `QuestionDto` with null explanation and option DTOs without `IsCorrect`.
- Attempt review responses use `TopicName`; topic study-note responses use `TopicId`, not stale subtopic names.

- [ ] **Step 1: Write failing assigned-delivery tests.** Verify stable order across pages, no answer/explanation leakage, a different user's attempt is forbidden, and a completed attempt cannot be used to start active delivery.
- [ ] **Step 2: Write failing submission tests.** Attempt submission with a question valid for the subject but not assigned to the attempt; expect `InvalidQuestion`. Verify assigned questions submit successfully and duplicate submitted IDs remain rejected.
- [ ] **Step 3: Run focused tests.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~QuestionDeliveryTests%7CFullyQualifiedName~SubmitAttemptAnswersCommandTests --nologo`; expected: new assertions fail before implementation.
- [ ] **Step 4: Implement owned, paged attempt question delivery.** Add authenticated `GET /api/v1/attempts/{attemptId}/questions?page=1&pageSize=50`; require owner, validate page and size (1–100), query only persisted assignments ordered by `OrderIndex`, project safe DTOs, and avoid returning correct-option flags or explanations.
- [ ] **Step 5: Enforce assignment at submission.** Load assignment IDs for the owned active attempt and reject any submitted question outside that set before grading. Continue validating selected option ownership and preserve historical `AttemptAnswer.IsCorrect` grading behavior.
- [ ] **Step 6: Run focused tests.** Expected: safe delivery, ownership, assignment-only submissions, duplicate prevention, and current review behavior PASS.

---

## Task 5: Implement overall, subject, and topic metrics

**Files:**
- Modify: `src/JamQuest.Application/DTOs/AttemptDto.cs`
- Modify: `src/JamQuest.Application/Interfaces/IAttemptRepository.cs`
- Modify: `src/JamQuest.Application/Features/Attempts/Queries/GetDashboardQuery.cs`
- Modify: `src/JamQuest.Infrastructure/Repositories/AttemptRepository.cs`
- Modify: `src/JamQuest.API/Controllers/AttemptsController.cs`
- Test: `src/JamQuest.Tests/AnalyticsAndAttemptsTests.cs`

**Interfaces:**
- `GetDashboardQuery(int UserId, int? SubjectId = null, int? TopicId = null)`.
- Dashboard response contains global streak, an unfiltered overall summary, filtered subject breakdowns, and topic breakdowns with completed attempt count, questions answered, correct answers, accuracy, and mastery fields.
- Repository aggregate methods receive `userId`, optional subject/topic filters, and `CancellationToken`; they use no-tracking projections and count only completed attempts.

- [ ] **Step 1: Add failing metrics tests.** Seed subject-wide and topic-specific completed attempts, with answers across multiple topics; assert overall includes both, subject stats include both modes, topic stats include answers from both modes, and streak remains unchanged by filters.
- [ ] **Step 2: Add filter and validation tests.** Verify subject filter narrows subjects/topics, topic filter returns only the selected topic and parent subject, mismatched subject/topic is rejected, and an unknown filter is not silently treated as a global query.
- [ ] **Step 3: Run the focused tests.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~GetDashboard --nologo`; expected: the new metrics shape and filters fail.
- [ ] **Step 4: Define typed metric DTOs.** Replace the positional all-global dashboard response with explicit overall, subject, and topic summary DTOs. Keep `CurrentStreak` and `LongestStreak` at the response root and preserve weak/mastery information for the selected breakdown.
- [ ] **Step 5: Add aggregate projections.** In `AttemptRepository`, aggregate completed attempts by subject for attempt count/average score; aggregate submitted answers joined through `AttemptAnswer → Question → Topic` for per-topic counts/accuracy. Compute topic mastery from existing `TopicMastery` records and answer-derived data without updating mastery during reads.
- [ ] **Step 6: Apply filters without losing the global baseline.** The overall block always uses all of the user's completed attempts. Subject/topic filters narrow breakdown collections; require `SubjectId` with `TopicId` and validate membership. Compute global streak separately.
- [ ] **Step 7: Wire query/controller filters and run focused tests.** Add optional `subjectId`/`topicId` to `GET /api/v1/attempts/dashboard`; expected: overall/subject/topic and filters all pass.

---

## Task 6: Add completed-attempt history and detail filtering

**Files:**
- Modify: `src/JamQuest.Application/DTOs/AttemptDto.cs`
- Modify: `src/JamQuest.Application/Interfaces/IAttemptRepository.cs`
- Create: `src/JamQuest.Application/Features/Attempts/Queries/GetAttemptHistoryQuery.cs`
- Create: `src/JamQuest.Application/Features/Attempts/Validators/GetAttemptHistoryQueryValidator.cs`
- Modify: `src/JamQuest.Infrastructure/Repositories/AttemptRepository.cs`
- Modify: `src/JamQuest.API/Controllers/AttemptsController.cs`
- Test: `src/JamQuest.Tests/AnalyticsAndAttemptsTests.cs`

**Interfaces:**
- `GetAttemptHistoryQuery(int UserId, int? SubjectId, int? TopicId, int Page = 1, int PageSize = 20)` returns `PagedResult<AttemptHistoryItemDto>`.
- History item includes attempt ID, subject/topic IDs and names, scope, score, total, percentage, timestamps, and time spent.

- [ ] **Step 1: Add failing history tests.** Cover completed-only, newest-first order, default page size, max page size 100, page metadata, subject filters, topic filters, subject-wide attempts with assigned questions from the filtered topic, and user isolation.
- [ ] **Step 2: Run focused history tests.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~GetAttemptHistory --nologo`; expected: FAIL because history query/endpoint do not exist.
- [ ] **Step 3: Implement query validation.** Require positive page, page size 1–100, and `SubjectId` when `TopicId` is supplied; validate topic membership before querying.
- [ ] **Step 4: Implement owner-scoped paged projection.** Filter `Attempts` by `UserId` and `CompletedAt != null`; sort `StartedAt DESC, Id DESC`; when topic is set, include dedicated topic attempts and subject-wide attempts whose `AttemptQuestions` contain a question from that topic. Return a bounded page and total metadata.
- [ ] **Step 5: Expose history route.** Add `GET /api/v1/attempts/history` with optional filters and paging. The controller passes `CurrentUserId` and query values to MediatR only.
- [ ] **Step 6: Run focused tests.** Expected: filter semantics, stable sorting, pagination, and ownership tests PASS; detail endpoint remains the drill-down route.

---

## Task 7: PostgreSQL integration, documentation, and full verification

**Files:**
- Modify: `src/JamQuest.Tests/PostgresIntegrationTests.cs`
- Modify: `docs/PROJECT_SPEC.md`
- Modify: `docs/PLAN.md`
- Modify: `docs/ARCHITECTURE.md`
- Modify: `docs/API_STANDARDS.md`

- [ ] **Step 1: Add end-to-end migration/data tests.** Verify a fresh Postgres migration creates `AttemptQuestions`, backfills old answer membership where possible, and enforces unique attempt/question assignments.
- [ ] **Step 2: Add end-to-end API tests.** Register a student, import/seed subject questions, request availability, start subject and topic attempts (including all/repeats behavior), page assigned questions, submit only assigned IDs, query dashboard filters, list history, and request a detail owned by that student.
- [ ] **Step 3: Run Docker-gated integration tests.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~PostgresIntegrationTests --nologo`; expected: PASS when Docker is available, otherwise the existing Docker-gated skip is reported.
- [ ] **Step 4: Update API and architecture docs.** Document the exact routes, `TopicId`, `AttemptAll`, `IncludePreviouslyAttempted`, availability counts, aggregate filter semantics, history paging, and answer-key withholding.
- [ ] **Step 5: Search for stale attempt contract names.** Run `rg -n "SubtopicId|GetByUserIdAsync|attempts/history|AttemptAll" src docs`; verify no active attempt DTO/controller/guide uses the obsolete subtopic field name.
- [ ] **Step 6: Run complete verification.** Run `dotnet build src/JamQuest.slnx --nologo` and `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --nologo`; expected: build succeeds with zero warnings/errors and all non-Docker tests pass.
- [ ] **Step 7: Review migration SQL and change set.** Confirm the migration preserves existing `Attempts` and `AttemptAnswers`, only backfills assignment links, creates no SQL Server-only types, and `git diff --check` reports no whitespace errors.

## Plan Self-Review

- **Spec coverage:** attempt scopes, random locked sets, availability counts, attempt-all, repeats/default, all-answered notice/error, safe delivery, overall/subject/topic metrics, filters, global streak, history filters/paging, ownership, migration/backfill, docs, and tests are covered by Tasks 1–7.
- **Placeholders:** none; task steps name files, commands, expected outcomes, and public contracts.
- **Type consistency:** `TopicId` is the sole optional scope selector; `AttemptQuestion` associates attempts to questions; `AttemptAnswer` remains submitted responses; metric/history queries accept `UserId`, filters, and paging as defined above.
