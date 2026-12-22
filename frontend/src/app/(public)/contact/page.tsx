import Link from "next/link";
import { publicPageMetadata } from "@/lib/public/seo";
import { PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Contact",
  description:
    "Contact Tindafy for demo questions, portfolio inquiries, and API integration notes for the Philippine retail POS trial site.",
  path: "/contact",
});

export default function ContactPage() {
  return (
    <PublicShell current="/contact">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Contact Tindafy</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Use this page when you need a human path for the public trial of Tindafy — the Philippine
          retail POS, multi-branch inventory, and retail CRM workspace. Prefer the in-product demo
          and developer portal for most agent and integrator questions.
        </p>

        <section className="mt-10" aria-labelledby="contact-issues-heading">
          <h2 id="contact-issues-heading" className="text-lg font-semibold tracking-tight">
            Questions and issues
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            For questions about the demo, the Tindafy API, or hosting for a live shop,{" "}
            <a
              href="https://github.com/domidomdomz/tindafy/issues"
              className="font-medium text-ink underline"
              rel="noopener noreferrer"
            >
              open a GitHub issue
            </a>
            . Issues are public, so leave out personal or shop data. We do not provide clinical,
            pharmacy licensing, or BIR fiscal-certification advice.
          </p>
        </section>

        <section className="mt-10" aria-labelledby="contact-selfserve-heading">
          <h2 id="contact-selfserve-heading" className="text-lg font-semibold tracking-tight">
            Self-serve first
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Most questions are already answered on this site. Open the{" "}
            <Link href="/demo" className="font-medium text-ink underline">
              public demo
            </Link>{" "}
            for one-click role logins, read{" "}
            <Link href="/developers" className="font-medium text-ink underline">
              Tindafy API
            </Link>{" "}
            docs, fetch{" "}
            <a href="/openapi.json" className="font-medium text-ink underline">
              /openapi.json
            </a>
            , or skim{" "}
            <a href="/llms.txt" className="font-medium text-ink underline">
              /llms.txt
            </a>{" "}
            for agent orientation. Demo email stays in the Demo Outbox rather than Resend. Source
            and issues live on{" "}
            <a
              href="https://github.com/domidomdomz/tindafy"
              className="font-medium text-ink underline"
              rel="noopener noreferrer"
            >
              GitHub
            </a>
            .
          </p>
        </section>

        <section className="mt-10" aria-labelledby="contact-scope-heading">
          <h2 id="contact-scope-heading" className="text-lg font-semibold tracking-tight">
            What we will not handle here
          </h2>
          <p className="mt-3 max-w-2xl text-sm leading-6 text-muted">
            Do not send real patient clinical data, controlled-substance workflows, or production
            secrets to the demo sandbox. Tindafy is operational retail software — not a licensed
            pharmacy system and not BIR-certified OR/SI invoicing. For privacy practices see{" "}
            <Link href="/privacy" className="font-medium text-ink underline">
              Privacy
            </Link>
            ; for product positioning see{" "}
            <Link href="/about" className="font-medium text-ink underline">
              About
            </Link>
            .
          </p>
        </section>
      </main>
    </PublicShell>
  );
}
