# JamQuest Frontend — Agent Operating Context

## Project Overview
Client application for JamQuest — a topic-tagged JAMB UTME CBT practice, diagnostic mastery, and 180-question exam-readiness platform for Nigerian science students.

**Stack:** Next.js (App Router), React 19, TypeScript (strict), Tailwind CSS v4, shadcn/ui (+ Kokonut UI & Watermelon MCP registries), `@phosphor-icons/react`, Motion (`motion/react`), TanStack Query, Zustand, Recharts, Serwist (PWA), Vitest, Playwright.

**Backend API:** ASP.NET Core Web API at `NEXT_PUBLIC_API_BASE_URL` (default `http://localhost:5173` locally). Frontend runs on port `3000`.

## Visual Direction (`Luminous Atelier`)
- **Keywords:** Utilitarian · Luxury Typography · Conceptual Sketch · Ethereal · Aurora
- **Character:** `Measured, lucid, scholarly`
- **Palette:** Cool porcelain `#F7F8FA` / `#FFFFFF` surfaces, deep ink `#0D1117`, single locked accent `#0F766E` (Deep Emerald-Teal). Zero raw hex in components — use `@theme` tokens only.
- **Typography:** `Cormorant Garamond` (display), `Plus Jakarta Sans` (UI & question stems, sentence case everywhere), `JetBrains Mono` (`tabular-nums` for timers, scores, grids, formulas).
- **Icons:** `@phosphor-icons/react` only (`16px`/`18px`, regular `1.5` stroke). Zero emojis.
- **Unslop Discipline:** No purple gradients, no glowing chrome, no uppercase tracked eyebrows, no `transition-all`, no `animate-pulse` on non-loading chrome, no exclamation marks or greeting headlines.

## Key Engineering Conventions
- **Mobile-First by Default:** Design and build every screen for `360px–412px` portrait Android phones first (down to `320px`), then progressively enhance for `md:` (`768px`) and `lg:` (`1024px+`). Primary actions live in the thumb zone, touch targets are `44px–52px` minimum, inputs are `>= 16px` (preventing mobile zoom), and bottom sheets replace cramped desktop popovers/drawers on small screens.
- **Verified API Contract First:** Always target the verified C# controller routes documented in `frontend/docs/API_INTEGRATION.md`.
- **Single-Flight Auth Refresh:** 15-minute JWT access tokens refresh silently through a single-flight mutex on `POST /api/v1/auth/refresh`.
- **Accurate Per-Question Timing:** CBT runner must track active dwell seconds per question (pausing on `visibilitychange`) for Tier 1 Speed-Accuracy (`40s`) and Tier 3 Exam Fatigue (first/last 30 min).
- **Paginated 180-Q Hydration:** Always paginate `GET /api/v1/attempts/{id}/questions` (`pageSize=100`) to load full UTME mocks.
- **Answer Security:** Never request, infer, or expose answer keys or explanations before submission.
- **Low-End Phone Performance:** Lightweight CSS/SVG aurora (never WebGL), zero `backdrop-blur` on scrolling content, `prefers-reduced-motion` honored, `sessionStorage` exam crash recovery, and safe-area inset handling.

## When You're Unsure
Check `frontend/docs/` before implementing:
- `PROJECT_SPEC.md` — Scope, routes, non-functional requirements
- `DESIGN_SYSTEM.md` — Tokens, typography, Unslop rules, MCP sourcing
- `ARCHITECTURE.md` — Route groups, state boundaries, folder layout
- `API_INTEGRATION.md` — Verified endpoints, DTOs, refresh mutex, query keys
- `CBT_EXAM_ENGINE.md` — Exam runner, dwell timer, 180-Q mocks, review UX
- `CODING_STANDARDS.md` — TypeScript, RSC, Tailwind v4, a11y rules
- `SECURITY_AND_PWA.md` — Auth storage, CSP, Serwist offline shell
- `TESTING_STRATEGY.md` — Vitest, Playwright E2E, visual audit gates
- `IMPLEMENTATION_PLAN.md` — Phased milestones and progress tracker
