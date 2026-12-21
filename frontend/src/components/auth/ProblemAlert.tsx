import type { ProblemDetails } from "@/lib/api/problem";

export function ProblemAlert({ problem }: { problem: ProblemDetails | null }) {
  if (!problem) return null;

  const message = problem.detail && problem.detail.length > 0 ? problem.detail : problem.title;

  return (
    <div role="alert" className="border border-danger bg-paper px-3 py-2 text-sm text-danger">
      <p>{message}</p>
      {problem.code ? <p className="mt-1 font-mono text-xs">{problem.code}</p> : null}
    </div>
  );
}
