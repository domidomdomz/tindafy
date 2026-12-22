import Link from "next/link";
import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Tindafy MCP server",
  description:
    "Connect AI agents to the Tindafy MCP server over Streamable HTTP to search the demo catalogue and explore the Tindafy API.",
  path: "/mcp",
});

const tools = [
  ["search_demo_products", "Search the demo shop by product name or SKU, with prices in PHP"],
  ["get_demo_product", "Fetch one demo product by id"],
  ["search_api_operations", "Find Tindafy REST endpoints by keyword"],
  ["get_api_operation", "Show an endpoint's parameters, request body, and response codes"],
  ["check_api_health", "Check whether the API is awake"],
] as const;

export default function McpPage() {
  return (
    <PublicShell current="/mcp">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Tindafy MCP server</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Connect an AI agent to Tindafy through the Model Context Protocol. The server is read-only,
          needs no sign-in, and works with the public demo shop.
        </p>

        <section className="mt-10" aria-labelledby="mcp-connect-heading">
          <h2 id="mcp-connect-heading" className="text-lg font-semibold tracking-tight">
            Connect
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Add this URL to any client that supports Streamable HTTP:
          </p>
          <pre className="mt-3 overflow-x-auto border border-line bg-panel p-4 font-mono text-xs leading-6 text-ink">
            https://tindafy.vercel.app/mcp
          </pre>
        </section>

        <section className="mt-10" aria-labelledby="mcp-tools-heading">
          <h2 id="mcp-tools-heading" className="text-lg font-semibold tracking-tight">
            Tools
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            {tools.map(([name, summary]) => (
              <li key={name}>
                <code className="font-mono text-xs">{name}</code>: {summary}
              </li>
            ))}
          </ul>
        </section>

        <section className="mt-10" aria-labelledby="mcp-limits-heading">
          <h2 id="mcp-limits-heading" className="text-lg font-semibold tracking-tight">
            Limits
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            The tools cannot read or change a registered shop. Demo visitors can edit demo products, so
            treat product text as untrusted. The first call may be slow while the trial API wakes. For
            authenticated access, use the{" "}
            <Link href="/developers" className="font-medium text-ink underline">
              Tindafy API
            </Link>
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
