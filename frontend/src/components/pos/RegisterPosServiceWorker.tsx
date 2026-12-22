"use client";

import { useEffect } from "react";

export function RegisterPosServiceWorker() {
  useEffect(() => {
    if (typeof window === "undefined" || !("serviceWorker" in navigator)) return;
    if (process.env.NODE_ENV === "development") return;

    void navigator.serviceWorker.register("/sw.js").catch(() => {
      // Registration is best-effort; offline queue still works via IndexedDB.
    });
  }, []);

  return null;
}
