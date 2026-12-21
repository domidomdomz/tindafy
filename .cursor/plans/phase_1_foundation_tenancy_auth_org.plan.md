---
name: Phase 1 Foundation, Tenancy, Auth & Org/Branches
overview: Scaffold the Tindafy .NET 10 modular monolith and Next.js mobile-first workspace, stand up Docker Postgres 16 + Mailpit, implement multi-tenant EF Core isolation, cookie JWT auth with self-service org sign-up, branches, and org customization settings.
todos:
  - id: phase1-repo-docker-sln
    content: "Task 1.1: Initialize repo hygiene, docker-compose.yml (Postgres 16 + Mailpit), Directory.Build.props, and .NET 10 solution + test projects"
    status: completed
  - id: phase1-common-abstractions
    content: "Task 1.2: Implement ITenantOwned, ITenantContext, IClock, AuthPolicies, Result<T>, and RFC 7807 ProblemDetails mapper with unit tests"
    status: completed
  - id: phase1-dbcontext-tenancy
    content: "Task 1.3: Build AppDbContext with global tenant query filters, SaveChanges tenant guards, Testcontainers fixture, and /api/health/ready"
    status: completed
  - id: phase1-cookie-jwt-auth
    content: "Task 1.4: Implement Features/Auth (register-org, login, refresh rotation, logout, me, select-branch) with HttpOnly SameSite=Lax cookies"
    status: completed
  - id: phase1-org-settings
    content: "Task 1.5: Implement Features/OrgSettings (branding, PHP defaults, branches, user management) with cross-tenant 404 tests"
    status: completed
  - id: phase1-next-shell
    content: "Task 1.6: Scaffold Next.js App Router + Tailwind, /api proxy, mobile-first 390px bottom nav shell, login/register, org settings UI"
    status: completed
  - id: phase1-local-readme
    content: "Task 1.7: Add README.md and AGENTS.md with verified local setup instructions"
    status: completed
isProject: false
---

# Phase 1: Foundation, Tenancy, Auth, Org/Branches & Next Shell

> **For agentic workers:** Follow `superpowers:subagent-driven-development` or `superpowers:executing-plans`. Full step-by-step instructions and code for every task are in [docs/PLAN.md](../../docs/PLAN.md) and [docs/SPEC.md](../../docs/SPEC.md).

**Goal:** Stand up a runnable, tested Tindafy baseline with `.NET 10` Minimal APIs, PostgreSQL 16 tenant isolation, cookie JWT auth with self-service org sign-up, branches, org settings, and a mobile-first Next.js app shell.

## Global Constraints
- `.NET 10 SDK`, `net10.0`, nullable enabled, warnings as errors (`backend/Directory.Build.props`).
- Every tenant-owned entity implements `ITenantOwned` (`Guid OrganizationId`); cross-tenant lookups return **404**, never `403`.
- Default currency `PHP`. Errors use RFC 7807 `ProblemDetails`. Auth uses `HttpOnly`, `SameSite=Lax`, `Secure` cookies via same-origin `/api/*` proxy.
- Verify every task with `dotnet test backend/Tindafy.sln` and frontend lint/test/build before Conventional Commits.

## Tasks

### Task 1.1: Repo Hygiene, Docker Compose & `.NET 10` Solution Skeleton
- **Files:** `.gitignore`, `.env.example`, `docker-compose.yml`, `backend/Directory.Build.props`, `backend/Tindafy.sln`, `backend/src/Tindafy.Api/`, `backend/tests/Tindafy.{UnitTests,IntegrationTests,ArchTests}/`
- **Verify:** `docker compose up -d` healthy; `dotnet test backend/Tindafy.sln` passes with 0 warnings.

### Task 1.2: Common Abstractions
- **Files:** `backend/src/Tindafy.Api/Common/{Tenancy,Time,Errors,Auth}/*`, `backend/tests/Tindafy.UnitTests/Common/ResultTests.cs`
- **Verify:** `dotnet test backend/tests/Tindafy.UnitTests` passes.

### Task 1.3: `AppDbContext`, Multi-Tenant Filters & Initial Migration
- **Files:** `Persistence/*`, `Features/Health/*`, Integration test infrastructure + `HealthTests`
- **Verify:** `/api/health` and `/api/health/ready` return `200`; tenant filter test passes on Testcontainers Postgres 16.

### Task 1.4: Cookie JWT Auth & Org Sign-Up
- **Files:** `Features/Auth/*`, `AuthTests.cs`
- **Verify:** Register creates org + default `Main` branch + Owner cookies; refresh rotation; `select-branch` membership checks.

### Task 1.5: Org Settings, Branches & Users
- **Files:** `Features/OrgSettings/*`, `OrgSettingsTests.cs`
- **Verify:** Owner updates settings; non-owner `403`; cross-tenant `404`; user-branch assignment works.

### Task 1.6: Next.js Mobile Shell
- **Files:** `frontend/**`
- **Verify:** lint/test/build pass; 390px bottom nav + desktop sidebar; login/register/settings/branch switcher.

### Task 1.7: README + AGENTS
- **Files:** `README.md`, `AGENTS.md`
- **Verify:** Clean-machine setup works from docs alone (API `:5080`, Next `:3000`).
