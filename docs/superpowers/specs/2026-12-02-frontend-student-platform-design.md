# JamQuest — Student Frontend Design & Architecture Specification

> **Date:** 2026-12-02  
> **Status:** Draft for Review  
> **Scope:** Full Student Experience in `frontend/` (Next.js App Router). Admin Portal (`/admin/*`) is deferred to Phase 2.  
> **Aesthetic Direction:** Luminous Atelier (`Utilitarian · Luxury Typography · Conceptual Sketch · Ethereal · Aurora`)
>
> **Amendment (2026-12-12):** UTME mocks are no longer fixed at 4 subjects / 180 questions. The `/mocks` hub builds a paper from whatever subjects the bank actually has, scales the clock to the question count (180 → 120 min, 80 → 54 min), and shows an explicit "reduced mock" notice when the set is incomplete; the exam HUD repeats it. See `docs/superpowers/plans/2026-12-12-partial-mocks-and-offline-pwa.md`. The same plan registers the service worker and adds the `/offline` fallback page.

---

## 1. Product Context, Scope & Constraints

### 1.1 Product Summary
JamQuest is a topic-tagged JAMB UTME CBT practice, diagnostic mastery, and 180-question exam-readiness platform for Nigerian science students preparing for Physics, Chemistry, Biology, and English Language.

### 1.2 In Scope (Phase 1 — Student Frontend)
- **Public Marketing & Onboarding:** Editorial Landing Page (`/`), Login (`/login`), Register (`/register`).
- **Authenticated Student Workspace:**
  - Diagnostic Dashboard (`/dashboard`) — streaks, overall/subject/topic metrics, top study actions, weak prerequisite foundations, error taxonomy, and skill-type breakdown.
  - Syllabus & Study Notes Explorer (`/syllabus`, `/syllabus/topics/[topicId]`) — Subject → Topic hierarchy, bank counts, mastery status (`60%` threshold), and structured study notes (`KeyConcepts`, `KeyFormulas`, `WorkedExample`, `VideoUrl`).
  - Practice Session Configurator (`/practice/new`) — subject-wide or topic-specific practice, live pool availability (`total`, `previouslyAnswered`, `unseen`, `allQuestionsAnswered`), unseen-only toggle, sample size / `attemptAll`, time limit.
  - Unified CBT Exam Engine (`/exam/[attemptId]`) — distraction-free timed CBT runner supporting Normal Practice, Tier 2 Smart Retakes, and Tier 3 180-Question 4-Subject UTME Mocks, with per-question dwell timing, keyboard shortcuts, question navigator, and diagram zoom.
  - Post-Submission Diagnostic Review (`/exam/[attemptId]/review`) — score, pass/fail (`60%`), speed-accuracy matrix (`40s` threshold), question-by-question explanations, on-demand Smart Retake trigger, error-category tagging, question flagging/reporting, and UTME Mock `/400` projection + fatigue analysis.
  - Tier 2 Mistake Bank (`/mistakes`) — active/resolved/all queues, 2-day UTC consecutive-correct progress tracking (`0/2 → 1/2 → 2/2`), relapse counters, and priority ordering.
  - Tier 3 UTME Exam-Day Mock Hub (`/mocks`) — 4-subject configurator (1 English + 3 Science), optional target cutoff (`/400`), 60–180 min timer, and paginated mock history.
  - Attempt History (`/history`) — paginated completed attempts filterable by subject and topic.
  - Exam Intelligence & Analytics (`/analytics`) — subject trends, hot topics, overdue topics, and semantic question models.
  - Account & Security Settings (`/settings`) — profile, password change, revoke session / logout all devices, PWA install prompt.

### 1.3 Out of Scope (Phase 1)
- Admin Portal (question bank JSON upload, Cloudinary image management, report triage, topic prerequisite editor, analytics compute jobs) — deferred to Phase 2.
- Payments, leaderboards, teacher dashboards, runtime AI note generation.

### 1.4 Hard Technical & Environmental Constraints
- **Mobile-First Design Priority:** Nigerian secondary school students primarily practice on Android smartphones (`360px–412px` portrait, down to `320px`, low-brightness LCDs, intermittent 3G/4G networks). Every screen, navigation shell, filter drawer, and CBT control is designed **mobile-first** (thumb-zone CTAs, `44px–52px` touch targets, `16px+` inputs, bottom sheets, `safe-area-inset` handling) and progressively enhanced for `md:`/`lg:`/`xl:` desktop viewports.
- **Zero Heavy GPU Effects:** No WebGL shaders, no `backdrop-blur` on scrolling content, no looping decorative animations. Ethereal aurora visuals must be lightweight CSS/SVG or static optimized imagery.
- **PWA Shell:** Offline-capable shell via Service Worker + Web App Manifest; active exam state persisted to `sessionStorage` to survive accidental tab reloads.
- **Port Allocation:** Backend Docker Compose binds to `http://localhost:5173`. The Next.js frontend runs on `http://localhost:3000` to avoid port collisions.
- **Answer Security:** Answer keys and explanations are never requested or exposed prior to attempt submission.
- **UTC Integrity:** All API timestamps are UTC ISO 8601; Mistake Bank 2-day resolution uses UTC dates, so UI copy clearly communicates UTC day boundaries when relevant while formatting local display times cleanly.

---

## 2. Design System & Unslop Visual Direction (`Luminous Atelier`)

### 2.1 The 5-Line Unslop Direction
- **Product:** Topic-tagged JAMB UTME science CBT practice, diagnostic mastery, and 180-question exam-readiness platform for Nigerian secondary school students.
- **Character:** `Measured, lucid, scholarly`
- **World:** An examination hall desk paired with an annotated Physics and Chemistry laboratory dossier — cool porcelain paper, deep ink, hairline coordinate rules, and pale clerestory daylight.
- **Moments:**
  1. **Landing Hero Scene:** A wide, calm atmospheric daylight-aurora scene (generated via `image-gen` MCP) with quiet empty space for the headline, and a live-rendered UTME CBT & `/400` diagnostic preview rising from the bottom edge.
  2. **Exam Readiness & Fatigue Chart:** One focal chart per diagnostic view visualizing `/400` projected score against target cutoff and first-30 vs. last-30 minute accuracy drop.
- **Signature Detail:** **Tactile CBT Keycaps (`A` `B` `C` `D`) + Drafting Threshold Ticks** (hairline `60%` mastery ticks on progress bars and subtle conceptual-sketch SVG underlines on key editorial/study-note terms — used consistently and nowhere else).

### 2.2 Three-Layer Token Architecture (Tailwind CSS v4 `@theme`)

All components consume semantic or component CSS variables — zero raw hex values in TSX.

