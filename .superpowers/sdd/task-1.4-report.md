# Task 1.4 Report: Cookie JWT Auth & Self-Service Org Sign-Up

**Status:** DONE  
**Branch:** `feat/phase1-task-1.1`  
**Commit:** `bd3fad1` `feat: add cookie JWT auth, refresh rotation, org registration, and branch select`

## What shipped

`Features/Auth` now exposes:

| Method | Path | Behavior |
|---|---|---|
| POST | `/api/auth/register-org` | Creates `Organization` (`CurrencyCode=PHP`), default branch `Main` / `MAIN`, `AppUser` with `Role=Owner`, `UserBranch`, and sets cookies. Duplicate email → 409 ProblemDetails (`auth.email_taken`). |
| POST | `/api/auth/login` | Password check via ASP.NET Core Identity. Invalid email/password/inactive user → 401 ProblemDetails. Success issues a new refresh family. |
| POST | `/api/auth/refresh` | Rotates the opaque refresh token in the same `FamilyId`. Reuse or expiry revokes the family and returns 401. |
| POST | `/api/auth/logout` | Revokes the presented refresh token and clears both cookies (204). |
| GET | `/api/auth/me` | 401 when anonymous. 200 with user id, org id, email, role, `isDemo`, optional `branchId` from the verified JWT. |
| POST | `/api/auth/select-branch` | Reissues the access cookie with `branch_id` after a membership check. In-org but unassigned → **403**. Branch hidden by the tenant filter (including cross-tenant) → **404**. |

Cookies: `tindafy_access` (JWT, 15 min) and `tindafy_refresh` (opaque, 7 days). Flags: `HttpOnly`, `SameSite=Lax`, `Secure` only when the host environment is Production (Testing/Development omit `Secure` so the WebApplicationFactory cookie jar accepts them). Refresh tokens are stored as lowercase SHA-256 hex in `RefreshToken.TokenHash`.

JWT claims: `org_id`, `uid`, `role`, `is_demo`, optional `branch_id`. `MapInboundClaims` is false so `role` is not rewritten to the long role claim URI. JwtBearer reads the access token from the cookie in `OnMessageReceived`.

Also wired: `AuthPolicies` via `AddAuthorization`, FluentValidation (`RegisterOrgValidator`, `LoginValidator`), CORS allow-list `http://localhost:3000` with credentials, CSRF origin/referer check on POST/PUT/PATCH/DELETE, and a fixed-window rate limit (100/minute per remote IP) on login and register. Jwt/Cors values match `.env.example` in `appsettings.json`, with the same keys applied in the test factory via `UseSetting`.

Errors go through `DomainError` + `ToHttpResult` (RFC 7807). The unauthenticated `/me` challenge is the JwtBearer 401.

## Test harness

`TindafyWebAppFactory` no longer replaces `ITenantContext` outright. Authenticated requests resolve `HttpTenantContext` (claims). Requests and out-of-band scopes with no authenticated user keep the singleton `MutableTenantContext`, so HealthTests and TenancyModelTests still set `OrganizationId` directly. Full suite stayed green.

Register/login clear `HttpContext.User` before inserting the new org or refresh row. A leftover access cookie would otherwise make `SaveChanges` reject the new tenant's rows. Lookups for email and refresh hashes use `IgnoreQueryFilters` because a null tenant filter matches nothing. Revocation uses `ExecuteUpdate` (and a transaction on rotation) so refresh still works when the access token is missing and `SaveChanges` would refuse a cross-tenant update.

## TDD evidence

### RED

Command:

```powershell
dotnet test backend\tests\Tindafy.IntegrationTests --filter AuthTests --nologo
```

Result: **Failed: 7, Passed: 0**. Endpoints were not mapped yet.

- `RegisterOrg_creates_org_default_branch_and_sets_httponly_cookies` — expected 201 Created, actual 404 NotFound
- `RegisterOrg_rejects_duplicate_email_with_409` — expected 201 Created, actual 404 NotFound
- `Login_returns_401_for_invalid_password` — expected 201 Created, actual 404 NotFound
- `Refresh_rotates_token_and_rejects_reused_token` — expected 201 Created, actual 404 NotFound
- `SelectBranch_rejects_unassigned_branch_with_403_or_404` — expected 201 Created, actual 404 NotFound
- `Me_returns_401_when_unauthenticated_and_200_when_authenticated` — expected 401 Unauthorized, actual 404 NotFound
- `Logout_revokes_refresh_and_me_returns_401` — expected 201 Created, actual 404 NotFound

Failure reason: missing feature (404), not a compile or assertion typo.

### GREEN

Same filter, after implementation:

```text
Passed!  - Failed:     0, Passed:     7, Skipped:     0, Total:     7, Duration: 3 s
```

Full solution (warnings-as-errors build, no CS warnings):

```powershell
dotnet test backend\Tindafy.sln --nologo
```

```text
Passed!  - Failed: 0, Passed:  1, Total:  1  Tindafy.ArchTests.dll
Passed!  - Failed: 0, Passed:  3, Total:  3  Tindafy.UnitTests.dll
Passed!  - Failed: 0, Passed: 13, Total: 13  Tindafy.IntegrationTests.dll
```

`NETSDK1057` is the existing preview-SDK message, not a compiler warning.

## Tests

Required brief tests, plus one logout test written in the same RED run (cookie clear + revoked refresh cannot be replayed):

