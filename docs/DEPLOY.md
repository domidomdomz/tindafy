# Free-tier deploy (Vercel · Render · Neon · R2 · Resend)

$0/mo stack for the public trial site. Free container hosts **sleep** — fine for portfolio demos and trials; a paying shop’s live POS should plan for an always-warm API tier.

**API host:** **Render** (free Docker web service). Spec also allows Koyeb / Cloud Run; use those when available — same image and env vars on port `8080`.

| Concern | Service | Notes |
| --- | --- | --- |
| Frontend | Vercel Hobby | Next.js App Router + `/api` rewrite for first-party cookies |
| API | **Render** free Docker | Koyeb / Cloud Run alternatives; expect cold starts |
| PostgreSQL | Neon free | Pooled string for the API; direct string for one-off migrations |
| Files | Cloudflare R2 | S3-compatible; set when `Storage__Driver=s3` is wired |
| Email | Resend free | Demo orgs still use Demo Outbox, not Resend |
| Errors | Sentry optional | Set DSN only when configured |

## 1. Neon

1. Create a project and database `tindafy`.
2. Copy the **pooled** connection string for the running API (`SSL Mode=Require`).
3. For `dotnet ef database update` / legacy migrator, use the **direct** (non-pooler) host.
4. Npgsql form:

   ```text
   Host=<endpoint>.<region>.aws.neon.tech;Database=tindafy;Username=<user>;Password=<password>;SSL Mode=Require
   ```

5. Apply migrations once (from a machine with the SDK), or let the container do it with `Database__MigrateOnStartup=true` (default in `backend/Dockerfile`):

   ```powershell
   $env:ConnectionStrings__DefaultConnection = "<neon-direct-string>"
   dotnet ef database update --project backend/src/Tindafy.Api --startup-project backend/src/Tindafy.Api
   ```

## 2. Render (API)

Use `backend/Dockerfile` built from the **repository root** (see [`render.yaml`](../render.yaml)).

1. In Render: **New → Blueprint** from this repo, or **New → Web Service** with:
   - Runtime: **Docker**
   - Dockerfile path: `backend/Dockerfile`
   - Docker build context: repo root (`.`)
   - Instance: free web service
2. Health check path: `/api/health/ready` (container listens on **8080**; Render maps HTTPS for you).
3. Set environment variables:

| Variable | Example |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | Neon pooled string + `SSL Mode=Require` |
| `Cors__AllowedOrigins__0` | `https://<your-vercel-app>.vercel.app` (update after first Vercel deploy) |
| `Jwt__Issuer` | `tindafy` |
| `Jwt__Audience` | `tindafy-web` |
| `Jwt__SigningKey` | ≥32 char secret (not the repo default) |
| `Email__Driver` | `resend` (or `console` for smoke tests) |
| `Email__ResendApiKey` | Resend API key when driver is `resend` |
| `Email__FromAddress` | verified sender |
| `Demo__SeedOnStartup` | `true` |
| `Demo__ResetSecret` | optional shared secret for cron reset |
| `Database__MigrateOnStartup` | `true` (image default) |

Optional R2 (when object storage is enabled):

| Variable | Purpose |
| --- | --- |
| `Storage__Driver` | `s3` |
| `Storage__S3__Bucket` | R2 bucket |
| `Storage__S3__AccessKey` | R2 access key id |
| `Storage__S3__SecretKey` | R2 secret |
| `Storage__S3__ServiceUrl` | `https://<accountid>.r2.cloudflarestorage.com` |
| `Storage__S3__Region` | `auto` |

4. Confirm: `https://<service>.onrender.com/api/health` and `/api/health/ready`.

**Koyeb / Cloud Run:** same image and env vars; map container port `8080`. Reference: `backend/koyeb.yaml`.

## 3. Vercel (frontend)

Root directory: `frontend`.

Environment:

| Variable | Purpose |
| --- | --- |
| `TINDAFY_API_ORIGIN` | API origin only, e.g. `https://tindafy-api.onrender.com` (no trailing slash) |
| `NEXT_PUBLIC_SITE_URL` | Canonical public URL, e.g. `https://tindafy.vercel.app` |

`next.config.ts` rewrites `/api/:path*` → `$TINDAFY_API_ORIGIN/api/:path*` so auth cookies stay first-party on the Vercel host. `vercel.json` keeps agentic content-type headers for discovery routes.

After the first deploy, set `Cors__AllowedOrigins__0` on Render to the Vercel URL and redeploy the API if needed.

## 4. Resend & R2

- **Resend:** verify a domain (or use the onboarding sender), set `Email__Driver=resend` + `Email__ResendApiKey`. Public demo orgs still persist mail to `DemoEmailMessages` (Demo Outbox).
- **R2:** create a private bucket and API token with object read/write; wire the `Storage__S3__*` variables above when uploads are enabled in production.

## 5. Cold starts

Free Render/Neon compute may sleep. The workspace shows a non-blocking **“Waking demo server…”** banner when an `/api` call takes longer than ~2.5s. Document this on `/demo` and in the README — do not promise always-warm POS latency on the free tier.

## 6. Post-deploy QA

1. `GET https://<vercel>/api/health` and `/api/health/ready` via the proxy.
2. Open `/demo`, one-click Owner login, run a sale.
3. Tick items in [`docs/QA-CHECKLIST.md`](QA-CHECKLIST.md).
4. Local agentic smoke (before or after deploy):

   ```powershell
   powershell -File scripts/verify-agentic.ps1
   powershell -File scripts/verify-agentic.ps1 -BaseUrl https://<your-vercel-app>.vercel.app
   ```

5. Record an `is-agentic.com` score against the **public Vercel host** (not a Cloudflare quick tunnel — those often return `scan_failed`):

   ```bash
   npx is-agentic <your-public-host> --json
   ```

   Paste score, date, and report URL into the Agentic section of the QA checklist.
