"use client";

import { useEffect } from "react";

/**
 * Registers the JamQuest service worker (see `public/sw.js`).
 *
 * Runs in production builds by default. Set `NEXT_PUBLIC_SW_ENABLED=true` to
 * exercise the offline shell against `next dev` as well. Registration failures
 * are logged once and swallowed: a browser that blocks service workers must
 * still get a fully usable app.
 */
export function ServiceWorkerRegistrar() {
  useEffect(() => {
    if (typeof window === "undefined") return;
    if (!("serviceWorker" in navigator)) return;

    const enabled =
      process.env.NODE_ENV === "production" ||
      process.env.NEXT_PUBLIC_SW_ENABLED === "true";
    if (!enabled) return;

    let cancelled = false;

    const register = async () => {
      try {
        const registration = await navigator.serviceWorker.register("/sw.js", {
          scope: "/",
        });
        if (cancelled) return;

        // Pick up a new build without making the student close every tab.
        registration.addEventListener("updatefound", () => {
          const installing = registration.installing;
          if (!installing) return;
          installing.addEventListener("statechange", () => {
            if (
              installing.state === "installed" &&
              navigator.serviceWorker.controller
            ) {
              installing.postMessage("SKIP_WAITING");
            }
          });
        });
      } catch (error) {
        console.warn("[jamquest] service worker registration failed", error);
      }
    };

    void register();

    return () => {
      cancelled = true;
    };
  }, []);

  return null;
}
