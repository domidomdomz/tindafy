import Link from "next/link";
import { DemoSandbox } from "@/components/demo/DemoSandbox";
import { PublicShell } from "@/components/public/PublicShell";
import { publicPageMetadata } from "@/lib/public/seo";

export const metadata = publicPageMetadata({
  title: "Demo",
  description:
    "Try Tindafy’s operational POS and retail CRM sandbox with one-click role logins. OTC/sundries sample data — not a licensed pharmacy system; receipts are not BIR-certified. Free-tier API hosts may cold-start.",
  path: "/demo",
});

export default function DemoPage() {
  return (
    <PublicShell current="/demo">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Public demo</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Explore a resettable Philippine retail workspace with OTC/sundries sample stock, purchase
          orders, loyalty, and operational receipts in PHP.
        </p>

        <section className="mt-8" aria-labelledby="demo-notes-heading">
          <h2 id="demo-notes-heading" className="text-lg font-semibold tracking-tight">
            Before you enter
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>Not a licensed pharmacy system — no Rx or controlled-substance workflows.</li>
            <li>Receipts are operational only — not BIR-certified OR/SI invoicing.</li>
            <li>
              Free-tier hosts may cold-start the API (a short “waking server” pause is normal for
              portfolio demos and trials). A paying shop’s live POS should plan for an always-warm
              API tier.
            </li>
          </ul>
        </section>

        <section className="mt-8" aria-labelledby="demo-login-heading">
          <h2 id="demo-login-heading" className="text-lg font-semibold tracking-tight">
            One-click role login
          </h2>
          <p className="mt-2 text-sm leading-6 text-muted">
            Pick a role to open the workspace. Reset restores the seeded snapshot when you want a
            clean counter.
          </p>
          <DemoSandbox />
        </section>

        <p className="mt-8 text-sm text-muted">
          Already have a shop?{" "}
          <Link href="/login" className="font-medium text-ink underline">
            Sign in
          </Link>{" "}
          or{" "}
          <Link href="/register" className="font-medium text-ink underline">
            register
          </Link>
          .
        </p>
      </main>
    </PublicShell>
  );
}
