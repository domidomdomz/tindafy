import type { Metadata } from "next";
import Link from "next/link";
import { DemoSandbox } from "@/components/demo/DemoSandbox";

export const metadata: Metadata = {
  title: "Demo",
  description:
    "Try Tindafy’s operational POS and retail CRM sandbox with one-click role logins. OTC/sundries sample data — not a licensed pharmacy system; receipts are not BIR-certified.",
};

export default function DemoPage() {
  return (
    <main className="mx-auto flex min-h-dvh w-full max-w-md flex-col justify-center px-5 py-10">
      <Link href="/" className="text-sm font-semibold tracking-tight">
        Tindafy
      </Link>
      <h1 className="mt-6 text-3xl font-semibold tracking-tight">Public demo</h1>
      <p className="mt-2 text-sm leading-6 text-muted">
        Explore a resettable Philippine retail workspace with OTC/sundries sample stock, purchase
        orders, loyalty, and operational receipts in PHP.
      </p>
      <ul className="mt-4 list-disc space-y-2 pl-5 text-sm leading-6 text-muted">
        <li>Not a licensed pharmacy system — no Rx or controlled-substance workflows.</li>
        <li>Receipts are operational only — not BIR-certified OR/SI invoicing.</li>
        <li>Free-tier hosts may cold-start; live POS shops should plan for an always-warm API.</li>
      </ul>
      <DemoSandbox />
      <p className="mt-6 text-sm text-muted">
        Already have a shop?{" "}
        <Link href="/login" className="font-medium text-ink underline">
          Sign in
        </Link>
      </p>
    </main>
  );
}
