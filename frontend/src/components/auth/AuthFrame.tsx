import Link from "next/link";

export function AuthFrame({
  title,
  lede,
  children,
  alternateHref,
  alternateLabel,
}: {
  title: string;
  lede: string;
  children: React.ReactNode;
  alternateHref: string;
  alternateLabel: string;
}) {
  return (
    <main className="mx-auto flex min-h-dvh w-full max-w-md flex-col justify-center px-5 py-10">
      <Link href="/" className="text-sm font-semibold tracking-tight">
        Tindafy
      </Link>
      <h1 className="mt-6 text-3xl font-semibold tracking-tight">{title}</h1>
      <p className="mt-2 text-sm leading-6 text-muted">{lede}</p>
      <div className="mt-6 border border-line bg-panel p-4">{children}</div>
      <p className="mt-4 text-sm text-muted">
        <Link href={alternateHref} className="font-medium text-ink underline">
          {alternateLabel}
        </Link>
      </p>
    </main>
  );
}
