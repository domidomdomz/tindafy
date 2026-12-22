"use client";

import { useEffect, useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { demoLogin } from "@/lib/auth/client";
import { loadDemoSummary, resetDemo, type DemoSummary } from "@/lib/demo/client";
import { ProblemAlert } from "@/components/auth/ProblemAlert";

const roles = ["Owner", "Manager", "Cashier", "Inventory"] as const;

export function DemoSandbox() {
  const router = useRouter();
  const [summary, setSummary] = useState<DemoSummary | null>(null);
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [status, setStatus] = useState<string | null>(null);
  const [pendingRole, setPendingRole] = useState<string | null>(null);
  const [resetPending, setResetPending] = useState(false);
  const [isPending, startTransition] = useTransition();

  useEffect(() => {
    let cancelled = false;
    loadDemoSummary()
      .then((value) => {
        if (!cancelled) setSummary(value);
      })
      .catch(() => {
        if (!cancelled) setSummary(null);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  async function onLogin(role: (typeof roles)[number]) {
    setPendingRole(role);
    setProblem(null);
    setStatus(null);
    try {
      await demoLogin(role);
      startTransition(() => {
        router.replace("/app");
      });
    } catch (error) {
      setProblem(
        error instanceof ApiProblemError
          ? error.problem
          : { title: "Request failed", status: 0, detail: errorMessage(error) },
      );
      setPendingRole(null);
    }
  }

  async function onReset() {
    setResetPending(true);
    setProblem(null);
    setStatus(null);
    try {
      await demoLogin("Owner");
      await resetDemo();
      const next = await loadDemoSummary();
      setSummary(next);
      setStatus("Demo data restored to the snapshot.");
    } catch (error) {
      setProblem(
        error instanceof ApiProblemError
          ? error.problem
          : { title: "Request failed", status: 0, detail: errorMessage(error) },
      );
    } finally {
      setResetPending(false);
    }
  }

  const busy = pendingRole !== null || resetPending || isPending;

  return (
    <div className="mt-6 flex flex-col gap-4">
      <ProblemAlert problem={problem} />
      {status ? <p className="text-sm text-accent">{status}</p> : null}

      {summary ? (
        <p className="text-sm leading-6 text-muted">
          {summary.organizationName}: {summary.branchCount} branches, {summary.productCount}{" "}
          products, {summary.customerCount} customers, {summary.openTaskCount} open tasks.
        </p>
      ) : (
        <p className="text-sm leading-6 text-muted">
          One-click role logins seed a pharmacy-flavored OTC sandbox on first use.
        </p>
      )}

      <div className="flex flex-col gap-3">
        {roles.map((role) => (
          <button
            key={role}
            type="button"
            disabled={busy}
            onClick={() => void onLogin(role)}
            className="inline-flex h-12 items-center justify-center bg-stall px-4 text-sm font-medium text-stall-ink disabled:opacity-60"
          >
            {pendingRole === role ? `Signing in as ${role}…` : `Enter as ${role}`}
          </button>
        ))}
      </div>

      <button
        type="button"
        disabled={busy}
        onClick={() => void onReset()}
        className="inline-flex h-11 items-center justify-center border border-line bg-panel px-4 text-sm font-medium disabled:opacity-60"
      >
        {resetPending ? "Resetting demo…" : "Reset demo data"}
      </button>
    </div>
  );
}
