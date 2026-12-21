# Task 1.6: Next.js Mobile-First App Shell, Auth Flows & Org Settings UI

**Files:**
- Create: `frontend/` via `create-next-app` (TypeScript, App Router, Tailwind, ESLint)
- Create: auth client (cookie-based `credentials: 'include'`), route guards, workspace shell (390px bottom tabs), login/register/org settings/branch switcher
- Create: `frontend/vercel.json` rewrite `/api/:path*` → backend (placeholder URL for local via `next.config` rewrites to `http://localhost:5080`)

**Interfaces:**
- Consumes: `/api/auth/*`, `/api/org/*`
- Produces: Mobile shell tabs **Dashboard**, **POS**, **Stock**, **Customers**, **More**; desktop sidebar; login & register-org; settings with accent color preview

- [ ] **Step 1: Scaffold Next.js app**

```powershell
npx create-next-app@latest frontend --typescript --tailwind --eslint --app --src-dir --import-alias "@/*" --turbopack --yes
```

Configure rewrites so `/api/*` proxies to `http://localhost:5080` in development.

- [ ] **Step 2: Auth helpers + unit tests (Vitest)** — parse RFC 7807 errors; session `me` loader

- [ ] **Step 3: Build shell, login, register, settings, branch switcher pages under `app/(workspace)/app/**` and public auth routes

- [ ] **Step 4: Verify**

```powershell
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
```
Expected: PASS; 390px layout usable.

- [ ] **Step 5: Commit**

```powershell
git commit --trailer "Co-authored-by: Grok Build <cursoragent@cursor.com>" -m "feat: scaffold Next.js mobile-first workspace, auth flows, and org settings UI"
```

## Exact API contracts to consume (already implemented in backend)

### Auth (`credentials: 'include'` on all calls)
- `POST /api/auth/register-org` body: `{ organizationName, email, password }` → `201` + `AuthSessionResponse` + sets cookies
- `POST /api/auth/login` body: `{ email, password }` → `200` + session + cookies
- `POST /api/auth/refresh` → `200` + session + rotated cookies
- `POST /api/auth/logout` → `204` clears cookies
- `GET /api/auth/me` → `200` session or `401`
- `POST /api/auth/select-branch` body: `{ branchId }` → `200` session with branch

`AuthSessionResponse`:
```ts
{ userId: string; organizationId: string; email: string; role: string; isDemo: boolean; branchId: string | null }
```

JSON uses camelCase. Cookies are `HttpOnly` (`tindafy_access` / `tindafy_refresh`); frontend never reads them — rely on same-origin `/api` proxy.

### Org
- `GET /api/org/settings` → `OrgSettingsResponse`
- `PUT /api/org/settings` → OwnerOnly; partial update (null = leave unchanged)
- `GET /api/org/branches` → `BranchResponse[]`
- Branch switcher: list branches then `POST /api/auth/select-branch`

`OrgSettingsResponse` fields include: `name`, `address`, `taxId`, `accentColorHex`, `currencyCode`, `taxLabel`, `taxPercent`, `receiptHeader`, `receiptFooter`, `lowStockDefaultThreshold`, `expiryWarnWithinDays`, `loyaltyEnabled`, `allowCashierSameDayVoid`, `isDemo`

### Errors
RFC 7807 ProblemDetails — typically `{ type, title, status, detail, code?, errors? }`. Auth helpers must parse these for UI.

### CSRF
Mutating requests need allowed Origin. Same-origin `/api` rewrite means browser Origin is `http://localhost:3000` (already in API Cors:AllowedOrigins).

## UI / structure requirements

1. **Scaffold:** Next.js App Router + TS + Tailwind + ESLint + `src/` + `@/*` alias.
2. **Proxy:** `next.config` rewrites `/api/:path*` → `http://localhost:5080/api/:path*` for local; `vercel.json` rewrite with a placeholder backend URL for deploy.
3. **Vitest:** unit tests for ProblemDetails parsing + session `me` loader helpers.
4. **Public auth routes:** login + register-org (not behind workspace shell).
5. **Workspace shell** under something like `src/app/(workspace)/app/**`:
   - Mobile (~390px): bottom nav with tabs **Dashboard**, **POS**, **Stock**, **Customers**, **More**
   - Desktop: sidebar with same destinations
   - Branch switcher (uses `/api/org/branches` + `/api/auth/select-branch`)
   - Org settings UI (load/save settings; accent color preview) reachable from More/settings
6. **Route guards:** unauthenticated users redirected to login; authenticated users can reach workspace.
7. Placeholder pages for POS/Stock/Customers/Dashboard are fine — shell + navigation must work.
8. Do **not** edit `.cursor/plans/*` or `docs/PLAN.md` / `docs/SPEC.md`.
9. Do **not** invent a Next.js BFF with business logic — UI + proxy only.
10. Default currency display context is **PHP**.

## Verification (must pass before commit)

```powershell
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
```

## Spec constraints that bind this task

- Cookie JWT via same-origin `/api/*` proxy (`HttpOnly`, `SameSite=Lax`, `Secure` set by API)
- No domain logic in Next.js beyond UI/proxy
- Mobile-first 390px shell
- Roles displayed from session: Owner/Manager/Cashier/Inventory
- Conventional Commit message exactly as Step 5 (with Co-authored-by trailer matching prior tasks)
