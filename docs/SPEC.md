# Tindafy — Retail CRM + POS Product & Technical Specification (v1)

Date: 2026-12-21  
Status: Ready for review  
Revised: 2026-12-21 — added fuller suppliers + purchase-order / goods-receipt workflow (Flow A2)

## 1. Goals

1. Provide a **mobile-first, multi-tenant retail CRM + POS web application** with inventory and sales tracking, built as a modular monolith with vertical slices (`.NET 10 LTS` + PostgreSQL 16 + Next.js App Router).
2. Support **self-service organization onboarding** (`/register`) and **zero-friction public demo access** (`/demo`) with one-click role logins, resettable demo data, and org-level customization so prospective shop owners and recruiters can test workflows immediately.
3. Deliver **multi-branch** operations: per-branch stock and sales, owner/manager rollups across branches, **suppliers + purchase orders with partial goods receipt**, and pharmacy-flavored demo data (OTC/sundries) with lots, expiry, and FEFO guidance.
4. Support **offline checkout only**: cashiers can complete sales from a cached catalog/stock snapshot and sync when online; CRM, reports, transfers, and settings remain online-only.
5. Run entirely on **$0 free-tier cloud platforms** (Vercel, Koyeb/Cloud Run/Render, Neon PostgreSQL, Cloudflare R2, Resend, optional Sentry) while remaining 100% runnable locally via Docker Compose.
6. Achieve a **high `is-agentic.com` score** via prerendered public pages, `Accept: text/markdown` content negotiation, real HTTP 404s, `/llms.txt`, RFC 9727 `/.well-known/api-catalog`, OpenAPI 3.1, and a public developer portal (`/developers`).
7. Document delivery like LexBill/Reelkix: `docs/SPEC.md`, `docs/PLAN.md`, `docs/QA-CHECKLIST.md`, and phased `.cursor/plans/*.plan.md`.

**Positioning:** Operational POS + inventory + retail CRM for small Philippine shops — **not** a licensed pharmacy system and **not** BIR-certified OR/SI invoicing.

---

## 2. Out of Scope for v1 (Documented Extension Seams)

- **Regulated pharmacy workflows:** Prescriptions, controlled substances, pharmacist licensing, clinical decision support, or medical advice. Demo copy must state this clearly.
- **BIR-certified fiscal documents:** Official Receipt / Sales Invoice compliance. v1 issues **operational receipts** only. Seam: `IFiscalDocument` for a future provider.
- **Live payment capture:** No Stripe/PayMongo/GCash API checkout. Payments are **manually recorded** (Cash, GCash, Card, BankTransfer, Other). Seam: `IPaymentProvider`.
- **Offline beyond checkout:** CRM, reports, stock transfers, purchasing/POs, product admin, and settings require connectivity.
- **Subdomain-per-tenant routing:** v1 uses single-domain JWT-scoped multi-tenancy so free `*.vercel.app` deployments work without custom DNS.
- **Fine-grained custom permission builder:** Fixed roles only (`Owner`, `Manager`, `Cashier`, `Inventory`).
- **E-commerce storefront, full accounting GL, HR/payroll, AP invoice matching, and supplier payment runs.** Purchase orders + goods receipt are in v1; paying the supplier’s bill in an AP module is not.

---

## 3. User Roles & Permission Matrix

| Capability | `Owner` | `Manager` | `Cashier` | `Inventory` |
| :--- | :---: | :---: | :---: | :---: |
| Manage org branding, tax/receipt settings, loyalty toggle, warning thresholds | Yes | No | No | No |
| Invite/manage users & roles; manage branches | Yes | No | No | No |
| Switch active branch / view all-branch rollups | Yes | Yes | Assigned branches | Assigned branches |
| Products & prices (create/edit) | Yes | Yes | View | Yes |
| Suppliers (create/edit) | Yes | Yes | No | Yes |
| Purchase orders (draft → order → receive / cancel) | Yes | Yes | No | Yes |
| Stock adjust / transfer / lots (non-PO corrections) | Yes | Yes | No | Yes |
| POS checkout (online + offline queue) | Yes | Yes | Yes | No |
| Void sales | Yes | Yes | Own same-day* | No |
| Customers, notes, loyalty earn/redeem | Yes | Yes | Yes | View |
| Follow-up tasks | Yes | Yes | Limited | View |
| Dashboard & sales/inventory reports | Yes | Yes | No** | Low-stock / expiry only |
| View audit log | Yes | No | No | No |
| View Demo Outbox (when `Organization.IsDemo == true`) | Yes | Yes | Yes | Yes |