- `RegisterOrg_creates_org_default_branch_and_sets_httponly_cookies`
- `RegisterOrg_rejects_duplicate_email_with_409`
- `Login_returns_401_for_invalid_password`
- `Refresh_rotates_token_and_rejects_reused_token` (new token works, replay of the old token is 401, and the rotated token is dead because the family is revoked)
- `SelectBranch_rejects_unassigned_branch_with_403_or_404`
- `Me_returns_401_when_unauthenticated_and_200_when_authenticated`
- `Logout_revokes_refresh_and_me_returns_401`

Auth requests send `Origin: http://localhost:3000` so they pass the CSRF check. There is no separate test that a missing origin is rejected, that login with the correct password returns 200, or that the 100/minute limiter returns 429.

## Self-review

- Access token is only read from the cookie. Claims, not headers, feed `HttpTenantContext`.
- Cross-tenant branch select is 404 via the global filter. Unassigned in-org branch is 403 (`branch.not_assigned`).
- Refresh reuse revokes the whole family, which the rotation test asserts by replaying the old cookie and then failing the already-rotated cookie.
- Register is one transaction: org + Main branch + Owner + membership + hashed refresh token.
- Password rules: length 8, upper, lower, digit, non-alphanumeric. Tests use `Password123!`.
- Dev signing key is the placeholder already in `.env.example`. It is not a production secret.
- Unrelated dirty files (docs, `.cursor/plans`, `.superpowers`) were not staged. This report is untracked and not part of the commit.

## Files

- `backend/src/Tindafy.Api/Features/Auth/AuthContracts.cs`
- `backend/src/Tindafy.Api/Features/Auth/AuthEndpoints.cs` (endpoints + `CsrfOriginMiddleware`)
- `backend/src/Tindafy.Api/Features/Auth/JwtTokenService.cs`
- `backend/src/Tindafy.Api/Features/Auth/LoginValidator.cs`
- `backend/src/Tindafy.Api/Features/Auth/RegisterOrgValidator.cs`
- `backend/src/Tindafy.Api/Program.cs`
- `backend/src/Tindafy.Api/appsettings.json`
- `backend/tests/Tindafy.IntegrationTests/Features/AuthTests.cs`
- `backend/tests/Tindafy.IntegrationTests/Infrastructure/TindafyWebAppFactory.cs`

## Fix round 1

**Finding:** Refresh dropped `branch_id` once the access token was missing or expired, because the next access token copied `branch_id` only from a validated principal (`tenant.UserId == user.Id`).

**Change:** Optional `RefreshToken.BranchId` is the source of truth for the selected branch. Login and register still issue a refresh row with `BranchId = null`. `select-branch` writes the chosen branch onto the current refresh row. `refresh` copies that value onto the rotated refresh row and into the new access token, so a client that calls `/api/auth/refresh` with only the refresh cookie keeps the branch.

Migration: `20261221140910_AddRefreshTokenBranchId` adds nullable `RefreshTokens.BranchId`.

**Covering test:** `Refresh_restores_branch_id_when_access_cookie_is_missing` in `backend/tests/Tindafy.IntegrationTests/Features/AuthTests.cs`. It selects the assigned Main branch, then refreshes with only `tindafy_refresh` and asserts `/api/auth/me` returns that `branchId`.

### RED

```powershell
dotnet test backend\tests\Tindafy.IntegrationTests --filter "FullyQualifiedName~Refresh_restores_branch_id_when_access_cookie_is_missing" --nologo
```

```text
  Failed Tindafy.IntegrationTests.Features.AuthTests.Refresh_restores_branch_id_when_access_cookie_is_missing [1 s]
  Error Message:
   Assert.Equal() Failure: Values differ
Expected: 18e386c6-0127-44a6-ad5f-ca7d5ab692e3
Actual:   null
  Stack Trace:
     at Tindafy.IntegrationTests.Features.AuthTests.Refresh_restores_branch_id_when_access_cookie_is_missing() in C:\Users\Domz\source\repos\domidomdomz\tindafy\backend\tests\Tindafy.IntegrationTests\Features\AuthTests.cs:line 210

Failed!  - Failed:     1, Passed:     0, Skipped:     0, Total:     1, Duration: 1 s - Tindafy.IntegrationTests.dll (net10.0)
```

Failure reason: refresh returned no `branchId` (feature missing), not a compile or setup error.

### GREEN

```powershell
dotnet test backend\tests\Tindafy.IntegrationTests --filter AuthTests --nologo
```

```text
Passed!  - Failed:     0, Passed:     8, Skipped:     0, Total:     8, Duration: 2 s - Tindafy.IntegrationTests.dll (net10.0)
```

```powershell
dotnet test backend\Tindafy.sln --nologo
```

```text
Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 9 ms - Tindafy.ArchTests.dll (net10.0)
Passed!  - Failed:     0, Passed:     3, Skipped:     0, Total:     3, Duration: 120 ms - Tindafy.UnitTests.dll (net10.0)
Passed!  - Failed:     0, Passed:    14, Skipped:     0, Total:    14, Duration: 1 s - Tindafy.IntegrationTests.dll (net10.0)
```

`NETSDK1057` preview notice still prints at build time. Left as recorded, not fixed.

### Minor findings left for whole-branch review

- Empty 401/429 without ProblemDetails for some paths
- Concurrent duplicate register race via CreateAsync
- Missing happy-path login / select-branch success / cross-tenant 404 tests
- NETSDK1057 preview notice