```css
/* src/app/globals.css */
@import "tailwindcss";

@theme {
  /* === LAYER 1: PRIMITIVES === */
  --color-porcelain-50: #F7F8FA;
  --color-porcelain-100: #EFF2F5;
  --color-porcelain-200: #E2E7EE;
  --color-white: #FFFFFF;

  --color-ink-950: #0D1117;
  --color-ink-700: #475467;
  --color-ink-500: #667085;

  --color-teal-700: #0F766E;
  --color-teal-800: #115E59;
  --color-teal-900: #134E4A;
  --color-teal-50: #F0FDFA;

  --color-emerald-700: #15803D;
  --color-emerald-50: #F0FDF4;
  --color-amber-700: #B45309;
  --color-amber-50: #FFFBEB;
  --color-crimson-700: #B91C1C;
  --color-crimson-50: #FEF2F2;

  /* === LAYER 2: SEMANTIC TOKENS === */
  --color-surface-canvas: var(--color-porcelain-50);
  --color-surface-elevated: var(--color-white);
  --color-surface-subtle: var(--color-porcelain-100);
  --color-surface-active: var(--color-porcelain-200);

  --color-text-primary: var(--color-ink-950);
  --color-text-secondary: var(--color-ink-700);
  --color-text-muted: var(--color-ink-500);

  --color-accent: var(--color-teal-700);
  --color-accent-hover: var(--color-teal-800);
  --color-accent-active: var(--color-teal-900);
  --color-accent-ink: var(--color-teal-800);
  --color-accent-tint: var(--color-teal-50);

  --color-status-pass: var(--color-emerald-700);
  --color-status-pass-bg: var(--color-emerald-50);
  --color-status-warn: var(--color-amber-700);
  --color-status-warn-bg: var(--color-amber-50);
  --color-status-fail: var(--color-crimson-700);
  --color-status-fail-bg: var(--color-crimson-50);

  --color-border-hairline: rgba(13, 17, 23, 0.08);
  --color-border-strong: rgba(13, 17, 23, 0.16);
  --color-focus-ring: rgba(15, 118, 110, 0.35);

  /* === LAYER 3: COMPONENT TOKENS === */
  --radius-shell: 1rem;        /* 16px outer double-bezel shell */
  --radius-core: 0.625rem;     /* 10px inner core (16px - 6px padding) */
  --radius-control: 0.5rem;    /* 8px buttons, inputs, tabs */
  --radius-keycap: 0.375rem;   /* 6px CBT option keycaps */

  --shadow-subtle: 0 1px 2px rgba(13, 17, 23, 0.04);
  --shadow-floating: 0 8px 24px rgba(13, 17, 23, 0.06);

  /* === TYPOGRAPHY === */
  --font-display: var(--font-cormorant), Georgia, serif;
  --font-sans: var(--font-jakarta), system-ui, sans-serif;
  --font-mono: var(--font-jetbrains), ui-monospace, monospace;

  /* === MOTION === */
  --ease-atelier: cubic-bezier(0.22, 1, 0.36, 1);
  --duration-fast: 150ms;
  --duration-base: 240ms;
  --duration-enter: 420ms;
}
```

### 2.3 Contrast & Accessibility Verification
- `--text-primary` (`#0D1117`) on `--surface-elevated` (`#FFFFFF`): **18.8:1** (AAA).
- `--text-secondary` (`#475467`) on `#FFFFFF`: **7.5:1** (AAA); on `#F7F8FA`: **7.1:1** (AAA).
- `--text-muted` (`#667085`) on `#FFFFFF`: **4.8:1** (AA).
- White text on `--accent` (`#0F766E`): **5.4:1** (AA).
- `--accent-ink` (`#115E59`) on `#FFFFFF`: **7.6:1** (AAA).

### 2.4 Ethereal Aurora & Conceptual Sketch Boundaries
- **Where Aurora IS used:**
  1. Landing Hero backdrop (`min-h-[100dvh]`) — generated wide daylight-aurora atmospheric scene or pale CSS radial mist (`rgba(15, 118, 110, 0.08)` + `rgba(56, 189, 248, 0.06)`) fading seamlessly into `#F7F8FA`.
  2. Post-submission milestone banner (passed attempt or UTME Mock `/400` header) — subtle `<= 8%` opacity top edge wash.
- **Where Aurora is FORBIDDEN:** Active CBT exam screen, form inputs, tables, sidebar chrome, stat cards, and buttons.
- **Where Conceptual Sketch IS used:**
  1. Hairline drafting-grid coordinate ticks (`rgba(13, 17, 23, 0.05)`) in the landing hero margin and study note worked-example blocks.
  2. Signature hand-drawn SVG underline (`stroke="#0F766E"`, `stroke-width="1.5"`) under at most one key phrase in the landing hero and key formula callouts in Study Notes.
  3. Hairline `60%` mastery threshold tick mark on topic mastery progress bars.

### 2.5 Typography Rules (`next/font`)
- **Display (`Cormorant Garamond`, weights `400`, `500`, `600`):** Hero H1 (`text-4xl md:text-6xl leading-[1.08] tracking-[-0.02em]`), major editorial section titles (`text-3xl md:text-4xl`), and `/400` projected score display. Never weight `700+`.
- **Interface & Exam Copy (`Plus Jakarta Sans`, weights `400`, `500`, `600`):** All navigation, labels, question stems (`text-base md:text-[17px] leading-[1.65] max-w-[68ch]`), and explanations. **Sentence case everywhere** — zero uppercase wide-tracked eyebrow labels, zero negative letter spacing on body/small text, zero italic emphasis on UI labels.
- **Data & Timers (`JetBrains Mono`, weights `400`, `500`):** Always paired with `font-variant-numeric: tabular-nums`. Used for CBT countdowns (`01:59:42`), per-question dwell timer (`00:34`), `1–180` navigator tiles, scores (`284 / 400`), and formula blocks.

### 2.6 Icons, Radii, Motion & Copy Guardrails (Unslop Compliance)
- **Icons:** `@phosphor-icons/react` exclusively (`size={18}` for nav/buttons, `size={16}` for inline meta, `weight="regular"`). Icons inherit their text role color; zero standalone colored icon tiles; **zero emojis anywhere**.
- **Double-Bezel Nested Containers:** Major panels (hero preview frame, CBT question sheet, diagnostic focus card) use an outer shell (`rounded-[16px] p-1.5 bg-[var(--color-surface-subtle)] border border-[var(--color-border-hairline)]`) wrapping an inner core (`rounded-[10px] bg-[var(--color-surface-elevated)] border border-[var(--color-border-hairline)]`).
- **Motion:** `motion/react` with `--ease-atelier` (`[0.22, 1, 0.36, 1]`). Animate only `transform` and `opacity` — never `transition-all`, `width`, `height`, `top`, `left`, or `blur` on scroll. Single calm entrance on page load; zero `animate-pulse` on non-loading chrome; `useReducedMotion()` respected everywhere.
- **Copy:** Plain, active, specific to Nigerian UTME science students. No exclamation marks, no trailing periods on headings/buttons/short labels, no `"Welcome back!"` greetings (use factual context like `"Study overview"` or `"Physics · Mechanics"`), no invented marketing stats (`"10,000+ students"` is banned).

