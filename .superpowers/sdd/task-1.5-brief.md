# Task 1.5: Org Settings, Branches & User Management (`Features/OrgSettings`)

**Files:**
- Create: `backend/src/Tindafy.Api/Features/OrgSettings/{OrgSettingsContracts,UpdateOrgSettingsValidator,OrgSettingsEndpoints,BranchEndpoints}.cs`
  - Also create user-management contracts/validators/endpoints as needed under the same feature folder (e.g. `UserEndpoints.cs` + validators) if that keeps files focused — do not invent a second feature folder.
- Test: `backend/tests/Tindafy.IntegrationTests/Features/OrgSettingsTests.cs`
- Wire: `app.MapOrgSettingsEndpoints()` / `MapBranchEndpoints()` / user maps from `Program.cs` (same pattern as `MapAuthEndpoints`).

**Interfaces:**
- `GET /api/org/settings` — `AnyMember`; returns current org branding + commercial/ops defaults
- `PUT /api/org/settings` — `OwnerOnly`; updates settings; non-owner → `403`
- `GET /api/org/branches` — authenticated member:
  - Owner/Manager: all branches in tenant
  - Cashier/Inventory: only branches assigned via `UserBranches`
- `POST /api/org/branches` — `OwnerOnly`; create branch (`Name`, `Code`; `IsActive` default true)
- `PUT /api/org/branches/{branchId}` — `OwnerOnly`; update name/code/active; **cross-tenant / unknown id → 404** (never 403)
- `GET /api/org/users` — `OwnerOnly`; list users in tenant (id, email, role, isActive, branchIds)
- `POST /api/org/users` — `OwnerOnly`; create user with role (`Manager`|`Cashier`|`Inventory` — not a second Owner), password, optional branchIds; new user can login
- `PATCH /api/org/users/{userId}` — `OwnerOnly`; update role / isActive / branch assignments; unknown/cross-tenant user → **404**; when org `IsDemo == true`, block mutating demo accounts with **403**

**Organization fields already on entity (use these; do not add migrations for LogoAttachmentId / UpdateProductCostOnReceive / PurchaseOrderPrefix / Branch.Address in this task):**
- Branding: `Name`, `Address`, `TaxId`, `AccentColorHex` (`#RRGGBB`)
- Commercial: `CurrencyCode` (default `PHP`), `TaxLabel`, `TaxPercent` (`decimal(5,2)`), `ReceiptHeader`, `ReceiptFooter`
- Ops: `LowStockDefaultThreshold`, `ExpiryWarnWithinDays`, `LoyaltyEnabled`, `AllowCashierSameDayVoid`
- Meta: `IsDemo` (read-only via settings GET if useful; never allow client to set `IsDemo` via PUT)

**Branch entity fields:** `Id`, `OrganizationId`, `Name`, `Code`, `IsActive`

**AppUser fields:** `Id`, `OrganizationId`, `Role`, `IsActive`, Identity email/password

- [ ] **Step 1: Failing integration tests** in `OrgSettingsTests.cs` covering at least:
  - Owner can GET then PUT branding/settings (e.g. accent color, tax percent, loyalty) and GET reflects changes; currency remains usable (PHP default intact unless explicitly updated)
  - Non-owner (create a Manager via API or seed) PUT settings → `403`
  - Cross-tenant: Org B Owner PUT/GET branch belonging to Org A → `404`
  - Owner creates Manager user → that user can `POST /api/auth/login` successfully
  - Owner assigns user to a branch (PATCH user branchIds) → membership row exists / select-branch works for that branch

- [ ] **Step 2: Run — expect FAIL**

```powershell
dotnet test backend\tests\Tindafy.IntegrationTests --filter OrgSettingsTests
```

- [ ] **Step 3: Implement endpoints + FluentValidation validators**
  - Follow Auth feature patterns: Minimal APIs, `IValidator<T>`, `DomainError` + `ToHttpResult()`, RFC 7807
  - `RequireAuthorization(AuthPolicies.OwnerOnly)` / `AnyMember` as specified
  - Tenant isolation via existing `AppDbContext` global filters + `ITenantContext` from JWT — never trust client org ids
  - AccentColorHex validate `#RRGGBB`; TaxPercent 0–100; CurrencyCode length 3 when provided
  - CSRF Origin header already required by middleware — integration tests must send `Origin: http://localhost:3000` like `AuthTests`

- [ ] **Step 4: Full backend tests PASS**

```powershell
dotnet test backend\Tindafy.sln
```

Expect 0 warnings (`TreatWarningsAsErrors`).

- [ ] **Step 5: Commit**

```powershell
git commit --trailer "Co-authored-by: Grok Build <cursoragent@cursor.com>" -m "feat: add org settings, branches, and user management"
```

## Spec constraints that bind this task (from docs/SPEC.md + plan Global Constraints)

- `.NET 10` / `net10.0`, nullable, warnings as errors
- Every tenant-owned entity uses `ITenantOwned`; cross-tenant lookups return **404**, never `403`
- Non-owner forbidden actions on settings/users/branch writes return **403**
- Default currency `PHP`; errors use RFC 7807 `ProblemDetails`
- Auth cookies already exist; reuse login for verifying created users
- Roles: `Owner`, `Manager`, `Cashier`, `Inventory` (`AuthPolicies`)
- Owner manages branding, tax/receipt settings, loyalty, thresholds, users, branches
- Demo org: block mutating demo accounts when `Organization.IsDemo == true` → `403`
- Verify with `dotnet test backend/Tindafy.sln`; Conventional Commit as specified
