import Link from "next/link";
import { formatMoney } from "@/lib/money";
import { publicPageMetadata } from "@/lib/public/seo";
import { CtaLink, PublicShell } from "@/components/public/PublicShell";

export const metadata = publicPageMetadata({
  title: "Tindafy",
  description:
    "Mobile-first POS, inventory, and retail CRM for Philippine shops. Multi-branch stock, offline checkout, and operational receipts in PHP.",
  path: "/",
});

export default function HomePage() {
  return (
    <PublicShell current="/">
      <main>
        <p className="text-xs font-medium uppercase tracking-[0.16em] text-muted">
          Philippine retail
        </p>
        <h1 className="mt-2 text-4xl font-semibold tracking-tight sm:text-5xl">Tindafy</h1>
        <p className="mt-4 max-w-xl text-base leading-7 text-muted">
          A counter workspace for shops that sell in pesos: who is working, which branch is open,
          and what the receipt should say.
        </p>
        <p className="mt-4 font-mono text-sm text-money">Sample ticket · {formatMoney(185)}</p>
        <div className="mt-8 flex flex-col gap-3 sm:flex-row">
          <CtaLink href="/demo">Try the demo</CtaLink>
          <CtaLink href="/register" variant="secondary">
            Register your shop
          </CtaLink>
        </div>
        <p className="mt-10 max-w-xl text-sm leading-6 text-muted">
          Operational POS + inventory + retail CRM — not a licensed pharmacy system, and not
          BIR-certified OR/SI invoicing. See{" "}
          <Link href="/features" className="font-medium text-ink underline">
            features
          </Link>{" "}
          or the{" "}
          <Link href="/developers" className="font-medium text-ink underline">
            developer portal
          </Link>
          .
        </p>
      </main>
    </PublicShell>
  );
}