### 2.7 MCP & Component Registry Strategy
- **`shadcn` MCP:** Primary accessible primitives (Dialog, Sheet, Select, Tabs, Switch, Tooltip, Popover, Accordion, Progress, Table, Form).
- **`kokonutui` & `watermelon` MCPs:** Used selectively for polished interactive primitives (e.g., command/filter bars, segmented controls, smooth number transitions, empty-state layouts). Every imported block must be stripped of default glows, purple gradients, and `lucide-react` icons (swapped to `@phosphor-icons/react` and bound strictly to our `@theme` tokens).
- **`image-gen` MCP:** Used to generate the single wide **Landing Hero Atmospheric Scene** (porcelain daylight + faint glacial aurora light over an architectural drafting desk, left/top calm space for copy, zero text in image).
- **`playwright` MCP:** Used during verification to capture screenshots at `320px`, `768px`, `1024px`, `1440px` and run keyboard/a11y checks.

---

## 3. Information Architecture & Complete Route Map

### 3.1 Route Groups (Next.js App Router)

| Route Group | Path | Auth | Layout Shell | Purpose |
|---|---|---|---|---|
| `(public)` | `/` | Public | Quiet top nav + editorial flow | Product thesis, live CBT & `/400` preview, how JamQuest works, syllabus coverage, CTA |
| `(public)` | `/login` | Public (redirects to `/dashboard` if authed) | Centered split/minimal card | Email/password login |
| `(public)` | `/register` | Public (redirects to `/dashboard` if authed) | Centered split/minimal card | Account creation (8–72 char password) |
| `(app)` | `/dashboard` | Protected | App Shell (248px sidebar + mobile bottom bar) | Streak, filtered metrics, top study actions, weak foundations, error taxonomy, skill metrics |
| `(app)` | `/syllabus` | Protected | App Shell | Subject → Topic tree, mastery bars with `60%` tick, quick practice launch, notes access |
| `(app)` | `/syllabus/topics/[topicId]` | Protected | App Shell | Topic Study Note reader (`Content`, `KeyConcepts`, `KeyFormulas`, `WorkedExample`, `VideoUrl`) + topic prerequisites + "Practice this topic" CTA |
| `(app)` | `/practice/new` | Protected | App Shell | Practice configurator with live pool availability & repeat controls |
| `(app)` | `/mocks` | Protected | App Shell | UTME 180-Q Mock configurator (1 English + 3 Science) + Mock history |
| `(app)` | `/mistakes` | Protected | App Shell | Tier 2 Mistake Bank (Active / Resolved / All) with 2-day UTC progress indicators |
| `(app)` | `/history` | Protected | App Shell | Paginated attempt history filterable by Subject & Topic |
| `(app)` | `/analytics` | Protected | App Shell | Subject trends, hot topics, overdue topics, recurring question models |
| `(app)` | `/settings` | Protected | App Shell | Account profile, change password, logout all devices, PWA install |
| `(exam)` | `/exam/[attemptId]` | Protected | Full-screen distraction-free CBT shell | Timed exam runner for Practice, Smart Retake, and 180-Q UTME Mock |
| `(exam)` | `/exam/[attemptId]/review` | Protected | Focused review shell with back-to-app header | Post-submission diagnostics, explanations, error tagging, Smart Retake CTA, Mock `/400` & fatigue report |

### 3.2 Navigation Structure (`(app)` Shell)
- **Desktop Sidebar (`248px` fixed, `border-r border-[var(--color-border-hairline)]`, `bg-[var(--color-surface-elevated)]`):**
  - Brand wordmark (`JamQuest` in `Cormorant Garamond`, simple geometric square-tick mark — no gradient tile)
  - Primary group (`36px` row height, `4px` gap, `18px` fixed icon column):
    - `Overview` (`/dashboard`)
    - `Syllabus` (`/syllabus`)
    - `Practice` (`/practice/new`)
    - `UTME Mock` (`/mocks`)
    - `Mistake bank` (`/mistakes`) — quiet mono count badge (`activeCount`)
  - Secondary group (`24px` top spacing):
    - `History` (`/history`)
    - `Exam trends` (`/analytics`)
    - `Settings` (`/settings`)
  - Footer: Active streak indicator (tabular mono days) + compact user email + Sign out action.
- **Mobile Bottom Bar (`< 768px`, fixed bottom, `56px` height, safe-area inset):**
  - 5 core tabs: `Overview`, `Practice`, `Mock`, `Mistakes`, `More` (opens sheet with Syllabus, History, Exam trends, Settings).

---

## 4. Screen-by-Screen UX Specifications

### 4.1 Landing Page (`/`)
- **Navbar (`68px` max height, single line on desktop):** `JamQuest` wordmark left; quiet links (`How it works`, `UTME Mock`, `Subjects`); right: quiet `Sign in` text link + one primary button `Start practicing` (`rounded-[8px]`, `#0F766E`).
- **Hero (`min-h-[100dvh]`, `pt-20` max):**
  - Full-bleed calm daylight-aurora background scene (generated via `image-gen` MCP) fading smoothly into `#F7F8FA`.
  - Left-aligned thesis headline in `Cormorant Garamond` (max 2 lines, e.g., `"Master JAMB UTME by topic, timing, and recall"`) with signature conceptual-sketch underline on one key phrase; 1-sentence subtext (`<= 20 words`); one primary CTA (`Start practicing`) + one secondary CTA (`Sign in`). Zero stacked taglines, trust strips, or bullet lists in the hero.
  - Rising from the bottom edge of the hero: a **real code-rendered product preview** inside a double-bezel frame showing an authentic Physics CBT question with `A/B/C/D` keycaps, live `00:34` dwell timer, and a `/400` projected score readout.