\*Same-day void of own sales may be enabled via org setting; otherwise Manager/Owner only.  
\*\*v1 keeps detailed reports to Owner/Manager to reduce scope; Cashier sees today’s personal ticket count on POS home only.

Authorization policies:
- `OwnerOnly`
- `ManagerAccess` (`Owner`, `Manager`)
- `PosAccess` (`Owner`, `Manager`, `Cashier`)
- `InventoryAccess` (`Owner`, `Manager`, `Inventory`)
- `CrmAccess` (`Owner`, `Manager`, `Cashier`)
- `ReportsAccess` (`Owner`, `Manager`)
- `AnyMember` (all four roles)

---

## 4. Architecture & Repository Layout

```text
tindafy/
  .gitignore
  .env.example
  docker-compose.yml                # PostgreSQL 16 (+ Mailpit for local email preview)
  README.md
  AGENTS.md
  docs/
    SPEC.md                         # This specification
    PLAN.md                         # Phased implementation master plan
    QA-CHECKLIST.md                 # Mobile, multi-tenant, offline, agentic & deploy QA
  .cursor/
    plans/
      phase_1_....plan.md           # One Cursor plan file per phase
  .github/
    workflows/ci.yml
  backend/
    Directory.Build.props           # net10.0, nullable enable, WarningsAsErrors
    Tindafy.sln
    Dockerfile                      # Multi-stage Linux container for Koyeb/Render/Cloud Run
    src/Tindafy.Api/
      Program.cs
      Domain/Pos/                   # Pure sale/tax/stock/sync math (zero EF, zero ASP.NET)
      Common/
        Tenancy/                    # ITenantContext, ITenantOwned, branch assignment helpers
        Errors/                     # Result<T>, DomainError, ProblemDetails mapper
        Time/                       # IClock
        Storage/                    # IFileStorage (LocalDisk + S3/R2)
        Email/                      # IEmailSender (Resend + DemoOutbox + Smtp/Console)
        Payments/                   # IPaymentProvider seam
        Fiscal/                     # IFiscalDocument seam (unused in v1)
        Audit/                      # IAuditWriter
        Offline/                    # Sync contracts / idempotency helpers shared by Features
      Persistence/
        AppDbContext.cs             # Global org query filters + SaveChanges tenant guards
        Configurations/
        Migrations/
        Seeding/                    # Idempotent Demo Org seeder & resetter
      Features/
        Auth/                       # Register org, login, refresh, logout, demo login, me
        OrgSettings/                # Branding, tax, receipt, thresholds, users, branches
        Products/
        Suppliers/                  # Supplier master
        Purchasing/                 # Purchase orders, goods receipts against POs
        Inventory/                  # Stock, lots, movements, transfers, low-stock, near-expiry
        Sales/                      # Online checkout, void, sync endpoint for offline queue
        Customers/
        Loyalty/
        Tasks/
        Reports/
        Attachments/
        Audit/
        Demo/                       # Demo summary, outbox viewer, reset demo data
        Health/
    tests/
      Tindafy.UnitTests/            # xUnit TDD for Domain/Pos & validators
      Tindafy.IntegrationTests/     # Testcontainers Postgres 16 + cross-tenant tests
      Tindafy.ArchTests/            # NetArchTest vertical-slice boundary rules
  frontend/                         # Next.js App Router
    package.json
    middleware.ts                   # Accept: text/markdown, real HTTP 404s, optional rewrites
    vercel.json                     # /api/* rewrite proxy + cache headers
    public/
      llms.txt
      robots.txt
      sitemap.xml
      openapi.json                  # Exported from backend OpenAPI 3.1
      .well-known/api-catalog       # RFC 9727 linkset
    app/
      (public)/                     # Prerendered showcase: /, /features, /demo, /developers, ...
      (workspace)/app/              # Mobile-first authenticated POS/CRM: /app/**
      api/                          # Avoid putting domain logic here; proxy to .NET
    e2e/                            # Playwright (mobile 390px + desktop 1280px)
```

### Architectural Guardrails

