# Loyalty Earn/Redeem Ledger Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Simple loyalty earn/redeem ledger when `LoyaltyEnabled`, with configurable points-per-currency-unit and redeem rate (no tiers).

**Architecture:** Pure math in `Domain/Pos/LoyaltyMath`; vertical slice `Features/Loyalty`; `LoyaltyAccounts` + `LoyaltyLedgerEntries`; auto-earn on linked sales; optional redeem-at-checkout via `Loyalty` payment; rates on `Organization`.

**Tech Stack:** .NET 10 Minimal APIs, EF Core 10 + Npgsql, FluentValidation, Next.js App Router.

## Global Constraints

- Money/qty: `decimal` / `numeric(19,4)` / `numeric(14,3)`; timestamps UTC; PKs `uuid`.
- Cross-tenant lookups return **404**.
- Loyalty mutations only when `LoyaltyEnabled`; otherwise **422**.
- Roles: earn/redeem/manual ledger = `CrmAccess`; reads = `AnyMember`; rates = Owner via org settings.
- Do not implement tasks/reports/audit UI here.

---

### Task 1: Domain LoyaltyMath

**Files:**
- Create: `backend/src/Tindafy.Api/Domain/Pos/LoyaltyMath.cs`
- Create: `backend/src/Tindafy.Api/Domain/Pos/LoyaltyEntryTypes.cs`
- Test: `backend/tests/Tindafy.UnitTests/Domain/Pos/LoyaltyMathTests.cs`

**Interfaces:**
- Produces: `EarnPoints(grandTotal, pointsPerCurrencyUnit)`, `RedeemCurrencyValue(points, currencyPerPoint)`, `ApplyEarn`/`ApplyRedeem` balance helpers returning `Result`

- [x] Write failing unit tests (floor earn, redeem value, insufficient balance, non-positive rates/points)
- [x] Implement LoyaltyMath + entry type constants
- [x] Verify tests pass

### Task 2: Org loyalty rate settings

**Files:**
- Modify: `Organization.cs`, `OrganizationConfiguration`, `OrgSettingsContracts`, endpoints, validators
- Modify: frontend `org/client.ts`, `OrgSettingsForm.tsx`, tests
- Migration: include rates with Task 3 migration

**Defaults:** `LoyaltyPointsPerCurrencyUnit = 1`, `LoyaltyCurrencyPerPoint = 0.01`

- [x] Extend settings contracts/API + Owner update
- [x] Frontend parse/save + form fields (shown when loyalty relevant)
- [x] Tests

### Task 3: Persistence + Loyalty API

**Files:**
- Create: `LoyaltyAccount`, `LoyaltyLedgerEntry` entities + EF configs
- Create: `Features/Loyalty/*` (contracts, validators, endpoints, `LoyaltyLedger` helper)
- Modify: `AppDbContext`, `Program.cs`
- Test: `LoyaltyTests.cs` integration

**API:**
- `GET /api/customers/{id}/loyalty` → balance + recent ledger (AnyMember)
- `POST /api/customers/{id}/loyalty/earn` → `{ points, note? }` (CrmAccess)
- `POST /api/customers/{id}/loyalty/redeem` → `{ points, note? }` returns currency value (CrmAccess)

- [x] Failing integration tests (disabled → 422, earn/redeem, insufficient, cross-tenant 404, roles)
- [x] Entities, migration, endpoints
- [x] Verify tests pass

### Task 4: Sale earn/redeem + void reverse

**Files:**
- Modify: `CompleteSaleRequest` / sync item (+ validators), `SaleCompleter`, void path
- Modify: `PaymentMethods` (+ Loyalty)
- Test: sales/loyalty integration

**Behavior:**
- When `LoyaltyEnabled` + `CustomerId`: auto-earn from `GrandTotal` using org rate; ledger `SaleId` set.
- Optional `LoyaltyPointsToRedeem`: redeem then add `Loyalty` payment for currency value; remaining payments cover rest.
- Void: reverse earn/redeem ledger entries for that sale (restore balance).

- [x] Failing tests
- [x] Implement
- [x] Verify tests pass

### Task 5: Customer loyalty UI

**Files:**
- Create: `frontend/src/lib/crm/loyalty.ts` + tests
- Modify: `CustomerForm.tsx` — balance, ledger, manual earn/redeem when org loyalty enabled

- [x] Client lib + tests
- [x] Detail panel wired to workspace settings flag
