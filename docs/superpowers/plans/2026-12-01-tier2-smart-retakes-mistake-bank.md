# Tier 2 — Smart Retakes and Mistake Bank Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a persistent Mistake Bank and on-demand Smart Retake flow with separate-UTC-day transfer credit and topic-fallback question assembly.

**Architecture:** Add a rich `MistakeBankEntry` aggregate updated inside normal submission/Smart Retake submission use cases. Add a Mistake Bank repository and smart-retake pool repository logic. Persist attempt/smart-item metadata for retraceability. Expose read and creation endpoints through MediatR and controllers.

**Tech Stack:** C# 13, .NET 11, ASP.NET Core, EF Core/Npgsql, PostgreSQL, MediatR, FluentValidation, xUnit, Moq, FluentAssertions, Testcontainers.

## Global Constraints

- Completion uses two correct credits on separate UTC dates; same-date credit counts once.
- Wrong answers reset consecutive correct progress and increment missed count.
- Resolved entries remain in PostgreSQL, excluded from default active Mistake Bank queries.
- Missed resolved entries reopen as active and increment relapse count.
- Smart Retakes are on-demand only and never auto-created during submission.
- Failed submissions set `RecommendSmartRetake = true`; passed submissions set false.
- Smart Retake sibling matching is by `QuestionModelId` only.
- Variation priority is `numbers`, `diagram`, `reworded`, `exact`.
- Fill remaining slots with unseen questions from each missed question's topic.
- Mistake entries and Smart Retake items expose transparent roles.
- The attempt must require separate-day transfer; exact repeats may credit progress but siblings are preferred.
- Default mistake queue size is 10; valid request count is 5–40.
- Question delivery never exposes correct options or explanations before submission.
- UTC timestamps and `DateOnly` UTC dates are mandatory.
- Clean Architecture, ProblemDetails, CancellationToken propagation, and no public generic repository remain mandatory.

---

## File map

### Domain
- Create `src/JamQuest.Domain/Entities/MistakeBankEntry.cs`
- Modify `src/JamQuest.Domain/Entities/Attempt.cs`
- Modify `src/JamQuest.Domain/Entities/AttemptQuestion.cs`

### Application
- Create `src/JamQuest.Application/Interfaces/IMistakeBankRepository.cs`
- Modify `src/JamQuest.Application/DTOs/AttemptDto.cs`
- Create Mistake DTOs in `src/JamQuest.Application/DTOs/MistakeBankDto.cs`
- Modify submit attempt command/DTO/handler/validator
- Create smart-retake command/query/validators
- Create Mistake list/count queries

### Infrastructure
- Create Mistake Bank EF configuration
- Modify attempt and attempt-question EF configurations
- Create migration for Mistake Bank and attempt metadata
- Implement Mistake Bank repository and sibling/pool repository queries
- Modify DbContext

### API
- Extend `AttemptsController` with Smart Retake endpoint
- Create `MistakesController`

### Tests/docs
- Add domain and handler unit tests
- Add PostgreSQL integration test coverage
- Update API and architecture docs

---

## Task 1: Add Mistake Bank domain entity and UTC-day progress invariants

**Files:**
- Create: `src/JamQuest.Domain/Entities/MistakeBankEntry.cs`
- Test: `src/JamQuest.Tests/DomainRuleTests.cs`

**Interfaces:**
- `MistakeBankEntry(int userId, int questionId, int topicId)` creates active status with count 1.
- `RecordMiss(DateTime utcNow)` increments missed count and resets consecutive correct.
- `RecordCorrect(DateOnly utcDate, DateTime utcNow)` credits once per UTC date and resolves at consecutive 2.
- `Reopen(DateTime utcNow)` increments relapse count and clears resolved state.

