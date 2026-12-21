"use client";

import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { selectBranch } from "@/lib/auth/client";
import { loadBranches, type Branch } from "@/lib/org/client";
import { useWorkspace } from "./workspace";

export function BranchSwitcher() {
  const { session, setSession } = useWorkspace();
  const [branches, setBranches] = useState<Branch[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    loadBranches()
      .then((list) => {
        if (!cancelled) setBranches(list);
      })
      .catch((caught: unknown) => {
        if (!cancelled) setError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, []);

  async function onChange(branchId: string) {
    setPending(true);
    setError(null);
    try {
      setSession(await selectBranch(branchId));
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setPending(false);
    }
  }

  return (
    <div>
      <label htmlFor="branch" className="mb-1 block text-xs font-medium uppercase tracking-wide text-muted">
        Branch
      </label>
      <select
        id="branch"
        className="h-10 w-full border border-line bg-panel px-2 text-sm"
        value={session.branchId ?? ""}
        disabled={pending || branches === null}
        onChange={(event) => {
          if (event.target.value) void onChange(event.target.value);
        }}
      >
        <option value="" disabled>
          {branches === null ? "Loading branches" : "Select a branch"}
        </option>
        {branches?.map((branch) => (
          <option
            key={branch.id}
            value={branch.id}
            disabled={!branch.isActive && branch.id !== session.branchId}
          >
            {branch.name} ({branch.code})
            {branch.isActive ? "" : " inactive"}
          </option>
        ))}
      </select>
      {error ? <p className="mt-1 text-sm text-danger">{error}</p> : null}
    </div>
  );
}
