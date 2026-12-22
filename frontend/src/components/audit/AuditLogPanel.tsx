"use client";

import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { hasAuditAccess } from "@/lib/audit/access";
import { getAuditLog, type AuditEntry } from "@/lib/audit/client";
import { useWorkspace } from "@/components/shell/workspace";
import { EmptyState, SectionCard, buttonClass } from "@/components/inventory/ui";

function shortId(id: string): string {
  return id.slice(0, 8);
}

function formatWhen(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toISOString().replace("T", " ").replace(/\.\d+Z$/, "Z");
}

export function AuditLogPanel() {
  const { session } = useWorkspace();
  const canAudit = hasAuditAccess(session.role);
  const [items, setItems] = useState<AuditEntry[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(canAudit);
  const [loadingMore, setLoadingMore] = useState(false);
  const [hasMore, setHasMore] = useState(false);

  useEffect(() => {
    if (!canAudit) return;

    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      setError(null);
      getAuditLog({ take: 50 })
        .then((page) => {
          if (!cancelled) {
            setItems(page.items);
            setHasMore(page.items.length >= 50);
          }
        })
        .catch((caught: unknown) => {
          if (!cancelled) {
            setItems([]);
            setHasMore(false);
            setError(errorMessage(caught));
          }
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 0);

    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [canAudit]);

  async function loadOlder() {
    const oldest = items[items.length - 1];
    if (!oldest) return;
    setLoadingMore(true);
    setError(null);
    try {
      const page = await getAuditLog({ take: 50, before: oldest.createdAt });
      setItems((prev) => [...prev, ...page.items]);
      setHasMore(page.items.length >= 50);
    } catch (caught: unknown) {
      setError(errorMessage(caught));
    } finally {
      setLoadingMore(false);
    }
  }

  if (!canAudit) {
    return (
      <section className="border border-line bg-panel p-4">
        <h1 className="text-2xl font-semibold tracking-tight">Audit log</h1>
        <p className="mt-2 text-sm leading-6 text-muted">
          The audit log is available to the Owner role only.
        </p>
      </section>
    );
  }

  return (
    <section className="space-y-4">
      <div className="border border-line bg-panel p-4">
        <h1 className="text-2xl font-semibold tracking-tight">Audit log</h1>
        <p className="mt-2 text-sm leading-6 text-muted">
          Append-only history of sensitive changes. Newest first. UTC timestamps.
        </p>
      </div>

      <SectionCard title="Entries" body="Voids, stock changes, purchasing, settings, and user or branch updates.">
        {loading ? <p className="mt-3 text-sm text-muted">Loading…</p> : null}
        {error ? <p className="mt-3 text-sm text-danger">{error}</p> : null}
        {!loading && !error && items.length === 0 ? (
          <EmptyState message="No audit entries yet." />
        ) : null}
        {!loading && items.length > 0 ? (
          <ul className="mt-3 divide-y divide-line border border-line">
            {items.map((row) => (
              <li key={row.id} className="px-3 py-3 text-sm">
                <div className="flex flex-wrap items-baseline justify-between gap-2">
                  <span className="font-medium">{row.action}</span>
                  <span className="text-xs text-muted">{formatWhen(row.createdAt)}</span>
                </div>
                <p className="mt-1 text-muted">
                  {row.entityType} · {shortId(row.entityId)} · actor {shortId(row.actorUserId)}
                </p>
                {row.details ? <p className="mt-1 text-xs leading-5">{row.details}</p> : null}
              </li>
            ))}
          </ul>
        ) : null}
        {hasMore ? (
          <button
            type="button"
            className={`mt-3 ${buttonClass}`}
            disabled={loadingMore}
            onClick={() => void loadOlder()}
          >
            {loadingMore ? "Loading…" : "Load older"}
          </button>
        ) : null}
      </SectionCard>
    </section>
  );
}
