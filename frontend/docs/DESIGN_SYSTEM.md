# JamQuest Frontend — Design System (`Luminous Atelier`)

## 1. Visual Direction (Unslop 5-Line Spec)
- **Product:** Topic-tagged JAMB UTME science CBT practice, diagnostic mastery, and 180-question exam-readiness platform for Nigerian secondary school students.
- **Character:** `Measured, lucid, scholarly`
- **World:** An examination hall desk paired with an annotated Physics and Chemistry laboratory dossier — cool porcelain paper, deep ink, hairline coordinate rules, and pale clerestory daylight.
- **Moments:**
  1. **Landing Hero Scene:** A wide, calm atmospheric daylight-aurora scene (generated via `image-gen` MCP) with quiet empty space for the headline and a live-rendered UTME CBT & `/400` diagnostic preview rising from the bottom edge.
  2. **Exam Readiness & Fatigue Chart:** One focal chart per diagnostic view showing `/400` projected score against target cutoff and first-30 vs. last-30 minute accuracy drop.
- **Signature Detail:** **Tactile CBT Keycaps (`A` `B` `C` `D`) + Drafting Threshold Ticks** (hairline `60%` mastery ticks on progress bars and subtle conceptual-sketch SVG underlines on key editorial/study-note terms — used consistently and nowhere else).

---

## 2. Three-Layer Token Architecture (Tailwind CSS v4 `@theme`)

Never write raw hex values inside components. Always consume semantic or component CSS variables defined in `src/app/globals.css`.

```css
@import "tailwindcss";

@theme {
  /* Layer 1 — Primitives */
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

  /* Layer 2 — Semantic */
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

  /* Layer 3 — Component */
  --radius-shell: 1rem;       /* 16px outer double-bezel shell */
  --radius-core: 0.625rem;    /* 10px inner core (16px - 6px padding) */
  --radius-control: 0.5rem;   /* 8px buttons, inputs, tabs */
  --radius-keycap: 0.375rem;  /* 6px CBT option keycaps */

  --shadow-subtle: 0 1px 2px rgba(13, 17, 23, 0.04);
  --shadow-floating: 0 8px 24px rgba(13, 17, 23, 0.06);

  /* Typography */
  --font-display: var(--font-cormorant), Georgia, serif;
  --font-sans: var(--font-jakarta), system-ui, sans-serif;
  --font-mono: var(--font-jetbrains), ui-monospace, monospace;

  /* Motion */
  --ease-atelier: cubic-bezier(0.22, 1, 0.36, 1);
  --duration-fast: 150ms;
  --duration-base: 240ms;
  --duration-enter: 420ms;
}
```

### Verified WCAG AA/AAA Contrast Ratios
| Pair | Ratio | Grade |
|---|---|---|
| `--text-primary` (`#0D1117`) on `#FFFFFF` | 18.8:1 | AAA |
| `--text-secondary` (`#475467`) on `#F7F8FA` | 7.1:1 | AAA |
| `--text-muted` (`#667085`) on `#FFFFFF` | 4.8:1 | AA |
| `#FFFFFF` on `--accent` (`#0F766E`) | 5.4:1 | AA |
| `--accent-ink` (`#115E59`) on `#FFFFFF` | 7.6:1 | AAA |

---

## 3. Typography (`next/font`)

- **Display — `Cormorant Garamond`** (`weights: ["400", "500", "600"]`):
  - Landing hero H1 (`text-4xl md:text-6xl leading-[1.08] tracking-[-0.02em]`), editorial section headings (`text-3xl md:text-4xl`), and `/400` projected mock score.
  - Never weight `700+`. Never use italic on small UI text.
- **Interface & Exam Copy — `Plus Jakarta Sans`** (`weights: ["400", "500", "600"]`):
  - All navigation, forms, tables, question stems (`16px–17px`, `leading-[1.65]`, `max-w-[68ch]`), and explanations.
  - **Sentence case everywhere.** No uppercase wide-tracked eyebrows (`TRACKING-[0.2EM]` is banned). No negative letter spacing on body or small labels.
- **Technical & Data — `JetBrains Mono`** (`weights: ["400", "500"]`):
  - Always paired with `tabular-nums`. Used for CBT countdowns (`01:59:42`), per-question dwell timer (`00:34`), `1–180` navigator tiles, scores, counts, and physics/chemistry formula blocks.
- **Banned Fonts:** Inter, Roboto, Arial, Open Sans, Helvetica, Fraunces, Instrument Serif.

---

## 4. Ethereal Aurora & Conceptual Sketch Rules

- **Aurora Allowed ONLY On:**
  1. Landing Hero backdrop (`min-h-[100dvh]`): wide generated daylight-aurora atmospheric scene or pale CSS mist (`rgba(15, 118, 110, 0.08)` + `rgba(56, 189, 248, 0.06)`) fading seamlessly into `#F7F8FA`.
  2. Post-submission passed/UTME Mock milestone header (`<= 8%` opacity subtle top wash).
