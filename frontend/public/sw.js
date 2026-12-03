const SHELL_CACHE = "jamquest-shell-v2";

self.addEventListener("install", (event) => {
  event.waitUntil(
    caches
      .open(SHELL_CACHE)
      .then((cache) => cache.addAll(["/", "/manifest.webmanifest"]))
  );
  self.skipWaiting();
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches.keys().then((keys) =>
      Promise.all(
        keys
          .filter((key) => key !== SHELL_CACHE)
          .map((key) => caches.delete(key))
      )
    )
  );
  self.clients.claim();
});

self.addEventListener("fetch", (event) => {
  const { request } = event;
  if (request.method !== "GET") return;

  const url = new URL(request.url);

  // Never intercept cross-origin requests (e.g., API calls or Cloudinary/CDN images).
  // Letting the browser load cross-origin <img> tags directly avoids CSP connect-src
  // blocks and opaque-response caching failures.
  if (url.origin !== self.location.origin) {
    return;
  }

  // Never cache API routes.
  if (url.pathname.startsWith("/api/")) {
    return;
  }

  // Network-first with shell cache fallback for same-origin static assets & root shell.
  if (url.pathname.startsWith("/_next/static/") || url.pathname === "/") {
    event.respondWith(
      fetch(request)
        .then((response) => {
          if (response.ok) {
            const copy = response.clone();
            caches.open(SHELL_CACHE).then((cache) => cache.put(request, copy));
          }
          return response;
        })
        .catch(async () => {
          const cached = await caches.match(request);
          return cached ?? Response.error();
        })
    );
  }
});
