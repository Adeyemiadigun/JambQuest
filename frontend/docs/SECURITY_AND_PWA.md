# JamQuest Frontend — Security & PWA Guidelines

## 1. Authentication & Token Hygiene
- **Access Token (15 min):** Held in memory (`authStore`) and mirrored in `sessionStorage` for soft tab refresh continuity; cleared immediately on logout or refresh failure.
- **Refresh Token (7 days, rotating):** Stored in `localStorage` because the ASP.NET Core API delivers rotated refresh tokens in the JSON response body (`AuthResponse`) rather than `HttpOnly` cookies.
- **Explicit Session Revocation:**
  - Single-device logout calls `POST /api/v1/auth/revoke` with the current refresh token before clearing local storage and TanStack Query cache.
  - `Logout all devices` in `/settings` calls `POST /api/v1/auth/logout-all`.
- **Zero Token Logging:** Never log access tokens, refresh tokens, or passwords to `console` or analytics.

## 2. XSS, CSP & Content Safety
- **Zero `dangerouslySetInnerHTML`** across the entire codebase.
- Render Study Notes (`Content`, `KeyConcepts`, `KeyFormulas`, `WorkedExample`) via safe structured React components / sanitized Markdown without raw HTML execution.
- Configure strict security headers in `next.config.ts` (`X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-Frame-Options: DENY`, plus `Content-Security-Policy` restricting `connect-src` to the JamQuest API origin and `img-src` to `'self'`, `data:`, and `https://res.cloudinary.com`).
- **Answer-Key Isolation:** Pre-submission endpoints never return `IsCorrect` or `Explanation`; frontend never caches or attempts to prefetch answer keys during an active attempt.

## 3. PWA & Offline Shell (`@serwist/next`)
- **Web App Manifest (`public/manifest.webmanifest`):**
  - `name: "JamQuest"`, `short_name: "JamQuest"`, `display: "standalone"`
  - `background_color: "#F7F8FA"`, `theme_color: "#F7F8FA"`
  - App icons: `192×192`, `512×512` (maskable)
- **Service Worker Caching Strategy:**
  - **Precache:** Static app shell chunks, CSS, and self-hosted/Next-optimized font files.
  - **Cloudinary Question Diagrams:** `StaleWhileRevalidate` (max 100 entries, 14-day expiration) to reduce mobile data usage on repeat practice.
  - **API Responses:** `NetworkOnly` for `/api/v1/auth/*` and all `POST`/`PUT`/`DELETE` mutations; never cache sensitive tokens in the Service Worker Cache API.
- **Offline Exam Protection:**
  - Global `OfflineBanner` driven by `navigator.onLine` + `online`/`offline` window events.
  - Active CBT answers and dwell timings remain safely persisted in `sessionStorage` so a student can submit cleanly once mobile data reconnects.

## 4. Low-End Android Performance Budget
- First Load JS on `/`: `< 140 KB` gzipped.
- Core Web Vitals targets on 4G Moto G-class device: `LCP < 2.2s`, `CLS < 0.05`, `INP < 200ms`.
- Zero WebGL shaders, zero heavy particle canvases, zero `backdrop-blur` on scrolling containers.
- Optimize Cloudinary images with responsive `sizes` and graceful fallback to `DiagramDescription`.
