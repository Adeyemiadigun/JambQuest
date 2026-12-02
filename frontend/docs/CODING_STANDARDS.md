# JamQuest Frontend — Coding Standards

## TypeScript & Next.js
- **TypeScript strict mode** enabled (`strict: true`, `noUncheckedIndexedAccess: true`). Zero `any` in production code.
- **Server Components by default** in `src/app/`. Add `'use client'` only at interactive leaf components, providers, Motion wrappers, or hooks.
- **All API DTOs** live in `src/types/api.ts` and mirror backend C# records 1:1.
- **Naming:** PascalCase for components and types (`QuestionStage.tsx`, `AttemptDetail`), camelCase for functions/hooks/variables (`useExamStore`, `formatUtcDate`), kebab-case for utility modules (`auth-store.ts`, `query-keys.ts`).

## Component Engineering
- **Single responsibility:** Split any component exceeding ~200 lines into focused sub-components.
- **Composition over configuration:** Prefer composable children (`<DoubleBezel><CardHeader>...</CardHeader></DoubleBezel>`) over giant prop bags.
- **Separate data fetching from presentation:** Container hooks/components handle loading skeletons, error states, and empty states; presentational components render pure typed props.
- **Full interactive states mandatory:** Every async view implements a layout-matched skeleton loader, an actionable empty state, and a clear `ProblemDetails`-backed error state with retry.

## Styling (Tailwind CSS v4)
- **CSS-first configuration:** Define all tokens in `src/app/globals.css` using `@theme`. No `tailwind.config.ts` overrides.
- **Zero raw hex colors** in TSX — always reference semantic/component tokens.
- **Grid over flex math:** Use CSS Grid (`grid-cols-1 md:grid-cols-12 gap-6`) instead of `w-[calc(...)]`.
- **Viewport stability:** Use `min-h-[100dvh]` instead of `h-screen` to prevent mobile browser bar jumping.
- **Explicit mobile collapse:** Every multi-column desktop layout must explicitly define its `< 768px` single-column fallback in the same component.

## Accessibility (WCAG 2.1 AA)
- Use semantic HTML (`<button>`, `<nav>`, `<main>`, `<label htmlFor>`). Never `<div onClick>` without keyboard parity.
- Labels strictly **above** inputs (`gap-2`); never placeholder-as-label.
- Visible focus rings (`focus-visible:ring-2 focus-visible:ring-[var(--color-focus-ring)]`) on every interactive control.
- Never convey state by color alone — pair with icons, labels, or borders.
- Honor `prefers-reduced-motion` on all Motion animations.

## Git & Quality
- Conventional commits (`feat(frontend):`, `fix(frontend):`, `docs(frontend):`, `test(frontend):`).
- Zero TypeScript errors (`tsc --noEmit`), zero ESLint errors, and passing Vitest suite required before merge.
