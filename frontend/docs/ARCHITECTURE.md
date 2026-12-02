# JamQuest Frontend — Architecture

## Framework & Rendering Model
- **Next.js (App Router)** with **React 19** and **TypeScript (strict)**.
- **Server Components (RSC) by default** for static shells, public landing sections, and metadata.
- **Client Components (`'use client'`)** isolated to interactive leaves, authenticated app shell providers, TanStack Query consumers, Zustand exam engine, and Motion components.

## Route Group Topology

```text
src/app/
├── (public)/               # Unauthenticated routes (Landing, Login, Register)
│   ├── page.tsx            # /
│   ├── login/page.tsx      # /login
│   └── register/page.tsx   # /register
├── (app)/                  # Authenticated Student Workspace (Sidebar + Mobile Bottom Bar)
│   ├── layout.tsx          # AuthGuard + AppShell + OfflineBanner
│   ├── dashboard/page.tsx
│   ├── syllabus/
│   │   ├── page.tsx
│   │   └── topics/[topicId]/page.tsx
│   ├── practice/new/page.tsx
│   ├── mocks/page.tsx
│   ├── mistakes/page.tsx
│   ├── history/page.tsx
│   ├── analytics/page.tsx
│   └── settings/page.tsx
└── (exam)/                 # Distraction-Free Exam & Review Shell (No Sidebar)
    ├── layout.tsx          # AuthGuard + Full-viewport exam container
    └── exam/[attemptId]/
        ├── page.tsx        # Unified CBT Exam Runner
        └── review/page.tsx # Post-Submission Diagnostic Review
```

## State Management Boundaries
Choose the simplest state layer that owns the data:

| State Kind | Tool | Examples |
|---|---|---|
| **Server / Remote State** | TanStack Query v5 | Syllabus, Dashboard, Pool Availability, Mistakes, History, Mocks, Study Notes, Analytics |
| **Auth Session State** | Zustand (`auth-store.ts`) | Access token (memory + sessionStorage), refresh token (localStorage), current user profile |
| **Active CBT Exam State** | Zustand (`exam-store.ts`) + `sessionStorage` | Assigned questions, selected options, flagged IDs, per-question dwell seconds, countdown clock |
| **URL / Filter State** | Next.js `useSearchParams` | Dashboard `?subjectId=&topicId=`, Mistake Bank `?status=&page=`, History pagination |
| **Local UI State** | `useState` / `useReducer` | Modal open/close, diagram lightbox zoom, form field state |
| **Continuous Animation** | Motion (`useMotionValue`) | Never store scroll/pointer physics in `useState` |

## Directory Structure

```text
frontend/
├── public/
│   ├── manifest.webmanifest
│   ├── icons/
│   └── images/hero-atelier.webp
├── src/
│   ├── app/                # Route groups, layouts, globals.css (@theme)
│   ├── components/
│   │   ├── ui/             # shadcn/ui + restyled Kokonut/Watermelon primitives
│   │   ├── layout/         # AppShell, Sidebar, MobileNav, AuthGuard, OfflineBanner
│   │   ├── landing/        # HeroScene, LiveCbtPreview, MockReadinessBand, Footer
│   │   ├── dashboard/      # StatCard, MasteryChart, TopStudyActions, WeakFoundations, ErrorTaxonomyCard
│   │   ├── exam/           # QuestionStage, OptionKeycapList, DwellTimer, CountdownClock, NavigatorGrid, DiagramLightbox
│   │   ├── review/         # ScoreSummary, SmartRetakeBanner, MockSummaryPanel, FatigueChart, ErrorTagger, ReportQuestionModal
│   │   └── shared/         # DoubleBezel, SketchUnderline, EmptyState, ErrorState, Skeletons
│   ├── lib/
│   │   ├── api/            # client.ts + domain modules (auth, syllabus, attempts, mocks, mistakes, analytics, study-notes)
│   │   ├── query-keys.ts   # Centralized TanStack Query key factory
│   │   └── utils.ts        # cn(), UTC formatters, duration formatters
│   ├── stores/             # auth-store.ts, exam-store.ts
│   └── types/              # api.ts (1:1 C# DTO mirrors)
└── tests/
    ├── unit/               # Vitest + React Testing Library
    └── e2e/                # Playwright
```

## Navigation Architecture (`(app)` Shell)
- **Desktop (`>= 1024px`):** Fixed `248px` left sidebar with `Overview`, `Syllabus`, `Practice`, `UTME Mock`, `Mistake bank` (live quiet mono count badge), plus secondary group (`History`, `Exam trends`, `Settings`) and streak/user footer.
- **Mobile (`< 768px`):** Fixed `56px` bottom tab bar (`Overview`, `Practice`, `Mock`, `Mistakes`, `More` sheet) with safe-area padding.
- **Exam Shell (`(exam)`):** Sidebar and bottom nav removed completely; replaced by a `56px` top exam HUD and sticky mobile-friendly Previous/Next footer.
