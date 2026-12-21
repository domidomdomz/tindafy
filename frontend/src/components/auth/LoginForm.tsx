"use client";

import { useEffect, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError, loadSession, login } from "@/lib/auth/client";
import { ProblemAlert } from "./ProblemAlert";
import { TextField } from "./TextField";

function nextPath(value: string | null): string {
  if (value && value.startsWith("/app") && !value.startsWith("//") && !value.includes("\\")) {
    return value;
  }
  return "/app";
}

export function LoginForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [pending, setPending] = useState(false);
  const destination = nextPath(searchParams.get("next"));

  useEffect(() => {
    let cancelled = false;
    loadSession()
      .then((current) => {
        if (!cancelled && current) router.replace(destination);
      })
      .catch(() => {});
    return () => {
      cancelled = true;
    };
  }, [destination, router]);

  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setPending(true);
    setProblem(null);
    try {
      await login({ email, password });
      router.replace(destination);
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
        id="email"
        label="Email"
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
        autoComplete="current-password"
        required
        value={password}
        error={fieldError(problem, "password")}
        onChange={(event) => setPassword(event.target.value)}
      />
      <button
        type="submit"
        disabled={pending}
        className="h-11 bg-stall text-sm font-medium text-stall-ink disabled:opacity-60"
      >
        {pending ? "Signing in…" : "Sign in"}
      </button>
    </form>
  );
}
