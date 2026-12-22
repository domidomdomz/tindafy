---
name: Phase 6 Demo, Agentic Showcase, E2E & Deploy
overview: Seed resettable pharmacy-flavored demo org, ship is-agentic.com public surface, Playwright E2E, CI, and free-tier deploy (Vercel + Koyeb + Neon + R2 + Resend).
todos:
  - id: phase6-demo-sandbox
    content: "Task 6.1: Demo org seeder, one-click role logins, demo outbox, rate-limited reset"
    status: completed
  - id: phase6-public-pages
    content: "Task 6.2: Prerendered public pages /, /features, /demo, /developers, /about, /privacy"
    status: completed
  - id: phase6-agentic-middleware
    content: "Task 6.3: middleware.ts markdown negotiation, real 404s, llms.txt, api-catalog, openapi.json"
    status: completed
  - id: phase6-playwright-ci
    content: "Task 6.4: Playwright E2E (390px + 1280px) + GitHub Actions CI + Dockerfile"
    status: completed
  - id: phase6-deploy-qa
    content: "Task 6.5: Free-tier deploy, docs/QA-CHECKLIST.md, is-agentic.com scan, cold-start banner"
    status: completed
isProject: false
---

# Phase 6: Demo, Agentic Showcase, E2E & Free-Tier Deploy

> Expand into bite-sized steps before executing. Spec: [docs/SPEC.md](../../docs/SPEC.md) §§8–11.

**Goal:** Public trial/demo site for portfolio and client leads, high `is-agentic.com` score, CI, and $0 hosting.

## Free-tier targets
- Frontend: Vercel · API: Koyeb (Cloud Run/Render alts) · DB: Neon · Files: R2 · Email: Resend · Sentry optional

## Positioning
Operational POS + retail CRM — not a licensed pharmacy system; not BIR-certified invoicing. Document API cold starts for real POS clients.
