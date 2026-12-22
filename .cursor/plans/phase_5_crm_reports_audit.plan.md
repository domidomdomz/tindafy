---
name: Phase 5 Retail CRM, Reports & Audit
overview: Implement customers, optional loyalty, follow-up tasks, sales/inventory dashboards and reports, and Owner audit log.
todos:
  - id: phase5-customers
    content: "Task 5.1: Customers CRUD/search and optional link on sales"
    status: completed
  - id: phase5-loyalty
    content: "Task 5.2: Simple loyalty earn/redeem ledger when LoyaltyEnabled"
    status: completed
  - id: phase5-tasks
    content: "Task 5.3: Customer follow-up tasks with non-medical copy"
    status: completed
  - id: phase5-reports
    content: "Task 5.4: Dashboard KPIs + sales day/week/month/custom + inventory alerts + branch rollup"
    status: completed
  - id: phase5-audit
    content: "Task 5.5: IAuditWriter + Owner-only audit UI"
    status: completed
isProject: false
---

# Phase 5: Retail CRM, Reports & Audit

> Expand into bite-sized TDD steps before executing. Spec: [docs/SPEC.md](../../docs/SPEC.md).

**Goal:** Retail CRM (not legal leads pipeline), Owner/Manager reporting, and audit trail for sensitive mutations.

## Constraints
- ReportsAccess = Owner/Manager. Loyalty only when org flag enabled.
- Task copy must not imply medical advice.
- Sales reports on-screen only in v1 (no CSV/PDF export).
