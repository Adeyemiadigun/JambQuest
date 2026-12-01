# JamQuest — Project Specification

## Product
Topic-tagged JAMB UTME CBT practice platform for Nigerian science students (Physics, Chemistry, Biology, English Language).

## Target Audience
Primary: Nigerian secondary school students preparing for JAMB UTME  
Secondary: Tutorial centers and schools (future, out of MVP)

## MVP Scope (In)
- Syllabus tree: Subject → Topic
- Question bank owned in Postgres (Route B), uploaded via JSON admin endpoint with questions assigned directly to topics
- Topic-based practice tests (timed, CBT-style UI on frontend); an attempt may target one topic or cover the whole subject
- Per-topic scoring, diagnostic breakdown, and mastery tracking
- Mastery at 60% threshold per topic
- Study notes for weak topics (< 60%)
- Streak tracking (daily habit)
- User registration/login with JWT + refresh tokens
- Question reporting (flag wrong answer/key)

## MVP Scope (Out)
- Leaderboards / group races
- Payments / monetization
- Teacher dashboard
- B2B bulk licensing
- AI-generated notes at runtime (notes are static/pre-authored)

## Non-Functional Requirements
- Works on low-end phones (PWA frontend, separate repo)
- Backend must be vendor-independent (own the question bank)
- Answer keys never exposed to client
- All timestamps UTC
- Offline-capable shell (frontend concern)

## Data Model (Core)
Subjects, Topics, Questions, QuestionOptions, Users, UserStreaks, Attempts, AttemptAnswers, TopicMasteries, StudyNotes, QuestionReports

## Integration Points
- None at MVP (no external question API, no payment gateway, no email provider yet)