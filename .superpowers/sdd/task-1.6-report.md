# Task 1.6 Report — Next.js Mobile-First App Shell, Auth Flows & Org Settings UI

**Status:** DONE_WITH_CONCERNS  
**Commit:** `34d3030` `feat: scaffold Next.js mobile-first workspace, auth flows, and org settings UI`  
**Trailer:** `Co-authored-by: Grok Build <cursoragent@cursor.com>`  
**Branch:** `feat/phase1-task-1.1`  
**Scope:** `frontend/` only. Did not edit backend, `.cursor/plans/*`, `docs/PLAN.md`, or `docs/SPEC.md`. Those doc/plan files were already dirty and were left unstaged. `.superpowers/` was not staged.

## What was implemented

Scaffolded `frontend/` with `create-next-app@latest` (Next.js 16.5.3, TypeScript, App Router, Tailwind 4, ESLint, `src/`, `@/*`). Added Vitest.

**Proxy**

- Development `next.config.ts` rewrites `/api/:path*` to `http://localhost:5080/api/:path*`.
- The rewrite is omitted when `NODE_ENV` is production so a production build does not point at localhost.
- `frontend/vercel.json` rewrites `/api/:path*` to the placeholder `https://tindafy-api.example.com/api/:path*`.

**Auth helpers** (`credentials: 'include'` on every call)

- RFC 7807 parser: `type`, `title`, `status`, `detail`, `instance`, `code`, and `errors`. FluentValidation keys such as `Email` are normalized to `email`. Malformed error entries are dropped.
- `loadSession` → `GET /api/auth/me` (401 is signed out, other errors throw `ApiProblemError`).
- `login`, `registerOrg`, `refreshSession`, `logout`, `selectBranch`.
- Org helpers: `loadOrgSettings`, `saveOrgSettings` (partial PUT, null means unchanged), `loadBranches`.

**Routes**

- Public: `/`, `/login`, `/register`.
- Workspace under `src/app/(workspace)/app/**`: `/app`, `/app/pos`, `/app/stock`, `/app/customers`, `/app/more`, `/app/settings`.
- POS, Stock, and Customers are placeholders. Dashboard shows role, branch selection state, and a PHP zero-sales figure. More links to settings and sign out.

**Shell**

- Mobile: fixed bottom nav, five tabs (Dashboard, POS, Stock, Customers, More), safe-area padding, content padded so it is not covered. Desktop (`lg` / 1024px): 240px sidebar, bottom nav hidden.
- Branch switcher lists `GET /api/org/branches` and posts `POST /api/auth/select-branch`.
- Org settings load/save every contract field. Owners can edit. Other roles see a disabled form. Accent color has a live receipt preview (sample line formatted as money, default PHP) and a 4px bar in the shell header.
- Shell chrome stays ink/market green. The org accent is not used as a full-page theme, so the API default `#4F46E5` does not turn the app into an indigo gradient.
- Fonts: Schibsted Grotesk and IBM Plex Mono via `next/font`.

**Route guard**

- Next.js 16 `src/proxy.ts` (the middleware successor) redirects `/app` and `/app/**` to `/login?next=...` when neither `tindafy_access` nor `tindafy_refresh` is present.
- Confirmed: `GET /app/settings` → `307` `location: /login?next=%2Fapp%2Fsettings`. Browser navigation to `/app/pos` landed on `/login?next=%2Fapp%2Fpos`.
- Login and register call `loadSession` and move into the workspace only when `/api/auth/me` actually returns a session. A leftover invalid access cookie does not bounce the user in a loop.

## TDD evidence

Helpers were stubbed to throw `not implemented` before any real logic.

- RED: `npm test` — 3 files, **23 failed**, failure was `Error: not implemented` (and assertion mismatches on that error), not a config crash.
- GREEN: same suite — **23 passed**.
- Final run after the UI landed: **23 passed** with no Vitest config warning (`vitest.config.mts`).

Covered: problem parsing, non-JSON and empty bodies, `GET /api/auth/me` with `credentials: 'include'`, 401 → null, problem throws, invalid session shape, login/register/logout/refresh/select-branch request shapes, org settings and branch parsers, GET settings, PUT partial update, GET branches.

## Verification

From `frontend/` after the final code:

| Command | Result |
| --- | --- |
| `npm run lint` | Pass (eslint, no warnings) |
| `npm test` | Pass — 3 files, 23 tests |
| `npm run build` | Pass — Next.js 16.5.3, 12 static routes including `/`, `/login`, `/register`, `/app`, `/app/pos`, `/app/stock`, `/app/customers`, `/app/more`, `/app/settings` |

Browser (dev server on port 3000, viewport 390×844):

- Home shows the Tindafy heading, Philippine-retail copy, and `₱185.00`. Computed font is Schibsted Grotesk. No horizontal overflow (`scrollWidth` 390).
- Login and register forms render with the expected fields. Submitting login posted through the rewrite; the dev log recorded `Failed to proxy http://localhost:5080/api/auth/login` with `ECONNREFUSED`, and the form showed “Internal Server Error” and re-enabled the button.
- Unauthenticated workspace URLs redirect to login with a `next` path.

The API on port 5080 was not running, so a real cookie session, the bottom nav, the sidebar, the branch switcher, and settings save were not clicked through in the browser.

## Files changed

Commit adds `frontend/` (46 files). Main groups:

- Scaffold: `package.json`, `package-lock.json`, `tsconfig.json`, `eslint.config.mjs`, `next.config.ts`, `vercel.json`, `vitest.config.mts`, `README.md`, `AGENTS.md`
- Auth/org/problem clients and tests under `src/lib/`
- Shell, auth, and settings components under `src/components/`
- App routes under `src/app/`, plus `src/proxy.ts`

## Self-review

- UI and proxy only. No Next.js business rules beyond parsing responses and sending the documented JSON.
- Cookies stay HttpOnly; the client never reads them.
- `next` query is restricted to paths that start with `/app`.
- Settings PUT sends the edited fields. Empty address/tax/receipt strings are sent so an owner can clear them. `isDemo` is displayed and not sent.
- Inactive branches stay visible and cannot be selected unless they are already the current branch.
- Placeholder public SVGs from create-next-app were removed before the commit.

## Concerns

1. Authenticated shell, branch switch, and settings save were not exercised against a live API. The 390px bottom nav and desktop sidebar are implemented and the public pages fit 390px, but the workspace chrome itself was not seen in the browser.
2. `vercel.json` still targets `https://tindafy-api.example.com`. Deploy will not reach the real API until that host is replaced. Local `next start` also will not proxy, because the localhost rewrite is development-only. `next dev` does proxy, and that was observed (connection refused to `:5080`).
3. When the proxy fails, the login form surfaces the proxy’s “Internal Server Error” title rather than a friendlier “API is down” message.
