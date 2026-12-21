---
name: Phase 2 Catalog, Inventory & Purchasing
overview: Implement products/variants, per-branch stock, lots with FEFO, suppliers, full purchase-order workflow with partial goods receipt into stock, transfers, adjustments, and mobile inventory/purchasing UI.
todos:
  - id: phase2-products
    content: "Task 2.1: Products & variants vertical slice with SKU/barcode search and TrackStock/TrackExpiry flags"
    status: completed
  - id: phase2-stock-adjustments
    content: "Task 2.2: Per-branch StockItem + Adjust movements ledger with concurrency (PoReceive written by Purchasing)"
    status: completed
  - id: phase2-lots-fefo
    content: "Task 2.3: Lots + TDD FEFO allocation in Domain/Pos + near-expiry queries"
    status: completed
  - id: phase2-suppliers
    content: "Task 2.4: Suppliers master CRUD/search with soft-deactivate when referenced"
    status: completed
  - id: phase2-purchase-orders
    content: "Task 2.5: Purchase orders Draft→Ordered, sequential PO numbers, cancel rules, xmin concurrency"
    status: completed
  - id: phase2-goods-receipt
    content: "Task 2.6: Partial/full goods receipt against PO, lots on receive, no over-receive, CloseShort, cost update flag"
    status: completed
  - id: phase2-transfers
    content: "Task 2.7: Atomic inter-branch stock transfers with lot support"
    status: completed
  - id: phase2-inventory-ui
    content: "Task 2.8: Mobile catalog/stock/suppliers/PO receive UI including low-stock, near-expiry, open POs"
    status: completed
isProject: false
---

# Phase 2: Catalog, Inventory & Purchasing

> Expand into bite-sized TDD steps in `docs/PLAN.md` before executing. Spec: [docs/SPEC.md](../../docs/SPEC.md) Flows A & A2.

**Goal:** Branch-scoped inventory with optional lots/FEFO, **suppliers + purchase orders with partial/full goods receipt**, low-stock/near-expiry/open-PO alerts, and mobile stock/purchasing UI.

## Constraints
- Stock and lots are per `BranchId` inside `OrganizationId`.
- Quantities `numeric(14,3)`; money `numeric(19,4)`.
- Cross-tenant access → 404. Inventory/Purchasing mutations require `InventoryAccess` (Owner/Manager/Inventory).
- Primary inbound path is **PO → Goods Receipt**. `Adjust` is for corrections only — not normal purchasing.
- No over-receive (`422`). Cancel only if zero received. Purchasing is **online-only**.
- No AP supplier payment runs / invoice matching (out of scope).
- Pharmacy disclaimer: no Rx workflows; expiry is operational FEFO only.

## PO status machine
`Draft` → `Ordered` → `PartiallyReceived` → `Received`  
`Draft` | `Ordered` → `Cancelled` (only if cumulative received qty is 0)  
`PartiallyReceived` → `Received` via full receive **or** `CloseShort`

## Tasks
1. Products & variants CRUD + search  
2. Stock items & adjust movements  
3. Lots + FEFO pure domain + near-expiry  
4. Suppliers master  
5. Purchase orders (draft/order/cancel)  
6. Goods receipt into stock/lots  
7. Branch transfers  
8. Mobile UI (catalog, suppliers, POs, alerts)  