- **Below the Fold (4 distinct layout families — no layout repetition):**
  1. **Editorial Split:** Topic-tagged diagnostics & `60%` mastery threshold + prerequisite weak-foundation callout (example: `"Scored 35% on Projectiles; strengthen Vectors first"`).
  2. **Asymmetric Feature Grid (3 cells, varied widths):** (a) Tier 2 Mistake Bank 2-day UTC transfer rule (`0/2 → 1/2 → 2/2`), (b) Smart Retake (`missed` + `sibling` + `fallback` role badges), (c) Speed-Accuracy `40s` quadrant breakdown.
  3. **Full-Width Exam-Day Readiness Band:** 180-question UTME Mock anatomy (`60 English + 40 × 3 Science`), `/400` cutoff comparison, and First-30 vs. Last-30 minute fatigue chart preview.
  4. **Compact Closing Band + Footer:** Single focused CTA (`Start practicing` — identical label to hero CTA per CTA consistency rule) and clean minimal footer.

### 4.2 Auth Screens (`/login`, `/register`)
- Calm porcelain canvas with a centered double-bezel card (`max-w-[420px]`).
- Labels strictly above inputs (`gap-2`), no placeholder-as-label, inline field validation errors parsed from RFC 7807 `ValidationProblemDetails.errors`, password visibility toggle, and `429` rate-limit countdown banner if triggered.
- Register enforces backend rules client-side before submit: valid email (`<= 255` chars), password `8–72` chars.

### 4.3 Student Dashboard (`/dashboard`)
- **Header:** Page title `"Study overview"` (no greeting) + compact `Subject` and `Topic` filter dropdowns (URL-synced via `?subjectId=&topicId=`; selecting a topic requires a subject, matching backend validation) + primary CTA `New practice`.
- **Top Stat Row (4 equal-height compact stat cards, numbers only — no mini sparklines):**
  - `Current streak` (e.g., `6 days`, subtext `Longest: 14 days`)
  - `Completed attempts` (tabular count)
  - `Average score` (e.g., `68.4%`)
  - `Active mistakes` (from `/mistakes/count`, subtext `X resolved`)
- **Primary Visual Row (Asymmetric 8-col / 4-col split on desktop, stacked on mobile):**
  - **Left (8 cols) — Focal Chart:** Subject & Topic Mastery Overview (horizontal bar comparison by subject or filtered topics with a clear hairline **`60%` mastery threshold reference line** and `#0F766E` accent on mastered topics vs neutral slate on below-threshold topics).
  - **Right (4 cols) — Top Study Actions (`topStudyActions`):** Ranked list (top 3–5) showing topic name, mastery %, recurrence rate, teacher advice, and one-click `Practice` link pre-filling `/practice/new?subjectId=...&topicId=...`.
- **Diagnostic Intelligence Row (2-col split on desktop, stacked on mobile):**
  - **Weak Foundations (`weakFoundations`):** Displays prerequisite advice cards (e.g., `"You scored 35% on Projectiles; strengthen Vectors first (45% mastery)"`) with direct link to study notes or prerequisite practice.
  - **Error Taxonomy (`errorTaxonomy`) & Skill Metrics (`questionTypeMetrics`):**
    - If `hasSufficientData === true` (`>= 5` tagged misses): ranked horizontal share list highlighting `#1 mark-loser` category + advice.
    - If `hasSufficientData === false`: quiet progress indicator (`"Tag 5 missed answers in review to unlock mark-loss patterns (X / 5)"`).
    - Compact skill accuracy strip (`Theory`, `Numbers`, `Diagram`) with `practiceAction`.

### 4.4 Syllabus & Study Notes (`/syllabus`, `/syllabus/topics/[topicId]`)
- **Syllabus Page:** Subject tabs (`English`, `Physics`, `Chemistry`, `Biology`) showing subject total questions (`SubjectDto.questionCount`). Beneath: clean scannable topic list (not dense card soup) with each row showing: Topic name, question count (`tabular-nums`), mastery bar with `60%` tick (hydrated from dashboard masteries), `Notes` link, and `Practice` button.
- **Study Note Reader (`/syllabus/topics/[topicId]`):** Editorial long-form typography (`max-w-[68ch]`) structured into clear sections:
  - `Concept summary` (`content`)
  - `Key concepts` (`keyConcepts`)
  - `Key formulas` (`keyFormulas` — rendered in `JetBrains Mono` drafting-ruled box)
  - `Worked example` (`workedExample`)
  - `Video walkthrough` (external link card if `videoUrl` present)
  - `Prerequisites` (`GET /topic-prerequisites/{topicId}` — links to foundation topics)
  - Sticky bottom/header action: `Practice this topic`.
  - Graceful `404` empty state when a topic has no authored study note yet (`"No study note published for this topic yet. You can still practice questions directly."`).

### 4.5 Practice Configurator (`/practice/new`)
- Pre-populates `subjectId` and `topicId` from query params if linked from Syllabus/Dashboard.
- **Controls:**
  1. Subject selector (required)
  2. Scope toggle: `Whole subject` (`topicId: null`) vs. `Single topic` (dropdown filtered to selected subject)
  3. **Live Pool Availability Panel** (fetches `GET /api/v1/questions/availability?subjectId=&topicId=` on every scope change):
     - Displays `Total`, `Unseen`, and `Previously answered` counts in tabular mono.
     - If `allQuestionsAnswered === true`: shows an informational notice (`"You have answered all available questions in this pool. Enable repeats to practice again."`).
  4. `Include previously attempted questions` switch (default `true`).
  5. Question count selector: `Default (20)`, `10`, `30`, `50`, custom input, or `Attempt all eligible` (`attemptAll: true`, mutually exclusive with `questionCount`).
  6. Time limit selector (`15m`, `30m`, `45m`, `60m`, or custom).
- **Conflict Recovery (`409 NoUnattemptedQuestions`):** Inline actionable banner offering one-click `"Switch to include repeats and start"`.

### 4.6 UTME Mock Hub (`/mocks`)
- **New 180-Question Mock Card:**
  - Subject selector enforcing exact backend rules: **English** locked/required (60 Qs) + **3 Science subjects** selectable (40 Qs each). Shows live readiness check (`180 / 180 questions configured`).
  - Optional `Target cutoff` input (`0–400`, e.g., `280`).
  - `Time limit` slider/selector (`60–180` mins, default `120`).
  - Clear note on exam conditions (2-hour continuous timer, fatigue tracking on first/last 30 mins).
  - Handles `409 MockInsufficientQuestions` with a clear message naming why the bank cannot assemble 180 questions yet.
- **Mock History Table/List (`GET /api/v1/mocks/history`):**
  - Paginated list showing date, projected score (`/400`), target cutoff & status badge (`On track`, `At risk`, `Below target`), fatigue level (`None`, `Mild`, `Moderate`, `Severe`), and `View report` link (`/exam/[attemptId]/review?type=mock`).

