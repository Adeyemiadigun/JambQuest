# JamQuest Frontend — Implementation Plan

## Phase A: Foundation & Design System
- [ ] Scaffold Next.js App Router + TypeScript (strict) + Tailwind CSS v4 in `frontend/` (port `3000`)
- [ ] Configure `next/font` (`Cormorant Garamond`, `Plus Jakarta Sans`, `JetBrains Mono`)
- [ ] Author 3-layer `@theme` tokens in `src/app/globals.css` (`Luminous Atelier`)
- [ ] Install core dependencies: `@tanstack/react-query`, `zustand`, `motion`, `@phosphor-icons/react`, `recharts`, `zod`, `react-hook-form`, `@hookform/resolvers`
- [ ] Initialize `shadcn/ui` (`components.json` with `@kokonutui` registry) and build shared primitives (`DoubleBezel`, `SketchUnderline`, `EmptyState`, `ErrorState`, `Skeletons`)
- [ ] Implement `src/types/api.ts` (1:1 C# DTOs), `src/lib/query-keys.ts`, and `src/lib/api/client.ts` (single-flight `401` refresh mutex, `ProblemDetails` parser, `429` handling)
- [ ] Set up Vitest + React Testing Library and unit-test `client.ts`

## Phase B: Auth & Authenticated App Shell
- [ ] Build `authStore` (`src/stores/auth-store.ts`) + `AuthGuard` + `OfflineBanner`
- [ ] Implement `/login` and `/register` with inline `ProblemDetails` validation
- [ ] Implement `(app)` shell: `248px` desktop sidebar (live Mistake Bank badge + streak footer) and `56px` mobile bottom nav + `More` sheet
- [ ] Implement `/settings` (profile, change password, logout all devices)

## Phase C: Editorial Landing Page (`/`)
- [ ] Generate wide daylight-aurora hero scene via `image-gen` MCP (`public/images/hero-atelier.webp`)
- [ ] Build Hero with thesis headline, conceptual-sketch underline, and live code-rendered CBT + `/400` preview
- [ ] Build 4 non-repeating below-the-fold sections (Topic Diagnostics, Mistake Bank / Smart Retake / Speed-Accuracy grid, 180-Q UTME Mock readiness band, Closing CTA + Footer)
- [ ] Run Unslop redline audit across `/`

## Phase D: Syllabus, Study Notes & Unified CBT Exam Engine
- [ ] Implement `/syllabus` (Subject tabs, topic list, `60%` mastery tick bars) and `/syllabus/topics/[topicId]` (Study Note reader + prerequisites)
- [ ] Implement `/practice/new` (live `/questions/availability`, unseen-only toggle, `attemptAll`, `409` recovery banner)
- [ ] Build `examStore` (`src/stores/exam-store.ts`) with multi-page hydration (`pageSize=100`), per-question dwell timer (`visibilitychange` pause), `sessionStorage` crash recovery, and option caching
- [ ] Build `/exam/[attemptId]` CBT runner (top HUD, subject tabs for 180-Q mock, `A/B/C/D` tactile keycaps, Cloudinary diagram lightbox with `DiagramDescription` fallback, navigator grid, keyboard shortcuts, submit modal)
- [ ] Unit-test `examStore` dwell timer, pagination, and keyboard shortcuts

## Phase E: Post-Submit Review, Mistake Bank & Smart Retake
- [ ] Implement `/exam/[attemptId]/review` (score summary, timing diagnostics, question-by-question explanations, Error Taxonomy 4-pill tagger, Question Report modal)
- [ ] Wire on-demand Smart Retake CTA (`recommendSmartRetake === true` → `POST /api/v1/attempts/smart-retake` → `/exam/[newId]`)
- [ ] Implement `/mistakes` (`Active` / `Resolved` / `All` tabs, 2-day UTC `0/2 → 1/2 → 2/2` progress segments, relapse indicators)
- [ ] Implement `/history` (subject/topic filters, paginated completed attempts)

## Phase F: Diagnostic Dashboard, UTME Mocks & Analytics
- [ ] Implement `/dashboard` (4 stat cards, URL-synced Subject/Topic filters, focal Mastery Chart with `60%` reference line, Top Study Actions, Weak Foundations, Error Taxonomy + Skill Metrics)
- [ ] Implement `/mocks` (4-subject UTME builder: 1 English + 3 Science, `/400` cutoff, 60–180m timer, paginated mock history) and UTME Mock `/400` + Fatigue Chart panel inside `/exam/[attemptId]/review`
- [ ] Implement `/analytics` (Hot topics, Overdue topics, Yearly Trends line chart, Question Models)

## Phase G: PWA, E2E Verification & Final Unslop Audit
- [ ] Configure `manifest.webmanifest`, PWA icons, and `@serwist/next` service worker
- [ ] Run Playwright E2E suite for Auth, Practice CBT, 180-Q Mock, and Mistake Bank
- [ ] Capture and review responsive screenshots (`320px`, `768px`, `1024px`, `1440px`) + WCAG keyboard/contrast check + final Unslop checklist

---

## Progress Tracker (Key Milestones Only)

| Milestone | Status | Notes |
|---|---|---|
| Frontend design spec & `frontend/docs/` | Complete | Architecture, Luminous Atelier design system, verified API contract, CBT engine, and testing docs written |
| Phase A: Foundation & Design System | Pending | Next.js App Router + Tailwind v4 `@theme` + API client |
| Phase B: Auth & App Shell | Pending | Login, register, refresh mutex, sidebar/mobile nav, settings |
| Phase C: Editorial Landing Page | Pending | Hero scene via `image-gen` MCP + live CBT preview |
| Phase D: Syllabus, Notes & CBT Engine | Pending | Unified runner with dwell timer & 180-Q pagination |
| Phase E: Review, Mistakes & Smart Retake | Pending | Post-submit review, error tagging, 2-day UTC Mistake Bank |
| Phase F: Dashboard, Mocks & Analytics | Pending | `/400` mock projection, fatigue chart, exam trends |
| Phase G: PWA & Verification | Pending | Serwist offline shell, Vitest, Playwright, Unslop audit |