- [ ] **Step 1: Write failing domain tests.** Assert first miss, same-day dedupe, separate-date resolve, wrong-answer reset, and relapse reopen behavior.
- [ ] **Step 2: Run focused tests.** Run `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --filter FullyQualifiedName~MistakeBank --nologo`; expected: FAIL because entity is absent.
- [ ] **Step 3: Implement domain entity.** Add private EF constructor and public methods with UTC DateOnly invariants, status transitions, and resolved metadata.
- [ ] **Step 4: Run focused tests.** Expected: all Mistake Bank domain tests PASS.

---

## Task 2: Add persistence mapping and EF migration

**Files:**
- Create: `src/JamQuest.Infrastructure/Data/Configurations/MistakeBankEntryConfiguration.cs`
- Modify: `src/JamQuest.Infrastructure/Data/AppDbContext.cs`
- Modify: `src/JamQuest.Domain/Entities/Attempt.cs`
- Modify: `src/JamQuest.Domain/Entities/AttemptQuestion.cs`
- Modify attempt/attempt-question EF configurations
- Create migration: `src/JamQuest.Infrastructure/Data/Migrations/<timestamp>_AddMistakeBankAndSmartRetakes.cs`
- Test: `src/JamQuest.Tests/PostgresIntegrationTests.cs`

**Interfaces:**
- `MistakeBankEntry` table with unique `(UserId, QuestionId)`.
- Attempt fields `AttemptType` and `SourceAttemptId`.
- AttemptQuestion fields `SourceRole` and `SourceMistakeEntryId`.

- [ ] **Step 1: Write failing persistence test.** Assert migration creates Mistake Bank table and new attempt/attempt-question columns/indexes.
- [ ] **Step 2: Run integration test if Docker is available.** Docker-gated test may skip locally; expected no compile failure.
- [ ] **Step 3: Add EF mapping.** Configure status strings, UTC DateTime converter compatibility, unique indexes, foreign keys, and check constraints where appropriate.
- [ ] **Step 4: Add migration.** Backfill `AttemptType = normal`, `SourceAttemptId = null`, `SourceRole = missed`, `SourceMistakeEntryId = null`.
- [ ] **Step 5: Run build/migration inspection.** `dotnet build src/JamQuest.slnx --nologo`; expected 0 warnings/0 errors and migration SQL contains no SQL Server-only types.

---

## Task 3: Implement Mistake Bank repository and list/count APIs

**Files:**
- Create: `src/JamQuest.Application/Interfaces/IMistakeBankRepository.cs`
- Create: `src/JamQuest.Infrastructure/Repositories/MistakeBankRepository.cs`
- Create: `src/JamQuest.Application/DTOs/MistakeBankDto.cs`
- Create Mistake list/count queries/validators
- Create `src/JamQuest.API/Controllers/MistakesController.cs`
- Modify DI registration
- Test: `src/JamQuest.Tests/MistakeBankTests.cs`

**Interfaces:**
- `GetActiveAsync(userId, page, pageSize)`
- `GetByStatusAsync(userId, status, page, pageSize)`
- `GetCountsAsync(userId)`
- `GetByUserAndQuestionAsync(userId, questionId)`
- `AddAsync/UpdateAsync` repository methods

- [ ] **Step 1: Write failing repository handler tests.** Assert active default, resolved/all filters, count summaries, ownership, pagination, and priority ordering.
- [ ] **Step 2: Implement repository and handlers.** Active priority: TimesMissed DESC, TopicRecurrenceRate DESC, LastMissedAt DESC.
- [ ] **Step 3: Add API routes.** `GET /api/v1/mistakes`, `GET /api/v1/mistakes/count`.
- [ ] **Step 4: Run focused tests.** Expected: ownership and status filter tests PASS.

---

## Task 4: Integrate wrong/correct answer transitions in submission

**Files:**
- Modify: `src/JamQuest.Application/Features/Attempts/Commands/SubmitAttemptAnswersCommand.cs`
- Modify: `src/JamQuest.Application/DTOs/AttemptDto.cs`
- Modify submit validator/controller mapping
- Modify repository/DI for Mistake Bank repository
- Test: `src/JamQuest.Tests/SubmitAttemptAnswersCommandTests.cs`

