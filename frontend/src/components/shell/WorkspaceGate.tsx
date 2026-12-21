"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { errorMessage } from "@/lib/api/problem";
import { loadSession, refreshSession, type AuthSession } from "@/lib/auth/client";
import { loadOrgSettings } from "@/lib/org/client";
import { safeAccent } from "@/lib/money";
import { AppShell } from "./AppShell";

export function WorkspaceGate({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const [session, setSession] = useState<AuthSession | null>(null);
  const [accent, setAccent] = useState(safeAccent(null));
  const [failure, setFailure] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function restore() {
      try {
        let current = await loadSession();
        if (!current) current = await refreshSession();
        if (cancelled) return;
        if (!current) {
          router.replace("/login");
          return;
        }
        setSession(current);
        try {
          const settings = await loadOrgSettings();
          if (!cancelled) setAccent(safeAccent(settings.accentColorHex));
        } catch {
          // The shell still works if branding cannot be loaded.
        }
      } catch (caught) {
        if (!cancelled) setFailure(errorMessage(caught));
      }
    }

    void restore();
    return () => {
      cancelled = true;
    };
  }, [router]);

  if (failure) {
    return (
      <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center px-5">
        <h1 className="text-2xl font-semibold">Tindafy</h1>
        <p className="mt-3 text-sm leading-6 text-danger">{failure}</p>
        <a href="/login" className="mt-6 text-sm font-medium underline">
          Back to sign in
        </a>
      </main>
    );
  }

  if (!session) {
    return (
      <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center px-5">
        <p className="text-sm text-muted">Checking your session…</p>
      </main>
    );
  }

  return (
    <AppShell session={session} setSession={setSession} accent={accent} setAccent={setAccent}>
      {children}
    </AppShell>
  );
}
