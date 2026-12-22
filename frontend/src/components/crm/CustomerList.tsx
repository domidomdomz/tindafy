"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { hasCrmAccess } from "@/lib/crm/access";
import { listCustomers, type Customer } from "@/lib/crm/customers";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  SectionCard,
  controlClass,
  primaryButtonClass,
} from "@/components/inventory/ui";

export function CustomerList() {
  const { session } = useWorkspace();
  const canMutate = hasCrmAccess(session.role);
  const [query, setQuery] = useState("");
  const [items, setItems] = useState<Customer[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      listCustomers(query)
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
    <SectionCard title="Customers" body="Retail customer records for optional sale linking.">
      <div className="mt-4 flex flex-wrap gap-2">
        {canMutate ? (
          <Link href="/app/customers/new" className={primaryButtonClass}>
            New customer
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
          placeholder="Search customers"
          className={controlClass}
          aria-label="Search customers"
        />
      </div>
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading customers…</EmptyState> : null}
      {!loading && !error && items.length === 0 ? <EmptyState>No customers match.</EmptyState> : null}
      {!loading && items.length > 0 ? (
        <ul className="mt-4 divide-y divide-line border border-line">
          {items.map((item) => (
            <li key={item.id}>
              <Link
                href={`/app/customers/${item.id}`}
                className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
              >
                <div className="min-w-0">
                  <p className="truncate font-medium">{item.name}</p>
                  <p className="text-xs text-muted">
                    {[item.phone, item.isActive ? null : "inactive"].filter(Boolean).join(" · ") ||
                      "No phone"}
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
