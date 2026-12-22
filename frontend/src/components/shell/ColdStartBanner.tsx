"use client";

import { useEffect, useState } from "react";
import { coldStartMonitor } from "@/lib/api/cold-start";

export function ColdStartBanner({ visible }: { visible: boolean }) {
  if (!visible) return null;

  return (
    <div
      role="status"
      aria-live="polite"
      className="pointer-events-none fixed inset-x-0 top-0 z-50 border-b border-line bg-panel/95 px-4 py-2 text-center text-sm text-ink shadow-sm backdrop-blur-sm"
      data-testid="cold-start-banner"
    >
      <p className="font-medium">Waking demo server…</p>
      <p className="mt-0.5 text-xs text-muted">
        Free-tier hosts may cold-start. Live POS should use an always-warm API.
      </p>
    </div>
  );
}

function isApiUrl(input: RequestInfo | URL): boolean {
  const raw =
    typeof input === "string" ? input : input instanceof URL ? input.href : input.url;
  try {
    const url = new URL(raw, window.location.origin);
    return url.pathname === "/api" || url.pathname.startsWith("/api/");
  } catch {
    return raw.includes("/api/");
  }
}

/** Mount once near the root so login, demo, and workspace share one banner. */
export function ColdStartBannerHost({ children }: { children: React.ReactNode }) {
  const [visible, setVisible] = useState(coldStartMonitor.visible);

  useEffect(() => coldStartMonitor.subscribe(setVisible), []);

  // Patch window.fetch in this client module so the monitor singleton that the
  // banner subscribes to is the same instance that tracks in-flight /api calls
  // (avoids duplicate-module singleton splits with apiRequest imports).
  useEffect(() => {
    const original = window.fetch.bind(window);
    window.fetch = ((input: RequestInfo | URL, init?: RequestInit) => {
      if (!isApiUrl(input)) {
        return original(input, init);
      }
      const end = coldStartMonitor.begin();
      return original(input, init).finally(end);
    }) as typeof fetch;

    return () => {
      window.fetch = original;
    };
  }, []);

  return (
    <>
      <ColdStartBanner visible={visible} />
      {children}
    </>
  );
}
