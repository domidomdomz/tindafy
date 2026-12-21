# Task 1.5 Report: Org Settings, Branches & User Management

## Implemented
- `GET/PUT /api/org/settings` (AnyMember / OwnerOnly). PUT is partial (null = unchanged); `IsDemo` is not in the request contract. Validators: `#RRGGBB`, TaxPercent 0-100, CurrencyCode length 3, length limits.
- `GET/POST /api/org/branches`, `PUT /api/org/branches/{id}`. Owner/Manager see all; Cashier/Inventory see only `UserBranches`-assigned. Cross-tenant/unknown id -> 404. Duplicate code -> 409.
- `GET/POST /api/org/users`, `PATCH /api/org/users/{id}` (OwnerOnly). Create allows Manager/Cashier/Inventory only (Owner -> 400), optional branchIds (validated against tenant), email unique -> 409. PATCH updates role/isActive/branch set (replace); unknown/cross-tenant -> 404; `tenant.IsDemo` -> 403.
- Wired in `Program.cs` (`MapOrgSettingsEndpoints`, `MapBranchEndpoints`, `MapUserEndpoints`).

## TDD
- RED: `dotnet test backend\tests\Tindafy.IntegrationTests --filter OrgSettingsTests` -> Failed 9, Passed 0 (endpoints returned 404).
- GREEN: same filter -> Passed 9/9.
- Full `dotnet test backend\Tindafy.sln`: Arch 1, Unit 3, Integration 23 all passed; no warnings/errors.

## Files
- Added: `Features/OrgSettings/{OrgSettingsContracts,UpdateOrgSettingsValidator,OrgSettingsEndpoints,BranchEndpoints,UserEndpoints}.cs`
- Added: `tests/.../Features/OrgSettingsTests.cs`
- Modified: `Program.cs`

## Self-review
- `Organization` is not `ITenantOwned` (no query filter), so settings queries explicitly use the JWT org id; never client-supplied.
- Owner user is protected from role change/deactivation (409) - an addition beyond the brief.
- Demo check happens after the 404 lookup, so cross-tenant still yields 404.

## Concerns
- Role/IsActive changes don't invalidate an already-issued access JWT (valid until expiry); refresh/login do check IsActive, but role claim stays stale until next refresh.
- Demo block applies to all user PATCHes in a demo org (based on the `is_demo` claim), not just specific accounts.
- Branch codes are upper-cased/trimmed on write.
