# Reports Dashboard Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Owner/Manager dashboard KPIs, sales reports (day/week/month/custom), inventory alerts report, and branch rollup — on-screen only.

**Architecture:** Vertical slice `Features/Reports` with read-only aggregation endpoints under `ReportsAccess`. Period math in pure helpers (unit-tested). Optional `branchId` query: omit = all-branches rollup; set = single branch. Sales exclude `Voided`. UTC day boundaries via `IClock`.

**Tech Stack:** .NET 10 Minimal APIs, EF Core 10 + Npgsql, FluentValidation, Next.js App Router.

## Global Constraints

- `ReportsAccess` = Owner/Manager only; Cashier/Inventory → 403 on report APIs.
- Money: `decimal` / `numeric(19,4)`; display AwayFromZero 2 dp on frontend.
- Cross-tenant branch/product/cashier filters that resolve to no data → empty aggregates (not 403); unknown foreign org entities → treat as empty or 404 per existing tenancy (branch in another org → empty via tenant filter).
- Sales reports on-screen only (no CSV/PDF).
- Do not implement audit log (Task 5.5).
- Timestamps UTC; “today” = UTC calendar date from `IClock`.

## File map

| File | Responsibility |
|------|----------------|
| `Features/Reports/ReportPeriod.cs` | Resolve day/week/month/custom → `[fromUtc, toUtcExclusive)` |
| `Features/Reports/ReportContracts.cs` | DTOs |
| `Features/Reports/ReportValidators.cs` | Query validation |
| `Features/Reports/ReportEndpoints.cs` | GET dashboard, sales, inventory |
| `frontend/src/lib/reports/*` | Client parse + fetch + access helper |
| `frontend/.../DashboardHome.tsx` | KPI cards for ReportsAccess |
| `frontend/.../app/more/reports/*` | Sales + inventory report UI |
| `MoreMenu.tsx` | Link for Owner/Manager |

---

### Task 1: Period helpers + validators (unit tests)

**Files:**
- Create: `backend/src/Tindafy.Api/Features/Reports/ReportPeriod.cs`
- Create: `backend/src/Tindafy.Api/Features/Reports/ReportContracts.cs`
- Create: `backend/src/Tindafy.Api/Features/Reports/ReportValidators.cs`
- Test: `backend/tests/Tindafy.UnitTests/Features/Reports/ReportPeriodTests.cs`
- Test: `backend/tests/Tindafy.UnitTests/Features/Reports/ReportValidatorsTests.cs`

**Behavior:**
- Periods: `day` | `week` | `month` | `custom` (case-insensitive).
- `day`: UTC date of `asOf` → `[00:00Z, next day 00:00Z)`.
- `week`: Monday 00:00Z of week containing `asOf` through next Monday (ISO-style Monday start).
- `month`: first of month 00:00Z through first of next month.
- `custom`: requires `from` + `to` as `DateOnly`; range is `[from 00:00Z, to+1 day 00:00Z)`; reject if `to < from` or span > 366 days.
- Sales query validator: period required; custom needs from/to; optional Guid filters.

- [x] Write failing unit tests
- [x] Implement helpers + validators + contracts
- [x] Verify tests pass

---

### Task 2: Dashboard + sales + inventory report APIs (integration)

**Files:**
- Create: `backend/src/Tindafy.Api/Features/Reports/ReportEndpoints.cs`
- Modify: `Program.cs` → `MapReportEndpoints()`
- Test: `backend/tests/Tindafy.IntegrationTests/Features/ReportsTests.cs`

**API:**
- `GET /api/reports/dashboard?branchId=` → `DashboardKpiResponse`
  - `salesTotalToday`, `ticketCountToday` (Completed only, UTC today)
  - `lowStockCount` (active products with `TrackStock`, qty ≤ org threshold; variant rows count separately)
  - `nearExpiryCount` (lots qty > 0, expiry ≤ asOf + ExpiryWarnWithinDays)
  - `openTaskCount` (Status = Open, org-wide)
  - `branchId` echo null = rollup
- `GET /api/reports/sales?period=&from=&to=&branchId=&cashierUserId=&productId=` → `SalesReportResponse`
  - `fromUtc`, `toUtcExclusive`, `salesTotal`, `ticketCount`, `lines[]` optional summary by sale or aggregate + top lines
  - Prefer: list of sale summaries (`id`, `completedAt`, `branchId`, `cashierUserId`, `grandTotal`, `status`) for on-screen table + header totals
  - Filter product via any SaleLine matching productId
  - Exclude Voided
- `GET /api/reports/inventory?branchId=` → `InventoryReportResponse`
  - `onHand[]` (stock rows with product name/sku)
  - `lowStock[]`
  - `nearExpiry[]` (FEFO ordered)
  - `openPurchaseOrders[]` (Ordered | PartiallyReceived; include supplier name, branchId, number, status)

**Auth:** all three `RequireAuthorization(ReportsAccess)`.

- [x] Write failing integration tests (KPIs, rollup vs branch, void excluded, period filters, roles 403, inventory alerts)
- [x] Implement endpoints
- [x] Verify tests pass

---

### Task 3: Frontend dashboard + reports pages

**Files:**
- Create: `frontend/src/lib/reports/access.ts`, `client.ts`, `client.test.ts`
- Modify: `DashboardHome.tsx`
- Create: `frontend/src/components/reports/SalesReportPanel.tsx`, `InventoryReportPanel.tsx`
- Create: pages under `frontend/src/app/(workspace)/app/more/reports/`
- Modify: `MoreMenu.tsx`

**UI:**
- Dashboard: if ReportsAccess, load KPIs; show sales total, tickets, low-stock, near-expiry, open tasks; note active branch vs rollup (use optional branch filter = session.branchId when set, else rollup — or toggle). Prefer: when branch selected, scope to that branch; when no branch, rollup.
- Reports page: tabs Sales | Inventory; period chips; filters; no export buttons.
- Cashier/Inventory: no reports More link; dashboard stays minimal (no sales KPIs API call).

- [x] Client helpers + tests
- [x] Dashboard KPIs
- [x] Reports UI + More link
- [x] `npm --prefix frontend test` + lint for touched files
