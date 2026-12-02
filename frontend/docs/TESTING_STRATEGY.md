# JamQuest Frontend — Testing Strategy

## 1. Testing Pyramid
- **Unit & Component Tests (Vitest + React Testing Library):** Pure logic, API client mechanics, Zustand exam engine, domain UI components, form validation.
- **End-to-End & Visual Verification (Playwright):** Critical authenticated journeys, responsive viewport audits, keyboard navigation, and Unslop compliance.

---

## 2. Unit & Component Test Matrix (`tests/unit/`)

| Suite | Scenarios Covered |
|---|---|
| `api-client.test.ts` | Bearer header injection, `X-Correlation-ID` generation, **single-flight `401` refresh mutex** (3 concurrent `401`s trigger exactly 1 `/auth/refresh` call), refresh failure logout redirect, RFC 7807 `ProblemDetails` field-error mapping, `429 Retry-After` parsing |
| `exam-store.test.ts` | Multi-page question hydration (`pageSize=100` for 180-Q mock), per-question dwell time accumulation across navigation, `visibilitychange` pause/resume, `sessionStorage` reload recovery, option caching, submission payload serialization |
| `cbt-shortcuts.test.tsx` | Keyboard shortcuts (`A/B/C/D`, `N`/`ArrowRight`, `P`/`ArrowLeft`, `F` flag, `G` navigator toggle) ignored while modal inputs have focus |
| `practice-config.test.tsx` | Live `/questions/availability` display, `attemptAll` mutual exclusion with `questionCount`, `409 NoUnattemptedQuestions` recovery banner |
| `utme-mock-config.test.tsx` | Enforcing exactly 1 English + 3 Science subjects (180 Qs), cutoff `0–400` bounds, time limit `60–180` mins |
| `mistake-bank.test.tsx` | 2-day UTC progress segments (`0/2`, `1/2`, `2/2`), relapse badge rendering, `Active`/`Resolved`/`All` tab switching |
| `review-diagnostics.test.tsx` | Smart Retake banner visible only when `recommendSmartRetake === true`, Error Taxonomy `< 5` vs `>= 5` threshold display, UTME Mock mandatory `/400` disclaimer presence |

---

## 3. End-to-End Critical Flows (`tests/e2e/` — Playwright)
1. **Auth Lifecycle:** Register → Login → Reload retains session → Logout revokes session.
2. **Topic Practice & Review:** Select Physics topic → Start attempt → Answer questions with dwell timing → Submit → Verify score, explanation, error tagging, and Smart Retake trigger on `< 60%`.
3. **180-Question UTME Mock:** Select English + 3 Science subjects + target cutoff `280` → Verify 2-page hydration and subject tab switching → Submit → Verify `/400` score, disclaimer, subject breakdown, and fatigue diagnosis.
4. **Mistake Bank & Study Notes:** Inspect active mistakes → Navigate to topic study notes → Launch topic practice.

---

## 4. Mobile-First Visual, Responsive & Unslop Verification Gates
Before marking any UI milestone complete, verify via Playwright **starting with mobile viewports first**:
- **Primary Mobile Audits:** **`360×800`** (standard Android portrait) and **`320×568`** (compact phone) — verify zero horizontal overflow, thumb-zone reachability, `44px+` touch targets, `16px+` inputs, and readable `tabular-nums`.
- **Progressive Enhancement Audits:** **`768px`** (tablet), **`1024px`** (desktop sidebar switch), and **`1440px`** (wide desktop).
- Keyboard-only `Tab` traversal with visible focus rings on every interactive control.
- Zero console errors, zero React hydration mismatches, zero failed network assets.
- Full pass on the **Unslop Pre-Flight Checklist** in `frontend/docs/DESIGN_SYSTEM.md`.
