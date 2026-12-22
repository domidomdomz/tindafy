"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { PendingSyncBadge } from "@/components/pos/OfflineQueuePanel";
import { useOptionalOfflineQueue } from "@/components/pos/OfflineQueueProvider";

export const workspaceNav = [
  { href: "/app", label: "Dashboard" },
  { href: "/app/pos", label: "POS" },
  { href: "/app/stock", label: "Stock" },
  { href: "/app/customers", label: "Customers" },
  { href: "/app/more", label: "More" },
] as const;

export function isNavActive(pathname: string, href: string): boolean {
  if (href === "/app") return pathname === "/app";
  if (href === "/app/more") {
    return pathname.startsWith("/app/more") || pathname.startsWith("/app/settings");
  }
  if (href === "/app/stock") {
    return pathname === "/app/stock" || pathname.startsWith("/app/stock/");
  }
  return pathname === href || pathname.startsWith(`${href}/`);
}

function NavIcon({ label }: { label: (typeof workspaceNav)[number]["label"] }) {
  return (
    <svg
      viewBox="0 0 24 24"
      aria-hidden="true"
      className="h-5 w-5"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.75"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      {label === "Dashboard" ? <path d="M4 4h7v7H4zM13 4h7v5h-7zM13 11h7v9h-7zM4 13h7v7H4z" /> : null}
      {label === "POS" ? (
        <>
          <rect x="4" y="3" width="16" height="12" />
          <path d="M7 19h10M8 15v2M16 15v2M7 7h10" />
        </>
      ) : null}
      {label === "Stock" ? (
        <>
          <path d="M4 8l8-4 8 4-8 4-8-4z" />
          <path d="M4 12l8 4 8-4M4 16l8 4 8-4" />
        </>
      ) : null}
      {label === "Customers" ? (
        <>
          <circle cx="12" cy="8" r="3" />
          <path d="M5 19c1.4-3 3.8-4.5 7-4.5S17.6 16 19 19" />
        </>
      ) : null}
      {label === "More" ? (
        <>
          <path d="M5 7h14M5 12h14M5 17h14" />
        </>
      ) : null}
    </svg>
  );
}

export function WorkspaceNav({
  variant,
  accent,
}: {
  variant: "bottom" | "side";
  accent: string;
}) {
  const pathname = usePathname();
  const offlineQueue = useOptionalOfflineQueue();
  const pendingCount = offlineQueue?.pendingCount ?? 0;

  if (variant === "bottom") {
    return (
      <nav
        aria-label="Workspace"
        className="fixed inset-x-0 bottom-0 z-20 border-t border-line bg-panel lg:hidden"
        style={{ paddingBottom: "env(safe-area-inset-bottom)" }}
      >
        <ul className="flex h-16">
          {workspaceNav.map((item) => {
            const active = isNavActive(pathname, item.href);
            return (
              <li key={item.href} className="min-w-0 flex-1">
                <Link
                  href={item.href}
                  aria-current={active ? "page" : undefined}
                  className={`relative flex h-full flex-col items-center justify-center gap-1 px-1 text-[11px] font-medium ${
                    active ? "text-ink" : "text-muted"
                  }`}
                >
                  <span
                    className="absolute inset-x-2 top-0 h-0.5"
                    style={{ backgroundColor: active ? accent : "transparent" }}
                  />
                  <span className="relative">
                    <NavIcon label={item.label} />
                    {item.label === "POS" ? <PendingSyncBadge count={pendingCount} /> : null}
                  </span>
                  {item.label}
                </Link>
              </li>
            );
          })}
        </ul>
      </nav>
    );
  }

  return (
    <nav aria-label="Workspace" className="flex flex-1 flex-col gap-1 px-3">
      {workspaceNav.map((item) => {
        const active = isNavActive(pathname, item.href);
        return (
          <Link
            key={item.href}
            href={item.href}
            aria-current={active ? "page" : undefined}
            className={`relative flex items-center gap-3 border-l-2 px-3 py-2.5 text-sm font-medium ${
              active ? "text-white" : "border-transparent text-stall-muted"
            }`}
            style={active ? { borderColor: accent } : undefined}
          >
            <span className="relative">
              <NavIcon label={item.label} />
              {item.label === "POS" ? <PendingSyncBadge count={pendingCount} /> : null}
            </span>
            {item.label}
            {item.label === "POS" && pendingCount > 0 ? (
              <span className="ml-auto text-xs text-stall-muted">{pendingCount}</span>
            ) : null}
          </Link>
        );
      })}
    </nav>
  );
}
