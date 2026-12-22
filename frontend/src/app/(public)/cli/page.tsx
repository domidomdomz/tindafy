import Link from "next/link";
import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Tindafy CLI",
  description:
    "Tindafy CLI — official command-line tool for health checks and OpenAPI discovery against the Tindafy API trial site.",
  path: "/cli",
});

export default function CliPage() {
  return (
    <PublicShell current="/cli">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Tindafy CLI</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          The official <strong className="font-medium text-ink">Tindafy CLI</strong> lets agents and
          developers script light interactions with the Tindafy API without hand-writing every curl.
          It targets the same-origin <code className="font-mono text-sm">/api/*</code> surface
          documented on the{" "}
          <Link href="/developers" className="font-medium text-ink underline">
            Tindafy API
          </Link>{" "}
          portal.
        </p>

        <section className="mt-10" aria-labelledby="cli-install-heading">
          <h2 id="cli-install-heading" className="text-lg font-semibold tracking-tight">
            Install
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            From the repository (Node.js 22+):
          </p>
          <pre className="mt-3 overflow-x-auto border border-line bg-panel p-4 font-mono text-xs leading-6 text-ink">
            {`npx tindafy health --base https://tindafy.vercel.app
npx tindafy openapi --base https://tindafy.vercel.app`}
          </pre>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Official npm package name: <code className="font-mono text-xs">tindafy</code>. From a
            checkout of the monorepo:
          </p>
          <pre className="mt-3 overflow-x-auto border border-line bg-panel p-4 font-mono text-xs leading-6 text-ink">
            {`npm --prefix packages/tindafy-cli install
npm --prefix packages/tindafy-cli link
tindafy --help`}
          </pre>
        </section>

        <section className="mt-10" aria-labelledby="cli-commands-heading">
          <h2 id="cli-commands-heading" className="text-lg font-semibold tracking-tight">
            Commands
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>
              <code className="font-mono text-xs">tindafy health</code> —{" "}
              <code className="font-mono text-xs">GET /api/health</code> and{" "}
              <code className="font-mono text-xs">/api/health/ready</code>
            </li>
            <li>
              <code className="font-mono text-xs">tindafy openapi</code> — download{" "}
              <code className="font-mono text-xs">/openapi.json</code>
            </li>
            <li>
              <code className="font-mono text-xs">tindafy version</code> — CLI package version
            </li>
          </ul>
        </section>

        <section className="mt-10" aria-labelledby="cli-agents-heading">
          <h2 id="cli-agents-heading" className="text-lg font-semibold tracking-tight">
            For agents
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Prefer the OpenAPI document for full HTTP integration. Use the CLI for smoke checks and
            to confirm the public trial is awake after a free-tier cold start. Source:{" "}
            <a
              href="https://github.com/domidomdomz/tindafy/tree/master/packages/tindafy-cli"
              className="font-medium text-ink underline"
              rel="noopener noreferrer"
            >
              packages/tindafy-cli on GitHub
            </a>
            .
          </p>
        </section>

        <div className="mt-10 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/developers">Tindafy API docs</CtaLink>
          <CtaLink href="/openapi.json" variant="secondary">
            OpenAPI JSON
          </CtaLink>
        </div>
      </main>
    </PublicShell>
  );
}