### 4.7 Mistake Bank (`/mistakes`)
- **Summary Strip (`GET /api/v1/mistakes/count`):** Active count, Resolved count, Relapsed count.
- **Tabs:** `Active` (default), `Resolved`, `All` (synced to URL `?status=active&page=1`).
- **Mistake Row Architecture:**
  - Question stem preview (never exposes correct option or explanation), topic tag, `Times missed`, `Relapse count` (if `> 0`), and `Last missed` relative time.
  - **2-Day UTC Transfer Progress Indicator:** Two crisp segments (`Day 1`, `Day 2`) showing `consecutiveCorrect` (`0/2`, `1/2`, or `2/2 Resolved`). Tooltip explains: *"Answer this question or a linked sibling correctly on two separate UTC days to resolve."*
  - Quick CTA: `Practice topic` (navigates to `/practice/new?topicId=...`).

### 4.8 Attempt History (`/history`) & Exam Intelligence (`/analytics`)
- **History (`/history`):** Subject & Topic filters, paginated list (`GET /api/v1/attempts/history`) showing scope badge (`Subject` / `Topic`), score (`16/20 · 80%`), time spent, completed date, and `Review` button → `/exam/[attemptId]/review`.
- **Analytics (`/analytics`):** Subject selector fetching:
  - `Hot topics` (`/analytics/subjects/{id}/hot-topics`) — ranked list with recurrence rate and last year seen.
  - `Overdue topics` (`/analytics/subjects/{id}/overdue-topics`) — topics overdue by `yearsSinceLastAppearance`.
  - `Yearly topic trends` (`/analytics/subjects/{id}/trends`) — selectable topic trend line chart.
  - `Question models` (`/analytics/subjects/{id}/question-models`) — paginated recurring exam templates showing `totalOccurrences`, `firstYearSeen–lastYearSeen`, `avgYearsBetween`, and `difficultyProfile`.

---

## 5. CBT Exam Engine Technical Specification (`/exam/[attemptId]`)

The CBT Exam Engine is the centerpiece of JamQuest. It is designed for **zero distraction, keyboard speed on desktop, thumb ergonomics on low-end Android phones, and rock-solid timing accuracy**.

### 5.1 Unified Engine for All 3 Attempt Types
`/exam/[attemptId]` handles:
1. **Normal Practice** (created via `POST /attempts/start`)
2. **Smart Retake** (created via `POST /attempts/smart-retake` — preserves item role badges `missed` / `sibling` / `fallback` in session metadata if desired as subtle post-submit info, never leaking answers)
3. **180-Question UTME Mock** (created via `POST /mocks/start` — groups the 180 questions by `subjectCounts` in the top subject-switcher bar: `English (60)`, `Physics (40)`, `Chemistry (40)`, `Biology (40)`)

### 5.2 Paginated Question Hydration
Because `GET /api/v1/attempts/{attemptId}/questions` caps `pageSize` at `100`:
- On mount, fetch `page=1&pageSize=100`.
- If `totalPages > 1` (e.g., 180-question UTME mock → 2 pages), immediately fetch remaining pages in parallel (`Promise.all`) and merge into a single ordered `questions[]` array.
- Cache the hydrated `QuestionDto[]` (including `Options`) in `sessionStorage` under `jamquest:exam:{attemptId}:questions` so:
  - Accidental browser refreshes resume instantaneously without losing selections or elapsed time.
  - Post-submission review (`/exam/[attemptId]/review`) has full option letters and option text to pair with `QuestionResult.SelectedOptionId` and `QuestionResult.CorrectOptionId`.

### 5.3 Per-Question Dwell Timer Engine (`TimeTakenSeconds`)
Both **Tier 1 Speed-Accuracy (`40s` threshold)** and **Tier 3 Exam Fatigue (first/last 30 mins)** depend on accurate `timeTakenSeconds` per question:
- Store `dwellSecondsByQuestionId: Record<number, number>` and `activeQuestionEnteredAtMs: number | null` in Zustand (`useExamStore`).
- Whenever the student navigates from Question A to Question B:
  1. Compute `deltaSec = Math.max(0, Math.round((Date.now() - activeQuestionEnteredAtMs) / 1000))`.
  2. Add `deltaSec` to `dwellSecondsByQuestionId[questionA.id]`.
  3. Set `activeQuestionEnteredAtMs = Date.now()` for Question B.
- Listen to `document.addEventListener('visibilitychange', ...)`:
  - On `hidden`: flush elapsed time for the active question and set `activeQuestionEnteredAtMs = null` (prevents inflated dwell times if the student receives a phone call or switches apps).
  - On `visible`: resume `activeQuestionEnteredAtMs = Date.now()`.
- Right before `POST /api/v1/attempts/{attemptId}/submit`: flush the currently viewed question's elapsed time, then map every assigned question to `{ questionId, selectedOptionId: answers[q.id] ?? null, timeTakenSeconds: dwellSecondsByQuestionId[q.id] ?? 0 }`.

