# Tier 2 — Smart Retakes and Mistake Bank Design

**Status:** Implemented (Tier 2 — shipped on `main`)
**Scope:** Backend/API in the JamQuest repository

## Goal

Add a transfer-oriented Mistake Bank and on-demand Smart Retake flow so students prove conceptual understanding across separate UTC days rather than repeatedly solving the exact same stem.

## Existing context

- Attempts belong to a subject and optionally one topic.
- Attempts persist an assigned question set in `AttemptQuestions`.
- Attempt submission persists submitted answers and can update topic mastery.
- `QuestionModelInstance` associates questions with a `QuestionModelId` and variation type.
- Subject-wide and topic-specific practice is already supported.
- Answer submission includes per-question timing and submission responses include timing diagnostics.
- There is no user Mistake Bank entity or Smart Retake attempt source metadata.

## Requirements

1. A missed question creates or updates a user Mistake Bank entry.
2. A correct answer can advance progress for:
   - the exact missed question, or
   - a sibling question linked through the same `QuestionModelId`.
3. Progress is credited only once per UTC date.
4. Resolution requires consecutive UTC-date correct crediting of at least two, with the latest correct date strictly later than the prior correct date.
5. An incorrect answer resets consecutive correct progress and increments missed count.
6. Smart Retakes are on-demand and are not auto-persisted after failed submissions.
7. Failed submissions set `RecommendSmartRetake = true`; passed submissions set it false.
8. Topic fallback is available after missed originals and unseen siblings.
9. Mistake history remains in PostgreSQL and soft-resolves active entries.
10. Previously resolved mistakes reopen with a relapse count on a later miss.
11. Mistake queue defaults to 10 items and can request 5–40 via `QuestionCount`.
12. Queue priority is: `TimesMissed DESC`, `TopicRecurrenceRate DESC`, `LastMissedAt DESC`.
13. Smart Retake response identifies each item role: `missed`, `sibling`, or `fallback`.
14. No answer keys or explanations are returned before submission.

## Data model

### MistakeBankEntry

- `Id`: integer primary key
- `UserId`: required foreign key to `Users`
- `QuestionId`: required foreign key to `Questions`
- `TopicId`: required foreign key to `Topics`
- `Status`: `active` or `resolved`
- `ConsecutiveCorrect`: integer, 0–2; resolved implies 2
- `LastCorrectUtcDate`: nullable `DateOnly`
- `TimesMissed`: integer, minimum 1
- `RelapseCount`: integer, minimum 0
- `FirstMissedAt`: UTC `DateTime`
- `LastMissedAt`: UTC `DateTime`
- `LastCorrectAt`: nullable UTC `DateTime`
- `ResolvedAt`: nullable UTC `DateTime`
- Unique index on `(UserId, QuestionId)`

Invariants:
- A resolved entry has `ConsecutiveCorrect = 2` and non-null `ResolvedAt`.
- An active entry has `Status = active` and `ResolvedAt = null`.
- An incorrect answer sets `ConsecutiveCorrect = 0`, increments `TimesMissed`, updates `LastMissedAt`, and leaves `FirstMissedAt` unchanged.
- A correct answer credits progress only if `todayUtcDate != LastCorrectUtcDate`; repeated passes on the same UTC date do not add a second point.
- Resolving requires the new consecutive correct value to become 2.
- A resolved entry that is missed again becomes active, increments `RelapseCount`, sets consecutive correct to 0, and updates missed metadata.

### Attempt metadata

- Add `AttemptType`: `normal` or `smart_retake`
- Add `SourceAttemptId`: nullable attempt reference
- Add to `AttemptQuestion`:
  - `SourceRole`: `missed`, `sibling`, or `fallback`
  - `SourceMistakeEntryId`: nullable MistakeBankEntry reference

Attempt/subject/topic ownership and existing attempt assignment rules remain unchanged. Source attempt reference is only valid for Smart Retake attempts and must belong to the same user.

## Mistake updates at submission

For every submitted incorrect answer:

1. Find or create active/resolved `MistakeBankEntry` for `(UserId, QuestionId)`.
2. If resolved, reopen it, increment `RelapseCount`, set active, clear resolved metadata, and set consecutive correct to 0.
3. Increment `TimesMissed`.
4. Update `LastMissedAt` and keep `FirstMissedAt` unless this is the first miss.

For every submitted correct answer:

1. Credit exact original mistake entries for that question if active.
2. Credit active mistake entries whose original question shares at least one `QuestionModelId` with the submitted correct question.
3. Credit the entry only once per UTC date.
4. A Day-1 correct pass sets consecutive correct to 1 and `LastCorrectUtcDate = today`.
5. A later UTC date correct pass increments consecutive correct to 2 and resolves the entry.
6. A same-day pass does not increment or resolve.
7. A later incorrect pass resets consecutive correct to 0 and increments missed count.

## Smart Retake pool assembly

Endpoint: `POST /api/v1/attempts/smart-retake`

Request:

```json
{
  "sourceAttemptId": 123,
  "subjectId": 1,
  "topicId": null,
  "questionCount": 10,
  "timeLimitMinutes": 30
}
```

Behavior:

- Require `sourceAttemptId` and verify it belongs to the user and is completed.
- Require the source attempt is failed (`Percentage < 60`) or allow only a failed source attempt. This preserves the feature's on-demand trigger.
- Default `QuestionCount` to 10, valid range 5–40.
- Optional `TopicId` restricts the retake scope; `SubjectId` plus topic membership are validated.
- Start with active missed entries associated with source-attempt wrong answers.
- Order missed originals by `TimesMissed DESC`, topic recurrence, and `LastMissedAt DESC`.
- For each missed original:
  1. Add the missed original as `missed` once.
  2. Add unseen sibling questions sharing a `QuestionModelId`, ordered by variation priority: `numbers`, `diagram`, `reworded`, `exact`, then stable question ID.
- Fill remaining slots with unseen questions from the original topic(s), tagged `fallback`, ordered by topic recurrence and stable question ID.
- A single question cannot appear twice with a conflicting role. Its strongest role wins in this priority: `missed`, `sibling`, `fallback`.
- Return an empty-pool error if no missed originals or fallback questions are available.

Response:

```json
{
  "attemptId": 456,
  "totalQuestions": 10,
  "timeLimitMinutes": 30,
  "items": [
    {
      "questionId": 100,
      "role": "sibling",
      "sourceMistakeEntryId": 42,
      "variationType": "numbers"
    }
  ]
}
```

`QuestionCount` is capped at the available pool. The response never returns correct options or explanations.

## Mistake list APIs

`GET /api/v1/mistakes?status=active&page=1&pageSize=20`

- Default status: `active`
- Supported status: `active`, `resolved`, `all`
- Order active: priority score or queue order
- Include question text safely, topic identity, times missed, consecutive correct, relapse count, first/last missed dates, resolved date, and days since last miss
- Resolved entries require `status=resolved` or `status=all`
- Never expose correct option IDs or explanations in list payloads

`GET /api/v1/mistakes/count`

- Return active, resolved, and relapse counts.

## Submission response change

Add to `SubmitAttemptResponse`:

- `RecommendSmartRetake: !passed`
- `NewMistakesCount`
- `UpdatedMistakesCount`
- `ResolvedMistakesCount`

For regular attempts below 60%, return true and no persisted attempt is created until the client calls Smart Retake.

## Repository and service boundaries

Add domain entity:

- `MistakeBankEntry` with domain methods `RecordMiss`, `RecordCorrect`, `Reopen`, `Resolve`, `IsProgressCreditToday`

Add repositories:

- `IMistakeBankRepository`
- Smart Retake query logic may use existing `IAttemptRepository`, `IQuestionRepository`, and `QuestionModelInstance` data

Keep repository interfaces domain-specific. No generic public repository in Application.

## EF migration

Create a PostgreSQL migration with:

- `MistakeBankEntries` table
- Unique `(UserId, QuestionId)` index
- indexes for `(UserId, Status, LastMissedAt)`, `(TopicId)`, and `(UserId, Status, ConsecutiveCorrect)`
- `Attempts.AttemptType`
- `Attempts.SourceAttemptId` plus FK/nullable source attempt reference
- `AttemptQuestions.SourceRole`
- `AttemptQuestions.SourceMistakeEntryId` plus FK/nullable mistake reference
- A check constraint or enum validation for `Status` and `AttemptType`, if EF/Npgsql supports the chosen string model cleanly

Backfill:

- Existing attempts: `AttemptType = normal`, `SourceAttemptId = null`
- Existing attempt questions: `SourceRole = missed` for historical rows because no original/sibling metadata can be reconstructed; `SourceMistakeEntryId = null`
- Do not fabricate Mistake Bank entries for old submissions. A later submission or explicit data migration can populate misses.

## API and error behavior

Use existing ProblemDetails conventions:

- `SourceAttemptNotFailed` for source attempts at 60% or higher
- `SourceAttemptNotOwned` for ownership violation
- `NoSmartRetakeQuestions` for an empty pool
- `InvalidSmartRetakeScope` for topic/subject mismatch
- `InvalidQuestionCount` for counts outside 5–40

## Testing

- Unit tests for separate UTC dates, same-day deduplication, wrong-answer reset, relapse reopen, resolve, and priority.
- Handler tests for missed-only, sibling, fallback pool assembly and role metadata.
- Handler tests for source ownership, failed-source requirement, count cap, and topic validation.
- Submission tests for creating/updating mistakes and crediting sibling models.
- API tests for active/resolved filters and count endpoints.
- PostgreSQL integration test for migration/backfill and unique/foreign-key constraints.

## Out of scope

- Spaced repetition mastery decay
- Confidence/WasFlagged/Unsure fields
- 4-subject mocks
- Prerequisite topic graph
- Structured error taxonomy
- Frontend UI implementation

## Acceptance criteria

1. A missed answer creates or updates exactly one Mistake Bank entry per user/question.
2. Two correct linked passes on separate UTC dates resolve active mistakes; same-day passes do not count twice.
3. Wrong answers reset consecutive correct progress and reopen resolved entries as active relapses.
4. Failed submissions set `RecommendSmartRetake`; normal successful submissions do not.
5. Smart Retake pool fills missed originals, prioritized siblings, then topic fallbacks to the capped target count.
6. Every Smart Retake item has a transparent role and source mistake reference where applicable.
7. Active/resolved/all mistake lists enforce ownership and soft resolution semantics.
8. Migration preserves normal-attempt behavior and backfills safe defaults.
9. No answer keys/explanations leak before submission.
