"use client";

import { useEffect, useState } from "react";
import { WifiSlash } from "@phosphor-icons/react";

export function OfflineBanner() {
  const [offline, setOffline] = useState(false);

  useEffect(() => {
    const update = () => setOffline(!navigator.onLine);
    update();
    window.addEventListener("online", update);
    window.addEventListener("offline", update);
    return () => {
      window.removeEventListener("online", update);
      window.removeEventListener("offline", update);
    };
  }, []);

  if (!offline) return null;

  return (
    <div
      role="status"
      className="flex items-center justify-center gap-2 border-b border-[var(--color-status-warn)]/25 bg-[var(--color-status-warn-bg)] px-4 py-2 text-xs font-medium text-[var(--color-status-warn)]"
    >
      <WifiSlash size={16} weight="regular" />
      <span>
        You are offline. Active exam answers remain saved on this device until
        connection returns.
      </span>
    </div>
  );
}
