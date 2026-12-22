"use client";

import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { EmptyState, Field, buttonClass, controlClass, primaryButtonClass } from "@/components/inventory/ui";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import {
  earnLoyaltyPoints,
  getLoyaltyAccount,
  redeemLoyaltyPoints,
  type LoyaltyAccount,
} from "@/lib/crm/loyalty";
import { formatMoney } from "@/lib/money";

export function CustomerLoyaltyPanel({
  customerId,
  canMutate,
  currencyCode = "PHP",
}: {
  customerId: string;
  canMutate: boolean;
  currencyCode?: string;
}) {
  const [account, setAccount] = useState<LoyaltyAccount | null>(null);
  const [points, setPoints] = useState("");
  const [note, setNote] = useState("");
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    getLoyaltyAccount(customerId)
      .then((loaded) => {
        if (!cancelled) setAccount(loaded);
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [customerId]);

  async function mutate(kind: "earn" | "redeem") {
    const value = Number(points);
    if (!Number.isFinite(value) || value <= 0) {
      setProblem({
        title: "Check points",
        status: 400,
        detail: "Enter a points amount greater than zero.",
        code: "validation_error",
      });
      return;
    }

    setPending(true);
    setProblem(null);
    try {
      const next =
        kind === "earn"
          ? await earnLoyaltyPoints(customerId, value, note.trim() || null)
          : await redeemLoyaltyPoints(customerId, value, note.trim() || null);
      setAccount(next);
      setPoints("");
      setNote("");
    } catch (caught) {
      setProblem(
        caught instanceof ApiProblemError
          ? caught.problem
          : { title: "Request failed", status: 0, detail: errorMessage(caught) },
      );
    } finally {
      setPending(false);
    }
  }

  if (loadError) {
    return <p className="mt-4 text-sm text-danger">{loadError}</p>;
  }
  if (!account) {
    return <p className="mt-4 text-sm text-muted">Loading loyalty…</p>;
  }

  return (
    <div className="mt-8">
      <h3 className="text-sm font-semibold">Loyalty</h3>
      <p className="mt-1 text-sm text-muted">
        Balance {account.balance} pts ({formatMoney(account.balanceCurrencyValue, currencyCode)})
      </p>

      {canMutate ? (
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          <Field id="loyaltyPoints" label="Points">
            <input
              id="loyaltyPoints"
              className={controlClass}
              inputMode="decimal"
              value={points}
              disabled={pending}
              onChange={(event) => setPoints(event.target.value)}
            />
          </Field>
          <Field id="loyaltyNote" label="Note">
            <input
              id="loyaltyNote"
              className={controlClass}
              value={note}
              disabled={pending}
              onChange={(event) => setNote(event.target.value)}
            />
          </Field>
          <div className="flex flex-wrap gap-2 sm:col-span-2">
            <button
              type="button"
              className={primaryButtonClass}
              disabled={pending}
              onClick={() => void mutate("earn")}
            >
              Earn
            </button>
            <button
              type="button"
              className={buttonClass}
              disabled={pending}
              onClick={() => void mutate("redeem")}
            >
              Redeem
            </button>
          </div>
          <ProblemAlert problem={problem} />
        </div>
      ) : null}

      {account.entries.length === 0 ? (
        <EmptyState>No loyalty ledger entries yet.</EmptyState>
      ) : (
        <ul className="mt-3 divide-y divide-line border border-line">
          {account.entries.map((entry) => (
            <li key={entry.id} className="flex items-center justify-between gap-3 px-3 py-3 text-sm">
              <div>
                <p className="font-medium">
                  {entry.entryType} · {entry.points} pts
                </p>
                <p className="text-xs text-muted">
                  {new Date(entry.createdAt).toLocaleString()}
                  {entry.note ? ` · ${entry.note}` : ""}
                </p>
              </div>
              <p className="font-mono text-muted">{entry.balanceAfter}</p>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
