import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Tindafy API documentation",
  description:
    "Tindafy API documentation: OpenAPI 3.1, llms.txt, RFC 9727 API catalog, ProblemDetails JSON errors, markdown content negotiation, and a .NET + Next.js stack for agents and integrators.",
  path: "/developers",
});

const discovery = [
  {
    href: "/openapi.json",
    title: "OpenAPI 3.1",
    body: "Machine-readable HTTP contract for the Tindafy API (auth, org, catalog, sales, CRM, demo).",
  },
  {
    href: "/llms.txt",
    title: "llms.txt",
    body: "Short orientation for agents: product positioning, public routes, and where to find the Tindafy API.",
  },
  {
    href: "/.well-known/api-catalog",
    title: "API catalog",
    body: "RFC 9727 linkset pointing at the OpenAPI document and related discovery resources.",
  },
  {
    href: "/robots.txt",
    title: "robots.txt & sitemap",
    body: "Public showcase pages are crawlable; authenticated /app routes stay out of broad crawling.",
  },
] as const;

export default function DevelopersPage() {
  return (
    <PublicShell current="/developers">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Tindafy API documentation</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Official documentation for the <strong className="font-medium text-ink">Tindafy API</strong>
          : a modular monolith on <strong className="font-medium text-ink">.NET 10</strong> Minimal
          APIs + EF Core (PostgreSQL), with a <strong className="font-medium text-ink">Next.js</strong>{" "}
          App Router UI that proxies <code className="font-mono text-sm">/api/*</code> same-origin so
          JWT cookies stay first-party.
        </p>
        <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
          Source repository:{" "}
          <a
            href="https://github.com/domidomdomz/tindafy"
            className="font-medium text-ink underline"
            rel="noopener noreferrer"
          >
            github.com/domidomdomz/tindafy
          </a>
          .
        </p>

        <section className="mt-10" aria-labelledby="discovery-heading">
          <h2 id="discovery-heading" className="text-lg font-semibold tracking-tight">
            Agent & integrator discovery
          </h2>
          <p className="mt-2 text-sm leading-6 text-muted">
            Public HTML routes also negotiate <code className="font-mono text-sm">text/markdown</code>{" "}
            when requested with <code className="font-mono text-sm">Accept: text/markdown</code>.
          </p>
          <ul className="mt-6 space-y-6">
            {discovery.map((item) => (
              <li key={item.href}>
                <h3 className="text-base font-semibold tracking-tight">
                  <a href={item.href} className="underline-offset-4 hover:underline">
                    {item.title}
                  </a>
                </h3>
                <p className="mt-1 text-sm leading-6 text-muted">{item.body}</p>
                <p className="mt-1 font-mono text-xs text-muted">{item.href}</p>
              </li>
            ))}
          </ul>
        </section>

        <section className="mt-12 border-t border-line pt-8" aria-labelledby="errors-heading">
          <h2 id="errors-heading" className="text-lg font-semibold tracking-tight">
            JSON error responses
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            The Tindafy API returns RFC 7807 / 9457{" "}
            <code className="font-mono text-xs">application/problem+json</code> bodies with{" "}
            <code className="font-mono text-xs">title</code>, <code className="font-mono text-xs">status</code>,{" "}
            <code className="font-mono text-xs">detail</code>, a stable{" "}
            <code className="font-mono text-xs">code</code>, and a{" "}
            <code className="font-mono text-xs">resolution</code> hint. Unknown{" "}
            <code className="font-mono text-xs">/api/*</code> routes return the same shape instead of an empty
            HTML page.
          </p>
        </section>

        <section className="mt-12 border-t border-line pt-8" aria-labelledby="versioning-heading">
          <h2 id="versioning-heading" className="text-lg font-semibold tracking-tight">
            Versioning &amp; rate limits
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Current surface is <strong className="font-medium text-ink">API v1</strong> under{" "}
            <code className="font-mono text-xs">/api/...</code>. Clients may send optional{" "}
            <code className="font-mono text-xs">API-Version: 1</code>. Breaking changes ship under{" "}
            <code className="font-mono text-xs">/api/v2/...</code> (or a new major OpenAPI{" "}
            <code className="font-mono text-xs">info.version</code>). Deprecated operations advertise RFC 8594{" "}
            <code className="font-mono text-xs">Deprecation</code> /{" "}
            <code className="font-mono text-xs">Sunset</code> headers and stay available at least 90 days.
            No sign-in is needed for{" "}
            <code className="font-mono text-xs">GET /api/v1/demo/products</code> or{" "}
            <code className="font-mono text-xs">GET /api/v1/health</code>. Each client can make 600
            requests per 60 seconds. Responses include <code className="font-mono text-xs">RateLimit</code>,{" "}
            <code className="font-mono text-xs">RateLimit-Policy</code>, and{" "}
            <code className="font-mono text-xs">RateLimit-Limit</code>; HTTP 429 includes{" "}
            <code className="font-mono text-xs">Retry-After</code>.
          </p>
        </section>

        <section className="mt-12 border-t border-line pt-8" aria-labelledby="auth-heading">
          <h2 id="auth-heading" className="text-lg font-semibold tracking-tight">
            Auth shape
          </h2>
          <ul className="mt-4 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>
              Cookie JWT: <code className="font-mono text-xs">tindafy_access</code> /{" "}
              <code className="font-mono text-xs">tindafy_refresh</code>,{" "}
              <code className="font-mono text-xs">HttpOnly</code>, <code className="font-mono text-xs">SameSite=Lax</code>.
            </li>
            <li>
              Claims include <code className="font-mono text-xs">org_id</code>,{" "}
              <code className="font-mono text-xs">uid</code>, <code className="font-mono text-xs">role</code>,{" "}
              <code className="font-mono text-xs">is_demo</code>, and optional{" "}
              <code className="font-mono text-xs">branch_id</code>.
            </li>
            <li>
              Demo one-click login:{" "}
              <code className="font-mono text-xs">POST /api/auth/demo-login</code> with{" "}
              <code className="font-mono text-xs">{`{ "role": "Owner" }`}</code>.
            </li>
            <li>Money is PHP with decimal precision on the wire and in storage.</li>
          </ul>
        </section>

        <div className="mt-10 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/demo">Open the demo</CtaLink>
          <CtaLink href="/cli" variant="secondary">
            Tindafy CLI
          </CtaLink>
          <CtaLink href="/openapi.json" variant="secondary">
            View OpenAPI
          </CtaLink>
        </div>
      </main>
    </PublicShell>
  );
}
