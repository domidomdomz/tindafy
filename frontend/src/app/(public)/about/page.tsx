import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "About",
  description:
    "About Tindafy: operational POS, inventory, and retail CRM for small Philippine shops — not a licensed pharmacy system and not BIR-certified invoicing.",
  path: "/about",
});

export default function AboutPage() {
  return (
    <PublicShell current="/about">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">About Tindafy</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Tindafy is a mobile-first workspace for small Philippine retail shops: sell at the
          counter, keep branch stock honest, and keep light customer follow-ups in one place —
          always in PHP.
        </p>

        <section className="mt-10" aria-labelledby="positioning-heading">
          <h2 id="positioning-heading" className="text-lg font-semibold tracking-tight">
            Positioning
          </h2>
          <p className="mt-3 text-sm leading-6 text-muted">
            The public demo is pharmacy-flavored (OTC and sundries with lots and expiry) so
            inventory workflows are easy to try. That does <em>not</em> make Tindafy a regulated
            pharmacy system. Prescriptions, controlled substances, pharmacist licensing, and
            clinical decision support are out of scope.
          </p>
          <p className="mt-3 text-sm leading-6 text-muted">
            v1 issues <strong className="font-medium text-ink">operational receipts</strong> only.
            Official Receipt / Sales Invoice compliance (BIR-certified fiscal documents) is
            intentionally deferred.
          </p>
        </section>

        <section className="mt-10" aria-labelledby="audience-heading">
          <h2 id="audience-heading" className="text-lg font-semibold tracking-tight">
            Who it is for
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>Shop owners evaluating multi-branch POS + inventory on a phone or tablet.</li>
            <li>Recruiters and clients reviewing a working portfolio demo with resettable data.</li>
            <li>Developers and agents that prefer OpenAPI, llms.txt, and prerendered public HTML.</li>
          </ul>
        </section>

        <section className="mt-10" aria-labelledby="hosting-heading">
          <h2 id="hosting-heading" className="text-lg font-semibold tracking-tight">
            Hosting note
          </h2>
          <p className="mt-3 text-sm leading-6 text-muted">
            The trial site may run on free-tier hosts that sleep. That is acceptable for demos and
            evaluations. A paying shop’s live POS should plan for an always-warm API so cashiers are
            not waiting on cold starts.
          </p>
        </section>

        <div className="mt-10 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/demo">Try the demo</CtaLink>
          <CtaLink href="/features" variant="secondary">
            See features
          </CtaLink>
        </div>
      </main>
    </PublicShell>
  );
}
