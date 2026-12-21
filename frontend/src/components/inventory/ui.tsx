import Link from "next/link";

export const controlClass =
  "h-11 w-full border border-line bg-panel px-3 text-base text-ink outline-none";

export const buttonClass =
  "inline-flex h-11 items-center justify-center border border-line px-3 text-sm font-medium disabled:opacity-60";

export const primaryButtonClass =
  "inline-flex h-11 items-center justify-center border border-stall bg-stall px-3 text-sm font-medium text-stall-ink disabled:opacity-60";

export function Field({
  id,
  label,
  error,
  children,
}: {
  id: string;
  label: string;
  error?: string;
  children: React.ReactNode;
}) {
  return (
    <div>
      <label htmlFor={id} className="mb-1 block text-sm font-medium">
        {label}
      </label>
      {children}
      {error ? <p className="mt-1 text-sm text-danger">{error}</p> : null}
    </div>
  );
}

export function SectionCard({
  title,
  body,
  children,
}: {
  title: string;
  body?: string;
  children?: React.ReactNode;
}) {
  return (
    <section className="border border-line bg-panel p-4">
      <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
      {body ? <p className="mt-2 text-sm leading-6 text-muted">{body}</p> : null}
      {children}
    </section>
  );
}

export function SubNav({ items }: { items: { href: string; label: string }[] }) {
  return (
    <div className="mt-4 flex flex-wrap gap-2">
      {items.map((item) => (
        <Link key={item.href} href={item.href} className={buttonClass}>
          {item.label}
        </Link>
      ))}
    </div>
  );
}

export function EmptyState({ children }: { children: React.ReactNode }) {
  return <p className="mt-4 text-sm text-muted">{children}</p>;
}

export function formatQty(value: number): string {
  return new Intl.NumberFormat("en-PH", {
    maximumFractionDigits: 3,
    minimumFractionDigits: 0,
  }).format(value);
}

export function NeedsBranchNotice() {
  return (
    <p className="mt-4 border border-line bg-paper px-3 py-2 text-sm text-muted">
      Select an active branch to view branch-scoped stock and purchasing.
    </p>
  );
}
