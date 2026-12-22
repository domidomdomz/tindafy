# Tindafy QA Checklist

Use before marking a phase or free-tier deploy complete. Tick only with evidence.

Deploy runbook: [`docs/DEPLOY.md`](DEPLOY.md).

## Multi-tenant & branches
- [ ] Org A cannot read/write Org B data (expect 404)
- [ ] User cannot select unassigned branch
- [ ] Stock and sales stay on the correct branch; rollup reports match sum of branches

## POS & inventory
- [ ] Online sale decrements stock/lots (FEFO when expiry tracked)
- [ ] Void restores stock per role rules / `AllowCashierSameDayVoid`
- [ ] Low-stock and near-expiry lists match thresholds
- [ ] Transfer moves qty between branches atomically

## Purchasing (PO)
- [ ] Supplier create/search; deactivated supplier cannot be used on new POs
- [ ] Draft PO editable; Ordered locks lines; number stable (e.g. `PO-2026-0001`)
- [ ] Cancel blocked after any goods receipt
- [ ] Partial receive updates stock/lots and PO status `PartiallyReceived`
- [ ] Over-receive rejected (`422`); full receive → `Received`
- [ ] CloseShort closes remaining qty without inventing stock; audit written
- [ ] Receipt movement is `PoReceive` linked to goods receipt; Adjust still works for corrections
- [ ] Purchasing unavailable / clearly blocked while offline

## Offline checkout
- [ ] Offline sale queues locally with pending badge
- [ ] Sync accepts idempotent `SaleId` once
- [ ] Insufficient stock rejects without corrupting server stock
- [ ] CRM/reports unavailable offline with clear messaging

## Mobile UX (390px)
- [ ] Bottom nav usable one-handed
- [x] Cold-start banner appears on slow first API calls — unit: `frontend/src/lib/api/cold-start.test.ts` (2500ms); E2E `mobile-390` `e2e/cold-start.spec.ts` passed 2026-12-22; UI: `data-testid="cold-start-banner"`
- [ ] Demo login works on a physical phone

## Agentic / public
- [x] Public pages render meaningful HTML without login — Playwright `e2e/public.spec.ts`
- [x] `Accept: text/markdown` on public routes — Playwright `e2e/public.spec.ts`
- [x] Real HTTP 404 on unknown public paths — Playwright `e2e/public.spec.ts`
- [x] `/llms.txt`, `/.well-known/api-catalog`, `/openapi.json` present — Playwright `e2e/public.spec.ts`
- [ ] `is-agentic.com` scan recorded (score + date)

### is-agentic.com evidence log

Local essentials (no public score):

```powershell
powershell -File scripts/verify-agentic.ps1
# or: powershell -File scripts/verify-agentic.ps1 -BaseUrl https://your-app.vercel.app
```

Public score (after Vercel is live — see [`DEPLOY.md`](DEPLOY.md) §6):

```bash
npx is-agentic <public-host> --json
```

| Date (UTC) | Host | Score | Report URL | Notes |
| --- | --- | --- | --- | --- |
| 2026-12-22 | local `:3000` via `scripts/verify-agentic.ps1` | n/a (local) | — | Essentials OK. Ephemeral Cloudflare quick-tunnel scan returned `scan_failed` (scanner blocked by tunnel CDN). |
| 2026-12-22 | https://tindafy.vercel.app | 74 / 100 (pre-fix) | is-agentic.com | Fixes shipped for homepage content, ProblemDetails API 404s, JSON Accept errors, JSON-LD, Tindafy API docs discoverability. Redeploy Vercel + Render, then rescan and replace this row. |

## Deploy
- [ ] Neon migrations applied — [`DEPLOY.md`](DEPLOY.md) §1
- [ ] Vercel `/api` proxy to API origin — set `TINDAFY_API_ORIGIN` on Vercel; rewrite lives in `frontend/next.config.ts` ([`DEPLOY.md`](DEPLOY.md) §3)
- [ ] R2 + Resend configured (demo uses outbox) — env names in `.env.example` + [`DEPLOY.md`](DEPLOY.md) §§2–4; demo orgs remain on Demo Outbox
- [ ] Health/ready endpoints green on hosted API
- [x] README documents free-tier cold starts vs live POS expectations — root `README.md` + [`DEPLOY.md`](DEPLOY.md) §5
- [x] Free-tier runbook + Render reference present — [`DEPLOY.md`](DEPLOY.md), `render.yaml`, `backend/Dockerfile` (Koyeb alt: `backend/koyeb.yaml`)
