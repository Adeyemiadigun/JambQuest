# Tier 3 Exam-Day Readiness Implementation Plan

## Objective

Implement 4-subject UTME mock assembly, projected `/400` scoring with target-cutoff comparison, timed first/last 30-minute fatigue diagnosis, admin-managed topic prerequisites, and one-category structured error tagging.

## Dependencies

1. Existing `Subject`, `Topic`, `Question`, `TopicTrend`, `Attempt`, `AttemptAnswer`, and `AttemptQuestion` entities.
2. Existing `IUnitOfWork`, MediatR, FluentValidation, and PostgreSQL migration pipeline.
3. Existing submitted-attempt timing and answer grading.

## Major Components

### 1. Mock assembly

- Add `UtmeMockSummary` and normalized subject-result storage.
- Add `UTME_MOCK` attempt metadata support.
- Add a mock command that validates exactly 60 English + 40×3 science question counts.
- Use recurrence-weighted topic selection with deterministic seed support.
- Add stable `AttemptQuestion` assignments and mock subject metadata.

### 2. Projected score and fatigue

- Add mock submission summary calculation.
- Scale each subject’s accuracy by JAMB subject weight.
- Project to `/400` and compare against per-mock cutoff.
- Calculate first/last 30-minute accuracy from positive `TimeTakenSeconds` or cumulative answer timing.
- Persist summary values and subject breakdown.

### 3. Prerequisites

- Add `TopicPrerequisite` domain entity and EF configuration.
- Add admin create/delete/list endpoints.
- Prevent self-links and duplicate/cyclic prerequisite definitions.
- Diagnose weak topics and weak prerequisites using `TopicMastery`.

### 4. Error taxonomy

- Add `AttemptAnswerErrorTag` domain entity and EF configuration.
- Add missed-answer-only tagging endpoint.
- Aggregate category lost-mark share for dashboard output.
- Require 5 tagged missed answers before showing #1 mark-loser summary.

### 5. API and DTOs

- `POST /api/v1/mocks/start`
- `GET /api/v1/mocks/{attemptId}/summary`
- `GET /api/v1/mocks/history`
- `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag`
- `GET /api/v1/topic-prerequisites/{topicId}`
- Admin prerequisite create/delete endpoints

## Implementation Order

1. Domain entities and persistence configuration.
2. Mock assembly command/weighted selection.
3. Mock submission summary/projection/fatigue.
4. Mock summary/history queries.
5. Prerequisite schema and diagnostics.
6. Error taxonomy entity/tag endpoint/dashboard aggregation.
7. Integration tests, migration verification, documentation.

## Risks

- Mock subject/English identification depends on subject codes/names being stable.
- Recurrence trend rows may be missing for some topics.
- Timing-only fatigue can undercount answers with missing timing.
- Projected score is estimated and must be labeled clearly.
- Prerequisite cycles could make diagnostics ambiguous.

## Mitigation

- Validate English subject code/name through Subject repository without relying on UI data.
- Fall back to balanced topic selection when trends are missing.
- Exclude untimed answers and expose timed sample size.
- Store and return “projected estimate” copy in every mock summary.
- Reject cycle/self/cross-subject? Do not reject cross-subject prerequisites if needed; only reject direct self/cycles.

## Verification

- Build: `dotnet build src/JamQuest.slnx --nologo`
- Unit tests: `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --nologo`
- Integration: Docker-gated tests remain skipped if Docker is unavailable.
- Migration: `dotnet ef migrations add` then inspect generated SQL/provider types.
