# JamQuest Frontend — CBT Exam Engine Specification

## 1. Unified Runner (`/exam/[attemptId]`)
A single distraction-free CBT engine powers all three exam modes:
1. **Normal Practice** (`POST /api/v1/attempts/start`) — subject-wide or single-topic timed test.
2. **Tier 2 Smart Retake** (`POST /api/v1/attempts/smart-retake`) — targeted retake with `missed`, `sibling`, and `fallback` items.
3. **Tier 3 180-Question UTME Mock** (`POST /api/v1/mocks/start`) — 4-subject exam (60 English + 40 × 3 Science = 180 questions, 60–180 min timer).

---

## 2. Paginated Question Hydration & Reload Recovery
`GET /api/v1/attempts/{attemptId}/questions` caps `pageSize` at `100`.
- On engine mount, fetch `page=1&pageSize=100`.
- If `totalPages > 1` (e.g., 180-Q mock returns `totalPages = 2`), immediately fetch remaining pages in parallel (`Promise.all`) and merge in order.
- Persist the active exam snapshot to `sessionStorage` under `jamquest:exam:{attemptId}`:
  - `questions: QuestionDto[]` (including `Options[]` so post-submission review can render full option letters/text alongside `SelectedOptionId` and `CorrectOptionId`)
  - `answers: Record<number, number | null>`
  - `flaggedIds: number[]`
  - `dwellSecondsByQuestionId: Record<number, number>`
  - `startedAtClientMs: number`, `timeLimitMinutes: number`
  - `attemptMeta` (mode: `practice | smart_retake | mock`, `subjectCounts?`, `smartRetakeItems?`)
- On browser reload mid-exam, rehydrate immediately from `sessionStorage` without losing answers or remaining time.

---

## 3. Per-Question Dwell Timer Engine (`TimeTakenSeconds`)
Accurate per-question timing drives two core backend diagnostics:
- **Tier 1 Speed-Accuracy Matrix:** `< 40s` vs `>= 40s` (`fast_right`, `slow_right`, `fast_wrong`, `slow_wrong`).
- **Tier 3 Exam Fatigue:** First 30 minutes vs. Final 30 minutes accuracy drop.

### Timing Rules
1. Maintain `dwellSecondsByQuestionId: Record<number, number>` and `activeQuestionEnteredAtMs: number | null`.
2. On navigating from Question A to Question B:
   - `elapsed = Math.max(0, Math.round((Date.now() - activeQuestionEnteredAtMs) / 1000))`
   - `dwellSecondsByQuestionId[A.id] += elapsed`
   - `activeQuestionEnteredAtMs = Date.now()`
3. On `document.visibilitychange`:
   - When `hidden`: flush active question elapsed seconds and set `activeQuestionEnteredAtMs = null` (prevents inflated timings if the student takes a call or switches apps).
   - When `visible`: set `activeQuestionEnteredAtMs = Date.now()`.
4. Immediately before `POST /api/v1/attempts/{attemptId}/submit`: flush active question elapsed seconds, then serialize every assigned question as `{ questionId, selectedOptionId: answers[q.id] ?? null, timeTakenSeconds: dwellSecondsByQuestionId[q.id] ?? 0 }`.

---

## 4. Countdown Clock, Offline Guard & Submission
- Global countdown computed from `timeLimitMinutes * 60 - elapsedSinceStart`.
- Visual thresholds: Neutral mono (`> 10m`), Amber (`<= 10m`), Crimson (`<= 2m`, subtle border highlight — no flashing).
- `beforeunload` confirmation listener active while unsubmitted.
- Clicking `Submit exam` opens a confirmation modal displaying: `Answered`, `Unanswered`, and `Flagged` counts.
- On `00:00:00`: auto-submit immediately (if online); if offline (`!navigator.onLine`), hold answers safely in `sessionStorage` and display an explicit `"Offline — tap Retry Submit once reconnected"` banner.

