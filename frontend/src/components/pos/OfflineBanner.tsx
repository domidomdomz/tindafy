"use client";

export function OfflineBanner({ online }: { online: boolean }) {
  if (online) return null;

  return (
    <div
      role="status"
      className="border border-line bg-stall px-3 py-2 text-sm text-stall-ink"
      data-testid="offline-banner"
    >
      <p className="font-medium">You are offline</p>
      <p className="mt-0.5 text-stall-muted">
        Checkout still works from the cached catalog. Sales queue locally until you reconnect.
        CRM, stock admin, and reports need a connection.
      </p>
    </div>
  );
}
