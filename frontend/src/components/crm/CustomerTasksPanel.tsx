"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { EmptyState, buttonClass, primaryButtonClass } from "@/components/inventory/ui";
import { errorMessage } from "@/lib/api/problem";
import { listCustomerTasks, type FollowUpTask } from "@/lib/crm/tasks";

export function CustomerTasksPanel({
  customerId,
  canMutate,
}: {
  customerId: string;
  canMutate: boolean;
}) {
  const [items, setItems] = useState<FollowUpTask[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      listCustomerTasks(customerId)
        .then((rows) => {
          if (!cancelled) setItems(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) setError(errorMessage(caught));
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 0);
    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [customerId]);

  const open = items.filter((item) => item.status === "Open");

  return (
    <div className="mt-8">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="text-sm font-semibold">Follow-up tasks</h3>
        {canMutate ? (
          <Link
            href={`/app/more/tasks/new?customerId=${encodeURIComponent(customerId)}`}
            className={primaryButtonClass}
          >
            New task
          </Link>
        ) : null}
      </div>
      <p className="mt-1 text-xs text-muted">Retail reminders only — not medical advice.</p>
      {error ? <p className="mt-3 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading tasks…</EmptyState> : null}
      {!loading && !error && open.length === 0 ? (
        <EmptyState>No open follow-up tasks.</EmptyState>
      ) : null}
      {!loading && open.length > 0 ? (
        <ul className="mt-3 divide-y divide-line border border-line">
          {open.map((item) => (
            <li key={item.id}>
              <Link
                href={`/app/more/tasks/${item.id}`}
                className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
              >
                <div className="min-w-0">
                  <p className="truncate font-medium">{item.title}</p>
                  <p className="text-xs text-muted">Due {item.dueDate}</p>
                </div>
                <span className={buttonClass}>Open</span>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}
