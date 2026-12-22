"use client";

import { OfflineQueueProvider } from "@/components/pos/OfflineQueueProvider";
import { RegisterPosServiceWorker } from "@/components/pos/RegisterPosServiceWorker";
import type { AuthSession } from "@/lib/auth/client";
import { BranchSwitcher } from "./BranchSwitcher";
import { WorkspaceNav } from "./nav";
import { WorkspaceProvider } from "./workspace";

export function AppShell({
  session,
  setSession,
  accent,
  setAccent,
  children,
}: {
  session: AuthSession;
  setSession: (session: AuthSession) => void;
  accent: string;
  setAccent: (accent: string) => void;
  children: React.ReactNode;
}) {
  return (
    <WorkspaceProvider value={{ session, setSession, accent, setAccent }}>
      <OfflineQueueProvider>
        <RegisterPosServiceWorker />
        <div className="min-h-dvh lg:grid lg:grid-cols-[240px_minmax(0,1fr)]">
          <aside className="hidden min-h-dvh flex-col bg-stall text-stall-ink lg:flex">
            <div className="px-5 pb-4 pt-6">
              <p className="text-xl font-semibold">Tindafy</p>
              <p className="mt-1 text-xs text-stall-muted">Retail workspace · PHP</p>
            </div>
            <WorkspaceNav variant="side" accent={accent} />
            <div className="px-5 py-4 text-xs leading-5 text-stall-muted">
              <p className="font-medium text-stall-ink">{session.role}</p>
              <p className="truncate">{session.email}</p>
              {session.isDemo ? <p>Demo shop</p> : null}
            </div>
          </aside>
          <div className="flex min-h-dvh min-w-0 flex-col pb-16 lg:pb-0">
            <header className="border-b border-line bg-panel">
              <div className="h-1" style={{ backgroundColor: accent }} />
              <div className="flex items-start justify-between gap-3 px-4 py-3">
                <div className="min-w-0">
                  <p className="text-lg font-semibold tracking-tight lg:sr-only">Tindafy</p>
                  <p className="truncate text-xs text-muted">{session.email}</p>
                </div>
                <p className="shrink-0 text-right text-xs leading-5">
                  <span className="block font-medium">{session.role}</span>
                  <span className="text-muted">{session.isDemo ? "Demo · PHP" : "PHP"}</span>
                </p>
              </div>
              <div className="px-4 pb-3">
                <BranchSwitcher />
              </div>
            </header>
            <main id="workspace-main" className="min-w-0 flex-1 px-4 py-4">
              {children}
            </main>
          </div>
          <WorkspaceNav variant="bottom" accent={accent} />
        </div>
      </OfflineQueueProvider>
    </WorkspaceProvider>
  );
}
