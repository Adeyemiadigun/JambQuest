# Tier 3 — Exam-Day Readiness Design

**Status:** Implemented (Tier 3 — shipped on `main`)
**Scope:** Backend/API in the existing JamQuest ASP.NET Core/PostgreSQL solution

> **Amendment (2026-12-12) — partial mocks.** The exact-4-subjects / 180-questions requirement below is superseded by `docs/superpowers/plans/2026-12-12-partial-mocks-and-offline-pwa.md`: a mock now takes 1–4 distinct active subjects (at most one English, any subject code), each section is capped at the distinct questions the bank holds (minimum 10 per subject), and the clock is derived server-side as `ceil(total × 120 / 180)` floored at 30 minutes. Responses carry `isFullMock`, true only for 4 subjects / 180 questions. The canonical 180-question paper described below remains the full-mock target.

## Objective

Build realistic exam-day mock readiness for JAMB UTME students using existing subjects, topic recurrence, mastery, attempt timing, and answer data.

The feature will support:

- 4-subject UTME mock assembly
- Subject-weighted projected score out of 400
- Mock target cutoff comparison
- Exam fatigue analysis
- Admin-managed topic prerequisites
- Structured missed-answer error taxonomy

It does not guarantee an official JAMB score. A projected score is an estimate derived from mock performance.

## Assumptions

- The user authenticates through existing JWT/ASP.NET authorization.
- English has 60 questions and the three selected science subjects have 40 questions each.
- A full mock uses exactly 180 questions: 60 English + 40 × 3 science subjects.
- `TopicTrend.RecurrenceRate` is the recurrence-weight source.
- A student provides target cutoff per mock.
- The mock is stored through `Attempt` plus a dedicated mock summary entity.
- Timing/fatigue uses submitted `AttemptAnswer.TimeTakenSeconds`; first/last 30-minute accuracy is calculated only from answers with positive timing.
- Prerequisites are admin-managed directed `TopicPrerequisite` rows.
- A missed answer has one primary structured error category.
- Answer keys/explanations remain hidden during mock delivery and return through normal post-submission review behavior.

## Mock assembly

### Request

`POST /api/v1/mocks/start`

```json
{
  "subjectIds": [1, 2, 3, 4],
  "targetCutoff": 280,
  "timeLimitMinutes": 120,
  "seed": null
}
```

Rules:

- Exactly four distinct active subjects are required.
- Exactly one subject must be English.
- Exactly three subjects must be science subjects selected by the caller.
- The four subjects must contain enough questions to fill the distribution.
- If English has fewer than 60 questions or a science subject has fewer than 40, return a `MockInsufficientQuestions` ProblemDetails error.
- `targetCutoff` is per mock and optional; valid range is 0–400.
- `timeLimitMinutes` defaults to 120 and may be overridden only within an allowed 60–180 range.
- `seed` is optional. When supplied, selection is deterministic for the same mock parameters and seed.

### Selection

For English:

- Select 60 questions.
- Weight topics by their highest/average `TopicTrend.RecurrenceRate`.
- Avoid duplicate `ExamReference` questions where possible.
- Shuffle deterministically after weighted topic selection.

For each science subject:

- Select 40 questions.
- Weight topics by `TopicTrend.RecurrenceRate`.
- Prefer topics with stronger recurrence and available question count.
- Avoid duplicate `ExamReference` questions where possible.
- Shuffle deterministically after weighted topic selection.

A weighted topic can provide multiple questions, but no topic may consume the full subject set unless it is the only topic with available questions.

### Mock attempt

Use the existing `Attempt` entity with:

- `AttemptType = utme_mock`
- `SubjectId` set to 0 or a special handling value is prohibited; mock spans subjects, so it requires a separate mock summary rather than a single subject FK.
- `TopicId = null`
- `TotalQuestions = 180`
- `TimeLimitMinutes = 120`
- assigned questions in stable order through `AttemptQuestions`

Subject context for each assigned question remains available through `Question.Topic.Subject`.

### Mock response

```json
{
  "attemptId": 500,
  "totalQuestions": 180,
  "timeLimitMinutes": 120,
  "subjectCounts": [
    { "subjectId": 1, "subjectName": "English", "questionCount": 60 },
    { "subjectId": 2, "subjectName": "Physics", "questionCount": 40 },
    { "subjectId": 3, "subjectName": "Chemistry", "questionCount": 40 },
    { "subjectId": 4, "subjectName": "Biology", "questionCount": 40 }
  ],
  "targetCutoff": 280
}
```

## Projected /400 score

After submission:

- Compute total percentage: `score / totalQuestions × 100`.
- Scale it to `/400`: `Math.Round(totalPercentage × 4, 1)`.
- The result is a projected estimate, not an official JAMB score.
- Store the projected score in `UtmeMockSummary`.
- Store per-subject projected scale: `subjectCorrect / subjectQuestionCount × 400`? This is capped independently for 40/60 subject distribution.
- Per-subject score display should use its JAMB weight: English 60/180 and science 40/180. The subject-weighted contribution is:
  `subjectPercentage × subjectQuestionWeight / 100 × 400`.
- Subject weights are derived from actual JAMB distribution: English 60/180, each science 40/180.

Example: Physics 25/40 = 62.5%; weighted contribution = 62.5 × (40/180) × 4 = 55.6 on /400.

`UTME` projection is therefore:

`sum(subjectCorrect/subjectQuestionCount × 400 × subjectWeight)`, where weights sum to 1.

This is equivalent to direct accuracy scaled for a proportional mock, but subject breakdown remains visible.

### Cutoff comparison

Persist `TargetCutoff` in the mock summary. Return:

- `projectedScore`
- `targetCutoff`
- `gapToCutoff = targetCutoff - projectedScore`
- `cutoffStatus`: `on_track`, `at_risk`, or `below_target`

Use a default cutoff band:

- `projectedScore >= targetCutoff`: `on_track`
- within 20 points: `at_risk`
- more than 20 below: `below_target`

## Exam fatigue

Using submitted answer timing:

- Build ordered answers by cumulative submitted time.
- First 30 minutes use answers completed inside elapsed window 0–30 minutes.
- Final 30 minutes use answers completed in the final elapsed 30-minute window.
- Accuracy is `correctAnswers / timedAnswers × 100`.
- Missing timing answers are excluded; timing diagnostics include `timedAnswerCount`.

Return:

- `first30Accuracy`
- `last30Accuracy`
- `accuracyDrop = first30Accuracy - last30Accuracy`
- `fatigueLevel`: `none`, `mild`, `moderate`, `severe`
- `diagnosis` string

Thresholds:

- accuracy drop < 5: `none`
- 5–10: `mild`
- 10–20: `moderate`
- >20: `severe`

## Mock summary persistence

Entity: `UtmeMockSummary`

- `AttemptId`
- `UserId`
- `TargetCutoff`
- `ProjectedScore`
- `GapToCutoff`
- `CutoffStatus`
- `First30Accuracy`
- `Last30Accuracy`
- `AccuracyDrop`
- `FatigueLevel`
- `CompletedAt`
- `SubjectBreakdownJson` (validated JSON string)

Per-attempt subject breakdown can instead be a separate `UtmeMockSubjectResult` entity if normalized data is preferred. The initial implementation may use JSON for the summary to minimize schema complexity, but only validated schema is accepted.

## Prerequisites

Entity: `TopicPrerequisite`

- `TopicId` — dependent topic
- `PrerequisiteTopicId` — foundation topic
- `Strength` — 1–5 optional weight
- Unique `(TopicId, PrerequisiteTopicId)`
- No self-prerequisite

Admin API:

- `POST /api/v1/admin/topic-prerequisites`
- `DELETE /api/v1/admin/topic-prerequisites/{topicId}/{prerequisiteTopicId}`
- `GET /api/v1/topic-prerequisites/{topicId}`

Diagnostics:

- When a topic is weak (`BestScore < 60`), resolve its linked prerequisite topics.
- Surface prerequisite if prerequisite mastery is below 60.
- Sort by prerequisite strength descending and mastery ascending.
- Return plain advice:
  `You scored 35% on Projectiles; strengthen Vectors first (45% mastery).`

## Structured error taxonomy

Entity: `AttemptAnswerErrorTag`

- `AttemptAnswerId`
- `UserId`
- `Category`
- `TaggedAt`
- Unique `(AttemptAnswerId, UserId)`

Allowed categories:

- `forgot_formula`
- `unit_conversion_arithmetic`
- `misread_question`
- `did_not_understand_concept`

API:

- `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag`
- Request: `{ "category": "unit_conversion_arithmetic" }`
- Replace an existing tag or reject duplicate category calls as idempotent update.
- Only a missed answer owned by the student can be tagged.
- One primary tag per missed answer.

Dashboard result:

- Aggregate lost marks per category across tagged attempts.
- Report #1 mark-loser only when at least 5 missed answers are tagged.
- Return percentage share and plain advice.

## API

- `POST /api/v1/mocks/start`
- `GET /api/v1/mocks/{attemptId}/summary`
- `GET /api/v1/mocks/history?page=1&pageSize=20`
- `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag`
- `GET /api/v1/topic-prerequisites/{topicId}`
- Admin prerequisite add/delete endpoints

## Error behavior

- `MockInsufficientQuestions`
- `InvalidMockSubjectSet`
- `InvalidTargetCutoff`
- `MockTimingUnavailable`
- `InvalidPrerequisiteLink`
- `CannotTagCorrectAnswer`
- `AttemptAnswerNotOwned`
- `InvalidErrorCategory`

## Testing

- Mock assembly tests for exact 60/40/40/40 subject distribution.
- Weighted topic selection tests for recurrence priority and determinism.
- Insufficient-question tests.
- Projected `/400` tests with weighted subject breakdown.
- Cutoff status boundary tests at exact cutoff and 20-point bands.
- Fatigue tests for first/last 30-minute timed accuracy and missing timing fallback.
- Prerequisite tests for weak topic/foundation ranking and cycle prevention.
- Error-tag tests for ownership, missed-only constraint, category validation, and idempotent update.
- Migration tests for mock summary, prerequisite, and error-tag persistence.
- Full suite/build verification.

## Success criteria

1. A full mock contains exactly 180 questions with English 60 and three science subjects 40 each.
2. Topic selection is recurrence-weighted and deterministic with a seed.
3. Mock result exposes weighted projected `/400`, cutoff gap/status, and subject breakdown.
4. Fatigue uses timed answer data and reports first/last 30-minute accuracy.
5. Prerequisites are admin-managed, directed, unique, and exclude cycles/self-links.
6. Diagnostic advice identifies weak prerequisites only when both dependent and foundation mastery are weak.
7. Missed answers accept exactly one valid primary error category and aggregate mark loss after 5 tags.
8. Mock summary persists in PostgreSQL with user/attempt ownership.
9. No correct answer or explanation leaks before mock submission.

## Out of scope

- Official JAMB calibration or IRT score prediction
- AI-generated target course cutoffs
- Automated prerequisite discovery
- Free-text answer taxonomy beyond the 4 fixed categories
- Frontend implementation
