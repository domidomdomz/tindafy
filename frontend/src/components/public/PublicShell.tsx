import Link from "next/link";

const nav = [
  { href: "/features", label: "Features" },
  { href: "/demo", label: "Demo" },
  { href: "/developers", label: "API" },
  { href: "/contact", label: "Contact" },
  { href: "/about", label: "About" },
] as const;

export function PublicHeader({ current }: { current?: string }) {
  return (
    <header className="border-b border-line/80 bg-paper/90">
      <div className="mx-auto flex w-full max-w-3xl items-center justify-between gap-4 px-5 py-4">
        <Link href="/" className="text-base font-semibold tracking-tight">
          Tindafy
        </Link>
        <nav aria-label="Public" className="flex flex-wrap items-center justify-end gap-x-4 gap-y-2 text-sm">
          {nav.map((item) => {
            const active = current === item.href;
            return (
              <Link
                key={item.href}
                href={item.href}
                className={active ? "font-medium text-ink" : "text-muted hover:text-ink"}
                aria-current={active ? "page" : undefined}
              >
                {item.label}
              </Link>
            );
          })}
          <Link href="/login" className="font-medium text-ink underline-offset-4 hover:underline">
            Sign in
          </Link>
        </nav>
      </div>
    </header>
  );
}

export function PublicFooter() {
  return (
    <footer className="mt-auto border-t border-line/80">
      <div className="mx-auto flex w-full max-w-3xl flex-col gap-3 px-5 py-8 text-sm text-muted sm:flex-row sm:items-center sm:justify-between">
        <p>Operational POS + retail CRM for Philippine shops · PHP</p>
        <nav aria-label="Legal" className="flex flex-wrap gap-x-4 gap-y-2">
          <Link href="/privacy" className="hover:text-ink">
            Privacy
          </Link>
          <Link href="/developers" className="hover:text-ink">
            Tindafy API
          </Link>
          <a
            href="https://github.com/domidomdomz/tindafy"
            className="hover:text-ink"
            rel="noopener noreferrer"
          >
            GitHub
          </a>
          <Link href="/demo" className="hover:text-ink">
            Demo
          </Link>
        </nav>
      </div>
    </footer>
  );
}

export function PublicShell({
  current,
  children,
}: {
  current?: string;
  children: React.ReactNode;
}) {
  return (
    <div className="flex min-h-dvh flex-col">
      <PublicHeader current={current} />
      <div className="mx-auto w-full max-w-3xl flex-1 px-5 py-10 sm:py-14">{children}</div>
      <PublicFooter />
    </div>
  );
}

export function CtaLink({
  href,
  children,
  variant = "primary",
}: {
  href: string;
  children: React.ReactNode;
  variant?: "primary" | "secondary";
}) {
  const className =
    variant === "primary"
      ? "inline-flex h-12 items-center justify-center bg-stall px-5 text-sm font-medium text-stall-ink"
      : "inline-flex h-12 items-center justify-center border border-line bg-panel px-5 text-sm font-medium";

  return (
    <Link href={href} className={className}>
      {children}
    </Link>
  );
}