1. **Pure POS Core:** Sale totals, tax, stock decrement, FEFO lot allocation outcomes, and sync accept/reject decisions that are pure functions live in `Domain/Pos/` with zero dependency on EF Core or ASP.NET Core.
2. **Vertical Slice Isolation:** A feature under `Features/<SliceA>/` must never directly reference types inside `Features/<SliceB>/`. Shared cross-slice lookups use narrow interfaces in `Common/`. Enforced in CI by `Tindafy.ArchTests` (`NetArchTest`).
3. **Database Access:** Single `AppDbContext` with PostgreSQL `Npgsql`, `xmin` optimistic concurrency where needed (e.g. `StockItem`, `Sale`), and indexes suitable for SKU/barcode and expiry queries.
4. **OpenAPI Contract:** The `.NET` API generates OpenAPI 3.1 exported to `frontend/public/openapi.json` and used to generate TypeScript types for the Next.js app.
5. **No Next.js BFF domain logic:** Next.js may proxy and host UI only; business rules stay in `.NET` so the portfolio narrative and test surface remain clear.

---

## 5. Multi-Tenancy, Branches, Auth & Demo Sandbox

### Tenant Isolation Rules

- Every tenant-owned table has a non-null `OrganizationId` (`uuid`, indexed) implementing `ITenantOwned`.
- `ITenantContext` derives `OrganizationId`, `UserId`, `Role`, `IsDemo`, and active `BranchId` strictly from verified JWT cookie claims (and server-side branch membership checks) — never from client headers, route params, or request bodies used as authority.
- `AppDbContext` applies an EF Core Global Query Filter on every `ITenantOwned` entity: `e.OrganizationId == _tenantContext.OrganizationId`.
- `AppDbContext.SaveChangesAsync` stamps `OrganizationId` on added entities and throws if any modified/deleted entity has a mismatched `OrganizationId`.
- Cross-tenant lookup returns **HTTP 404 Not Found** (never `403`), preventing tenant ID enumeration.

### Branches

- `Branch` belongs to an `Organization` (name, code, address, active flag).
- Users have `UserBranch` assignments. Cashier/Inventory must select an **active branch** they belong to before POS/inventory mutations.
- `StockItem`, `StockMovement`, and `Sale` are branch-scoped.
- Owner/Manager reports support `branchId` filter or all-branches rollup.

### Authentication & Sessions

- ASP.NET Core Identity password hashing with JWT access tokens (15 min TTL) and rotating opaque refresh tokens (7 day TTL, hashed in DB) stored in **`HttpOnly`, `SameSite=Lax`, `Secure`** cookies.
- Frontend proxies `/api/*` through Vercel (`vercel.json`) so cookies are strictly first-party on the same origin.
- State-changing requests (`POST`/`PUT`/`PATCH`/`DELETE`) verify `Origin`/`Referer` matches allowed origins.
- Self-service `POST /api/auth/register-org` creates a new `Organization` (defaults: currency `PHP`, tax label configurable, low-stock/expiry warn days, one default `Branch`) and its `Owner` user in one transaction.

### Organization Customization

Stored on `Organization` (+ related settings):

- Branding: `Name`, `Address`, `TaxId` (optional string), `LogoAttachmentId`, `AccentColorHex` (`#RRGGBB`).
- Commercial defaults: `CurrencyCode` (default `PHP`), `TaxLabel`, `TaxPercent` (`decimal(5,2)`), receipt header/footer text.
- Ops defaults: `LowStockDefaultThreshold`, `ExpiryWarnWithinDays`, `LoyaltyEnabled`, `AllowCashierSameDayVoid` (default `false`), `UpdateProductCostOnReceive` (default `true`), `PurchaseOrderPrefix` (default `PO-`).
- Branches list managed by Owner.

### Public Demo Organization Guardrails (`Organization.IsDemo == true`)

- Pre-seeded pharmacy-flavored OTC/sundries org with **2–3 branches**, products with and without lots, staggered expiries, **sample suppliers + POs (draft/ordered/partially received)**, sample customers, loyalty balances, follow-up tasks, and historical sales.
- One-click login endpoints (`POST /api/auth/demo-login` with `{ "role": "Owner" | "Manager" | "Cashier" | "Inventory" }`) from `/demo`.
- Demo accounts block password changes, email changes, and account deletion (`403`).
- Outbound emails for demo orgs persist to `DemoEmailMessages` (Demo Outbox) instead of Resend.
- `POST /api/demo/reset` (rate-limited per IP, or authorized via `X-Demo-Reset-Secret` for scheduled cron) restores the demo snapshot.

---

## 6. Core User Flows & Business Rules

### Flow A: Catalog, Lots & Inventory

