# ADR 0001: Next.js App Router, Luminous Atelier Design System & Client Auth Architecture

- **Date:** 2026-12-02
- **Status:** Accepted

## Context
JamQuest has a completed ASP.NET Core 11 backend exposing 32 student endpoints with Bearer JWT authentication (15-min access token, 7-day rotating refresh token delivered in JSON bodies), Tier 1–3 learning diagnostics, and 180-question UTME mocks. The frontend must serve both a distinctive editorial public landing page and a fast, low-end Android-friendly PWA CBT workspace.

## Decision
1. **Monorepo Subdirectory (`frontend/`):** Place the Next.js (App Router) + TypeScript + Tailwind CSS v4 frontend in `frontend/` running on port `3000` (avoiding collision with Docker API on `5173`), deferring the Admin Portal to Phase 2.
2. **Visual System (`Luminous Atelier`):** Adopt a light-first porcelain (`#F7F8FA` / `#FFFFFF`) and deep ink (`#0D1117`) palette with a single locked Deep Emerald-Teal accent (`#0F766E`), `Cormorant Garamond` + `Plus Jakarta Sans` + `JetBrains Mono` typography, `@phosphor-icons/react`, and strict Unslop discipline (bounded Ethereal Aurora + Conceptual Sketch accents; zero heavy WebGL or glowing chrome).
3. **Auth & Data Layer:** Use TanStack Query for server state, Zustand + `sessionStorage` for the active CBT exam engine (dwell timer + crash recovery + option caching), and a single-flight `401` refresh token mutex so concurrent requests never trigger duplicate refresh-token rotations.
4. **Component Sourcing:** Use `shadcn/ui` primitives plus curated blocks from `kokonutui` and `watermelon` MCPs, restyled strictly to our Tailwind v4 `@theme` tokens.

## Consequences
- **Positive:** High readability on budget Android LCDs during 2-hour mocks; strong SEO and `next/font` optimization on `/`; zero race conditions on 15-minute JWT expiry; clean separation between distraction-free `(exam)` shell and `(app)` workspace.
- **Trade-offs:** Refresh token storage in `localStorage` requires strict XSS hygiene (zero `dangerouslySetInnerHTML` and strict CSP headers) until/unless the backend adds `HttpOnly` refresh cookies in a future iteration.
