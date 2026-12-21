export function Placeholder({
  title,
  body,
}: {
  title: string;
  body: string;
}) {
  return (
    <section className="border border-line bg-panel p-4">
      <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
      <p className="mt-2 max-w-prose text-sm leading-6 text-muted">{body}</p>
    </section>
  );
}
