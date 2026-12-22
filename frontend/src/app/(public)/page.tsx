import Link from "next/link";
import { formatMoney } from "@/lib/money";
import { homeJsonLdGraph } from "@/lib/public/json-ld";
import { publicPageMetadata } from "@/lib/public/seo";
import { JsonLd } from "@/components/public/JsonLd";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Tindafy",
  description:
    "Tindafy is a mobile-first Philippine retail POS, multi-branch inventory, and retail CRM for small shops. Sell in PHP with online and offline checkout, lots/FEFO stock, suppliers and purchase orders, and operational receipts.",
  path: "/",
});

export default function HomePage() {
  return (
    <PublicShell current="/">
      <JsonLd data={homeJsonLdGraph()} />
      <main>
        <p className="text-xs font-medium uppercase tracking-[0.16em] text-muted">
          Philippine retail POS
        </p>
        <h1 className="mt-2 text-4xl font-semibold tracking-tight sm:text-5xl">Tindafy</h1>
        <p className="mt-4 max-w-xl text-base leading-7 text-muted">
          Tindafy Philippine retail POS brings a mobile-first counter workspace to small shops:
          point of sale, multi-branch inventory, and retail CRM in one place, priced and totaled in
          PHP.
        </p>
        <p className="mt-4 font-mono text-sm text-money">Sample ticket · {formatMoney(185)}</p>
        <div className="mt-8 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/demo">Try the demo</CtaLink>
          <CtaLink href="/register" variant="secondary">
            Register your shop
          </CtaLink>
        </div>

        <section className="mt-12" aria-labelledby="home-what-heading">
          <h2 id="home-what-heading" className="text-lg font-semibold tracking-tight">
            Multi-branch inventory and checkout
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Tindafy multi branch inventory keeps stock honest per branch with optional lots, expiry,
            and FEFO guidance. Cashiers take payments recorded as cash, GCash, card, bank transfer,
            or other, then print or share an operational receipt. When the network drops, offline
            checkout queues sales from a cached catalog and syncs when you reconnect. Owners track
            suppliers, purchase orders, goods receipts, customers, loyalty, follow-up tasks, and
            sales reports without leaving the workspace.
          </p>
        </section>

        <section className="mt-10" aria-labelledby="home-scope-heading">
          <h2 id="home-scope-heading" className="text-lg font-semibold tracking-tight">
            Clear scope
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Operational POS + inventory + retail CRM — not a licensed pharmacy system, and not
            BIR-certified OR/SI invoicing. The public demo uses pharmacy-flavored OTC and sundries
            sample data so lots and expiry are easy to try; prescriptions and controlled substances
            stay out of scope. See{" "}
            <Link href="/features" className="font-medium text-ink underline">
              features
            </Link>
            , try the{" "}
            <Link href="/demo" className="font-medium text-ink underline">
              public demo
            </Link>
            , or open the{" "}
            <Link href="/developers" className="font-medium text-ink underline">
              Tindafy API documentation
            </Link>{" "}
            portal for OpenAPI, llms.txt, and agent discovery. Contact:{" "}
            <Link href="/contact" className="font-medium text-ink underline">
              /contact
            </Link>
            .
          </p>
        </section>

        <section className="mt-10" aria-labelledby="home-api-heading">
          <h2 id="home-api-heading" className="text-lg font-semibold tracking-tight">
            Tindafy API for agents
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Integrators and agents can load the machine-readable contract at{" "}
            <a href="/openapi.json" className="font-medium text-ink underline">
              /openapi.json
            </a>
            , orientation at{" "}
            <a href="/llms.txt" className="font-medium text-ink underline">
              /llms.txt
            </a>
            , the RFC 9727 catalog at{" "}
            <a href="/.well-known/api-catalog" className="font-medium text-ink underline">
              /.well-known/api-catalog
            </a>
            , and the{" "}
            <Link href="/cli" className="font-medium text-ink underline">
              Tindafy CLI
            </Link>
            , and{" "}
            <Link href="/mcp" className="font-medium text-ink underline">
              Tindafy MCP
            </Link>{" "}
            status. Public probe:{" "}
            <code className="font-mono text-xs">GET /api/v1/health</code>. Source lives on{" "}
            <a
              href="https://github.com/domidomdomz/tindafy"
              className="font-medium text-ink underline"
              rel="noopener noreferrer"
            >
              GitHub
            </a>
            . Errors from <code className="font-mono text-xs">/api/*</code> return RFC 7807
            ProblemDetails JSON with stable <code className="font-mono text-xs">code</code>,{" "}
            <code className="font-mono text-xs">message</code>, and{" "}
            <code className="font-mono text-xs">resolution</code> fields (including HTTP 401).
          </p>
        </section>
      </main>
    </PublicShell>
  );
}