1. **Products:** Create/search products by name/SKU/barcode. Optional variants (e.g. size/strength presentation). Flags: `TrackStock`, `TrackExpiry`, taxable, active.
2. **Stock per branch:** `StockItem` holds on-hand quantity. Movements are append-only (`PoReceive`, `Adjust`, `TransferOut`, `TransferIn`, `Sale`, `SaleVoid`) with actor + timestamp and optional links to `GoodsReceiptId` / `SaleId`.
3. **Lots:** When `TrackExpiry`, goods receipt creates/updates `Lot` rows (`LotCode`, `ExpiryDate`, `Quantity`). Sales prefer **FEFO** (earliest expiry first).
4. **Transfers:** Move quantity (and lot allocations when applicable) between branches in one transaction.
5. **Adjustments:** Non-PO stock corrections (shrinkage, count variance) via `Adjust` — not a substitute for normal inbound purchasing.
6. **Alerts:** Low-stock (on-hand ≤ threshold) and near-expiry (`ExpiryDate <= UtcNow + ExpiryWarnWithinDays` with remaining qty > 0).

### Flow A2: Suppliers, Purchase Orders & Goods Receipt

1. **Suppliers:** Org-scoped master data — `Name`, phone, email, address, notes, `IsActive`. Soft-deactivate preferred over hard delete when referenced by POs.
2. **Create PO (`Draft`):** Destination `BranchId`, `SupplierId`, optional expected date/notes, one or more lines (`ProductId`, `OrderedQty`, `UnitCost`). Sequential per-org number e.g. `PO-2026-0001` assigned on first transition to `Ordered` (or on create — **v1 assigns on create** and keeps the number through cancel for auditability).
3. **Edit / cancel draft:** Lines editable while `Draft`. `Cancel` allowed from `Draft` or `Ordered` only if **zero** quantity has been received; cancelled POs are immutable.
4. **Place order (`Draft` → `Ordered`):** Locks commercial lines (product, ordered qty, unit cost). Further qty/cost edits require cancel + new PO (or a future revision seam — **not in v1**).
5. **Goods receipt (partial or full):** Against an `Ordered` or `PartiallyReceived` PO for the PO’s destination branch. Each receipt captures optional supplier invoice/DR reference, received-at timestamp, and per-line `ReceivedQty` this time (must not cause `ReceivedQty` cumulative > `OrderedQty` — over-receive → `422`). When `TrackExpiry`, each received line requires `LotCode` + `ExpiryDate`.
6. **Stock effect:** Receipt atomically increments `StockItem` / `Lot`, writes `PoReceive` movements linked to `GoodsReceipt`, and updates line `ReceivedQty`. Status → `PartiallyReceived` or `Received` when all lines are fully received.
7. **Close short-ship (optional v1):** Owner/Manager may mark remaining unordered qty as closed (`CloseShort`) on a `PartiallyReceived` PO → status `Received` without inventing stock for unreceived qty; writes audit entry. (Keeps shelves honest when supplier under-delivers.)
8. **Costing:** `UnitCost` on PO lines snapshots onto receipt lines; may update product `Cost` on receive when org setting `UpdateProductCostOnReceive` is true (default `true`).
9. **Online only:** Purchasing/POs are not available offline.

### Flow B: Online POS Checkout

1. Cashier selects active branch; loads catalog + stock for that branch.
2. Cart lines reference product (and lot allocation when required). Unit price/tax snapshotted onto `SaleLine` at completion.
3. **Sale math (`Domain/Pos`):** line amount and tax use `decimal` with `MidpointRounding.AwayFromZero` to 2 decimal places for display totals; stored money columns use `numeric(19,4)`.
4. Payments: one or more `SalePayment` rows summing to sale total (manual methods only).
5. Completing a sale decrements stock/lots and writes movements atomically. Operational receipt available for print/share.
6. Void (per role rules) reverses stock/lot movements and marks sale `Voided`.

### Flow C: Offline Checkout Sync

1. While online, the PWA caches a **branch-scoped catalog + stock snapshot** (and lot summary if needed) with a snapshot timestamp.
2. While offline, cashier creates sales locally in IndexedDB with a client-generated `SaleId` (`uuid`), line items, payments, and timestamps. UI status: `PendingSync`.
3. On reconnect, client calls `POST /api/sales/sync` with a batch of pending sales (idempotent by `SaleId` per organization).
4. Server evaluates each sale independently:
   - **Accept:** persists sale, decrements stock using current server quantities / FEFO; returns accepted result.
   - **Reject:** insufficient stock, unknown product, inactive branch, validation error — sale not persisted; client keeps local copy for edit/retry/discard.