**Interfaces:**
- Submission updates every wrong answer and every correct answer with UTC date credit.
- Add `RecommendSmartRetake`, `NewMistakesCount`, `UpdatedMistakesCount`, `ResolvedMistakesCount` to `SubmitAttemptResponse`.

- [ ] **Step 1: Write failing submission tests.** Wrong first miss creates entry, wrong repeat resets streak/increments miss, correct sibling advances separate-day progress, same-date pass does not add progress, wrong resolved entry reopens and increments relapse.
- [ ] **Step 2: Implement transitions.** Resolve sibling credit through shared `QuestionModelId`; exact question credit too; keep one UTC-date credit per mistake.
- [ ] **Step 3: Add response recommendation.** Set `RecommendSmartRetake = !passed` and counters.
- [ ] **Step 4: Run focused tests.** Expected: all Mistake submission tests PASS.

---

## Task 5: Add Smart Retake pool assembly and endpoint

**Files:**
- Create `src/JamQuest.Application/Features/Attempts/Commands/CreateSmartRetakeCommand.cs`
- Create Smart Retake validator/DTO
- Modify `src/JamQuest.Application/Interfaces/IQuestionRepository.cs`
- Modify `src/JamQuest.Infrastructure/Repositories/QuestionRepository.cs`
- Modify `src/JamQuest.Infrastructure/Repositories/AttemptRepository.cs`
- Modify `src/JamQuest.API/Controllers/AttemptsController.cs`
- Test: `src/JamQuest.Tests/SmartRetakeTests.cs`

**Interfaces:**
- `CreateSmartRetakeCommand(UserId, SourceAttemptId, SubjectId, TopicId, QuestionCount, TimeLimitMinutes)`.
- Response includes attempt ID and item metadata `(QuestionId, Role, SourceMistakeEntryId, VariationType)`.

- [ ] **Step 1: Write failing pool tests.** Test missed originals first, sibling variation priority, topic fallback, duplicate role deconfliction, count cap, and failed-source requirement.
- [ ] **Step 2: Implement source validation.** Verify ownership/completion/failed source and subject/topic membership.
- [ ] **Step 3: Implement pool assembly.** Add missed originals, siblings by shared QuestionModel, then topic fallbacks; cap to 5–40.
- [ ] **Step 4: Persist attempt metadata.** Set normal/smart attempt type and selected question source role/mistake entry reference.
- [ ] **Step 5: Add API endpoint.** `POST /api/v1/attempts/smart-retake`.
- [ ] **Step 6: Run focused tests.** Expected: pool and validation tests PASS.

---

## Task 6: Add end-to-end integration and documentation

**Files:**
- Modify `src/JamQuest.Tests/PostgresIntegrationTests.cs`
- Update API/architecture/docs

- [ ] **Step 1: Add PostgreSQL migration test.** Verify Mistake Bank table, unique index, attempt metadata, attempt-question metadata, and historical backfill.
- [ ] **Step 2: Add HTTP integration test.** Submit a failed attempt, list active mistakes, create a Smart Retake, submit siblings on separate UTC dates, and verify resolution.
- [ ] **Step 3: Update API docs.** Document mistake routes, smart retake contract, UTC-day semantics, and response roles.
- [ ] **Step 4: Run full verification.** `dotnet build src/JamQuest.slnx --nologo`; `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --nologo`.
- [ ] **Step 5: Commit each vertical task; final branch review.**

## Plan self-review

- Spec coverage: domain state, separate-day credit, sibling exactness, relapse, on-demand trigger, pool assembly, fallback, role metadata, APIs, migration/backfill, and tests are covered.
- Placeholders: none.
- Type consistency: UTC DateOnly progress, MistakeBankEntry unique key, Attempt smart metadata, and AttemptQuestion source-role fields are consistent across tasks.
