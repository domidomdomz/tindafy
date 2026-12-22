# Customers CRUD & Sale Link Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Retail CRM customers with CRUD/search, sales history, and optional `CustomerId` on checkout (online + offline sync).

**Architecture:** Vertical slice `Features/Customers` mirroring Suppliers; `Sale.CustomerId` optional FK; mutations use `CrmAccess`, reads use `AnyMember`.

**Tech Stack:** .NET 10 Minimal APIs, EF Core 10 + Npgsql, FluentValidation, Next.js App Router.

## Global Constraints

- Money: `decimal` / `numeric(19,4)`; timestamps UTC; PKs `uuid`.
- Cross-tenant lookups return **404**.
- Spec Flow D: name, phone, notes; optional link on sales; list sales for customer.
- Roles: Customers mutate Owner/Manager/Cashier (`CrmAccess`); Inventory view-only.
- Task copy must not imply medical advice (N/A for this task).
- Do not implement loyalty/tasks/reports here.

---

### Task 1: Customer validators

**Files:**
- Create: `backend/src/Tindafy.Api/Features/Customers/CustomerContracts.cs`
- Create: `backend/src/Tindafy.Api/Features/Customers/CustomerValidators.cs`
- Test: `backend/tests/Tindafy.UnitTests/Features/Customers/CustomerValidatorsTests.cs`

**Interfaces:**
- Produces: `CreateCustomerRequest(Name, Phone?, Notes?, IsActive)`, `UpdateCustomerRequest(...)`, validators

- [x] Write failing validator unit tests
- [x] Implement contracts + validators
- [x] Verify tests pass

### Task 2: Customer persistence + API

**Files:**
- Create: `Customer` entity, EF config, migration `AddCustomers`
- Create: `CustomerEndpoints.cs` (`/api/customers`)
- Modify: `AppDbContext.cs`, `Program.cs`
- Test: `CustomersTests.cs` integration

- [x] Write failing integration tests (CRUD, search, soft-delete when sale-linked, roles, cross-tenant 404, sales history)
- [x] Implement entity/endpoints/migration
- [x] Verify tests pass

### Task 3: Optional customer on sale

**Files:**
- Modify: `Sale.cs`, `SaleConfiguration`, `SaleContracts`, `SaleCompleter`, `SaleEndpoints`, sync contracts/validators as needed
- Modify: frontend `sales.ts`, offline queue, PaySheet, PosCheckout
- Test: sales integration + frontend parse tests

- [x] Write failing test: complete sale with CustomerId; unknown customer 404; response includes CustomerId
- [x] Implement link end-to-end
- [x] Verify tests pass

### Task 4: Customers workspace UI

**Files:**
- Create: `frontend/src/lib/crm/customers.ts`, access helper, components, pages under `/app/customers`
- Replace placeholder customers page

- [x] Client lib + tests
- [x] List/form/detail with sales history
- [x] POS customer picker on PaySheet