### 5.4 Countdown Timer & Submission Guardrails
- Global countdown initialized from `timeLimitMinutes * 60` (persisted with `startedAtClientMs` in `sessionStorage` so reload doesn't reset the clock).
- Visual states: Neutral mono (`> 10m`), Amber (`<= 10m`), Crimson (`<= 2m`, subtle border highlight — no frantic flashing).
- Clicking `Submit exam` opens a confirmation dialog showing: `Answered count`, `Unanswered count`, `Flagged count`.
- When timer reaches `00:00:00`, auto-submit triggers immediately with an informational toast (`"Time elapsed — submitting your answers"`).
- `beforeunload` warning active while an attempt is in progress and unsubmitted.

### 5.5 CBT Screen Layout & Ergonomics
- **Top Chrome (`56px` fixed, `bg-[var(--color-surface-elevated)]`, hairline bottom border):**
  - Left: Attempt title / Subject tabs (for 180-Q Mock) + `Q 14 / 40` (`tabular-nums`).
  - Center: Global countdown clock (`JetBrains Mono`) + subtle per-question dwell counter.
  - Right: `Grid` toggle button (mobile drawer / desktop side panel) + `Submit` button.
- **Main Stage (`max-w-[820px]` centered on porcelain canvas):**
  - Question metadata strip: `Topic` / `Year` / `ExamReference` + `Flag for review` button (`F`).
  - Question stem (`17px` Plus Jakarta Sans, `leading-[1.65]`).
  - **Diagram Block** (if `imageUrl` or `hasDiagram`): Clean framed Cloudinary image with click-to-zoom lightbox; if image fails to load on slow mobile data, renders `diagramDescription` in a drafting-ruled fallback box with a `Retry image` button.
  - **Option List (`A` `B` `C` `D`):** Full-width clickable rows (`min-h-[52px]` for comfortable thumb taps), left **tactile keycap** (`28×28px`, `rounded-[6px]`, mono letter), option text right. Selected state uses `--accent-tint` background + `1.5px solid --accent` border + solid `--accent` keycap.
- **Bottom Action Bar (sticky bottom):** `Previous (P)`, `Clear choice`, `Next (N)` — easy one-handed thumb reach on mobile.
- **Question Navigator (Desktop right drawer `280px` / Mobile bottom sheet):**
  - Compact `tabular-nums` grid (`1..N`) with 4 distinct accessible states (shape + border + fill, not color-only): Unanswered (neutral outline), Answered (solid `--accent`), Flagged (amber corner dot), Current (dark ink ring).
- **Keyboard Shortcuts (Desktop):** `A`/`B`/`C`/`D` select option, `N` or `ArrowRight` next, `P` or `ArrowLeft` previous, `F` toggle flag, `G` toggle navigator grid. Shortcut hints shown as tiny muted keycaps on desktop, hidden on touch devices.

### 5.6 Post-Submission Diagnostic Review (`/exam/[attemptId]/review`)
- **Data Hydration:** Reads `SubmitAttemptResponse` directly from navigation/session cache right after submission, or fetches `GET /api/v1/attempts/{attemptId}` (and `GET /api/v1/mocks/{attemptId}/summary` if a mock) when revisiting from History.
- **Header Summary:**
  - For Normal/Smart Retake: Score (`14 / 20`), Percentage (`70%`), Pass/Fail status (`60%` threshold), Mistake Bank delta (`+3 new`, `2 updated`, `1 resolved`).
  - **Smart Retake Callout** (shown when `recommendSmartRetake === true`): Clear banner explaining failed threshold (`< 60%`) with one-click `Launch Smart Retake` button calling `POST /api/v1/attempts/smart-retake` and routing straight into `/exam/{newAttemptId}`.
  - **UTME Mock Summary Block** (when `mockSummary` exists):
    - Large `Cormorant Garamond` projected score (`284 / 400`) + mandatory disclaimer (`"Projected score is an estimate from mock performance, not an official JAMB UTME score."`).
    - Target cutoff gap & status badge (`On track` / `At risk` / `Below target`).
    - Per-subject breakdown table (English 60, 3 Sciences 40 each — raw score, %, weighted `/400` contribution).
    - **Exam Fatigue Chart:** Visual comparison of `First 30 min accuracy` vs. `Last 30 min accuracy`, `accuracyDrop`, `fatigueLevel`, and plain `diagnosis` string.
- **Timing Diagnostics Strip:** Displays `timingDiagnostics` (`fast_right`, `slow_right`, `fast_wrong`, `slow_wrong` counts and advice).
- **Question-by-Question Review List:**
  - Filter pills: `All`, `Incorrect`, `Correct`, `Slow (> 40s)`.
  - Each item displays: Question text, your selected option vs. correct option (using cached `QuestionOptionDto[]` when available), `Explanation`, `TimeTakenSeconds` + `SpeedAccuracyDiagnosis` + `PracticeAction`.
  - **For Incorrect Answers — Error Taxonomy Tagger:** 4 crisp pill buttons (`Forgot formula`, `Unit / arithmetic`, `Misread question`, `Concept gap`) calling `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag` with optimistic UI update.
  - **Report Question Button:** Opens modal with `Reason` select + optional `Description` calling `POST /api/v1/reports/questions/{questionId}`.

---

## 6. Verified Backend API Contract & Data Layer

> **Source of Truth:** Verified directly against `src/JamQuest.API/Controllers/*.cs` and `src/JamQuest.Application/DTOs/*.cs`. Where `API_ALL_ENDPOINTS.md` differed in route paths, the compiled C# controller routes below take precedence.

### 6.1 Complete Student Endpoint Matrix

| Domain | Method | Verified Route | Request | Response DTO |
|---|---|---|---|---|
| **Auth** | `POST` | `/api/v1/auth/register` | `{ email, password }` | `AuthResponse` (`201`) |
| **Auth** | `POST` | `/api/v1/auth/login` | `{ email, password }` | `AuthResponse` (`200`) |
| **Auth** | `POST` | `/api/v1/auth/refresh` | `{ refreshToken }` | `AuthResponse` (`200`) |
| **Auth** | `POST` | `/api/v1/auth/revoke` | `{ refreshToken }` | `204 No Content` |
| **Auth** | `GET` | `/api/v1/auth/me` | — | `UserProfileDto` |
| **Auth** | `POST` | `/api/v1/auth/change-password` | `{ currentPassword, newPassword }` | `204 No Content` |
| **Auth** | `POST` | `/api/v1/auth/logout-all` | — | `204 No Content` |
| **Syllabus** | `GET` | `/api/v1/syllabus` | — | `SubjectDto[]` |
| **Questions** | `GET` | `/api/v1/questions/availability` | `?subjectId=&topicId=` | `QuestionPoolAvailabilityDto` |
| **Questions** | `GET` | `/api/v1/questions/topic/{topicId}` | `?page=1&pageSize=50` | `PagedResult<QuestionDto>` |
| **Attempts** | `POST` | `/api/v1/attempts/start` | `StartAttemptRequest` | `StartAttemptResponse` (`201`) |
| **Attempts** | `GET` | `/api/v1/attempts/{attemptId}/questions` | `?page=1&pageSize=100` | `PagedResult<QuestionDto>` |
| **Attempts** | `POST` | `/api/v1/attempts/{attemptId}/submit` | `SubmitAnswer[]` | `SubmitAttemptResponse` (`200`) |
| **Attempts** | `GET` | `/api/v1/attempts/{attemptId}` | — | `AttemptDetail` |
| **Attempts** | `POST` | `/api/v1/attempts/smart-retake` | `CreateSmartRetakeRequest` | `SmartRetakeResponse` (`201`) |
| **Attempts** | `POST` | `/api/v1/attempts/{attemptId}/answers/{questionId}/error-tag` | `{ category }` | `AnswerErrorTagDto` (`200`) |
| **Attempts** | `GET` | `/api/v1/attempts/history` | `?subjectId=&topicId=&page=1&pageSize=20` | `PagedResult<AttemptHistoryItemDto>` |
| **Attempts** | `GET` | `/api/v1/attempts/dashboard` | `?subjectId=&topicId=` | `DashboardDto` |
| **Mistakes** | `GET` | `/api/v1/mistakes` | `?status=active&page=1&pageSize=20` | `PagedResult<MistakeBankItemDto>` |
| **Mistakes** | `GET` | `/api/v1/mistakes/count` | — | `MistakeBankCountsDto` |
| **Mocks** | `POST` | `/api/v1/mocks/start` | `StartUtmeMockRequest` | `StartUtmeMockResponse` (`201`) |
| **Mocks** | `GET` | `/api/v1/mocks/{attemptId}/summary` | — | `UtmeMockSummaryDto` |
| **Mocks** | `GET` | `/api/v1/mocks/history` | `?page=1&pageSize=20` | `PagedResult<UtmeMockSummaryDto>` |
| **Study Notes** | `GET` | `/api/v1/study-notes/topic/{topicId}` | — | `StudyNoteDto` |
| **Prerequisites** | `GET` | `/api/v1/topic-prerequisites/weak-foundations` | — | `WeakFoundationDto[]` |
| **Prerequisites** | `GET` | `/api/v1/topic-prerequisites/{topicId}` | — | `TopicPrerequisiteDto[]` |
| **Analytics** | `GET` | `/api/v1/analytics/error-taxonomy` | — | `ErrorTaxonomyDto` |
| **Analytics** | `GET` | `/api/v1/analytics/subjects/{subjectId}/trends` | — | `TopicTrendDto[]` |
| **Analytics** | `GET` | `/api/v1/analytics/subjects/{subjectId}/hot-topics` | `?limit=10` | `HotTopicDto[]` |
| **Analytics** | `GET` | `/api/v1/analytics/subjects/{subjectId}/overdue-topics` | `?limit=10` | `OverdueTopicDto[]` |
| **Analytics** | `GET` | `/api/v1/analytics/subjects/{subjectId}/question-models` | `?page=1&pageSize=20` | `PagedResult<QuestionModelDto>` |
| **Reports** | `POST` | `/api/v1/reports/questions/{questionId}` | `{ reason, description? }` | `204 No Content` |

### 6.2 HTTP Client, Silent Refresh Mutex & Error Handling
- **Base URL:** `process.env.NEXT_PUBLIC_API_BASE_URL` (default `http://localhost:5173` in `.env.local`).
- **Headers:** `Content-Type: application/json`, `Accept: application/json`, `Authorization: Bearer <accessToken>`, and `X-Correlation-ID: <crypto.randomUUID()>` on every request.
- **RFC 7807 `ProblemDetails` Parser:** Normalizes all `4xx`/`5xx` responses into a typed `ApiError` class containing `status`, `title`, `detail`, `type`, `traceId`, `fieldErrors` (`Record<string, string[]>`), and `retryAfterSeconds` (for `429`).
- **Single-Flight Refresh Mutex:**
  - Access tokens expire every **15 minutes**; refresh tokens rotate on every use (**7 days**).
  - If a request returns `401` (and is not `/auth/login`, `/auth/register`, or `/auth/refresh`), acquire a shared `refreshPromise` singleton so parallel requests (e.g., Dashboard + Syllabus + Mistakes Count firing together) trigger **only one** `POST /api/v1/auth/refresh` call.
  - On success: update stored access + rotated refresh tokens and replay all queued requests.
  - On failure: clear tokens, clear TanStack Query cache, and redirect to `/login?reason=session_expired`.
- **Rate-Limit (`429`) UX:** Parse `Retry-After` header and surface a calm inline countdown message (never spam retries).

### 6.3 TanStack Query Key Factory & Invalidation Matrix
- **Query Keys (`src/lib/query-keys.ts`):**
  - `['auth', 'me']`
  - `['syllabus']`
  - `['questions', 'availability', subjectId, topicId]`
  - `['dashboard', subjectId, topicId]`
  - `['attempts', 'history', subjectId, topicId, page, pageSize]`
  - `['attempts', 'detail', attemptId]`
  - `['mistakes', 'list', status, page, pageSize]`
  - `['mistakes', 'count']`
  - `['mocks', 'history', page, pageSize]`
  - `['mocks', 'summary', attemptId]`
  - `['study-notes', topicId]`
  - `['prerequisites', 'topic', topicId]`
  - `['prerequisites', 'weak-foundations']`
  - `['analytics', 'error-taxonomy']`
  - `['analytics', 'subject', subjectId, kind, params]`
- **Invalidation Rules:**
  - After `submitAttempt`: invalidate `['dashboard']`, `['attempts', 'history']`, `['mistakes']`, `['mocks', 'history']`, `['questions', 'availability']`, `['prerequisites', 'weak-foundations']`.
  - After `tagAnswerError`: invalidate `['dashboard']`, `['analytics', 'error-taxonomy']`.
  - After `logout` / `logoutAll`: `queryClient.clear()`.

---

## 7. Auth, Session & Security Architecture

- **Token Storage:**
  - Access token stored in memory (`authStore`) + mirrored in `sessionStorage` for soft tab refresh recovery (cleared on explicit logout).
  - Refresh token persisted in `localStorage` (required for cross-session 7-day persistence since the backend delivers refresh tokens in the JSON body rather than `HttpOnly` cookies) with strict XSS hygiene: zero `dangerouslySetInnerHTML`, strict Content Security Policy headers in `next.config.ts`, and sanitized Markdown/plain-text rendering for Study Notes.
- **Route Protection:** Client-side `AuthGuard` wrapper around `(app)` and `(exam)` layouts that verifies/refreshes session on boot and preserves `?next=<encoded-path>` when redirecting to `/login`.
- **Logout Flow:** Calls `POST /api/v1/auth/revoke` with current refresh token (best-effort) before wiping local state; `Logout all devices` in Settings calls `POST /api/v1/auth/logout-all`.

---

## 8. PWA, Offline Shell & Performance Budget

- **Manifest (`public/manifest.webmanifest`):** App name `JamQuest`, short name `JamQuest`, theme color `#F7F8FA`, background color `#F7F8FA`, `display: standalone`, icons `192×192` and `512×512`.
- **Service Worker (`@serwist/next`):**
  - Precache static app shell, CSS, and font files.
  - Runtime cache Cloudinary question images (`StaleWhileRevalidate`, max 100 entries) to save mobile data on repeat practice.
  - **Never cache** `/api/v1/auth/*` or `POST` mutations.
  - Offline banner component (`navigator.onLine` listener) warns students clearly before attempting to submit an exam offline, keeping their answers safe in `sessionStorage` until connectivity returns.
- **Performance Targets (Mid/Low-End Android 4G):**
  - First Load JS on `/` `< 140 KB` gzipped.
  - LCP `< 2.2s`, CLS `< 0.05`.
  - Zero layout-triggering CSS animations; zero `backdrop-blur` on scroll areas.

---

## 9. Directory & Module Structure (`frontend/`)

```text
frontend/
├── public/
│   ├── manifest.webmanifest
│   ├── icons/                      # PWA 192/512 icons
│   └── images/
│       └── hero-atelier.webp       # Generated via image-gen MCP
├── src/
│   ├── app/
│   │   ├── layout.tsx              # next/font (Cormorant, Jakarta, JetBrains Mono), QueryProvider
│   │   ├── globals.css             # Tailwind v4 @theme 3-layer tokens
│   │   ├── (public)/
│   │   │   ├── page.tsx            # Editorial Landing Page
│   │   │   ├── login/page.tsx
│   │   │   └── register/page.tsx
│   │   ├── (app)/
│   │   │   ├── layout.tsx          # AuthGuard + Sidebar + Mobile Bottom Nav
│   │   │   ├── dashboard/page.tsx
│   │   │   ├── syllabus/
│   │   │   │   ├── page.tsx
│   │   │   │   └── topics/[topicId]/page.tsx
│   │   │   ├── practice/new/page.tsx
│   │   │   ├── mocks/page.tsx
│   │   │   ├── mistakes/page.tsx
│   │   │   ├── history/page.tsx
│   │   │   ├── analytics/page.tsx
│   │   │   └── settings/page.tsx
│   │   └── (exam)/
│   │       ├── layout.tsx          # AuthGuard + Distraction-free exam wrapper
│   │       └── exam/[attemptId]/
│   │           ├── page.tsx        # Unified CBT Exam Runner
│   │           └── review/page.tsx # Post-submission Review & Diagnostics
│   ├── components/
│   │   ├── ui/                     # shadcn/ui + restyled Kokonut/Watermelon primitives
│   │   ├── layout/                 # AppShell, Sidebar, MobileNav, AuthGuard, OfflineBanner
│   │   ├── landing/                # HeroScene, LiveCbtPreview, MockReadinessBand, Footer
│   │   ├── dashboard/              # StatCard, MasteryChart, TopStudyActions, WeakFoundations, ErrorTaxonomyCard
│   │   ├── exam/                   # QuestionStage, OptionKeycapList, DwellTimer, CountdownClock, NavigatorGrid, DiagramLightbox
│   │   ├── review/                 # ScoreSummary, SmartRetakeBanner, MockSummaryPanel, FatigueChart, ErrorTagger, ReportQuestionModal
│   │   └── shared/                 # DoubleBezel, SketchUnderline, EmptyState, ErrorState, Skeletons
│   ├── lib/
│   │   ├── api/
│   │   │   ├── client.ts           # Fetch wrapper, refresh mutex, ProblemDetails parser
│   │   │   ├── auth.ts
│   │   │   ├── syllabus.ts
│   │   │   ├── attempts.ts
│   │   │   ├── mocks.ts
│   │   │   ├── mistakes.ts
│   │   │   ├── analytics.ts
│   │   │   └── study-notes.ts
│   │   ├── query-keys.ts
│   │   └── utils.ts                # cn(), UTC date formatters, duration formatters
│   ├── stores/
│   │   ├── auth-store.ts           # Zustand auth session store
│   │   └── exam-store.ts           # Zustand CBT engine + dwell timer + sessionStorage sync
│   └── types/
│       └── api.ts                  # 1:1 TypeScript contracts matching C# DTOs
├── tests/
│   ├── unit/                       # Vitest + RTL tests
│   └── e2e/                        # Playwright E2E flows
├── next.config.ts
├── components.json                 # shadcn + @kokonutui registry config
├── package.json
└── tsconfig.json
```

---

## 10. Testing, Verification & Quality Gates

### 10.1 Unit & Component Tests (Vitest + React Testing Library)
- **API Client:** Single-flight `401` refresh mutex (verifies 3 concurrent `401`s trigger exactly 1 `/auth/refresh` call), `ProblemDetails` field-error mapping, `429 Retry-After` parsing.
- **CBT Engine (`exam-store`):** Per-question dwell time accumulation across question switches, `visibilitychange` pause/resume, `sessionStorage` rehydration, auto-submit payload mapping, keyboard shortcut dispatch (`A/B/C/D`, `N/P`, `F`, `G`).
- **Domain UI Logic:** 4-subject UTME mock validation (1 English + 3 Science), `409 NoUnattemptedQuestions` recovery toggle, 2-day UTC mistake progress rendering (`0/2`, `1/2`, `2/2`), error-taxonomy `< 5` vs `>= 5` threshold states.

### 10.2 End-to-End & Visual Verification (Playwright)
- **Critical User Journeys:**
  1. Register → Login → Dashboard load.
  2. Configure Topic Practice → Complete CBT attempt with timed answers → Submit → Verify Review, Error Tagging, and Smart Retake CTA on `< 60%`.
  3. Launch 180-Q UTME Mock → Verify paginated question hydration (page 1 + page 2) and subject tab switching → Submit → Verify `/400` projection, disclaimer, and fatigue diagnosis.
  4. Browse Mistake Bank tabs (`Active` / `Resolved` / `All`) and Study Notes reader.
- **Responsive & Unslop Audit:**
  - Screenshots captured at `320px`, `768px`, `1024px`, and `1440px`.
  - Keyboard-only Tab walkthrough + focus-ring verification.
  - Zero console errors, zero hydration mismatches, zero emojis, zero banned fonts, zero un-tokenized hex colors, and verified `tabular-nums` alignment.

---

## 11. High-Level Implementation Phases

1. **Phase A — Foundation & Design System:** Next.js App Router scaffold in `frontend/`, Tailwind v4 3-layer `@theme` tokens, `next/font` setup, `shadcn/ui` + `@phosphor-icons/react` + Motion + TanStack Query + Zustand, TypeScript API types, HTTP client with refresh mutex & ProblemDetails parser.
2. **Phase B — Auth & App Shell:** `/login`, `/register`, `AuthGuard`, persistent desktop sidebar + mobile bottom nav, `/settings`, offline banner.
3. **Phase C — Editorial Landing Page:** Generate hero visual via `image-gen` MCP, build `/` with live CBT & `/400` preview and Unslop polish pass.
4. **Phase D — Syllabus, Study Notes & CBT Exam Engine:** `/syllabus`, `/syllabus/topics/[topicId]`, `/practice/new`, `/exam/[attemptId]` (paginated hydration, dwell timer, keyboard shortcuts, diagram lightbox, session recovery).
5. **Phase E — Post-Submit Review, Mistake Bank & Smart Retake:** `/exam/[attemptId]/review`, error tagging, question reporting, Smart Retake launch flow, `/mistakes`, `/history`.
6. **Phase F — Dashboard, UTME Mocks & Analytics:** `/dashboard` (focal mastery chart, top study actions, weak foundations, error taxonomy), `/mocks` (4-subject configurator + `/400` fatigue report), `/analytics`.
7. **Phase G — PWA, Testing & Unslop Redline Audit:** Serwist service worker + manifest, Vitest unit suite, Playwright E2E + responsive screenshots (`320px`–`1440px`) + final Unslop verification checklist.
