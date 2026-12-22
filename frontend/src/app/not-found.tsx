import Link from "next/link";
import { PublicShell } from "@/components/public/PublicShell";

export default function NotFound() {
  return (
    <PublicShell current="/">
      <main>
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">404</h1>
        <p className="mt-3 max-w-xl text-base leading-7 text-muted">
          This path is not a Tindafy public page.
        </p>
        <p className="mt-6 text-sm leading-6 text-muted">
          Try the{" "}
          <Link href="/" className="font-medium text-ink underline">
            home page
          </Link>
          ,{" "}
          <Link href="/developers" className="font-medium text-ink underline">
            developers
          </Link>
          , or{" "}
          <a href="/llms.txt" className="font-medium text-ink underline">
            llms.txt
          </a>
          .
        </p>
      </main>
    </PublicShell>
  );
}