- **Aurora FORBIDDEN On:** Active CBT exam canvas, forms, sidebar chrome, tables, stat cards, and buttons. Zero radial color blobs or glowing borders anywhere.
- **Conceptual Sketch Allowed ONLY On:**
  1. Hairline drafting-grid ticks (`rgba(13, 17, 23, 0.05)`) in landing hero margins and study note worked-example blocks.
  2. Signature hand-drawn SVG underline (`stroke="#0F766E"`, `stroke-width="1.5"`) under at most one key phrase in the hero and key formula callouts in Study Notes.
  3. Hairline `60%` mastery threshold tick on topic mastery progress bars.

---

## 5. Mobile-First Ergonomics, Spacing, Radii, Icons & Motion

### Mobile-First Layout & Thumb-Zone Rules (Primary Viewport: `360px–412px`)
- **Design Mobile First, Enhance Desktop:** Every screen is designed first for one-handed portrait Android usage (`360px–412px`, minimum `320px`), then progressively enhanced at `md` (`768px`) and `lg` (`1024px+`).
- **Thumb-Zone Priority:** Primary navigation, CBT `Previous / Flag / Next` controls, and primary form CTAs anchor in the lower reachable thumb zone (sticky bottom bar or full-width bottom-anchored buttons).
- **Touch Targets & Inputs:** All interactive targets are at least `44×44px` (`min-h-[52px]` for CBT option rows). All form `<input>` and `<select>` elements use `text-base` (`16px`) minimum to prevent mobile browser auto-zoom.
- **Mobile Surfaces:** Use bottom sheets (`Sheet` / drawer from bottom) for filters, question navigator grids, and secondary menus on `< 768px` instead of tiny dropdowns or side popovers. Use horizontal scroll-snap pills for subject/status selectors rather than multi-row wrapping button clusters.
- **Safe Areas & Viewport Stability:** Always use `min-h-[100dvh]` (never `h-screen`) and respect `env(safe-area-inset-bottom)` on fixed bottom bars.

### Spacing, Radii, Icons & Motion
- **Spacing:** Strict `4px` scale (`4, 8, 12, 16, 20, 24, 32...`). Mobile page gutters `16px` (`px-4`), card padding `16px–20px` on mobile expanding to `20px–24px` on desktop; desktop sidebar `248px` (`36px` nav rows, `4px` gap, fixed `18px` icon column); max desktop content width `1440px`.
- **Concentric Double-Bezel Radii:** Outer shell `16px` (`p-1.5` = `6px`) → inner core `10px`. Controls/buttons/inputs `8px`. CBT keycaps `6px`. Not everything is a pill.
- **Icons:** `@phosphor-icons/react` exclusively (`size={18}` nav/buttons, `size={16}` inline meta, `weight="regular"`). Icons inherit their text role color. Zero `lucide-react` mixing. **Zero emojis anywhere in UI or copy.**
- **Motion (`motion/react`):**
  - Single easing curve: `[0.22, 1, 0.36, 1]`.
  - GPU-only properties: `transform` and `opacity` (never `transition-all`, `width`, `height`, `top`, `left`, or `blur`).
  - Zero looping decorative animations (`animate-pulse` only for actual loading skeletons).
  - Honor `useReducedMotion()` on every animated component.

---

## 6. Copywriting & MCP Component Sourcing

- **Copy Rules:** Plain, active, Nigerian UTME-specific copy. No exclamation marks (`!`), no trailing periods on headings/buttons/short labels, no `"Welcome back!"` greetings (name the context instead, e.g. `"Study overview"`), no hype words (`supercharge`, `seamless`, `unlock`, `AI-powered`), no invented marketing claims.
- **One CTA Label Per Intent:** Use `"Start practicing"` consistently across navbar, hero, and closing band.
- **MCP Registries:**
  - `shadcn` MCP: Accessible primitives (Dialog, Sheet, Select, Tabs, Switch, Tooltip, Popover, Accordion, Progress, Table).
  - `kokonutui` & `watermelon` MCPs: Selected interactive controls and layout blocks — strip all default glows, purple gradients, and Lucide icons; swap to `@phosphor-icons/react` and bind strictly to `@theme` tokens.
  - `image-gen` MCP: Generate the single wide Landing Hero daylight-aurora scene (`public/images/hero-atelier.webp`).

---

## 7. Unslop Pre-Flight Checklist (Mandatory Before Merge)
- [ ] Mobile-first verified first at `360px` and `320px` (zero horizontal overflow, `44px+` touch targets, `16px+` inputs, thumb-zone actions), then enhanced cleanly at `768px`, `1024px`, `1440px`
- [ ] All spacing values lie on the `4px` scale; equal rows/cards share equal sizes
- [ ] One porcelain/ink neutral ramp, 3 text roles, 1 locked accent (`#0F766E`)
- [ ] Zero hue gradients on surfaces, zero gradient text, zero colored glows/shadows, zero color blobs
- [ ] Zero emojis in markup or copy; `@phosphor-icons/react` only at consistent size/stroke
- [ ] Weights `400–600` only; sentence case everywhere; `tabular-nums` on all figures
- [ ] Concentric nested radii (`16px` shell → `10px` core, `8px` controls, `6px` keycaps)
- [ ] No exclamation marks, no greeting headlines, no unverified marketing numbers
- [ ] Single easing curve, GPU-only transforms, `useReducedMotion` honored
