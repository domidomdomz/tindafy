---
name: Phase 2 Catalog & Inventory
overview: Implement products/variants, per-branch stock, lots with FEFO expiry, stock movements, branch transfers, and mobile inventory UI for Tindafy.
todos:
  - id: phase2-products
    content: "Task 2.1: Products & variants vertical slice with SKU/barcode search and TrackStock/TrackExpiry flags"
    status: pending
  - id: phase2-stock-movements
    content: "Task 2.2: Per-branch StockItem + append-only stock movements (receive/adjust) with concurrency"
    status: pending
  - id: phase2-lots-fefo
    content: "Task 2.3: Lots + TDD FEFO allocation in Domain/Pos + near-expiry queries"
    status: pending
  - id: phase2-transfers
    content: "Task 2.4: Atomic inter-branch stock transfers with lot support"
    status: pending
  - id: phase2-inventory-ui
    content: "Task 2.5: Mobile catalog/stock UI including low-stock and near-expiry lists"
    status: pending
---

# Phase 2: Catalog & Inventory

> Expand into bite-sized TDD steps in `docs/PLAN.md` before executing. Spec: [docs/SPEC.md](../../docs/SPEC.md).

**Goal:** Branch-scoped inventory with optional lots/FEFO, low-stock and near-expiry alerts, and mobile stock ops UI.

## Constraints
- Stock and lots are per `BranchId` inside `OrganizationId`.
- Quantities `numeric(14,3)`; money `numeric(19,4)`.
- Cross-tenant access → 404. Inventory mutations require `InventoryAccess` (or Owner/Manager).
- Pharmacy disclaimer: no Rx workflows; expiry is operational FEFO only.

## Tasks
1. Products & variants CRUD + search
2. Stock items & movements ledger
3. Lots + FEFO pure domain + near-expiry
4. Branch transfers
5. Mobile UI
