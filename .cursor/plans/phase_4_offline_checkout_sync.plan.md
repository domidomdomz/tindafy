---
name: Phase 4 Offline Checkout Sync
overview: Add PWA catalog/stock snapshots, IndexedDB offline sale queue, idempotent POST /api/sales/sync with accept/reject results, and conflict UX.
todos:
  - id: phase4-snapshot-api
    content: "Task 4.1: Branch-scoped catalog/stock snapshot API for PWA cache"
    status: completed
  - id: phase4-sync-endpoint
    content: "Task 4.2: Idempotent POST /api/sales/sync + SaleSyncBatches logging"
    status: completed
  - id: phase4-conflict-tests
    content: "Task 4.3: Integration tests for insufficient stock, duplicate SaleId, unknown SKU, inactive branch"
    status: completed
  - id: phase4-offline-queue-ui
    content: "Task 4.4: IndexedDB queue, pending badge, retry/discard UX, offline banner"
    status: completed
  - id: phase4-sync-verification
    content: "Task 4.5: End-to-end offline→online sync verification (tests; Playwright may complete in Phase 6)"
    status: completed
isProject: false
---

# Phase 4: Offline Checkout Sync

> Expand into bite-sized TDD steps before executing. Spec: [docs/SPEC.md](../../docs/SPEC.md) Flow C.

**Goal:** Cashiers can complete checkouts offline and sync idempotently; server on-hand at accept time wins; rejects stay local for fix/retry.

## Constraints
- Offline = checkout only. No offline CRM/reports/transfers/settings.
- Client `SaleId` (uuid) is the idempotency key per organization.
- Never silently last-write-wins stock conflicts.
