# Follow-up Tasks Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Customer-linked follow-up tasks with due date/status, non-medical suggested copy, and Cashier-limited mutations (no delete).

**Architecture:** Vertical slice `Features/Tasks` with entity `CrmTask` mapped to table `Tasks` (avoids `System.Threading.Tasks` clash). Suggested titles live in shared constants for API validation hints and frontend chips. Mutations: create/update = `CrmAccess`; delete = `ManagerAccess`; reads = `AnyMember`.

**Tech Stack:** .NET 10 Minimal APIs, EF Core 10 + Npgsql, FluentValidation, Next.js App Router.

## Global Constraints

- Timestamps UTC `timestamptz`; PKs `uuid`; cross-tenant lookups return **404**.
- Spec Flow D: due date, status, linked customer; copy must not imply medical advice (prefer “restock check” / “courtesy follow-up”).
- Roles: Follow-up tasks Owner/Manager Yes; Cashier Limited; Inventory View.
- Do not implement reports/dashboard KPI aggregation or audit UI here (open-task count comes in 5.4).

---

### Task 1: Status constants, title suggestions, validators

**Files:**
- Create: `backend/src/Tindafy.Api/Features/Tasks/TaskStatuses.cs`
- Create: `backend/src/Tindafy.Api/Features/Tasks/TaskTitleSuggestions.cs`
- Create: `backend/src/Tindafy.Api/Features/Tasks/TaskContracts.cs`
- Create: `backend/src/Tindafy.Api/Features/Tasks/TaskValidators.cs`
- Test: `backend/tests/Tindafy.UnitTests/Features/Tasks/TaskValidatorsTests.cs`
- Test: `backend/tests/Tindafy.UnitTests/Features/Tasks/TaskTitleSuggestionsTests.cs`

**Interfaces:**
- Produces: statuses `Open` | `Completed` | `Cancelled`; suggestions `Courtesy follow-up`, `Restock check`, `Callback reminder`;
  `CreateFollowUpTaskRequest(CustomerId, Title, DueDate, Notes?)`,
  `UpdateFollowUpTaskRequest(Title, DueDate, Status, Notes?)`,
  `FollowUpTaskResponse(...)`

- [x] Write failing unit tests (required fields, max lengths, status enum, suggestions are non-medical)
- [x] Implement constants + contracts + validators
- [x] Verify tests pass

---

### Task 2: Persistence + Tasks API

**Files:**
- Create: `backend/src/Tindafy.Api/Persistence/Entities/CrmTask.cs`
- Modify: `EntityConfigurations.cs`, `AppDbContext.cs`, migration `AddCrmTasks`
- Create: `backend/src/Tindafy.Api/Features/Tasks/TaskEndpoints.cs`
- Modify: `Program.cs`
- Test: `backend/tests/Tindafy.IntegrationTests/Features/TasksTests.cs`

**API:**
- `GET /api/tasks?status=&customerId=` → list (AnyMember); default open-first then due date
- `GET /api/tasks/{id}` → detail (AnyMember)
- `GET /api/customers/{customerId}/tasks` → customer tasks (AnyMember)
- `POST /api/tasks` → create Open (CrmAccess); unknown customer → 404
- `PUT /api/tasks/{id}` → update title/due/status/notes (CrmAccess); set `CompletedAt` when → Completed
- `DELETE /api/tasks/{id}` → hard delete (ManagerAccess only); Cashier → 403

**Entity `CrmTask` → table `Tasks`:**
`Id`, `OrganizationId`, `CustomerId`, `Title`, `Notes?`, `DueDate` (`date`), `Status`, `CreatedByUserId`, `CreatedAt`, `UpdatedAt`, `CompletedAt?`

- [x] Write failing integration tests (CRUD, filters, roles, cross-tenant 404, unknown customer 404, Cashier cannot delete)
- [x] Implement entity/endpoints/migration
- [x] Verify tests pass

---

### Task 3: Tasks workspace UI + customer panel

**Files:**
- Create: `frontend/src/lib/crm/tasks.ts` + `tasks.test.ts`
- Modify: `frontend/src/lib/crm/access.ts` (`canDeleteCrmTasks` = Owner/Manager)
- Create: `frontend/src/components/crm/TaskList.tsx`, `TaskForm.tsx`, `CustomerTasksPanel.tsx`
- Create: pages under `frontend/src/app/(workspace)/app/more/tasks/`
- Modify: `MoreMenu.tsx`, `CustomerForm.tsx`

**UI behavior:**
- Suggested title chips (non-medical); help text: retail follow-ups only, not medical advice
- List filter Open / Completed / All; mark complete; delete for Owner/Manager
- Customer detail shows linked open tasks + link to create with customer prefilled

- [x] Client parse/API helpers + tests
- [x] List/form pages + More menu link
- [x] Customer tasks panel
- [x] `npm --prefix frontend test` + lint for touched files
