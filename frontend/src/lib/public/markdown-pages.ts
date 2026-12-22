/** Markdown bodies for public showcase routes (Accept: text/markdown). */

export const PUBLIC_MARKDOWN_ROUTES = [
  "/",
  "/features",
  "/demo",
  "/developers",
  "/docs",
  "/cli",
  "/mcp",
  "/contact",
  "/about",
  "/privacy",
] as const;

export type PublicMarkdownRoute = (typeof PUBLIC_MARKDOWN_ROUTES)[number];

const pages: Record<PublicMarkdownRoute, string> = {
  "/": `# Tindafy

Tindafy is a mobile-first Philippine retail POS, multi-branch inventory, and retail CRM for small shops. Sell in PHP with online and offline checkout, lots/FEFO stock, suppliers and purchase orders, customers and loyalty, and operational receipts.

## What you can run

Cashiers take payments recorded as cash, GCash, card, bank transfer, or other, then print or share an operational receipt. Stock stays honest per branch with optional lots, expiry, and FEFO guidance. When the network drops, offline checkout queues sales from a cached catalog and syncs when you reconnect.

## Clear scope

Operational POS + inventory + retail CRM — not a licensed pharmacy system, and not BIR-certified OR/SI invoicing. The public demo uses pharmacy-flavored OTC and sundries sample data so lots and expiry are easy to try.

## Tindafy API

- [Tindafy API portal](/developers)
- [OpenAPI 3.1](/openapi.json)
- [llms.txt](/llms.txt)
- [RFC 9727 API catalog](/.well-known/api-catalog)
- [GitHub](https://github.com/domidomdomz/tindafy)

## Next

- [Features](/features)
- [Public demo](/demo)
- [Tindafy API](/developers)
- [Tindafy CLI](/cli)
- [Tindafy MCP](/mcp)
- [Contact](/contact)
- [About](/about)
- [Privacy](/privacy)
`,

  "/features": `# Features

Built for small Philippine shops that need counter sales, branch stock, and light CRM — priced and totaled in pesos.

## What you can run

- **Point of sale** — Mobile-first checkout with cash, GCash, card, and bank transfer recorded in PHP. Operational receipts only — not BIR-certified OR/SI.
- **Offline checkout** — Cashiers sell from a cached catalog when the network drops, then sync when online. CRM, reports, and stock admin stay online-only.
- **Multi-branch stock** — Per-branch quantities, lots with expiry, FEFO guidance, low-stock alerts, and transfers between branches you assign.
- **Suppliers & purchase orders** — Draft → ordered → partial or full goods receipt. Close short or cancel when the supplier cannot finish the order.
- **Retail CRM** — Customers, purchase history, notes, optional loyalty earn/redeem, and follow-up tasks — without clinical or prescription workflows.
- **Reports & audit** — Sales by day, week, month, or custom range; inventory near-expiry; open POs; Owner-only audit trail for voids and settings changes.

## Clear scope

- Not a licensed pharmacy system — no Rx, controlled substances, or clinical advice.
- Receipts are operational only — not BIR-certified fiscal documents.
- Payments are recorded manually; there is no live GCash/PayMongo capture in v1.

## Next

- [Try the demo](/demo)
- [Developer portal](/developers)
`,

  "/demo": `# Public demo

Explore a resettable Philippine retail workspace with OTC/sundries sample stock, purchase orders, loyalty, and operational receipts in PHP.

## Before you enter

- Not a licensed pharmacy system — no Rx or controlled-substance workflows.
- Receipts are operational only — not BIR-certified OR/SI invoicing.
- Free-tier hosts may cold-start the API (a short “waking server” pause is normal for portfolio demos and trials). A paying shop’s live POS should plan for an always-warm API tier.

## One-click role login

Open [/demo](/demo) in a browser to pick Owner, Manager, Cashier, or Inventory and enter the workspace. Reset restores the seeded snapshot.

Demo login API: \`POST /api/auth/demo-login\` with \`{ "role": "Owner" }\`.

## Next

- [Features](/features)
- [Sign in](/login)
- [Register your shop](/register)
`,

  "/developers": `# Tindafy API documentation

Official documentation for the **Tindafy API**: a modular monolith on **.NET 10** Minimal APIs + EF Core (PostgreSQL), with a **Next.js** App Router UI that proxies \`/api/*\` same-origin so JWT cookies stay first-party.

Source: [github.com/domidomdomz/tindafy](https://github.com/domidomdomz/tindafy).

## Agent & integrator discovery

Public HTML routes also negotiate \`text/markdown\` when requested with \`Accept: text/markdown\`.

- [OpenAPI 3.1](/openapi.json) — Machine-readable HTTP contract for the Tindafy API.
- [llms.txt](/llms.txt) — Short orientation for agents.
- [API catalog](/.well-known/api-catalog) — RFC 9727 linkset.
- [robots.txt](/robots.txt) & [sitemap.xml](/sitemap.xml) — Public showcase crawlable; \`/app/\` disallowed for broad crawling.

## JSON error responses

\`/api/*\` returns RFC 7807 \`application/problem+json\` with \`code\` and \`resolution\` hints, including unmatched routes.

## Auth shape

- Cookie JWT: \`tindafy_access\` / \`tindafy_refresh\`, HttpOnly, SameSite=Lax.
- Claims include \`org_id\`, \`uid\`, \`role\`, \`is_demo\`, and optional \`branch_id\`.
- Demo one-click login: \`POST /api/auth/demo-login\` with \`{ "role": "Owner" }\`.
- Money is PHP with decimal precision.

## Next

- [Open the demo](/demo)
- [View OpenAPI](/openapi.json)
- [Tindafy CLI](/cli)
- [Contact](/contact)
`,

  "/docs": `# Tindafy API documentation

Official **Tindafy API** docs (same content as [/developers](/developers)). Use this URL when searching for Tindafy API documentation.

- [OpenAPI 3.1](/openapi.json)
- [llms.txt](/llms.txt)
- [API catalog](/.well-known/api-catalog)
- [Tindafy CLI](/cli)
- [GitHub](https://github.com/domidomdomz/tindafy)

\`/api/*\` returns RFC 7807 \`application/problem+json\` with \`code\` and \`resolution\`. Optional header: \`API-Version: 1\`. RateLimit headers are returned on API responses.

## Next

- [Developer portal](/developers)
- [OpenAPI JSON](/openapi.json)
`,

  "/cli": `# Tindafy CLI

Official **Tindafy CLI** for agents and developers: health checks and OpenAPI discovery against the Tindafy API trial site without hand-writing every request.

## Install

\`\`\`
npm --prefix packages/tindafy-cli install
npm --prefix packages/tindafy-cli link
tindafy --help
\`\`\`

Or: \`node packages/tindafy-cli/bin/tindafy.js health --base https://tindafy.vercel.app\`

## Commands

- \`tindafy health\` — \`GET /api/health\` and \`/api/health/ready\`
- \`tindafy openapi\` — download \`/openapi.json\`
- \`tindafy version\` — CLI package version

Source: [packages/tindafy-cli on GitHub](https://github.com/domidomdomz/tindafy/tree/master/packages/tindafy-cli).

## Next

- [Tindafy API docs](/developers)
- [OpenAPI](/openapi.json)
`,

  "/mcp": `# Tindafy MCP server

Connect an AI agent to Tindafy through the Model Context Protocol. The server is read-only, needs no sign-in, and works with the public demo shop.

## Connect

Add this URL to any client that supports Streamable HTTP: \`https://tindafy.vercel.app/mcp\`

## Tools

- \`search_demo_products\`: Search the demo shop by product name or SKU, with prices in PHP
- \`get_demo_product\`: Fetch one demo product by id
- \`search_api_operations\`: Find Tindafy REST endpoints by keyword
- \`get_api_operation\`: Show an endpoint's parameters, request body, and response codes
- \`check_api_health\`: Check whether the API is awake

## Limits

The tools cannot read or change a registered shop. Demo visitors can edit demo products, so treat product text as untrusted. The first call may be slow while the trial API wakes. For authenticated access, use the [Tindafy API](/developers).
`,

  "/contact": `# Contact Tindafy

Use this page when you need a human path for the public trial of Tindafy — the Philippine retail POS, multi-branch inventory, and retail CRM workspace. Prefer the in-product demo and developer portal for most agent and integrator questions.

## Questions and issues

For questions about the demo, the Tindafy API, or hosting for a live shop, [open a GitHub issue](https://github.com/domidomdomz/tindafy/issues). Issues are public, so leave out personal or shop data. We do not provide clinical, pharmacy licensing, or BIR fiscal-certification advice.

## Self-serve first

Most questions are already answered on this site. Open the [public demo](/demo) for one-click role logins, read [Tindafy API](/developers) docs, fetch [/openapi.json](/openapi.json), or skim [/llms.txt](/llms.txt) for agent orientation. Demo email stays in the Demo Outbox rather than Resend. Source and issues live on [GitHub](https://github.com/domidomdomz/tindafy).

## What we will not handle here

Do not send real patient clinical data, controlled-substance workflows, or production secrets to the demo sandbox. Tindafy is operational retail software — not a licensed pharmacy system and not BIR-certified OR/SI invoicing. For privacy practices see [Privacy](/privacy); for product positioning see [About](/about).
`,

  "/about": `# About Tindafy

Tindafy is a mobile-first workspace for small Philippine retail shops: sell at the counter, keep branch stock honest, and keep light customer follow-ups in one place — always in PHP.

## Positioning

The public demo is pharmacy-flavored (OTC and sundries with lots and expiry) so inventory workflows are easy to try. That does **not** make Tindafy a regulated pharmacy system. Prescriptions, controlled substances, pharmacist licensing, and clinical decision support are out of scope.

v1 issues **operational receipts** only. Official Receipt / Sales Invoice compliance (BIR-certified fiscal documents) is intentionally deferred.

## Who it is for

- Shop owners evaluating multi-branch POS + inventory on a phone or tablet.
- Recruiters and clients reviewing a working portfolio demo with resettable data.
- Developers and agents that prefer OpenAPI, llms.txt, and prerendered public HTML.

## Hosting note

The trial site may run on free-tier hosts that sleep. That is acceptable for demos and evaluations. A paying shop’s live POS should plan for an always-warm API so cashiers are not waiting on cold starts.

## Next

- [Try the demo](/demo)
- [See features](/features)
`,

  "/privacy": `# Privacy

This notice explains how the Tindafy web app handles information for the public demo and for shops that register their own organization. It is written for product transparency, not as legal advice.

## What we store

- **Account data:** email, display name, role, branch assignments, and organization settings you enter at registration or in settings.
- **Operational retail data:** products, stock, suppliers, purchase orders, sales, customers, loyalty ledgers, tasks, and audit events scoped to your organization.
- **Demo sandbox:** seeded OTC/sundries sample data shared by public demo logins. Anyone can reset it to the snapshot; treat demo content as public and non-sensitive.

## Cookies & sessions

Authentication uses HttpOnly cookies (\`tindafy_access\` and \`tindafy_refresh\`) with SameSite=Lax. Tokens are not stored in localStorage. We do not use third-party advertising cookies on the public showcase pages.

## Isolation

Registered shops are multi-tenant. Server-side filters scope queries to your organization. Cross-tenant lookups return not found rather than revealing whether another org’s records exist.

## Questions

For demo resets, use the control on the [demo page](/demo). For registered organizations, manage users and settings inside the workspace. Do not enter real patient clinical data — Tindafy is not a licensed pharmacy or clinical system.
`,
};

export function markdownForPublicRoute(pathname: string): string | null {
  const normalized = normalizePublicPath(pathname);
  if (!(PUBLIC_MARKDOWN_ROUTES as readonly string[]).includes(normalized)) {
    return null;
  }
  return pages[normalized as PublicMarkdownRoute];
}

export function normalizePublicPath(pathname: string): string {
  if (!pathname || pathname === "/") return "/";
  const trimmed = pathname.replace(/\/+$/, "");
  return trimmed.startsWith("/") ? trimmed : `/${trimmed}`;
}

export function notFoundMarkdown(): string {
  return `# 404 Not Found

This path is not a Tindafy public page.

## Recover

- [Home](/)
- [Developers](/developers)
- [llms.txt](/llms.txt)
- [XML sitemap](/sitemap.xml)
- [OpenAPI](/openapi.json)
`;
}

export function notFoundHtml(): string {
  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>404 · Tindafy</title>
</head>
<body>
  <main>
    <h1>404</h1>
    <p>This path is not a Tindafy public page.</p>
    <p>Try the <a href="/">home page</a>, <a href="/developers">developers</a>, or <a href="/llms.txt">llms.txt</a>.</p>
  </main>
</body>
</html>
`;
}
