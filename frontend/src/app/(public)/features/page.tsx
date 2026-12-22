import { formatMoney } from "@/lib/money";
import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Features",
  description:
    "Tindafy features for Philippine shops: multi-branch inventory with lots and FEFO, suppliers and purchase orders, online and offline POS, customers and loyalty, and sales reports in PHP.",
  path: "/features",
});

const features = [
  {
    title: "Point of sale",
    body: "Mobile-first checkout with cash, GCash, card, and bank transfer recorded in PHP. Operational receipts only — not BIR-certified OR/SI.",
  },
  {
    title: "Offline checkout",
    body: "Cashiers sell from a cached catalog when the network drops, then sync when online. CRM, reports, and stock admin stay online-only.",
  },
  {
    title: "Multi-branch stock",
    body: "Per-branch quantities, lots with expiry, FEFO guidance, low-stock alerts, and transfers between branches you assign.",
  },
  {
    title: "Suppliers & purchase orders",
    body: "Draft → ordered → partial or full goods receipt. Close short or cancel when the supplier cannot finish the order.",
  },
  {
    title: "Retail CRM",
    body: "Customers, purchase history, notes, optional loyalty earn/redeem, and follow-up tasks — without clinical or prescription workflows.",
  },
  {
    title: "Reports & audit",
    body: "Sales by day, week, month, or custom range; inventory near-expiry; open POs; Owner-only audit trail for voids and settings changes.",
  },
] as const;

export default function FeaturesPage() {
  return (
    <PublicShell current="/features">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">Features</h1>
        <p className="mt-3 max-w-2xl text-base leading-7 text-muted">
          Built for small Philippine shops that need counter sales, branch stock, and light CRM —
          priced and totaled in pesos (for example {formatMoney(49.75)} on a sundry line).
        </p>

        <section className="mt-10" aria-labelledby="capabilities-heading">
          <h2 id="capabilities-heading" className="text-lg font-semibold tracking-tight">
            What you can run
          </h2>
          <ul className="mt-6 space-y-6">
            {features.map((feature) => (
              <li key={feature.title}>
                <h3 className="text-base font-semibold tracking-tight">{feature.title}</h3>
                <p className="mt-1 text-sm leading-6 text-muted">{feature.body}</p>
              </li>
            ))}
          </ul>
        </section>

        <section className="mt-12 border-t border-line pt-8" aria-labelledby="scope-heading">
          <h2 id="scope-heading" className="text-lg font-semibold tracking-tight">
            Clear scope
          </h2>
          <ul className="mt-4 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
            <li>Not a licensed pharmacy system — no Rx, controlled substances, or clinical advice.</li>
            <li>Receipts are operational only — not BIR-certified fiscal documents.</li>
            <li>Payments are recorded manually; there is no live GCash/PayMongo capture in v1.</li>
          </ul>
        </section>

        <div className="mt-10 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/demo">Try the demo</CtaLink>
          <CtaLink href="/developers" variant="secondary">
            Developer portal
          </CtaLink>
        </div>
      </main>
    </PublicShell>
  );
}