---

## 5. Mobile-First Layout, Touch Ergonomics & Desktop Shortcuts
Designed first for **one-handed portrait Android usage (`360px–412px`)**, then progressively enhanced for tablet/desktop:
- **Compact Top HUD (`48px` mobile / `56px` desktop, fixed, hairline border):**
  - Left: `Q 14 / 40` (`tabular-nums`) + compact subject pill switcher (for 180-Q Mock, horizontally scrollable on mobile).
  - Center: Global countdown clock (`JetBrains Mono`, always visible).
  - Right: `Grid` button + `Submit` button (`min-h-[36px]`).
- **Main Stage (`px-4 py-4` mobile → `max-w-[820px] mx-auto px-6 py-8` desktop, porcelain canvas):**
  - Metadata row: Topic / Year / ExamReference.
  - Question stem (`16px` mobile / `17px` desktop Plus Jakarta Sans, `leading-[1.65]`).
  - **Diagram Lightbox:** Renders Cloudinary `imageUrl` responsively with tap-to-zoom full-screen modal (pinch/zoom friendly on mobile). If image fails on slow 3G/4G, falls back to `diagramDescription` in a drafting-ruled panel with a `Retry image` button.
  - **Options (`A` `B` `C` `D`):** Full-width tap cards (`min-h-[52px]`, `gap-3`), left `28×28px` `JetBrains Mono` keycap (`rounded-[6px]`), `--accent-tint` + `1.5px solid --accent` selected state, tactile `active:scale-[0.99]`.
- **Sticky Thumb-Zone Bottom Bar (fixed bottom, `pb-[env(safe-area-inset-bottom)]`):**
  - Mobile & Desktop: `Previous`, `Flag`, `Clear`, and primary `Next` button (`min-h-[48px]`) anchored cleanly in the lower thumb zone.
- **Question Navigator:**
  - **Mobile Primary (`< 1024px`):** Opens as a thumb-reachable **bottom sheet** (`max-h-[70dvh]`) with `44×44px` `tabular-nums` grid cells (`1..N`) and 4 non-color-only states (Unanswered, Answered, Flagged dot, Current ink ring).
  - **Desktop Enhancement (`>= 1024px`):** Optional pinned `280px` right side drawer.
- **Desktop Progressive Enhancement — Keyboard Shortcuts:** `A/B/C/D` select option, `N`/`ArrowRight` next, `P`/`ArrowLeft` previous, `F` flag, `G` toggle grid. Shortcut keycap hints are hidden on touch viewports.

---

## 6. Post-Submission Review (`/exam/[attemptId]/review`)
- **Immediate vs. Historical Hydration:** Uses `SubmitAttemptResponse` + cached `QuestionOptionDto[]` immediately after submit; falls back to `GET /api/v1/attempts/{attemptId}` (+ `GET /api/v1/mocks/{attemptId}/summary` for mocks) when opened from History.
- **Smart Retake Trigger:** When `recommendSmartRetake === true` (score `< 60%`), renders an on-demand `Launch Smart Retake` banner calling `POST /api/v1/attempts/smart-retake` and routing directly to `/exam/{newAttemptId}`.
- **UTME Mock Report:** Displays `/400` projected score in `Cormorant Garamond`, mandatory official-score disclaimer, cutoff status badge (`On track` / `At risk` / `Below target`), per-subject weighted table, and First-30 vs. Last-30 minute Fatigue Chart.
- **Error Taxonomy Tagging:** Every incorrect answer exposes 4 one-tap pills (`Forgot formula`, `Unit / arithmetic`, `Misread question`, `Concept gap`) calling `POST /api/v1/attempts/{attemptId}/answers/{questionId}/error-tag`.
- **Question Reporting:** Per-question `Report issue` button opens modal (`Reason`, `Description?`) calling `POST /api/v1/reports/questions/{questionId}`.
