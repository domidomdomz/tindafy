import Link from "next/link";
import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Tindafy MCP",
  description:
    "Tindafy MCP guidance: use the Tindafy API (OpenAPI) and Tindafy CLI today. A native MCP server is planned; agents should call /api/v1/health and /openapi.json meanwhile.",
  path: "/mcp",
});

export default function McpPage() {
  return (
    <PublicShell current="/mcp">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Tindafy MCP</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Looking for a <strong className="font-medium text-ink">Tindafy MCP</strong> server? A dedicated
          Model Context Protocol endpoint is not published yet. Agents should integrate through the
          official <strong className="font-medium text-ink">Tindafy API</strong> and{" "}
          <strong className="font-medium text-ink">Tindafy CLI</strong> on this domain until Streamable
          HTTP MCP ships.
        </p>

        <section className="mt-10" aria-labelledby="mcp-use-heading">
          <h2 id="mcp-use-heading" className="text-lg font-semibold tracking-tight">
            What to use instead
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>
              <Link href="/developers" className="font-medium text-ink underline">
                Tindafy API documentation
              </Link>{" "}
              — OpenAPI 3.1, ProblemDetails JSON errors, RateLimit headers
            </li>
            <li>
              <code className="font-mono text-xs">GET /api/v1/health</code> — public reachability probe
            </li>
            <li>
              <Link href="/cli" className="font-medium text-ink underline">
                Tindafy CLI
              </Link>{" "}
              — <code className="font-mono text-xs">npx tindafy health</code> after npm publish
            </li>
            <li>
              <a href="/openapi.json" className="font-medium text-ink underline">
                /openapi.json
              </a>{" "}
              — machine-readable contract for function calling
            </li>
          </ul>
        </section>

        <section className="mt-10" aria-labelledby="mcp-roadmap-heading">
          <h2 id="mcp-roadmap-heading" className="text-lg font-semibold tracking-tight">
            MCP roadmap
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            When a Tindafy MCP server is available, this page will link the Streamable HTTP endpoint and
            tool catalog. Until then, treat this URL as the canonical discovery page for “Tindafy MCP”
            searches and follow the API/CLI paths above. Source:{" "}
            <a
              href="https://github.com/domidomdomz/tindafy"
              className="font-medium text-ink underline"
              rel="noopener noreferrer"
            >
              github.com/domidomdomz/tindafy
            </a>
            .
          </p>
        </section>

        <div className="mt-10 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/developers">Tindafy API docs</CtaLink>
          <CtaLink href="/cli" variant="secondary">
            Tindafy CLI
          </CtaLink>
        </div>
      </main>
    </PublicShell>
  );
}