5. Server on-hand at accept time is source of truth. No silent last-write-wins on conflicting stock.
6. CRM/reports/settings are not available offline; app shows a clear offline banner limited to POS.

### Flow D: Retail CRM

1. **Customers:** Person records with name, phone, notes; linked optionally on sales.
2. **History:** List sales for a customer (online).
3. **Loyalty (optional):** When `LoyaltyEnabled`, earn/redeem simple points per org rules (v1: configurable points-per-currency-unit and redeem rate; no complex tiers).
4. **Tasks:** Follow-up reminders (due date, status, linked customer). Copy must not imply medical advice (e.g. prefer “restock check” / “courtesy follow-up”).

### Flow E: Reports & Audit

1. **Dashboard KPIs:** Today’s sales total & ticket count (active branch or rollup), low-stock count, near-expiry count, open tasks.
2. **Sales report:** Day / week / month / custom range; filter by branch, cashier, product. **v1 is on-screen only** (no CSV/PDF export).
3. **Inventory reports:** On-hand by branch, low-stock, near-expiry FEFO list; open POs (Ordered / PartiallyReceived) by supplier/branch.
4. **Audit log:** Append-only entries for sensitive mutations (voids, stock adjusts, PO place-order/receive/cancel/close-short, settings, user/branch changes, sync rejects at summary level as needed).

---

## 7. Data Model Summary (PostgreSQL 16 + EF Core 10)

All monetary columns use `numeric(19,4)`, quantities use `numeric(14,3)` (supports fractional packs), timestamps use `timestamptz` (UTC), primary keys use `uuid`.

- **Tenancy & Auth:** `Organizations`, `Branches`, `Users` (Identity), `UserBranches`, `RefreshTokens`
- **Catalog & Inventory:** `Products`, `ProductVariants` (optional), `StockItems`, `Lots`, `StockMovements`, `StockTransfers`
- **Purchasing:** `Suppliers`, `PurchaseOrders` (`xmin`), `PurchaseOrderLines`, `PurchaseOrderCounters`, `GoodsReceipts`, `GoodsReceiptLines`
- **Sales:** `Sales` (`xmin` as needed), `SaleLines`, `SalePayments`, `SaleSyncBatches` (server log of offline sync attempts for idempotency/debug)
- **CRM:** `Customers`, `LoyaltyAccounts`, `LoyaltyLedgerEntries`, `Tasks`
- **Platform:** `Attachments`, `AuditEntries`, `DemoEmailMessages`

---

## 8. Mobile-First UX & `is-agentic.com` Readiness

### Mobile-First Workspace (`/app/**`)

- Designed at `390px` first; desktop `>= 1024px` gets sidebar + denser tables.
- **Mobile navigation (bottom tabs):** **Dashboard**, **POS**, **Products/Stock**, **Customers**, **More** (POs/suppliers, reports, tasks, settings by role).
- Offline banner on POS when network unavailable; pending sync count badge.
- Cold-start UX: non-blocking “Waking demo server…” when API calls exceed ~2.5s.
- Camera/barcode input: use device camera / USB keyboard wedge where available (progressive enhancement).

### `is-agentic.com` Readiness Checklist

- **Public HTML without JS or login:** `/`, `/features`, `/demo`, `/developers`, `/about`, `/privacy` statically prerendered or SSR’d via Next.js, each with a single `<h1>`, semantic headings, `<html lang="en">`, PH-focused copy and `PHP` examples, canonical URL, meta description, Open Graph tags, and `<meta name="is-agentic-site-type" content="app">`.
- **Markdown content negotiation:** `middleware.ts` serves `text/markdown; charset=utf-8` with `Vary: Accept` when requested on public routes; `406` for unsupported types.
- **Agent-friendly 404s:** Unknown public routes return real **HTTP 404**.
- **Machine-readable discovery:** `/llms.txt`, `/.well-known/api-catalog` (RFC 9727), `/openapi.json` (OpenAPI 3.1), `/robots.txt`, `/sitemap.xml`.
- `/app/` and authenticated APIs disallowed for broad crawling in `robots.txt`.

---

## 9. Error Handling, Security & Observability

- **ProblemDetails (RFC 7807):** `400` validation, `401`, `403`, `404` (including cross-tenant), `409` concurrency/stock conflict, `422` domain rule violation.
- **Security:** security headers; rate limiting on auth, demo reset, and sale sync; magic-byte file inspection + size cap for uploads; no local disk writes in production.
- **Health:** `GET /api/health`, `GET /api/health/ready` (DB `SELECT 1`).
- **Logging:** Serilog structured JSON with redaction for secrets/cookies/tokens.
- **Sentry:** optional on Next and `.NET` when DSN configured.

