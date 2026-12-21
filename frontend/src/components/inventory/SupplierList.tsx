"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { listSuppliers, type Supplier } from "@/lib/inventory/suppliers";
import { useWorkspace } from "@/components/shell/workspace";
import { EmptyState, SectionCard, buttonClass, controlClass, primaryButtonClass } from "./ui";

export function SupplierList() {
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [query, setQuery] = useState("");
  const [items, setItems] = useState<Supplier[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      listSuppliers(query)
        .then((rows) => {
          if (!cancelled) setItems(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) setError(errorMessage(caught));
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 200);
    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [query]);

  return (
    <SectionCard title="Suppliers" body="Org-wide supplier master for purchase orders.">
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/more" className={buttonClass}>
          More
        </Link>
        {canMutate ? (
          <Link href="/app/more/suppliers/new" className={primaryButtonClass}>
            New supplier
          </Link>
        ) : null}
      </div>
      <div className="mt-4">
        <input
          type="search"
          value={query}
          onChange={(event) => {
            setError(null);
            setQuery(event.target.value);
          }}
          placeholder="Search suppliers"
          className={controlClass}
          aria-label="Search suppliers"
        />
      </div>
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading suppliers…</EmptyState> : null}
      {!loading && !error && items.length === 0 ? <EmptyState>No suppliers match.</EmptyState> : null}
      {!loading && items.length > 0 ? (
        <ul className="mt-4 divide-y divide-line border border-line">
          {items.map((item) => (
            <li key={item.id}>
              <Link
                href={`/app/more/suppliers/${item.id}`}
                className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
              >
                <div className="min-w-0">
                  <p className="truncate font-medium">{item.name}</p>
                  <p className="text-xs text-muted">
                    {[item.phone, item.email, item.isActive ? null : "inactive"].filter(Boolean).join(" · ") ||
                      "No contact"}
                  </p>
                </div>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </SectionCard>
  );
}
