---
name: Phase 3 Online POS
overview: Implement online checkout, Domain/Pos sale math, manual payment recording, operational receipts, void rules, and mobile POS UI.
todos:
  - id: phase3-domain-pos
    content: "Task 3.1: TDD Domain/Pos sale, tax, payment validation, and void reversal helpers"
    status: completed
  - id: phase3-sales-slice
    content: "Task 3.2: Sales vertical slice completing sales with atomic stock/lot decrement"
    status: completed
  - id: phase3-payments-receipt
    content: "Task 3.3: Manual payments (Cash/GCash/Card/BankTransfer/Other) + operational receipt DTO"
    status: completed
  - id: phase3-void
    content: "Task 3.4: Void rules (Owner/Manager; optional cashier same-day via org setting)"
    status: completed
  - id: phase3-pos-ui
    content: "Task 3.5: Mobile POS cart, pay sheet, and receipt screens"
    status: completed
isProject: false
---

# Phase 3: Online POS

> Expand into bite-sized TDD steps before executing. Spec: [docs/SPEC.md](../../docs/SPEC.md).

**Goal:** Online branch POS with manual payments, operational receipts (not BIR), and role-aware voids.

## Constraints
- `PosAccess` for checkout. Snapshot product name/SKU/price onto sale lines.
- No live PSP. `IPaymentProvider` seam only.
- Server stock is decremented only on completed online sale (offline sync is Phase 4).
