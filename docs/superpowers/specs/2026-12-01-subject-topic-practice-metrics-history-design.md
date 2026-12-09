# Subject/Topic Practice, Metrics, and Attempt History

**Status:** Implemented (Tier 1 — shipped on `main`)
**Scope:** Backend/API in the JamQuest repository; the frontend is maintained elsewhere.

## Goal

Let an authenticated student:

- Start a randomized attempt across a whole subject or within one topic belonging to that subject.
- See how many questions are available in a subject and in each topic, and choose a normal question set or all eligible questions.
- Choose whether previously answered questions can be included.
- View overall, subject-level, and topic-level performance, plus a filterable history of completed attempts.

## Current state

- `StartAttemptCommand` accepts an optional `TopicId`, persists a fixed question set in `AttemptQuestions`, and supports subject-wide (`topicId: null`) and topic-specific attempts.
- Topic question counts appear in `TopicDto`; subject totals are available through `QuestionPoolAvailabilityDto`.
- The start-attempt request DTO uses `topicId` (nullable), replacing the stale `SubtopicId` contract name.
- Dashboard statistics support optional subject/topic filters; the API has both attempt-detail and attempt-history list endpoints.
- A frontend project is present under `frontend/` (Next.js 15 App Router).

## User-visible behavior

### Attempt modes and question selection

- **Subject-wide:** `TopicId` is null. Select questions randomly from the selected subject across its topics.
- **Topic-specific:** `TopicId` is set and must belong to `SubjectId`. Select randomly only from that topic.
- Default sample size is **20**, provided through configuration. A request may choose another positive `QuestionCount`; the selected count is capped at the eligible pool size.
- `AttemptAll` explicitly selects the whole eligible pool. It is mutually exclusive with an explicit `QuestionCount`.
- `IncludePreviouslyAttempted` defaults to `true`. If false, only questions for which the student has not submitted an answer in a completed attempt are eligible.
- An assigned question counts as previously attempted only after an answer for it is submitted in a completed attempt. Abandoned attempts do not consume the unseen pool.
- Availability reports total, previously answered, and unseen question counts. `allQuestionsAnswered` is true only when the pool is non-empty and unseen count is zero. When no unseen questions remain and repeats are disabled, return a clear `NoUnattemptedQuestions` error and do not create an attempt; the client can offer repeat practice. An empty bank is reported as no questions available, not as all questions answered.
- If all questions have already been answered but repeats are enabled, allow practice and return the availability signal for the client to show an informational notice.
- Each attempt stores its selected question IDs and stable order. Delivery and submission use that locked set. Question delivery never returns correct answers or explanations; review may expose them after completion.

### Metrics

- Provide **overall**, **per-subject**, and **per-topic** aggregates.
- Overall metrics include every completed subject-wide and topic-specific attempt.
- Subject aggregates include all completed attempts for that subject, whether the attempt was subject-wide or topic-specific.
- Topic performance includes submitted answers from both dedicated topic attempts and subject-wide attempts. A topic's attempted-attempt count is the number of distinct completed attempts with a submitted answer for that topic.
- Preserve current account-wide streak metrics; subject/topic filters do not change streaks.
- Optional subject/topic filters narrow the subject and topic breakdowns. Require `subjectId` whenever `topicId` is supplied, and validate that the topic belongs to that subject. The response retains an unfiltered overall baseline.

### Attempt history

- Return completed attempts only, newest first, with pagination (default 20 items, maximum 100).
- Support optional subject and topic filters. Require `subjectId` with `topicId` and validate their relationship. A topic filter includes dedicated attempts for that topic and subject-wide attempts whose locked question set included that topic.
- Each list item identifies attempt scope (`subject` or `topic`) and includes the attempt ID, subject/topic identity and names, score, total questions, percentage, start/completion times, and time spent.
- Reuse the existing owner-checked attempt-detail endpoint to review an individual history item. Students can only list and read their own attempts.

## Proposed API contract

All paths below are under `/api/v1` and require authentication.

### Syllabus question totals

`GET /syllabus` continues returning topic question counts and adds a subject-level total question count. Counts are bank totals and are independent of a student's repeat preference.

### Student question-pool availability

`GET /questions/availability?subjectId={id}&topicId={optional-id}`

Example response:

```json
{
  "subjectId": 1,
  "topicId": 12,
  "totalQuestions": 42,
  "previouslyAnsweredQuestions": 18,
  "unseenQuestions": 24,
  "allQuestionsAnswered": false
}
```

When `topicId` is provided, validate it belongs to `subjectId`. The same endpoint without a topic reports the whole subject pool.

### Start an attempt

`POST /attempts/start`

```json
{
  "subjectId": 1,
  "topicId": 12,
  "timeLimitMinutes": 30,
  "questionCount": null,
  "attemptAll": false,
  "includePreviouslyAttempted": true
}
```

