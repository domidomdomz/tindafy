# Task 1.4: Cookie JWT Auth & Self-Service Org Sign-Up (`Features/Auth`)

**Files:**
- Create: `Features/Auth/{AuthContracts,JwtTokenService,RegisterOrgValidator,LoginValidator,AuthEndpoints}.cs`
- Test: `Features/AuthTests.cs`

**Interfaces:**
- Produces:
  - `POST /api/auth/register-org` → org + default branch + Owner; sets `tindafy_access` & `tindafy_refresh` HttpOnly cookies
  - `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /api/auth/me`
  - `POST /api/auth/select-branch` (sets/refreshes access token with `branch_id` claim after membership check)

- [ ] **Step 1: Write failing Auth integration tests**
  - `RegisterOrg_creates_org_default_branch_and_sets_httponly_cookies`
  - `RegisterOrg_rejects_duplicate_email_with_409`
  - `Login_returns_401_for_invalid_password`
  - `Refresh_rotates_token_and_rejects_reused_token`
  - `SelectBranch_rejects_unassigned_branch_with_403_or_404`
  - `Me_returns_401_when_unauthenticated_and_200_when_authenticated`

- [ ] **Step 2: Run filtered tests — expect FAIL**

Run: `dotnet test backend\tests\Tindafy.IntegrationTests --filter AuthTests`

- [ ] **Step 3: Implement Auth feature**

JWT cookie extraction via `OnMessageReceived`; CSRF origin middleware; rate limits on login/register.  
Claims include `org_id`, `uid`, `role`, `is_demo`, optional `branch_id`.  
Register seeds currency `PHP` and one default branch named `Main`.

- [ ] **Step 4: `dotnet test backend\Tindafy.sln` — expect PASS**

- [ ] **Step 5: Commit**

```powershell
git commit --trailer "Co-authored-by: Grok Build <cursoragent@cursor.com>" -m "feat: add cookie JWT auth, refresh rotation, org registration, and branch select"
```

## Spec constraints that bind this task (from docs/SPEC.md + plan Global Constraints)

- Auth uses `HttpOnly`, `SameSite=Lax`, `Secure` (prod) JWT access + rotating opaque refresh tokens; cookies named `tindafy_access` / `tindafy_refresh`.
- Access JWT TTL 15 min; refresh opaque token 7 day TTL, hashed in DB (`RefreshToken` entity already exists with `TokenHash`, `FamilyId`, `IsRevoked`).
- ASP.NET Core Identity password hashing; roles Owner/Manager/Cashier/Inventory (constants in `AuthPolicies`).
- Self-service register creates `Organization` (default currency `PHP`) + default `Branch` named `Main` + `Owner` user in one transaction.
- `ITenantContext` derives from verified JWT cookie claims (`org_id`, `uid`, `role`, `is_demo`, optional `branch_id`) — never client headers as authority.
- Cross-tenant lookups return **404**, never 403. Errors use RFC 7807 `ProblemDetails`.
- State-changing requests verify `Origin`/`Referer` matches allowed origins (CSRF origin middleware).
- Rate limiting on login/register.
- Wire `AuthPolicies` via `AddAuthorization`.
- Env keys already in `.env.example`: `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey`, `Cors__AllowedOrigins__0`.
- Verify with `dotnet test backend/Tindafy.sln` (0 warnings); Conventional Commit as specified.
