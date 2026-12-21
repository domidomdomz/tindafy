"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError, loadSession, registerOrg } from "@/lib/auth/client";
import { ProblemAlert } from "./ProblemAlert";
import { TextField } from "./TextField";

export function RegisterForm() {
  const router = useRouter();
  const [organizationName, setOrganizationName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    loadSession()
      .then((current) => {
        if (!cancelled && current) router.replace("/app");
      })
      .catch(() => {});
    return () => {
      cancelled = true;
    };
  }, [router]);

  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setPending(true);
    setProblem(null);
    try {
      await registerOrg({ organizationName, email, password });
      router.replace("/app");
    } catch (error) {
      setProblem(
        error instanceof ApiProblemError
          ? error.problem
          : { title: "Request failed", status: 0, detail: errorMessage(error) },
      );
    } finally {
      setPending(false);
    }
  }

  return (
    <form className="flex flex-col gap-4" onSubmit={onSubmit}>
      <ProblemAlert problem={problem} />
      <TextField
        id="organizationName"
        label="Shop name"
        autoComplete="organization"
        required
        maxLength={200}
        value={organizationName}
        error={fieldError(problem, "organizationName")}
        onChange={(event) => setOrganizationName(event.target.value)}
      />
      <TextField
        id="email"
        label="Owner email"
        type="email"
        autoComplete="email"
        required
        value={email}
        error={fieldError(problem, "email")}
        onChange={(event) => setEmail(event.target.value)}
      />
      <TextField
        id="password"
        label="Password"
        type="password"
        autoComplete="new-password"
        required
        minLength={8}
        maxLength={128}
        value={password}
        error={fieldError(problem, "password")}
        onChange={(event) => setPassword(event.target.value)}
      />
      <p className="text-xs leading-5 text-muted">At least 8 characters. You join as Owner.</p>
      <button
        type="submit"
        disabled={pending}
        className="h-11 bg-stall text-sm font-medium text-stall-ink disabled:opacity-60"
      >
        {pending ? "Creating shop…" : "Create shop"}
      </button>
    </form>
  );
}
