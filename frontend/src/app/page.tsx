import Link from "next/link";
import { formatMoney } from "@/lib/money";

export default function Home() {
  return (
    <main className="mx-auto flex min-h-dvh w-full max-w-lg flex-col justify-center px-5 py-12">
      <p className="text-xs font-medium uppercase tracking-[0.16em] text-muted">Philippine retail</p>
      <h1 className="mt-2 text-4xl font-semibold tracking-tight">Tindafy</h1>
      <p className="mt-3 text-base leading-7 text-muted">
        A counter workspace for shops that sell in pesos: who is working, which branch is open, and
        what the receipt should say.
      </p>
      <p className="mt-4 font-mono text-sm text-money">Sample ticket · {formatMoney(185)}</p>
      <div className="mt-8 flex flex-col gap-3">
        <Link
          href="/demo"
          className="inline-flex h-12 items-center justify-center bg-stall px-4 text-sm font-medium text-stall-ink"
        >
          Try the demo
        </Link>
        <Link
          href="/login"
          className="inline-flex h-12 items-center justify-center border border-line bg-panel px-4 text-sm font-medium"
        >
          Sign in
        </Link>
        <Link
          href="/register"
          className="inline-flex h-12 items-center justify-center border border-line bg-panel px-4 text-sm font-medium"
        >
          Register your shop
        </Link>
      </div>
    </main>
  );
}