`questionCount: null` uses the configured default of 20. When `attemptAll` is true, `questionCount` must be null and all eligible questions are selected. Subject-wide attempts send `topicId: null`. The request property is `topicId`, replacing the stale `SubtopicId` contract name.

Response remains compact (`attemptId`, selected question count, time limit, and scope). The assigned questions are retrieved separately:

`GET /attempts/{attemptId}/questions?page=1&pageSize=50`

This returns the same assigned questions and order on repeat requests, with no answer key or explanation. `pageSize` is capped at 100. Both retrieval and submission verify attempt ownership. Submission rejects question IDs not assigned to the attempt.

If repeats are disabled and the eligible pool is empty, return HTTP 409 with ProblemDetails code `NoUnattemptedQuestions`; do not persist a new attempt.

### Dashboard metrics

`GET /attempts/dashboard?subjectId={optional-id}&topicId={optional-id}`

Return the account-wide streak, an unfiltered overall summary, subject-level summaries, and topic-level summaries. Optional filters narrow the subject/topic breakdowns without changing the overall baseline. Include completed-attempt count and average score for overall/subject summaries; topic summaries also include answered/correct counts, accuracy, and mastery fields. Topic summaries aggregate submitted answers across both attempt modes.

### Attempt history

`GET /attempts/history?subjectId={optional-id}&topicId={optional-id}&page=1&pageSize=20`

Return a paged result with completed-attempt summaries, newest first. If a topic filter is set, validate the topic's subject and include subject-wide attempts with assigned questions for that topic, as well as dedicated topic attempts. Attempt details continue to use `GET /attempts/{attemptId}`.

## Data and migration

- Add an `AttemptQuestion` association between `Attempt` and `Question`, including a stable order index. Enforce uniqueness per `(AttemptId, QuestionId)` and foreign keys to both parent records.
- When starting a new attempt, choose and persist the eligible question set in the same unit of work as the attempt.
- Keep `AttemptAnswer` for submitted answers; do not use unanswered answer rows to represent assignment.
- Backfill `AttemptQuestion` rows for historical attempts from existing `AttemptAnswers`, preserving available historical detail and enabling topic history filtering where answers exist.
- Determine previously answered questions from `AttemptAnswers` joined to completed attempts, deduplicated by question and user.
- Add subject question counts to syllabus output and filtered aggregate/history query support. No change to question-bank ownership or the topic-only hierarchy.

## Validation and authorization

- Require an active subject; validate any topic belongs to that subject.
- Validate positive time limit and positive explicit question count. Reject `AttemptAll` combined with `QuestionCount`.
- Cap an explicit count at the number of eligible questions. An empty eligible pool produces a clear error rather than an empty attempt.
- Apply filters only within the authenticated user's completed attempts for student metrics/history; always enforce owner checks on attempt question delivery and detail.
- Preserve ProblemDetails conventions and cancellation-token propagation.

## Acceptance criteria

1. A student can start a random subject-wide attempt and a random topic-specific attempt under a subject.
2. The selected question set and order remain fixed for that attempt; only assigned question IDs can be submitted.
3. Subject and topic totals are visible; availability distinguishes total, previously answered, and unseen questions.
4. A student can request the configured/default sample, an explicit sample, or all eligible questions in either scope.
5. Repeats are allowed by default; opting out excludes questions answered in prior completed attempts. Abandoned attempts do not count as answered.
6. All-answered states are reported; choosing unseen-only when none remain creates no attempt and returns a user-actionable error.
7. Overall metrics include all completed attempts; subject metrics include both modes; topic metrics include answers from both modes. Streak remains global.
8. Subject/topic filters narrow the breakdowns; topic/subject mismatches are rejected.
9. Completed history is paginated, newest first, filterable by subject/topic, and includes scope labels. Topic-filtered history includes relevant subject-wide attempts.
10. A student cannot read another user's history, assigned questions, or attempt details.
11. Existing historical attempt answers remain available after migration; migration backfill populates historical assignment rows wherever answer records exist.
12. Question delivery does not expose correct answers or explanations; post-attempt detail retains existing review behavior.

## Testing plan

- Unit tests for random pool selection, repeat inclusion/exclusion, count caps, attempt-all behavior, default count, invalid topic/subject pairs, and empty unseen pools.
- Handler/repository tests for stable assigned-question retrieval, assigned-only submission, and ownership checks.
- Metrics tests covering overall, subject, and topic aggregates across both attempt modes, with submitted-answer-only topic contribution and filter behavior.
- History tests for completed-only, newest-first paging, subject/topic filtering (including subject-wide attempts containing topic questions), and owner isolation.
- PostgreSQL integration test for migration/backfill, assignment persistence, and unique/FK constraints.
- Build and full unit test suite; run Postgres integration tests where Docker/Testcontainers is available.

## Out of scope

- Frontend implementation (this repository contains no frontend project).
- Admin/global question-trend analytics; this change targets student practice metrics and history.
- Changes to question-bank content or question-answer/explanation review policy.
