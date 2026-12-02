# JamQuest Frontend — Project Specification

## Product
Web & PWA student client for JamQuest — a topic-tagged JAMB UTME CBT practice, diagnostic mastery, Mistake Bank, and 180-question Exam-Day Mock platform for Nigerian science students (English Language, Physics, Chemistry, Biology).

## Target Audience
- **Primary:** Nigerian secondary school students preparing for JAMB UTME, frequently studying on budget Android smartphones (`360px–412px` viewports, low-brightness LCDs, intermittent 3G/4G networks) as well as desktop browsers.
- **Secondary:** Tutorial centers and schools (future, out of Phase 1).

## Phase 1 Scope (In — Full Student Experience)
- **Public Surfaces:**
  - Editorial Landing Page (`/`) with live-rendered CBT & `/400` diagnostic preview
  - Student Registration (`/register`) & Login (`/login`)
- **Core Practice & Syllabus (Tier 1):**
  - Syllabus explorer (`/syllabus`) — Subject → Topic tree with question counts and `60%` mastery threshold indicators
  - Topic Study Notes reader (`/syllabus/topics/[topicId]`) — summary, key concepts, formulas, worked examples, video walkthroughs, and topic prerequisites
  - Practice Session Configurator (`/practice/new`) — whole-subject or single-topic practice, live pool availability (`total`, `previouslyAnswered`, `unseen`, `allQuestionsAnswered`), unseen-only filter, sample size or `attemptAll`, time limit
  - Unified Timed CBT Exam Engine (`/exam/[attemptId]`) — distraction-free runner with per-question dwell timing, keyboard shortcuts, question navigator, and Cloudinary diagram lightbox
  - Post-Submission Diagnostic Review (`/exam/[attemptId]/review`) — score, `60%` mastery check, `40s` speed-accuracy diagnostics, explanations, question reporting
  - Diagnostic Dashboard (`/dashboard`) — daily streak, overall/subject/topic metrics with subject/topic filters, top study actions, skill-type metrics
  - Paginated Attempt History (`/history`) filterable by subject & topic
- **Mistake Bank & Smart Retakes (Tier 2):**
  - Mistake Bank (`/mistakes`) — `Active` / `Resolved` / `All` tabs, 2-day UTC consecutive-correct transfer progress (`0/2 → 1/2 → 2/2`), relapse counts, priority ordering
  - On-Demand Smart Retake launch from failed attempts (`< 60%`) inside post-submission review (`missed`, `sibling`, `fallback` pool roles)
- **Exam-Day Readiness (Tier 3):**
  - UTME Mock Hub (`/mocks`) — 4-subject mock builder (1 English 60 Qs + 3 Science 40 Qs each = 180 Qs, 60–180 min timer, optional `/400` target cutoff) + paginated mock history
  - Mock Readiness & Fatigue Report — `/400` projected score with mandatory official-score disclaimer, cutoff status (`on_track`, `at_risk`, `below_target`), per-subject weighted breakdown, first-30 vs. last-30 minute fatigue analysis
  - Prerequisite Weak Foundations diagnostics on Dashboard & Topic pages
  - Structured Error Taxonomy tagging (`forgot_formula`, `unit_conversion_arithmetic`, `misread_question`, `did_not_understand_concept`) in post-submit review + `#1 mark-loser` analytics after `>= 5` tagged misses
  - Exam Intelligence (`/analytics`) — subject trends, hot topics, overdue topics, recurring question models
- **Account & PWA:**
  - Settings (`/settings`) — profile, change password, logout all devices, PWA install prompt
  - Offline-capable PWA shell (`manifest.webmanifest` + Serwist service worker)

## Phase 2 Scope (Out of Phase 1)
- Admin Portal (`/admin/*`): question bank JSON import, question lookup & Cloudinary image upload, report triage, topic prerequisite management, study note editor, analytics compute job triggers.
- Payments, monetization, leaderboards, group races, teacher dashboards.

## Non-Functional Requirements
- **Low-End Mobile First:** Fast load (`< 140 KB` first-load JS on `/`), `LCP < 2.2s`, `CLS < 0.05`, `44px+` touch targets, zero WebGL, no `backdrop-blur` on scrolling containers.
- **Accessibility:** WCAG 2.1 AA contrast (`>= 4.5:1` body, `>= 3:1` large text), full keyboard navigation, visible focus rings, `prefers-reduced-motion` compliance, never color-only state indicators.
- **Data Integrity:** Zero answer-key exposure before submit; `sessionStorage` recovery during active exams; accurate UTC date handling.
- **Local Development Port:** Frontend runs on `http://localhost:3000`; backend Docker Compose API runs on `http://localhost:5173`.
