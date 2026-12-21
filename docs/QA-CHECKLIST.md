# Tindafy QA Checklist

Use before marking a phase or free-tier deploy complete. Tick only with evidence.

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
- [ ] Cold-start banner appears on slow first API calls
- [ ] Demo login works on a physical phone

## Agentic / public
- [ ] Public pages render meaningful HTML without login
- [ ] `Accept: text/markdown` on public routes
- [ ] Real HTTP 404 on unknown public paths
- [ ] `/llms.txt`, `/.well-known/api-catalog`, `/openapi.json` present
- [ ] `is-agentic.com` scan recorded (score + date)

## Deploy
- [ ] Neon migrations applied
- [ ] Vercel `/api` proxy to API origin
- [ ] R2 + Resend configured (demo uses outbox)
- [ ] Health/ready endpoints green
- [ ] README documents free-tier cold starts vs live POS expectations