---

## 10. Free-Tier Infrastructure & Local Development

### Local Development

- Prerequisites: `.NET 10 SDK` (`10.0.x`), Node.js 22+ / npm 10+, Docker Desktop.
- `docker compose up -d` → PostgreSQL 16 (`5432`) + Mailpit (`1025` / UI `8025`).
- API: `http://localhost:5080` · Frontend: `http://localhost:3000` (proxies `/api/*`).

### Production Free-Tier Stack ($0/mo)

| Concern | Recommended | Notes |
| :--- | :--- | :--- |
| Frontend | **Vercel** (Hobby) | Next.js App Router + middleware + `/api` rewrite |
| Backend API | **Koyeb** free Docker | Cloud Run / Render as documented alternatives; expect cold starts |
| PostgreSQL | **Neon** free | Pooled connection string, `SSL Mode=Require` |
| Object storage | **Cloudflare R2** | S3-compatible via `IFileStorage` |
| Email | **Resend** free | Demo orgs use Demo Outbox |
| Errors | **Sentry** optional | Free tier |

**Important misunderstanding to avoid:** free container hosts that sleep are acceptable for **portfolio demos and trials**, but a paying shop’s live POS should plan for an always-warm API tier. Document this in README and `/demo`.

---

## 11. Delivery Phases & Verification

- **Phase 1 — Foundation, Tenancy, Auth, Org/Branches & Next shell:** Repo/Docker, `.NET 10` API skeleton, tenant filters, cookie JWT, register-org, org settings & branches, Next.js mobile shell, `README.md` / `AGENTS.md`.
- **Phase 2 — Catalog, Inventory & Purchasing:** Products/variants, suppliers, purchase orders (draft → ordered → partial/full receive / cancel / close-short), goods receipts into stock/lots, transfers, adjustments, low-stock & near-expiry APIs + mobile UI.
- **Phase 3 — Online POS:** Checkout, manual payments, operational receipts, void, branch-scoped sales.
- **Phase 4 — Offline Checkout Sync:** PWA caching, IndexedDB queue, `POST /api/sales/sync`, idempotency, accept/reject UX, conflict tests.
- **Phase 5 — Retail CRM, Reports & Audit:** Customers, loyalty, tasks, dashboard & sales/inventory reports, audit log.
- **Phase 6 — Demo, Agentic Showcase, E2E & Free-Tier Deploy:** Seeded demo org, prerendered public pages, middleware agentic behaviors, Playwright, CI, Neon/R2/Resend/Koyeb/Vercel, `docs/QA-CHECKLIST.md`, `is-agentic.com` scan.

Every phase must pass `dotnet test backend/Tindafy.sln`, frontend typecheck/lint/tests once scaffolded, and use Conventional Commits before moving on.

---

## 12. Knowledge Gaps, Corrections & Recommendations

### Corrections to the original notes

1. **“CRM POS” is not one blob.** v1 CRM is **retail CRM** (customers/loyalty/tasks), not a LexBill-style legal leads pipeline.
2. **Pharmacy demo ≠ regulated pharmacy.** Lots/FEFO/expiry are in; Rx/controlled drugs are out.
3. **Multi-tenant ≠ multi-branch.** Both are required: org isolation plus branch-scoped stock/sales.
4. **React SPA alone will not score well on is-agentic.com.** Next.js public prerender/SSR + middleware is required for the agentic goal.
5. **“Free hosting” has cold starts.** Fine for demos; call it out for real POS clients.
6. **Apparel/shoes vs consumables** share one flexible catalog (optional variants + optional expiry), not two apps.

### Recommended learning focus (unemployment / portfolio period)

- Multi-tenant EF global filters + branch authorization.
- Idempotent offline sale sync and stock conflict design.
- FEFO allocation and inventory movement ledgers.
- Next.js middleware for agentic HTTP behavior.
- Vertical slice + ArchTests discipline on `.NET`.
- Shipping a public trial site that doubles as a client lead magnet (`/demo`, `/developers`, clear positioning).

### Stack recommendation (confirmed)

Mirror **LexBill’s free-tier topology**, replace Angular with **Next.js**, add **offline checkout sync** and **branch-scoped inventory/POS**, keep docs/plans structure identical in spirit to LexBill/Reelkix.
