import Link from "next/link";
import { publicPageMetadata } from "@/lib/public/seo";
import { PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Privacy",
  description:
    "Tindafy privacy notice: what the public demo and self-serve shop accounts store, how cookies work, and how to reset demo data.",
  path: "/privacy",
});

export default function PrivacyPage() {
  return (
    <PublicShell current="/privacy">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Privacy</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          This notice explains how the Tindafy web app handles information for the public demo and
          for shops that register their own organization. It is written for product transparency,
          not as legal advice.
        </p>

        <section className="mt-10" aria-labelledby="what-we-collect-heading">
          <h2 id="what-we-collect-heading" className="text-lg font-semibold tracking-tight">
            What we store
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>
              <strong className="font-medium text-ink">Account data:</strong> email, display name,
              role, branch assignments, and organization settings you enter at registration or in
              settings.
            </li>
            <li>
              <strong className="font-medium text-ink">Operational retail data:</strong> products,
              stock, suppliers, purchase orders, sales, customers, loyalty ledgers, tasks, and
              audit events scoped to your organization.
            </li>
            <li>
              <strong className="font-medium text-ink">Demo sandbox:</strong> seeded OTC/sundries
              sample data shared by public demo logins. Anyone can reset it to the snapshot;
              treat demo content as public and non-sensitive.
            </li>
          </ul>
        </section>

        <section className="mt-10" aria-labelledby="cookies-heading">
          <h2 id="cookies-heading" className="text-lg font-semibold tracking-tight">
            Cookies & sessions
          </h2>
          <p className="mt-3 text-sm leading-6 text-muted">
            Authentication uses <code className="font-mono text-xs">HttpOnly</code> cookies (
            <code className="font-mono text-xs">tindafy_access</code> and{" "}
            <code className="font-mono text-xs">tindafy_refresh</code>) with{" "}
            <code className="font-mono text-xs">SameSite=Lax</code>. Tokens are not stored in{" "}
            <code className="font-mono text-xs">localStorage</code>. We do not use third-party
            advertising cookies on the public showcase pages.
          </p>
        </section>

        <section className="mt-10" aria-labelledby="tenancy-heading">
          <h2 id="tenancy-heading" className="text-lg font-semibold tracking-tight">
            Isolation
          </h2>
          <p className="mt-3 text-sm leading-6 text-muted">
            Registered shops are multi-tenant. Server-side filters scope queries to your
            organization. Cross-tenant lookups return not found rather than revealing whether
            another org’s records exist.
          </p>
        </section>

        <section className="mt-10" aria-labelledby="contact-heading">
          <h2 id="contact-heading" className="text-lg font-semibold tracking-tight">
            Questions
          </h2>
          <p className="mt-3 text-sm leading-6 text-muted">
            For demo resets, use the control on the{" "}
            <Link href="/demo" className="font-medium text-ink underline">
              demo page
            </Link>
            . For registered organizations, manage users and settings inside the workspace. Do not
            enter real patient clinical data — Tindafy is not a licensed pharmacy or clinical
            system.
          </p>
        </section>
      </main>
    </PublicShell>
  );
}
