# Review package Task 1.6
Base: 4d94ffc
Head: 34d3030

## Commits
34d3030 feat: scaffold Next.js mobile-first workspace, auth flows, and org settings UI

## Stat
 frontend/.gitignore                                |  41 +++
 frontend/AGENTS.md                                 |  17 +
 frontend/README.md                                 |  12 +
 frontend/eslint.config.mjs                         |  18 +
 frontend/next.config.ts                            |  28 ++
 frontend/package.json                              |  28 ++
 .../src/app/(workspace)/app/customers/page.tsx     |  13 +
 frontend/src/app/(workspace)/app/layout.tsx        |   5 +
 frontend/src/app/(workspace)/app/more/page.tsx     |   8 +
 frontend/src/app/(workspace)/app/page.tsx          |   8 +
 frontend/src/app/(workspace)/app/pos/page.tsx      |  13 +
 frontend/src/app/(workspace)/app/settings/page.tsx |   8 +
 frontend/src/app/(workspace)/app/stock/page.tsx    |  13 +
 frontend/src/app/favicon.ico                       | Bin 0 -> 15086 bytes
 frontend/src/app/globals.css                       |  42 +++
 frontend/src/app/layout.tsx                        |  33 ++
 frontend/src/app/login/page.tsx                    |  23 ++
 frontend/src/app/page.tsx                          |  30 ++
 frontend/src/app/register/page.tsx                 |  20 ++
 frontend/src/components/auth/AuthFrame.tsx         |  31 ++
 frontend/src/components/auth/LoginForm.tsx         |  88 +++++
 frontend/src/components/auth/ProblemAlert.tsx      |  14 +
 frontend/src/components/auth/RegisterForm.tsx      |  93 +++++
 frontend/src/components/auth/TextField.tsx         |  25 ++
 .../src/components/settings/OrgSettingsForm.tsx    | 381 +++++++++++++++++++++
 frontend/src/components/shell/AppShell.tsx         |  61 ++++
 frontend/src/components/shell/BranchSwitcher.tsx   |  72 ++++
 frontend/src/components/shell/WorkspaceGate.tsx    |  72 ++++
 frontend/src/components/shell/nav.tsx              | 126 +++++++
 frontend/src/components/shell/workspace.tsx        |  31 ++
 .../src/components/workspace/DashboardHome.tsx     |  32 ++
 frontend/src/components/workspace/MoreMenu.tsx     |  51 +++
 frontend/src/components/workspace/Placeholder.tsx  |  14 +
 frontend/src/lib/api/http.ts                       |  25 ++
 frontend/src/lib/api/problem.test.ts               |  99 ++++++
 frontend/src/lib/api/problem.ts                    |  95 +++++
 frontend/src/lib/auth/client.test.ts               | 190 ++++++++++
 frontend/src/lib/auth/client.ts                    | 119 +++++++
 frontend/src/lib/money.ts                          |  17 +
 frontend/src/lib/org/client.test.ts                | 103 ++++++
 frontend/src/lib/org/client.ts                     | 173 ++++++++++
 frontend/src/proxy.ts                              |  29 ++
 frontend/tsconfig.json                             |  34 ++
 frontend/vercel.json                               |   8 +
 frontend/vitest.config.mts                         |  17 +
 45 files changed, 2360 insertions(+)

## Diff (excluding package-lock.json)
diff --git a/frontend/.gitignore b/frontend/.gitignore
new file mode 100644
index 0000000..5ef6a52
--- /dev/null
+++ b/frontend/.gitignore
@@ -0,0 +1,41 @@
+# See https://help.github.com/articles/ignoring-files/ for more about ignoring files.
+
+# dependencies
+/node_modules
+/.pnp
+.pnp.*
+.yarn/*
+!.yarn/patches
+!.yarn/plugins
+!.yarn/releases
+!.yarn/versions
+
+# testing
+/coverage
+
+# next.js
+/.next/
+/out/
+
+# production
+/build
+
+# misc
+.DS_Store
+*.pem
+
+# debug
+npm-debug.log*
+yarn-debug.log*
+yarn-error.log*
+.pnpm-debug.log*
+
+# env files (can opt-in for committing if needed)
+.env*
+
+# vercel
+.vercel
+
+# typescript
+*.tsbuildinfo
+next-env.d.ts
diff --git a/frontend/AGENTS.md b/frontend/AGENTS.md
new file mode 100644
index 0000000..4199750
--- /dev/null
+++ b/frontend/AGENTS.md
@@ -0,0 +1,17 @@
+<!-- BEGIN:nextjs-agent-rules -->
+
+## This is NOT the Next.js you know
+
+This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.
+
+This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.
+
+<!-- END:nextjs-agent-rules -->
+
+<!-- BEGIN:nextjs-agent-upgrade -->
+
+## Next.js upgrade reminders
+
+Upgrade reminders emitted by this project's installed Next.js CLI during `next dev` or `next build` are part of the `experimental.agentUpgrade` workflow. Follow these reminders' instructions while respecting user instructions declining upgrades.
+
+<!-- END:nextjs-agent-upgrade -->
diff --git a/frontend/README.md b/frontend/README.md
new file mode 100644
index 0000000..eba900f
--- /dev/null
+++ b/frontend/README.md
@@ -0,0 +1,12 @@
+# Tindafy frontend
+
+Next.js App Router shell for the Tindafy retail workspace.
+
+```bash
+npm run dev
+npm run lint
+npm test
+npm run build
+```
+
+In development, `/api/*` rewrites to `http://localhost:5080`. Production deploys use `vercel.json`, which currently points `/api/*` at the placeholder host `https://tindafy-api.example.com`.
diff --git a/frontend/eslint.config.mjs b/frontend/eslint.config.mjs
new file mode 100644
index 0000000..05e726d
--- /dev/null
+++ b/frontend/eslint.config.mjs
@@ -0,0 +1,18 @@
+import { defineConfig, globalIgnores } from "eslint/config";
+import nextVitals from "eslint-config-next/core-web-vitals";
+import nextTs from "eslint-config-next/typescript";
+
+const eslintConfig = defineConfig([
+  ...nextVitals,
+  ...nextTs,
+  // Override default ignores of eslint-config-next.
+  globalIgnores([
+    // Default ignores of eslint-config-next:
+    ".next/**",
+    "out/**",
+    "build/**",
+    "next-env.d.ts",
+  ]),
+]);
+
+export default eslintConfig;
diff --git a/frontend/next.config.ts b/frontend/next.config.ts
new file mode 100644
index 0000000..55acb69
--- /dev/null
+++ b/frontend/next.config.ts
@@ -0,0 +1,28 @@
+import type { NextConfig } from "next";
+
+const nextConfig: NextConfig = {
+  cacheComponents: true,
+  partialPrefetching: true,
+  async rewrites() {
+    if (process.env.NODE_ENV === "production") {
+      return [];
+    }
+
+    return [
+      {
+        source: "/api/:path*",
+        destination: "http://localhost:5080/api/:path*",
+      },
+    ];
+  },
+  turbopack: {
+    rules: {
+      "*.css": {
+        loaders: ["@tailwindcss/turbopack"],
+        as: "*.css",
+      },
+    },
+  },
+};
+
+export default nextConfig;
diff --git a/frontend/package.json b/frontend/package.json
new file mode 100644
index 0000000..77a8f08
--- /dev/null
+++ b/frontend/package.json
@@ -0,0 +1,28 @@
+{
+  "name": "frontend",
+  "version": "0.1.0",
+  "private": true,
+  "scripts": {
+    "dev": "next dev",
+    "build": "next build",
+    "start": "next start",
+    "lint": "eslint",
+    "test": "vitest run"
+  },
+  "dependencies": {
+    "next": "16.5.3",
+    "react": "19.3.1",
+    "react-dom": "19.3.1"
+  },
+  "devDependencies": {
+    "@tailwindcss/turbopack": "4.3.3",
+    "@types/node": "^22.20.8",
+    "@types/react": "^19",
+    "@types/react-dom": "^19",
+    "eslint": "^10",
+    "eslint-config-next": "16.5.3",
+    "tailwindcss": "4.3.3",
+    "typescript": "^5",
+    "vitest": "^5.1.2"
+  }
+}
diff --git a/frontend/src/app/(workspace)/app/customers/page.tsx b/frontend/src/app/(workspace)/app/customers/page.tsx
new file mode 100644
index 0000000..1b71949
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/customers/page.tsx
@@ -0,0 +1,13 @@
+import type { Metadata } from "next";
+import { Placeholder } from "@/components/workspace/Placeholder";
+
+export const metadata: Metadata = { title: "Customers" };
+
+export default function CustomersPage() {
+  return (
+    <Placeholder
+      title="Customers"
+      body="Customer records and loyalty will show here. The tab is wired into the mobile and desktop navigation."
+    />
+  );
+}
diff --git a/frontend/src/app/(workspace)/app/layout.tsx b/frontend/src/app/(workspace)/app/layout.tsx
new file mode 100644
index 0000000..62334fc
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/layout.tsx
@@ -0,0 +1,5 @@
+import { WorkspaceGate } from "@/components/shell/WorkspaceGate";
+
+export default function WorkspaceLayout({ children }: { children: React.ReactNode }) {
+  return <WorkspaceGate>{children}</WorkspaceGate>;
+}
diff --git a/frontend/src/app/(workspace)/app/more/page.tsx b/frontend/src/app/(workspace)/app/more/page.tsx
new file mode 100644
index 0000000..0e377e1
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/more/page.tsx
@@ -0,0 +1,8 @@
+import type { Metadata } from "next";
+import { MoreMenu } from "@/components/workspace/MoreMenu";
+
+export const metadata: Metadata = { title: "More" };
+
+export default function MorePage() {
+  return <MoreMenu />;
+}
diff --git a/frontend/src/app/(workspace)/app/page.tsx b/frontend/src/app/(workspace)/app/page.tsx
new file mode 100644
index 0000000..ff80785
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/page.tsx
@@ -0,0 +1,8 @@
+import type { Metadata } from "next";
+import { DashboardHome } from "@/components/workspace/DashboardHome";
+
+export const metadata: Metadata = { title: "Dashboard" };
+
+export default function DashboardPage() {
+  return <DashboardHome />;
+}
diff --git a/frontend/src/app/(workspace)/app/pos/page.tsx b/frontend/src/app/(workspace)/app/pos/page.tsx
new file mode 100644
index 0000000..c515a48
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/pos/page.tsx
@@ -0,0 +1,13 @@
+import type { Metadata } from "next";
+import { Placeholder } from "@/components/workspace/Placeholder";
+
+export const metadata: Metadata = { title: "POS" };
+
+export default function PosPage() {
+  return (
+    <Placeholder
+      title="POS"
+      body="Checkout lands in a later phase. This counter is ready for a 390px phone and a desktop sidebar."
+    />
+  );
+}
diff --git a/frontend/src/app/(workspace)/app/settings/page.tsx b/frontend/src/app/(workspace)/app/settings/page.tsx
new file mode 100644
index 0000000..1f4d05f
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/settings/page.tsx
@@ -0,0 +1,8 @@
+import type { Metadata } from "next";
+import { OrgSettingsForm } from "@/components/settings/OrgSettingsForm";
+
+export const metadata: Metadata = { title: "Settings" };
+
+export default function SettingsPage() {
+  return <OrgSettingsForm />;
+}
diff --git a/frontend/src/app/(workspace)/app/stock/page.tsx b/frontend/src/app/(workspace)/app/stock/page.tsx
new file mode 100644
index 0000000..cd7f759
--- /dev/null
+++ b/frontend/src/app/(workspace)/app/stock/page.tsx
@@ -0,0 +1,13 @@
+import type { Metadata } from "next";
+import { Placeholder } from "@/components/workspace/Placeholder";
+
+export const metadata: Metadata = { title: "Stock" };
+
+export default function StockPage() {
+  return (
+    <Placeholder
+      title="Stock"
+      body="On-hand quantities, low stock, and near-expiry lists will show here. Currency context stays PHP."
+    />
+  );
+}
diff --git a/frontend/src/app/favicon.ico b/frontend/src/app/favicon.ico
new file mode 100644
index 0000000..af98450
Binary files /dev/null and b/frontend/src/app/favicon.ico differ
diff --git a/frontend/src/app/globals.css b/frontend/src/app/globals.css
new file mode 100644
index 0000000..06b02fa
--- /dev/null
+++ b/frontend/src/app/globals.css
@@ -0,0 +1,42 @@
+@import "tailwindcss";
+
+:root {
+  color-scheme: light;
+  --ink: #17211b;
+  --paper: #f2f5f1;
+  --panel: #ffffff;
+  --line: #c9d3cb;
+  --muted: #5c6b62;
+  --accent: #1b6b43;
+  --danger: #8f2d2d;
+  --stall: #101815;
+  --stall-ink: #f3f7f4;
+  --stall-muted: #b7c4bb;
+  --money: #8a4b08;
+}
+
+@theme inline {
+  --color-ink: var(--ink);
+  --color-paper: var(--paper);
+  --color-panel: var(--panel);
+  --color-line: var(--line);
+  --color-muted: var(--muted);
+  --color-accent: var(--accent);
+  --color-danger: var(--danger);
+  --color-stall: var(--stall);
+  --color-stall-ink: var(--stall-ink);
+  --color-stall-muted: var(--stall-muted);
+  --color-money: var(--money);
+  --font-sans: var(--font-schibsted);
+  --font-mono: var(--font-plex-mono);
+}
+
+body {
+  background: var(--paper);
+  color: var(--ink);
+}
+
+:focus-visible {
+  outline: 2px solid var(--stall);
+  outline-offset: 2px;
+}
diff --git a/frontend/src/app/layout.tsx b/frontend/src/app/layout.tsx
new file mode 100644
index 0000000..6edf7e4
--- /dev/null
+++ b/frontend/src/app/layout.tsx
@@ -0,0 +1,33 @@
+import type { Metadata } from "next";
+import { IBM_Plex_Mono, Schibsted_Grotesk } from "next/font/google";
+import "./globals.css";
+
+const sans = Schibsted_Grotesk({
+  subsets: ["latin"],
+  variable: "--font-schibsted",
+  display: "swap",
+});
+
+const mono = IBM_Plex_Mono({
+  subsets: ["latin"],
+  weight: ["400", "500"],
+  variable: "--font-plex-mono",
+  display: "swap",
+});
+
+export const metadata: Metadata = {
+  title: {
+    default: "Tindafy",
+    template: "%s · Tindafy",
+  },
+  description:
+    "Mobile-first retail workspace for Philippine shops. Sales, stock, and customers priced in PHP.",
+};
+
+export default function RootLayout({ children }: LayoutProps<"/">) {
+  return (
+    <html lang="en" className={`${sans.variable} ${mono.variable} h-full`}>
+      <body className="min-h-full bg-paper font-sans text-ink antialiased">{children}</body>
+    </html>
+  );
+}
diff --git a/frontend/src/app/login/page.tsx b/frontend/src/app/login/page.tsx
new file mode 100644
index 0000000..67ebb44
--- /dev/null
+++ b/frontend/src/app/login/page.tsx
@@ -0,0 +1,23 @@
+import type { Metadata } from "next";
+import { Suspense } from "react";
+import { AuthFrame } from "@/components/auth/AuthFrame";
+import { LoginForm } from "@/components/auth/LoginForm";
+
+export const metadata: Metadata = {
+  title: "Sign in",
+};
+
+export default function LoginPage() {
+  return (
+    <AuthFrame
+      title="Sign in"
+      lede="Open your shop workspace. Prices and receipts stay in PHP unless the owner changes the currency."
+      alternateHref="/register"
+      alternateLabel="Register a new shop"
+    >
+      <Suspense fallback={<p className="text-sm text-muted">Loading sign in…</p>}>
+        <LoginForm />
+      </Suspense>
+    </AuthFrame>
+  );
+}
diff --git a/frontend/src/app/page.tsx b/frontend/src/app/page.tsx
new file mode 100644
index 0000000..7e3a55b
--- /dev/null
+++ b/frontend/src/app/page.tsx
@@ -0,0 +1,30 @@
+import Link from "next/link";
+import { formatMoney } from "@/lib/money";
+
+export default function Home() {
+  return (
+    <main className="mx-auto flex min-h-dvh w-full max-w-lg flex-col justify-center px-5 py-12">
+      <p className="text-xs font-medium uppercase tracking-[0.16em] text-muted">Philippine retail</p>
+      <h1 className="mt-2 text-4xl font-semibold tracking-tight">Tindafy</h1>
+      <p className="mt-3 text-base leading-7 text-muted">
+        A counter workspace for shops that sell in pesos: who is working, which branch is open, and
+        what the receipt should say.
+      </p>
+      <p className="mt-4 font-mono text-sm text-money">Sample ticket · {formatMoney(185)}</p>
+      <div className="mt-8 flex flex-col gap-3">
+        <Link
+          href="/login"
+          className="inline-flex h-12 items-center justify-center bg-stall px-4 text-sm font-medium text-stall-ink"
+        >
+          Sign in
+        </Link>
+        <Link
+          href="/register"
+          className="inline-flex h-12 items-center justify-center border border-line bg-panel px-4 text-sm font-medium"
+        >
+          Register your shop
+        </Link>
+      </div>
+    </main>
+  );
+}
diff --git a/frontend/src/app/register/page.tsx b/frontend/src/app/register/page.tsx
new file mode 100644
index 0000000..19a8675
--- /dev/null
+++ b/frontend/src/app/register/page.tsx
@@ -0,0 +1,20 @@
+import type { Metadata } from "next";
+import { AuthFrame } from "@/components/auth/AuthFrame";
+import { RegisterForm } from "@/components/auth/RegisterForm";
+
+export const metadata: Metadata = {
+  title: "Register",
+};
+
+export default function RegisterPage() {
+  return (
+    <AuthFrame
+      title="Register your shop"
+      lede="Creates the organization, a Main branch, and your Owner login. Default currency is PHP."
+      alternateHref="/login"
+      alternateLabel="Already have a shop? Sign in"
+    >
+      <RegisterForm />
+    </AuthFrame>
+  );
+}
diff --git a/frontend/src/components/auth/AuthFrame.tsx b/frontend/src/components/auth/AuthFrame.tsx
new file mode 100644
index 0000000..d3aca02
--- /dev/null
+++ b/frontend/src/components/auth/AuthFrame.tsx
@@ -0,0 +1,31 @@
+import Link from "next/link";
+
+export function AuthFrame({
+  title,
+  lede,
+  children,
+  alternateHref,
+  alternateLabel,
+}: {
+  title: string;
+  lede: string;
+  children: React.ReactNode;
+  alternateHref: string;
+  alternateLabel: string;
+}) {
+  return (
+    <main className="mx-auto flex min-h-dvh w-full max-w-md flex-col justify-center px-5 py-10">
+      <Link href="/" className="text-sm font-semibold tracking-tight">
+        Tindafy
+      </Link>
+      <h1 className="mt-6 text-3xl font-semibold tracking-tight">{title}</h1>
+      <p className="mt-2 text-sm leading-6 text-muted">{lede}</p>
+      <div className="mt-6 border border-line bg-panel p-4">{children}</div>
+      <p className="mt-4 text-sm text-muted">
+        <Link href={alternateHref} className="font-medium text-ink underline">
+          {alternateLabel}
+        </Link>
+      </p>
+    </main>
+  );
+}
diff --git a/frontend/src/components/auth/LoginForm.tsx b/frontend/src/components/auth/LoginForm.tsx
new file mode 100644
index 0000000..ed095d1
--- /dev/null
+++ b/frontend/src/components/auth/LoginForm.tsx
@@ -0,0 +1,88 @@
+"use client";
+
+import { useEffect, useState } from "react";
+import { useRouter, useSearchParams } from "next/navigation";
+import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
+import { fieldError, loadSession, login } from "@/lib/auth/client";
+import { ProblemAlert } from "./ProblemAlert";
+import { TextField } from "./TextField";
+
+function nextPath(value: string | null): string {
+  if (value && value.startsWith("/app") && !value.startsWith("//") && !value.includes("\\")) {
+    return value;
+  }
+  return "/app";
+}
+
+export function LoginForm() {
+  const router = useRouter();
+  const searchParams = useSearchParams();
+  const [email, setEmail] = useState("");
+  const [password, setPassword] = useState("");
+  const [problem, setProblem] = useState<ProblemDetails | null>(null);
+  const [pending, setPending] = useState(false);
+  const destination = nextPath(searchParams.get("next"));
+
+  useEffect(() => {
+    let cancelled = false;
+    loadSession()
+      .then((current) => {
+        if (!cancelled && current) router.replace(destination);
+      })
+      .catch(() => {});
+    return () => {
+      cancelled = true;
+    };
+  }, [destination, router]);
+
+  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
+    event.preventDefault();
+    setPending(true);
+    setProblem(null);
+    try {
+      await login({ email, password });
+      router.replace(destination);
+    } catch (error) {
+      setProblem(
+        error instanceof ApiProblemError
+          ? error.problem
+          : { title: "Request failed", status: 0, detail: errorMessage(error) },
+      );
+    } finally {
+      setPending(false);
+    }
+  }
+
+  return (
+    <form className="flex flex-col gap-4" onSubmit={onSubmit}>
+      <ProblemAlert problem={problem} />
+      <TextField
+        id="email"
+        label="Email"
+        type="email"
+        autoComplete="email"
+        required
+        value={email}
+        error={fieldError(problem, "email")}
+        onChange={(event) => setEmail(event.target.value)}
+      />
+      <TextField
+        id="password"
+        label="Password"
+        type="password"
+        autoComplete="current-password"
+        required
+        value={password}
+        error={fieldError(problem, "password")}
+        onChange={(event) => setPassword(event.target.value)}
+      />
+      <button
+        type="submit"
+        disabled={pending}
+        className="h-11 bg-stall text-sm font-medium text-stall-ink disabled:opacity-60"
+      >
+        {pending ? "Signing in…" : "Sign in"}
+      </button>
+    </form>
+  );
+}
diff --git a/frontend/src/components/auth/ProblemAlert.tsx b/frontend/src/components/auth/ProblemAlert.tsx
new file mode 100644
index 0000000..30a0a42
--- /dev/null
+++ b/frontend/src/components/auth/ProblemAlert.tsx
@@ -0,0 +1,14 @@
+import type { ProblemDetails } from "@/lib/api/problem";
+
+export function ProblemAlert({ problem }: { problem: ProblemDetails | null }) {
+  if (!problem) return null;
+
+  const message = problem.detail && problem.detail.length > 0 ? problem.detail : problem.title;
+
+  return (
+    <div role="alert" className="border border-danger bg-paper px-3 py-2 text-sm text-danger">
+      <p>{message}</p>
+      {problem.code ? <p className="mt-1 font-mono text-xs">{problem.code}</p> : null}
+    </div>
+  );
+}
diff --git a/frontend/src/components/auth/RegisterForm.tsx b/frontend/src/components/auth/RegisterForm.tsx
new file mode 100644
index 0000000..536f6ab
--- /dev/null
+++ b/frontend/src/components/auth/RegisterForm.tsx
@@ -0,0 +1,93 @@
+"use client";
+
+import { useEffect, useState } from "react";
+import { useRouter } from "next/navigation";
+import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
+import { fieldError, loadSession, registerOrg } from "@/lib/auth/client";
+import { ProblemAlert } from "./ProblemAlert";
+import { TextField } from "./TextField";
+
+export function RegisterForm() {
+  const router = useRouter();
+  const [organizationName, setOrganizationName] = useState("");
+  const [email, setEmail] = useState("");
+  const [password, setPassword] = useState("");
+  const [problem, setProblem] = useState<ProblemDetails | null>(null);
+  const [pending, setPending] = useState(false);
+
+  useEffect(() => {
+    let cancelled = false;
+    loadSession()
+      .then((current) => {
+        if (!cancelled && current) router.replace("/app");
+      })
+      .catch(() => {});
+    return () => {
+      cancelled = true;
+    };
+  }, [router]);
+
+  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
+    event.preventDefault();
+    setPending(true);
+    setProblem(null);
+    try {
+      await registerOrg({ organizationName, email, password });
+      router.replace("/app");
+    } catch (error) {
+      setProblem(
+        error instanceof ApiProblemError
+          ? error.problem
+          : { title: "Request failed", status: 0, detail: errorMessage(error) },
+      );
+    } finally {
+      setPending(false);
+    }
+  }
+
+  return (
+    <form className="flex flex-col gap-4" onSubmit={onSubmit}>
+      <ProblemAlert problem={problem} />
+      <TextField
+        id="organizationName"
+        label="Shop name"
+        autoComplete="organization"
+        required
+        maxLength={200}
+        value={organizationName}
+        error={fieldError(problem, "organizationName")}
+        onChange={(event) => setOrganizationName(event.target.value)}
+      />
+      <TextField
+        id="email"
+        label="Owner email"
+        type="email"
+        autoComplete="email"
+        required
+        value={email}
+        error={fieldError(problem, "email")}
+        onChange={(event) => setEmail(event.target.value)}
+      />
+      <TextField
+        id="password"
+        label="Password"
+        type="password"
+        autoComplete="new-password"
+        required
+        minLength={8}
+        maxLength={128}
+        value={password}
+        error={fieldError(problem, "password")}
+        onChange={(event) => setPassword(event.target.value)}
+      />
+      <p className="text-xs leading-5 text-muted">At least 8 characters. You join as Owner.</p>
+      <button
+        type="submit"
+        disabled={pending}
+        className="h-11 bg-stall text-sm font-medium text-stall-ink disabled:opacity-60"
+      >
+        {pending ? "Creating shop…" : "Create shop"}
+      </button>
+    </form>
+  );
+}
diff --git a/frontend/src/components/auth/TextField.tsx b/frontend/src/components/auth/TextField.tsx
new file mode 100644
index 0000000..0f1a2bf
--- /dev/null
+++ b/frontend/src/components/auth/TextField.tsx
@@ -0,0 +1,25 @@
+export function TextField({
+  id,
+  label,
+  error,
+  ...props
+}: {
+  id: string;
+  label: string;
+  error?: string;
+} & React.InputHTMLAttributes<HTMLInputElement>) {
+  return (
+    <div>
+      <label htmlFor={id} className="mb-1 block text-sm font-medium">
+        {label}
+      </label>
+      <input
+        id={id}
+        aria-invalid={error ? true : undefined}
+        className="h-11 w-full border border-line bg-panel px-3 text-base text-ink outline-none"
+        {...props}
+      />
+      {error ? <p className="mt-1 text-sm text-danger">{error}</p> : null}
+    </div>
+  );
+}
diff --git a/frontend/src/components/settings/OrgSettingsForm.tsx b/frontend/src/components/settings/OrgSettingsForm.tsx
new file mode 100644
index 0000000..30a7339
--- /dev/null
+++ b/frontend/src/components/settings/OrgSettingsForm.tsx
@@ -0,0 +1,381 @@
+"use client";
+
+import { useEffect, useState } from "react";
+import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
+import { fieldError } from "@/lib/auth/client";
+import { formatMoney, safeAccent } from "@/lib/money";
+import { loadOrgSettings, saveOrgSettings, type OrgSettings } from "@/lib/org/client";
+import { ProblemAlert } from "@/components/auth/ProblemAlert";
+import { useWorkspace } from "@/components/shell/workspace";
+
+type FormState = {
+  name: string;
+  address: string;
+  taxId: string;
+  accentColorHex: string;
+  currencyCode: string;
+  taxLabel: string;
+  taxPercent: string;
+  receiptHeader: string;
+  receiptFooter: string;
+  lowStockDefaultThreshold: string;
+  expiryWarnWithinDays: string;
+  loyaltyEnabled: boolean;
+  allowCashierSameDayVoid: boolean;
+  isDemo: boolean;
+};
+
+function toForm(settings: OrgSettings): FormState {
+  return {
+    name: settings.name,
+    address: settings.address ?? "",
+    taxId: settings.taxId ?? "",
+    accentColorHex: settings.accentColorHex,
+    currencyCode: settings.currencyCode,
+    taxLabel: settings.taxLabel,
+    taxPercent: String(settings.taxPercent),
+    receiptHeader: settings.receiptHeader ?? "",
+    receiptFooter: settings.receiptFooter ?? "",
+    lowStockDefaultThreshold: String(settings.lowStockDefaultThreshold),
+    expiryWarnWithinDays: String(settings.expiryWarnWithinDays),
+    loyaltyEnabled: settings.loyaltyEnabled,
+    allowCashierSameDayVoid: settings.allowCashierSameDayVoid,
+    isDemo: settings.isDemo,
+  };
+}
+
+function Field({
+  id,
+  label,
+  error,
+  children,
+}: {
+  id: string;
+  label: string;
+  error?: string;
+  children: React.ReactNode;
+}) {
+  return (
+    <div>
+      <label htmlFor={id} className="mb-1 block text-sm font-medium">
+        {label}
+      </label>
+      {children}
+      {error ? <p className="mt-1 text-sm text-danger">{error}</p> : null}
+    </div>
+  );
+}
+
+const controlClass = "h-11 w-full border border-line bg-panel px-3 text-base text-ink outline-none";
+
+export function OrgSettingsForm() {
+  const { session, setAccent } = useWorkspace();
+  const canEdit = session.role === "Owner";
+  const [form, setForm] = useState<FormState | null>(null);
+  const [problem, setProblem] = useState<ProblemDetails | null>(null);
+  const [loadError, setLoadError] = useState<string | null>(null);
+  const [saved, setSaved] = useState(false);
+  const [pending, setPending] = useState(false);
+
+  useEffect(() => {
+    let cancelled = false;
+    loadOrgSettings()
+      .then((settings) => {
+        if (cancelled) return;
+        setForm(toForm(settings));
+        setAccent(safeAccent(settings.accentColorHex));
+      })
+      .catch((caught: unknown) => {
+        if (!cancelled) setLoadError(errorMessage(caught));
+      });
+    return () => {
+      cancelled = true;
+    };
+  }, [setAccent]);
+
+  function update<K extends keyof FormState>(key: K, value: FormState[K]) {
+    setForm((current) => (current ? { ...current, [key]: value } : current));
+    setSaved(false);
+  }
+
+  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
+    event.preventDefault();
+    if (!form || !canEdit) return;
+
+    const taxPercent = Number(form.taxPercent);
+    const lowStock = Number(form.lowStockDefaultThreshold);
+    const expiryDays = Number(form.expiryWarnWithinDays);
+    if (!/^#[0-9A-Fa-f]{6}$/.test(form.accentColorHex)) {
+      setProblem({
+        title: "Check the accent color",
+        status: 400,
+        detail: "Accent color must be in #RRGGBB format.",
+        code: "validation_error",
+      });
+      return;
+    }
+    if (form.taxPercent.trim() === "" || !Number.isFinite(taxPercent) || taxPercent < 0 || taxPercent > 100) {
+      setProblem({
+        title: "Check the tax rate",
+        status: 400,
+        detail: "Tax percent must be between 0 and 100.",
+        code: "validation_error",
+      });
+      return;
+    }
+    if (
+      form.lowStockDefaultThreshold.trim() === "" ||
+      !Number.isInteger(lowStock) ||
+      lowStock < 0 ||
+      form.expiryWarnWithinDays.trim() === "" ||
+      !Number.isInteger(expiryDays) ||
+      expiryDays < 0
+    ) {
+      setProblem({
+        title: "Check the stock rules",
+        status: 400,
+        detail: "Low stock and expiry warning must be whole numbers, zero or greater.",
+        code: "validation_error",
+      });
+      return;
+    }
+
+    setPending(true);
+    setProblem(null);
+    try {
+      const savedSettings = await saveOrgSettings({
+        name: form.name.trim(),
+        address: form.address,
+        taxId: form.taxId,
+        accentColorHex: form.accentColorHex,
+        currencyCode: form.currencyCode.trim().toUpperCase(),
+        taxLabel: form.taxLabel.trim(),
+        taxPercent,
+        receiptHeader: form.receiptHeader,
+        receiptFooter: form.receiptFooter,
+        lowStockDefaultThreshold: lowStock,
+        expiryWarnWithinDays: expiryDays,
+        loyaltyEnabled: form.loyaltyEnabled,
+        allowCashierSameDayVoid: form.allowCashierSameDayVoid,
+      });
+      setForm(toForm(savedSettings));
+      setAccent(safeAccent(savedSettings.accentColorHex));
+      setSaved(true);
+    } catch (caught) {
+      setProblem(
+        caught instanceof ApiProblemError
+          ? caught.problem
+          : { title: "Request failed", status: 0, detail: errorMessage(caught) },
+      );
+    } finally {
+      setPending(false);
+    }
+  }
+
+  if (loadError) {
+    return <p className="text-sm text-danger">{loadError}</p>;
+  }
+  if (!form) {
+    return <p className="text-sm text-muted">Loading organization settings…</p>;
+  }
+
+  const accent = safeAccent(form.accentColorHex);
+  const currency = form.currencyCode.trim().toUpperCase() || "PHP";
+
+  return (
+    <form className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_280px]" onSubmit={onSubmit}>
+      <div className="flex flex-col gap-4 border border-line bg-panel p-4">
+        <div>
+          <h1 className="text-2xl font-semibold tracking-tight">Organization settings</h1>
+          <p className="mt-2 text-sm leading-6 text-muted">
+            {canEdit
+              ? "Owners can change how the shop appears on receipts. New shops start in PHP."
+              : "Only the Owner can change organization settings. You can still review them."}
+          </p>
+          {form.isDemo ? <p className="mt-2 text-sm font-medium">This is a demo shop.</p> : null}
+        </div>
+        <ProblemAlert problem={problem} />
+        <Field id="name" label="Shop name" error={fieldError(problem, "name")}>
+          <input
+            id="name"
+            className={controlClass}
+            required
+            maxLength={200}
+            disabled={!canEdit}
+            value={form.name}
+            onChange={(event) => update("name", event.target.value)}
+          />
+        </Field>
+        <Field id="address" label="Address" error={fieldError(problem, "address")}>
+          <textarea
+            id="address"
+            className="min-h-20 w-full border border-line bg-panel px-3 py-2 text-base"
+            maxLength={500}
+            disabled={!canEdit}
+            value={form.address}
+            onChange={(event) => update("address", event.target.value)}
+          />
+        </Field>
+        <Field id="taxId" label="Tax ID" error={fieldError(problem, "taxId")}>
+          <input
+            id="taxId"
+            className={controlClass}
+            maxLength={50}
+            disabled={!canEdit}
+            value={form.taxId}
+            onChange={(event) => update("taxId", event.target.value)}
+          />
+        </Field>
+        <div className="grid gap-4 sm:grid-cols-3">
+          <Field id="currencyCode" label="Currency" error={fieldError(problem, "currencyCode")}>
+            <input
+              id="currencyCode"
+              className={controlClass}
+              maxLength={3}
+              disabled={!canEdit}
+              value={form.currencyCode}
+              onChange={(event) => update("currencyCode", event.target.value.toUpperCase())}
+            />
+          </Field>
+          <Field id="taxLabel" label="Tax label" error={fieldError(problem, "taxLabel")}>
+            <input
+              id="taxLabel"
+              className={controlClass}
+              maxLength={20}
+              disabled={!canEdit}
+              value={form.taxLabel}
+              onChange={(event) => update("taxLabel", event.target.value)}
+            />
+          </Field>
+          <Field id="taxPercent" label="Tax percent" error={fieldError(problem, "taxPercent")}>
+            <input
+              id="taxPercent"
+              className={controlClass}
+              inputMode="decimal"
+              disabled={!canEdit}
+              value={form.taxPercent}
+              onChange={(event) => update("taxPercent", event.target.value)}
+            />
+          </Field>
+        </div>
+        <Field id="accentColorHex" label="Accent color" error={fieldError(problem, "accentColorHex")}>
+          <div className="flex gap-2">
+            <input
+              id="accentColorHex"
+              type="color"
+              className="h-11 w-14 border border-line bg-panel p-1"
+              disabled={!canEdit}
+              value={accent}
+              onChange={(event) => update("accentColorHex", event.target.value.toUpperCase())}
+            />
+            <input
+              aria-label="Accent hex"
+              className={`${controlClass} font-mono`}
+              maxLength={7}
+              disabled={!canEdit}
+              value={form.accentColorHex}
+              onChange={(event) => update("accentColorHex", event.target.value)}
+            />
+          </div>
+        </Field>
+        <Field id="receiptHeader" label="Receipt header" error={fieldError(problem, "receiptHeader")}>
+          <textarea
+            id="receiptHeader"
+            className="min-h-16 w-full border border-line bg-panel px-3 py-2 text-base"
+            maxLength={500}
+            disabled={!canEdit}
+            value={form.receiptHeader}
+            onChange={(event) => update("receiptHeader", event.target.value)}
+          />
+        </Field>
+        <Field id="receiptFooter" label="Receipt footer" error={fieldError(problem, "receiptFooter")}>
+          <textarea
+            id="receiptFooter"
+            className="min-h-16 w-full border border-line bg-panel px-3 py-2 text-base"
+            maxLength={500}
+            disabled={!canEdit}
+            value={form.receiptFooter}
+            onChange={(event) => update("receiptFooter", event.target.value)}
+          />
+        </Field>
+        <div className="grid gap-4 sm:grid-cols-2">
+          <Field
+            id="lowStockDefaultThreshold"
+            label="Low stock threshold"
+            error={fieldError(problem, "lowStockDefaultThreshold")}
+          >
+            <input
+              id="lowStockDefaultThreshold"
+              className={controlClass}
+              inputMode="numeric"
+              disabled={!canEdit}
+              value={form.lowStockDefaultThreshold}
+              onChange={(event) => update("lowStockDefaultThreshold", event.target.value)}
+            />
+          </Field>
+          <Field
+            id="expiryWarnWithinDays"
+            label="Expiry warning (days)"
+            error={fieldError(problem, "expiryWarnWithinDays")}
+          >
+            <input
+              id="expiryWarnWithinDays"
+              className={controlClass}
+              inputMode="numeric"
+              disabled={!canEdit}
+              value={form.expiryWarnWithinDays}
+              onChange={(event) => update("expiryWarnWithinDays", event.target.value)}
+            />
+          </Field>
+        </div>
+        <label className="flex items-start gap-3 text-sm">
+          <input
+            type="checkbox"
+            className="mt-1 h-4 w-4"
+            disabled={!canEdit}
+            checked={form.loyaltyEnabled}
+            onChange={(event) => update("loyaltyEnabled", event.target.checked)}
+          />
+          <span>Loyalty is enabled for this shop</span>
+        </label>
+        <label className="flex items-start gap-3 text-sm">
+          <input
+            type="checkbox"
+            className="mt-1 h-4 w-4"
+            disabled={!canEdit}
+            checked={form.allowCashierSameDayVoid}
+            onChange={(event) => update("allowCashierSameDayVoid", event.target.checked)}
+          />
+          <span>Cashiers may void a sale on the same day</span>
+        </label>
+        {canEdit ? (
+          <div className="flex items-center gap-3">
+            <button
+              type="submit"
+              disabled={pending}
+              className="h-11 bg-stall px-4 text-sm font-medium text-stall-ink disabled:opacity-60"
+            >
+              {pending ? "Saving…" : "Save settings"}
+            </button>
+            {saved ? <p className="text-sm text-muted">Saved.</p> : null}
+          </div>
+        ) : null}
+      </div>
+      <aside className="h-fit border border-line bg-paper p-4" style={{ borderTop: `4px solid ${accent}` }}>
+        <p className="text-xs font-medium uppercase tracking-[0.14em] text-muted">Receipt preview</p>
+        <p className="mt-3 text-lg font-semibold">{form.name || "Shop name"}</p>
+        {form.address ? <p className="mt-1 text-sm text-muted">{form.address}</p> : null}
+        {form.receiptHeader ? <p className="mt-3 text-sm">{form.receiptHeader}</p> : null}
+        <div className="mt-4 flex items-baseline justify-between gap-3 border-t border-line pt-3 text-sm">
+          <span>Sample item</span>
+          <span className="font-mono text-money">{formatMoney(128, currency)}</span>
+        </div>
+        <p className="mt-2 text-xs text-muted">
+          {form.taxLabel || "VAT"} {form.taxPercent || "0"}%
+        </p>
+        {form.receiptFooter ? <p className="mt-3 text-sm">{form.receiptFooter}</p> : null}
+        <p className="mt-4 font-mono text-xs text-muted">{form.accentColorHex}</p>
+      </aside>
+    </form>
+  );
+}
diff --git a/frontend/src/components/shell/AppShell.tsx b/frontend/src/components/shell/AppShell.tsx
new file mode 100644
index 0000000..d0792b6
--- /dev/null
+++ b/frontend/src/components/shell/AppShell.tsx
@@ -0,0 +1,61 @@
+"use client";
+
+import type { AuthSession } from "@/lib/auth/client";
+import { BranchSwitcher } from "./BranchSwitcher";
+import { WorkspaceNav } from "./nav";
+import { WorkspaceProvider } from "./workspace";
+
+export function AppShell({
+  session,
+  setSession,
+  accent,
+  setAccent,
+  children,
+}: {
+  session: AuthSession;
+  setSession: (session: AuthSession) => void;
+  accent: string;
+  setAccent: (accent: string) => void;
+  children: React.ReactNode;
+}) {
+  return (
+    <WorkspaceProvider value={{ session, setSession, accent, setAccent }}>
+      <div className="min-h-dvh lg:grid lg:grid-cols-[240px_minmax(0,1fr)]">
+        <aside className="hidden min-h-dvh flex-col bg-stall text-stall-ink lg:flex">
+          <div className="px-5 pb-4 pt-6">
+            <p className="text-xl font-semibold">Tindafy</p>
+            <p className="mt-1 text-xs text-stall-muted">Retail workspace · PHP</p>
+          </div>
+          <WorkspaceNav variant="side" accent={accent} />
+          <div className="px-5 py-4 text-xs leading-5 text-stall-muted">
+            <p className="font-medium text-stall-ink">{session.role}</p>
+            <p className="truncate">{session.email}</p>
+            {session.isDemo ? <p>Demo shop</p> : null}
+          </div>
+        </aside>
+        <div className="flex min-h-dvh min-w-0 flex-col pb-16 lg:pb-0">
+          <header className="border-b border-line bg-panel">
+            <div className="h-1" style={{ backgroundColor: accent }} />
+            <div className="flex items-start justify-between gap-3 px-4 py-3">
+              <div className="min-w-0">
+                <p className="text-lg font-semibold tracking-tight lg:sr-only">Tindafy</p>
+                <p className="truncate text-xs text-muted">{session.email}</p>
+              </div>
+              <p className="shrink-0 text-right text-xs leading-5">
+                <span className="block font-medium">{session.role}</span>
+                <span className="text-muted">{session.isDemo ? "Demo · PHP" : "PHP"}</span>
+              </p>
+            </div>
+            <div className="px-4 pb-3">
+              <BranchSwitcher />
+            </div>
+          </header>
+          <main id="workspace-main" className="min-w-0 flex-1 px-4 py-4">
+            {children}
+          </main>
+        </div>
+        <WorkspaceNav variant="bottom" accent={accent} />
+      </div>
+    </WorkspaceProvider>
+  );
+}
diff --git a/frontend/src/components/shell/BranchSwitcher.tsx b/frontend/src/components/shell/BranchSwitcher.tsx
new file mode 100644
index 0000000..971e4eb
--- /dev/null
+++ b/frontend/src/components/shell/BranchSwitcher.tsx
@@ -0,0 +1,72 @@
+"use client";
+
+import { useEffect, useState } from "react";
+import { errorMessage } from "@/lib/api/problem";
+import { selectBranch } from "@/lib/auth/client";
+import { loadBranches, type Branch } from "@/lib/org/client";
+import { useWorkspace } from "./workspace";
+
+export function BranchSwitcher() {
+  const { session, setSession } = useWorkspace();
+  const [branches, setBranches] = useState<Branch[] | null>(null);
+  const [error, setError] = useState<string | null>(null);
+  const [pending, setPending] = useState(false);
+
+  useEffect(() => {
+    let cancelled = false;
+    loadBranches()
+      .then((list) => {
+        if (!cancelled) setBranches(list);
+      })
+      .catch((caught: unknown) => {
+        if (!cancelled) setError(errorMessage(caught));
+      });
+    return () => {
+      cancelled = true;
+    };
+  }, []);
+
+  async function onChange(branchId: string) {
+    setPending(true);
+    setError(null);
+    try {
+      setSession(await selectBranch(branchId));
+    } catch (caught) {
+      setError(errorMessage(caught));
+    } finally {
+      setPending(false);
+    }
+  }
+
+  return (
+    <div>
+      <label htmlFor="branch" className="mb-1 block text-xs font-medium uppercase tracking-wide text-muted">
+        Branch
+      </label>
+      <select
+        id="branch"
+        className="h-10 w-full border border-line bg-panel px-2 text-sm"
+        value={session.branchId ?? ""}
+        disabled={pending || branches === null}
+        onChange={(event) => {
+          if (event.target.value) void onChange(event.target.value);
+        }}
+      >
+        <option value="" disabled>
+          {branches === null ? "Loading branches" : "Select a branch"}
+        </option>
+        {branches?.map((branch) => (
+          <option
+            key={branch.id}
+            value={branch.id}
+            disabled={!branch.isActive && branch.id !== session.branchId}
+          >
+            {branch.name} ({branch.code})
+            {branch.isActive ? "" : " inactive"}
+          </option>
+        ))}
+      </select>
+      {error ? <p className="mt-1 text-sm text-danger">{error}</p> : null}
+    </div>
+  );
+}
diff --git a/frontend/src/components/shell/WorkspaceGate.tsx b/frontend/src/components/shell/WorkspaceGate.tsx
new file mode 100644
index 0000000..3fe6e03
--- /dev/null
+++ b/frontend/src/components/shell/WorkspaceGate.tsx
@@ -0,0 +1,72 @@
+"use client";
+
+import { useEffect, useState } from "react";
+import { useRouter } from "next/navigation";
+import { errorMessage } from "@/lib/api/problem";
+import { loadSession, refreshSession, type AuthSession } from "@/lib/auth/client";
+import { loadOrgSettings } from "@/lib/org/client";
+import { safeAccent } from "@/lib/money";
+import { AppShell } from "./AppShell";
+
+export function WorkspaceGate({ children }: { children: React.ReactNode }) {
+  const router = useRouter();
+  const [session, setSession] = useState<AuthSession | null>(null);
+  const [accent, setAccent] = useState(safeAccent(null));
+  const [failure, setFailure] = useState<string | null>(null);
+
+  useEffect(() => {
+    let cancelled = false;
+
+    async function restore() {
+      try {
+        let current = await loadSession();
+        if (!current) current = await refreshSession();
+        if (cancelled) return;
+        if (!current) {
+          router.replace("/login");
+          return;
+        }
+        setSession(current);
+        try {
+          const settings = await loadOrgSettings();
+          if (!cancelled) setAccent(safeAccent(settings.accentColorHex));
+        } catch {
+          // The shell still works if branding cannot be loaded.
+        }
+      } catch (caught) {
+        if (!cancelled) setFailure(errorMessage(caught));
+      }
+    }
+
+    void restore();
+    return () => {
+      cancelled = true;
+    };
+  }, [router]);
+
+  if (failure) {
+    return (
+      <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center px-5">
+        <h1 className="text-2xl font-semibold">Tindafy</h1>
+        <p className="mt-3 text-sm leading-6 text-danger">{failure}</p>
+        <a href="/login" className="mt-6 text-sm font-medium underline">
+          Back to sign in
+        </a>
+      </main>
+    );
+  }
+
+  if (!session) {
+    return (
+      <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center px-5">
+        <p className="text-sm text-muted">Checking your session…</p>
+      </main>
+    );
+  }
+
+  return (
+    <AppShell session={session} setSession={setSession} accent={accent} setAccent={setAccent}>
+      {children}
+    </AppShell>
+  );
+}
diff --git a/frontend/src/components/shell/nav.tsx b/frontend/src/components/shell/nav.tsx
new file mode 100644
index 0000000..45d0ef7
--- /dev/null
+++ b/frontend/src/components/shell/nav.tsx
@@ -0,0 +1,126 @@
+"use client";
+
+import Link from "next/link";
+import { usePathname } from "next/navigation";
+
+export const workspaceNav = [
+  { href: "/app", label: "Dashboard" },
+  { href: "/app/pos", label: "POS" },
+  { href: "/app/stock", label: "Stock" },
+  { href: "/app/customers", label: "Customers" },
+  { href: "/app/more", label: "More" },
+] as const;
+
+export function isNavActive(pathname: string, href: string): boolean {
+  if (href === "/app") return pathname === "/app";
+  if (href === "/app/more") {
+    return pathname.startsWith("/app/more") || pathname.startsWith("/app/settings");
+  }
+  return pathname === href || pathname.startsWith(`${href}/`);
+}
+
+function NavIcon({ label }: { label: (typeof workspaceNav)[number]["label"] }) {
+  return (
+    <svg
+      viewBox="0 0 24 24"
+      aria-hidden="true"
+      className="h-5 w-5"
+      fill="none"
+      stroke="currentColor"
+      strokeWidth="1.75"
+      strokeLinecap="round"
+      strokeLinejoin="round"
+    >
+      {label === "Dashboard" ? <path d="M4 4h7v7H4zM13 4h7v5h-7zM13 11h7v9h-7zM4 13h7v7H4z" /> : null}
+      {label === "POS" ? (
+        <>
+          <rect x="4" y="3" width="16" height="12" />
+          <path d="M7 19h10M8 15v2M16 15v2M7 7h10" />
+        </>
+      ) : null}
+      {label === "Stock" ? (
+        <>
+          <path d="M4 8l8-4 8 4-8 4-8-4z" />
+          <path d="M4 12l8 4 8-4M4 16l8 4 8-4" />
+        </>
+      ) : null}
+      {label === "Customers" ? (
+        <>
+          <circle cx="12" cy="8" r="3" />
+          <path d="M5 19c1.4-3 3.8-4.5 7-4.5S17.6 16 19 19" />
+        </>
+      ) : null}
+      {label === "More" ? (
+        <>
+          <path d="M5 7h14M5 12h14M5 17h14" />
+        </>
+      ) : null}
+    </svg>
+  );
+}
+
+export function WorkspaceNav({
+  variant,
+  accent,
+}: {
+  variant: "bottom" | "side";
+  accent: string;
+}) {
+  const pathname = usePathname();
+
+  if (variant === "bottom") {
+    return (
+      <nav
+        aria-label="Workspace"
+        className="fixed inset-x-0 bottom-0 z-20 border-t border-line bg-panel lg:hidden"
+        style={{ paddingBottom: "env(safe-area-inset-bottom)" }}
+      >
+        <ul className="flex h-16">
+          {workspaceNav.map((item) => {
+            const active = isNavActive(pathname, item.href);
+            return (
+              <li key={item.href} className="min-w-0 flex-1">
+                <Link
+                  href={item.href}
+                  aria-current={active ? "page" : undefined}
+                  className={`relative flex h-full flex-col items-center justify-center gap-1 px-1 text-[11px] font-medium ${
+                    active ? "text-ink" : "text-muted"
+                  }`}
+                >
+                  <span
+                    className="absolute inset-x-2 top-0 h-0.5"
+                    style={{ backgroundColor: active ? accent : "transparent" }}
+                  />
+                  <NavIcon label={item.label} />
+                  {item.label}
+                </Link>
+              </li>
+            );
+          })}
+        </ul>
+      </nav>
+    );
+  }
+
+  return (
+    <nav aria-label="Workspace" className="flex flex-1 flex-col gap-1 px-3">
+      {workspaceNav.map((item) => {
+        const active = isNavActive(pathname, item.href);
+        return (
+          <Link
+            key={item.href}
+            href={item.href}
+            aria-current={active ? "page" : undefined}
+            className={`flex items-center gap-3 border-l-2 px-3 py-2.5 text-sm font-medium ${
+              active ? "text-white" : "border-transparent text-stall-muted"
+            }`}
+            style={active ? { borderColor: accent } : undefined}
+          >
+            <NavIcon label={item.label} />
+            {item.label}
+          </Link>
+        );
+      })}
+    </nav>
+  );
+}
diff --git a/frontend/src/components/shell/workspace.tsx b/frontend/src/components/shell/workspace.tsx
new file mode 100644
index 0000000..fe32df9
--- /dev/null
+++ b/frontend/src/components/shell/workspace.tsx
@@ -0,0 +1,31 @@
+"use client";
+
+import { createContext, useContext } from "react";
+import type { AuthSession } from "@/lib/auth/client";
+
+export type WorkspaceValue = {
+  session: AuthSession;
+  setSession: (session: AuthSession) => void;
+  accent: string;
+  setAccent: (accent: string) => void;
+};
+
+const WorkspaceContext = createContext<WorkspaceValue | null>(null);
+
+export function WorkspaceProvider({
+  value,
+  children,
+}: {
+  value: WorkspaceValue;
+  children: React.ReactNode;
+}) {
+  return <WorkspaceContext.Provider value={value}>{children}</WorkspaceContext.Provider>;
+}
+
+export function useWorkspace(): WorkspaceValue {
+  const value = useContext(WorkspaceContext);
+  if (!value) {
+    throw new Error("Workspace session is only available inside the app shell.");
+  }
+  return value;
+}
diff --git a/frontend/src/components/workspace/DashboardHome.tsx b/frontend/src/components/workspace/DashboardHome.tsx
new file mode 100644
index 0000000..a10dfb7
--- /dev/null
+++ b/frontend/src/components/workspace/DashboardHome.tsx
@@ -0,0 +1,32 @@
+"use client";
+
+import { formatMoney } from "@/lib/money";
+import { useWorkspace } from "@/components/shell/workspace";
+
+export function DashboardHome() {
+  const { session } = useWorkspace();
+
+  return (
+    <section className="border border-line bg-panel p-4">
+      <h1 className="text-2xl font-semibold tracking-tight">Dashboard</h1>
+      <p className="mt-2 text-sm leading-6 text-muted">
+        Today&apos;s counter is quiet until sales land. Amounts on this workspace are in Philippine
+        pesos.
+      </p>
+      <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-3">
+        <div className="border border-line px-3 py-2">
+          <dt className="text-xs uppercase tracking-wide text-muted">Role</dt>
+          <dd className="mt-1 font-medium">{session.role}</dd>
+        </div>
+        <div className="border border-line px-3 py-2">
+          <dt className="text-xs uppercase tracking-wide text-muted">Branch</dt>
+          <dd className="mt-1 font-medium">{session.branchId ? "Selected" : "Not selected"}</dd>
+        </div>
+        <div className="border border-line px-3 py-2">
+          <dt className="text-xs uppercase tracking-wide text-muted">Open sales</dt>
+          <dd className="mt-1 font-mono text-money">{formatMoney(0)}</dd>
+        </div>
+      </dl>
+    </section>
+  );
+}
diff --git a/frontend/src/components/workspace/MoreMenu.tsx b/frontend/src/components/workspace/MoreMenu.tsx
new file mode 100644
index 0000000..6bef980
--- /dev/null
+++ b/frontend/src/components/workspace/MoreMenu.tsx
@@ -0,0 +1,51 @@
+"use client";
+
+import Link from "next/link";
+import { useState } from "react";
+import { useRouter } from "next/navigation";
+import { errorMessage } from "@/lib/api/problem";
+import { logout } from "@/lib/auth/client";
+
+export function MoreMenu() {
+  const router = useRouter();
+  const [error, setError] = useState<string | null>(null);
+  const [pending, setPending] = useState(false);
+
+  async function onLogout() {
+    setPending(true);
+    setError(null);
+    try {
+      await logout();
+      router.replace("/login");
+    } catch (caught) {
+      setError(errorMessage(caught));
+      setPending(false);
+    }
+  }
+
+  return (
+    <section className="border border-line bg-panel p-4">
+      <h1 className="text-2xl font-semibold tracking-tight">More</h1>
+      <p className="mt-2 text-sm leading-6 text-muted">
+        Shop setup lives here. Purchasing, reports, and tasks arrive in later phases.
+      </p>
+      <div className="mt-4 flex flex-col gap-3">
+        <Link
+          href="/app/settings"
+          className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
+        >
+          Organization settings
+        </Link>
+        <button
+          type="button"
+          onClick={() => void onLogout()}
+          disabled={pending}
+          className="h-11 border border-line px-3 text-left text-sm font-medium disabled:opacity-60"
+        >
+          {pending ? "Signing out…" : "Sign out"}
+        </button>
+        {error ? <p className="text-sm text-danger">{error}</p> : null}
+      </div>
+    </section>
+  );
+}
diff --git a/frontend/src/components/workspace/Placeholder.tsx b/frontend/src/components/workspace/Placeholder.tsx
new file mode 100644
index 0000000..a78c1a8
--- /dev/null
+++ b/frontend/src/components/workspace/Placeholder.tsx
@@ -0,0 +1,14 @@
+export function Placeholder({
+  title,
+  body,
+}: {
+  title: string;
+  body: string;
+}) {
+  return (
+    <section className="border border-line bg-panel p-4">
+      <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
+      <p className="mt-2 max-w-prose text-sm leading-6 text-muted">{body}</p>
+    </section>
+  );
+}
diff --git a/frontend/src/lib/api/http.ts b/frontend/src/lib/api/http.ts
new file mode 100644
index 0000000..cf38ba4
--- /dev/null
+++ b/frontend/src/lib/api/http.ts
@@ -0,0 +1,25 @@
+export type FetchLike = (input: string, init?: RequestInit) => Promise<Response>;
+
+const acceptHeaders = { Accept: "application/json" };
+const jsonHeaders = {
+  Accept: "application/json",
+  "Content-Type": "application/json",
+};
+
+export function isRecord(value: unknown): value is Record<string, unknown> {
+  return typeof value === "object" && value !== null && !Array.isArray(value);
+}
+
+export function apiRequest(
+  fetchImpl: FetchLike | undefined,
+  path: string,
+  init: { method: "GET" | "POST" | "PUT"; body?: unknown },
+): Promise<Response> {
+  const hasBody = Object.prototype.hasOwnProperty.call(init, "body");
+  return (fetchImpl ?? fetch)(path, {
+    method: init.method,
+    credentials: "include",
+    headers: hasBody ? jsonHeaders : acceptHeaders,
+    body: hasBody ? JSON.stringify(init.body) : undefined,
+  });
+}
diff --git a/frontend/src/lib/api/problem.test.ts b/frontend/src/lib/api/problem.test.ts
new file mode 100644
index 0000000..90c7f2e
--- /dev/null
+++ b/frontend/src/lib/api/problem.test.ts
@@ -0,0 +1,99 @@
+import { describe, expect, it } from "vitest";
+import { parseProblemDetails, readProblem } from "./problem";
+
+describe("parseProblemDetails", () => {
+  it("parses an RFC 7807 body including code and field errors", () => {
+    const problem = parseProblemDetails({
+      type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
+      title: "Bad Request",
+      status: 400,
+      detail: "One or more validation errors occurred.",
+      instance: "/api/auth/login",
+      code: "validation_error",
+      errors: {
+        Email: ["Email is required."],
+        Password: ["Password is required."],
+      },
+    });
+
+    expect(problem).toEqual({
+      type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
+      title: "Bad Request",
+      status: 400,
+      detail: "One or more validation errors occurred.",
+      instance: "/api/auth/login",
+      code: "validation_error",
+      errors: {
+        email: ["Email is required."],
+        password: ["Password is required."],
+      },
+    });
+  });
+
+  it("keeps already-camelCase field names and drops malformed entries", () => {
+    const problem = parseProblemDetails({
+      title: "Bad Request",
+      status: 400,
+      errors: {
+        accentColorHex: ["Accent color must be in #RRGGBB format."],
+        taxPercent: "not-an-array",
+        address: [12, "Address is too long."],
+        empty: [],
+      },
+    });
+
+    expect(problem.errors).toEqual({
+      accentColorHex: ["Accent color must be in #RRGGBB format."],
+      address: ["Address is too long."],
+    });
+  });
+
+  it("falls back when the payload is not a problem object", () => {
+    expect(parseProblemDetails(null, 502)).toEqual({
+      title: "Request failed",
+      status: 502,
+    });
+    expect(parseProblemDetails("nope", 500).status).toBe(500);
+    expect(parseProblemDetails({ status: "400", title: "" }, 418)).toMatchObject({
+      title: "Request failed",
+      status: 418,
+    });
+  });
+});
+
+describe("readProblem", () => {
+  it("parses a JSON problem response", async () => {
+    const response = new Response(
+      JSON.stringify({
+        title: "Conflict",
+        status: 409,
+        detail: "Email is already registered.",
+        code: "auth.email_taken",
+      }),
+      { status: 409, headers: { "Content-Type": "application/problem+json" } },
+    );
+
+    await expect(readProblem(response)).resolves.toMatchObject({
+      title: "Conflict",
+      status: 409,
+      detail: "Email is already registered.",
+      code: "auth.email_taken",
+    });
+  });
+
+  it("uses response text when the body is not JSON", async () => {
+    const response = new Response("gateway timed out", { status: 504 });
+    const problem = await readProblem(response);
+    expect(problem.status).toBe(504);
+    expect(problem.detail).toBe("gateway timed out");
+    expect(problem.title).toBe("Request failed");
+  });
+
+  it("returns a status-only problem for an empty body", async () => {
+    const response = new Response(null, { status: 401 });
+    await expect(readProblem(response)).resolves.toEqual({
+      title: "Request failed",
+      status: 401,
+    });
+  });
+});
diff --git a/frontend/src/lib/api/problem.ts b/frontend/src/lib/api/problem.ts
new file mode 100644
index 0000000..4eb6481
--- /dev/null
+++ b/frontend/src/lib/api/problem.ts
@@ -0,0 +1,95 @@
+import { isRecord } from "./http";
+
+export type ProblemDetails = {
+  type?: string;
+  title: string;
+  status: number;
+  detail?: string;
+  instance?: string;
+  code?: string;
+  errors?: Record<string, string[]>;
+};
+
+const fallbackTitle = "Request failed";
+
+export class ApiProblemError extends Error {
+  readonly problem: ProblemDetails;
+
+  constructor(problem: ProblemDetails) {
+    super(problem.detail ?? problem.title);
+    this.name = "ApiProblemError";
+    this.problem = problem;
+  }
+}
+
+function camelCaseKey(key: string): string {
+  if (key.length === 0) return key;
+  return key.charAt(0).toLowerCase() + key.slice(1);
+}
+
+function normalizeErrors(value: unknown): Record<string, string[]> | undefined {
+  if (!isRecord(value)) return undefined;
+
+  const errors: Record<string, string[]> = {};
+  for (const [key, messages] of Object.entries(value)) {
+    if (!Array.isArray(messages)) continue;
+    const text = messages.filter(
+      (message): message is string => typeof message === "string" && message.length > 0,
+    );
+    if (text.length === 0) continue;
+    errors[camelCaseKey(key)] = text;
+  }
+
+  return Object.keys(errors).length > 0 ? errors : undefined;
+}
+
+export function parseProblemDetails(payload: unknown, fallbackStatus = 0): ProblemDetails {
+  if (!isRecord(payload)) {
+    return { title: fallbackTitle, status: fallbackStatus };
+  }
+
+  const status =
+    typeof payload.status === "number" && Number.isFinite(payload.status)
+      ? payload.status
+      : fallbackStatus;
+  const title =
+    typeof payload.title === "string" && payload.title.trim().length > 0
+      ? payload.title
+      : fallbackTitle;
+
+  const problem: ProblemDetails = { title, status };
+  if (typeof payload.type === "string") problem.type = payload.type;
+  if (typeof payload.detail === "string") problem.detail = payload.detail;
+  if (typeof payload.instance === "string") problem.instance = payload.instance;
+  if (typeof payload.code === "string") problem.code = payload.code;
+
+  const errors = normalizeErrors(payload.errors);
+  if (errors) problem.errors = errors;
+  return problem;
+}
+
+export function errorMessage(error: unknown): string {
+  if (error instanceof ApiProblemError) {
+    return error.problem.detail && error.problem.detail.length > 0
+      ? error.problem.detail
+      : error.problem.title;
+  }
+  return "Could not reach Tindafy. Check your connection and try again.";
+}
+
+export async function readProblem(response: Response): Promise<ProblemDetails> {
+  const text = (await response.text()).trim();
+  if (text.length === 0) {
+    return { title: fallbackTitle, status: response.status };
+  }
+
+  try {
+    return parseProblemDetails(JSON.parse(text) as unknown, response.status);
+  } catch {
+    return {
+      title: fallbackTitle,
+      status: response.status,
+      detail: text.slice(0, 500),
+    };
+  }
+}
diff --git a/frontend/src/lib/auth/client.test.ts b/frontend/src/lib/auth/client.test.ts
new file mode 100644
index 0000000..b69fd25
--- /dev/null
+++ b/frontend/src/lib/auth/client.test.ts
@@ -0,0 +1,190 @@
+import { describe, expect, it, vi } from "vitest";
+import { ApiProblemError } from "@/lib/api/problem";
+import {
+  fieldError,
+  loadSession,
+  login,
+  logout,
+  refreshSession,
+  registerOrg,
+  selectBranch,
+} from "./client";
+
+const session = {
+  userId: "6f1c0b4e-1c2d-4a3b-9f0e-111111111111",
+  organizationId: "7a2d1c5f-2d3e-4b4c-8a1f-222222222222",
+  email: "owner@shop.test",
+  role: "Owner",
+  isDemo: false,
+  branchId: null,
+};
+
+function jsonResponse(status: number, body: unknown) {
+  return new Response(JSON.stringify(body), {
+    status,
+    headers: { "Content-Type": "application/json" },
+  });
+}
+
+describe("loadSession", () => {
+  it("loads the current session from GET /api/auth/me", async () => {
+    const fetchImpl = vi.fn(async () => jsonResponse(200, session));
+
+    await expect(loadSession(fetchImpl)).resolves.toEqual(session);
+    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/me", {
+      method: "GET",
+      credentials: "include",
+      headers: { Accept: "application/json" },
+    });
+  });
+
+  it("returns null on 401 without throwing", async () => {
+    const fetchImpl = vi.fn(async () =>
+      jsonResponse(401, {
+        title: "Unauthorized",
+        status: 401,
+        detail: "Sign in required.",
+      }),
+    );
+
+    await expect(loadSession(fetchImpl)).resolves.toBeNull();
+  });
+
+  it("throws the parsed problem for other error statuses", async () => {
+    const fetchImpl = vi.fn(async () =>
+      jsonResponse(403, {
+        title: "Forbidden",
+        status: 403,
+        detail: "You cannot open this shop.",
+        code: "auth.forbidden",
+      }),
+    );
+
+    await expect(loadSession(fetchImpl)).rejects.toBeInstanceOf(ApiProblemError);
+    await expect(loadSession(fetchImpl)).rejects.toMatchObject({
+      problem: {
+        status: 403,
+        code: "auth.forbidden",
+        detail: "You cannot open this shop.",
+      },
+    });
+  });
+
+  it("rejects a 200 body that is not a session", async () => {
+    const fetchImpl = vi.fn(async () => jsonResponse(200, { email: "only-email" }));
+
+    await expect(loadSession(fetchImpl)).rejects.toMatchObject({
+      problem: { code: "invalid_session" },
+    });
+  });
+});
+
+describe("auth mutations", () => {
+  it("posts login credentials and returns the session", async () => {
+    const fetchImpl = vi.fn(async () => jsonResponse(200, session));
+
+    await expect(
+      login({ email: "owner@shop.test", password: "secret123" }, fetchImpl),
+    ).resolves.toEqual(session);
+
+    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/login", {
+      method: "POST",
+      credentials: "include",
+      headers: {
+        Accept: "application/json",
+        "Content-Type": "application/json",
+      },
+      body: JSON.stringify({ email: "owner@shop.test", password: "secret123" }),
+    });
+  });
+
+  it("surfaces field errors from a failed login", async () => {
+    const fetchImpl = vi.fn(async () =>
+      jsonResponse(400, {
+        title: "Bad Request",
+        status: 400,
+        detail: "One or more validation errors occurred.",
+        code: "validation_error",
+        errors: { Email: ["Email is required."] },
+      }),
+    );
+
+    try {
+      await login({ email: "", password: "" }, fetchImpl);
+      throw new Error("expected login to fail");
+    } catch (error) {
+      expect(error).toBeInstanceOf(ApiProblemError);
+      expect(fieldError((error as ApiProblemError).problem, "email")).toBe(
+        "Email is required.",
+      );
+    }
+  });
+
+  it("registers an organization and returns the session", async () => {
+    const created = { ...session, branchId: "8b3e2d60-3e4f-4c5d-9b20-333333333333" };
+    const fetchImpl = vi.fn(async () => jsonResponse(201, created));
+
+    await expect(
+      registerOrg(
+        {
+          organizationName: "Mercado Uno",
+          email: "owner@shop.test",
+          password: "secret123",
+        },
+        fetchImpl,
+      ),
+    ).resolves.toEqual(created);
+
+    expect(fetchImpl).toHaveBeenCalledWith(
+      "/api/auth/register-org",
+      expect.objectContaining({
+        method: "POST",
+        credentials: "include",
+        body: JSON.stringify({
+          organizationName: "Mercado Uno",
+          email: "owner@shop.test",
+          password: "secret123",
+        }),
+      }),
+    );
+  });
+
+  it("logs out with an empty POST and accepts 204", async () => {
+    const fetchImpl = vi.fn(async () => new Response(null, { status: 204 }));
+    await expect(logout(fetchImpl)).resolves.toBeUndefined();
+    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/logout", {
+      method: "POST",
+      credentials: "include",
+      headers: { Accept: "application/json" },
+    });
+  });
+
+  it("refreshes a session and treats 401 as signed out", async () => {
+    const fetchImpl = vi.fn(async () => jsonResponse(200, session));
+    await expect(refreshSession(fetchImpl)).resolves.toEqual(session);
+    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/refresh", {
+      method: "POST",
+      credentials: "include",
+      headers: { Accept: "application/json" },
+    });
+
+    const denied = vi.fn(async () => new Response(null, { status: 401 }));
+    await expect(refreshSession(denied)).resolves.toBeNull();
+  });
+
+  it("selects a branch and returns the updated session", async () => {
+    const switched = { ...session, branchId: "branch-1" };
+    const fetchImpl = vi.fn(async () => jsonResponse(200, switched));
+
+    await expect(selectBranch("branch-1", fetchImpl)).resolves.toEqual(switched);
+    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/select-branch", {
+      method: "POST",
+      credentials: "include",
+      headers: {
+        Accept: "application/json",
+        "Content-Type": "application/json",
+      },
+      body: JSON.stringify({ branchId: "branch-1" }),
+    });
+  });
+});
diff --git a/frontend/src/lib/auth/client.ts b/frontend/src/lib/auth/client.ts
new file mode 100644
index 0000000..b6b3264
--- /dev/null
+++ b/frontend/src/lib/auth/client.ts
@@ -0,0 +1,119 @@
+import { apiRequest, isRecord, type FetchLike } from "@/lib/api/http";
+import { ApiProblemError, readProblem, type ProblemDetails } from "@/lib/api/problem";
+
+export type { FetchLike };
+
+export type AuthSession = {
+  userId: string;
+  organizationId: string;
+  email: string;
+  role: string;
+  isDemo: boolean;
+  branchId: string | null;
+};
+
+function isId(value: unknown): value is string {
+  return typeof value === "string" && value.length > 0;
+}
+
+export function parseAuthSession(value: unknown): AuthSession | null {
+  if (!isRecord(value)) return null;
+  if (!isId(value.userId) || !isId(value.organizationId) || !isId(value.email) || !isId(value.role)) {
+    return null;
+  }
+  if (typeof value.isDemo !== "boolean") return null;
+  if (!(value.branchId === null || isId(value.branchId))) return null;
+
+  return {
+    userId: value.userId,
+    organizationId: value.organizationId,
+    email: value.email,
+    role: value.role,
+    isDemo: value.isDemo,
+    branchId: value.branchId,
+  };
+}
+
+function invalidSession(status: number): ApiProblemError {
+  return new ApiProblemError({
+    title: "Invalid session",
+    status,
+    detail: "The session response did not match the expected shape.",
+    code: "invalid_session",
+  });
+}
+
+async function readSession(response: Response): Promise<AuthSession> {
+  if (!response.ok) {
+    throw new ApiProblemError(await readProblem(response));
+  }
+
+  let payload: unknown;
+  try {
+    payload = await response.json();
+  } catch {
+    throw invalidSession(response.status);
+  }
+
+  const session = parseAuthSession(payload);
+  if (!session) throw invalidSession(response.status);
+  return session;
+}
+
+export async function loadSession(fetchImpl?: FetchLike): Promise<AuthSession | null> {
+  const response = await apiRequest(fetchImpl, "/api/auth/me", { method: "GET" });
+  if (response.status === 401) return null;
+  return readSession(response);
+}
+
+export async function refreshSession(fetchImpl?: FetchLike): Promise<AuthSession | null> {
+  const response = await apiRequest(fetchImpl, "/api/auth/refresh", { method: "POST" });
+  if (response.status === 401) return null;
+  return readSession(response);
+}
+
+export async function login(
+  input: { email: string; password: string },
+  fetchImpl?: FetchLike,
+): Promise<AuthSession> {
+  const response = await apiRequest(fetchImpl, "/api/auth/login", {
+    method: "POST",
+    body: input,
+  });
+  return readSession(response);
+}
+
+export async function registerOrg(
+  input: { organizationName: string; email: string; password: string },
+  fetchImpl?: FetchLike,
+): Promise<AuthSession> {
+  const response = await apiRequest(fetchImpl, "/api/auth/register-org", {
+    method: "POST",
+    body: input,
+  });
+  return readSession(response);
+}
+
+export async function logout(fetchImpl?: FetchLike): Promise<void> {
+  const response = await apiRequest(fetchImpl, "/api/auth/logout", { method: "POST" });
+  if (!response.ok) {
+    throw new ApiProblemError(await readProblem(response));
+  }
+}
+
+export async function selectBranch(
+  branchId: string,
+  fetchImpl?: FetchLike,
+): Promise<AuthSession> {
+  const response = await apiRequest(fetchImpl, "/api/auth/select-branch", {
+    method: "POST",
+    body: { branchId },
+  });
+  return readSession(response);
+}
+
+export function fieldError(problem: ProblemDetails | null, field: string): string | undefined {
+  if (!problem?.errors) return undefined;
+  const key = field.length === 0 ? field : field.charAt(0).toLowerCase() + field.slice(1);
+  return problem.errors[key]?.[0] ?? problem.errors[field]?.[0];
+}
diff --git a/frontend/src/lib/money.ts b/frontend/src/lib/money.ts
new file mode 100644
index 0000000..5030680
--- /dev/null
+++ b/frontend/src/lib/money.ts
@@ -0,0 +1,17 @@
+export function formatMoney(amount: number, currencyCode = "PHP"): string {
+  const currency = /^[A-Za-z]{3}$/.test(currencyCode) ? currencyCode.toUpperCase() : "PHP";
+  try {
+    return new Intl.NumberFormat("en-PH", {
+      style: "currency",
+      currency,
+    }).format(amount);
+  } catch {
+    return `PHP ${amount.toFixed(2)}`;
+  }
+}
+
+export const ACCENT_FALLBACK = "#1B6B43";
+
+export function safeAccent(value: string | null | undefined): string {
+  return value && /^#[0-9A-Fa-f]{6}$/.test(value) ? value : ACCENT_FALLBACK;
+}
diff --git a/frontend/src/lib/org/client.test.ts b/frontend/src/lib/org/client.test.ts
new file mode 100644
index 0000000..02abf89
--- /dev/null
+++ b/frontend/src/lib/org/client.test.ts
@@ -0,0 +1,103 @@
+import { describe, expect, it, vi } from "vitest";
+import { loadBranches, loadOrgSettings, parseBranches, parseOrgSettings, saveOrgSettings } from "./client";
+
+const settings = {
+  name: "Mercado Uno",
+  address: "123 Rizal St, Quezon City",
+  taxId: "123-456-789-000",
+  accentColorHex: "#1B6B43",
+  currencyCode: "PHP",
+  taxLabel: "VAT",
+  taxPercent: 12,
+  receiptHeader: "Salamat!",
+  receiptFooter: "Balik kayo.",
+  lowStockDefaultThreshold: 5,
+  expiryWarnWithinDays: 30,
+  loyaltyEnabled: true,
+  allowCashierSameDayVoid: false,
+  isDemo: false,
+};
+
+function jsonResponse(status: number, body: unknown) {
+  return new Response(JSON.stringify(body), {
+    status,
+    headers: { "Content-Type": "application/json" },
+  });
+}
+
+describe("parseOrgSettings", () => {
+  it("accepts the organization settings contract", () => {
+    expect(parseOrgSettings({ ...settings, address: null, taxId: null })).toEqual({
+      ...settings,
+      address: null,
+      taxId: null,
+    });
+  });
+
+  it("rejects a payload missing required fields", () => {
+    expect(parseOrgSettings({ name: "Only a name" })).toBeNull();
+    expect(parseOrgSettings({ ...settings, taxPercent: "12" })).toBeNull();
+  });
+});
+
+describe("parseBranches", () => {
+  it("parses a branch list", () => {
+    expect(
+      parseBranches([
+        { id: "b1", name: "Main", code: "MAIN", isActive: true },
+        { id: "b2", name: "Cubao", code: "CUBAO", isActive: false },
+      ]),
+    ).toEqual([
+      { id: "b1", name: "Main", code: "MAIN", isActive: true },
+      { id: "b2", name: "Cubao", code: "CUBAO", isActive: false },
+    ]);
+  });
+
+  it("rejects a list containing an invalid branch", () => {
+    expect(parseBranches([{ id: "b1", name: "Main" }])).toBeNull();
+    expect(parseBranches({ id: "b1" })).toBeNull();
+  });
+});
+
+describe("org requests", () => {
+  it("loads settings with credentials", async () => {
+    const fetchImpl = vi.fn(async () => jsonResponse(200, settings));
+    await expect(loadOrgSettings(fetchImpl)).resolves.toEqual(settings);
+    expect(fetchImpl).toHaveBeenCalledWith("/api/org/settings", {
+      method: "GET",
+      credentials: "include",
+      headers: { Accept: "application/json" },
+    });
+  });
+
+  it("saves a partial settings update", async () => {
+    const fetchImpl = vi.fn(async () =>
+      jsonResponse(200, { ...settings, accentColorHex: "#0E4D8A" }),
+    );
+    const update = { accentColorHex: "#0E4D8A", name: null };
+
+    await expect(saveOrgSettings(update, fetchImpl)).resolves.toMatchObject({
+      accentColorHex: "#0E4D8A",
+    });
+    expect(fetchImpl).toHaveBeenCalledWith("/api/org/settings", {
+      method: "PUT",
+      credentials: "include",
+      headers: {
+        Accept: "application/json",
+        "Content-Type": "application/json",
+      },
+      body: JSON.stringify(update),
+    });
+  });
+
+  it("loads branches", async () => {
+    const branches = [{ id: "b1", name: "Main", code: "MAIN", isActive: true }];
+    const fetchImpl = vi.fn(async () => jsonResponse(200, branches));
+    await expect(loadBranches(fetchImpl)).resolves.toEqual(branches);
+    expect(fetchImpl).toHaveBeenCalledWith("/api/org/branches", {
+      method: "GET",
+      credentials: "include",
+      headers: { Accept: "application/json" },
+    });
+  });
+});
diff --git a/frontend/src/lib/org/client.ts b/frontend/src/lib/org/client.ts
new file mode 100644
index 0000000..a161474
--- /dev/null
+++ b/frontend/src/lib/org/client.ts
@@ -0,0 +1,173 @@
+import { apiRequest, isRecord, type FetchLike } from "@/lib/api/http";
+import { ApiProblemError, readProblem } from "@/lib/api/problem";
+
+export type OrgSettings = {
+  name: string;
+  address: string | null;
+  taxId: string | null;
+  accentColorHex: string;
+  currencyCode: string;
+  taxLabel: string;
+  taxPercent: number;
+  receiptHeader: string | null;
+  receiptFooter: string | null;
+  lowStockDefaultThreshold: number;
+  expiryWarnWithinDays: number;
+  loyaltyEnabled: boolean;
+  allowCashierSameDayVoid: boolean;
+  isDemo: boolean;
+};
+
+export type OrgSettingsUpdate = {
+  name?: string | null;
+  address?: string | null;
+  taxId?: string | null;
+  accentColorHex?: string | null;
+  currencyCode?: string | null;
+  taxLabel?: string | null;
+  taxPercent?: number | null;
+  receiptHeader?: string | null;
+  receiptFooter?: string | null;
+  lowStockDefaultThreshold?: number | null;
+  expiryWarnWithinDays?: number | null;
+  loyaltyEnabled?: boolean | null;
+  allowCashierSameDayVoid?: boolean | null;
+};
+
+export type Branch = {
+  id: string;
+  name: string;
+  code: string;
+  isActive: boolean;
+};
+
+function isText(value: unknown): value is string {
+  return typeof value === "string" && value.length > 0;
+}
+
+function nullableText(value: unknown): string | null | undefined {
+  if (value === null) return null;
+  if (typeof value === "string") return value;
+  return undefined;
+}
+
+export function parseOrgSettings(value: unknown): OrgSettings | null {
+  if (!isRecord(value)) return null;
+
+  const address = nullableText(value.address);
+  const taxId = nullableText(value.taxId);
+  const receiptHeader = nullableText(value.receiptHeader);
+  const receiptFooter = nullableText(value.receiptFooter);
+
+  if (
+    !isText(value.name) ||
+    address === undefined ||
+    taxId === undefined ||
+    !isText(value.accentColorHex) ||
+    !isText(value.currencyCode) ||
+    !isText(value.taxLabel) ||
+    typeof value.taxPercent !== "number" ||
+    !Number.isFinite(value.taxPercent) ||
+    receiptHeader === undefined ||
+    receiptFooter === undefined ||
+    typeof value.lowStockDefaultThreshold !== "number" ||
+    !Number.isInteger(value.lowStockDefaultThreshold) ||
+    typeof value.expiryWarnWithinDays !== "number" ||
+    !Number.isInteger(value.expiryWarnWithinDays) ||
+    typeof value.loyaltyEnabled !== "boolean" ||
+    typeof value.allowCashierSameDayVoid !== "boolean" ||
+    typeof value.isDemo !== "boolean"
+  ) {
+    return null;
+  }
+
+  return {
+    name: value.name,
+    address,
+    taxId,
+    accentColorHex: value.accentColorHex,
+    currencyCode: value.currencyCode,
+    taxLabel: value.taxLabel,
+    taxPercent: value.taxPercent,
+    receiptHeader,
+    receiptFooter,
+    lowStockDefaultThreshold: value.lowStockDefaultThreshold,
+    expiryWarnWithinDays: value.expiryWarnWithinDays,
+    loyaltyEnabled: value.loyaltyEnabled,
+    allowCashierSameDayVoid: value.allowCashierSameDayVoid,
+    isDemo: value.isDemo,
+  };
+}
+
+function parseBranch(value: unknown): Branch | null {
+  if (!isRecord(value)) return null;
+  if (!isText(value.id) || !isText(value.name) || !isText(value.code)) return null;
+  if (typeof value.isActive !== "boolean") return null;
+  return { id: value.id, name: value.name, code: value.code, isActive: value.isActive };
+}
+
+export function parseBranches(value: unknown): Branch[] | null {
+  if (!Array.isArray(value)) return null;
+  const branches: Branch[] = [];
+  for (const item of value) {
+    const branch = parseBranch(item);
+    if (!branch) return null;
+    branches.push(branch);
+  }
+  return branches;
+}
+
+async function readJson(response: Response): Promise<unknown> {
+  if (!response.ok) {
+    throw new ApiProblemError(await readProblem(response));
+  }
+  return response.json() as Promise<unknown>;
+}
+
+export async function loadOrgSettings(fetchImpl?: FetchLike): Promise<OrgSettings> {
+  const response = await apiRequest(fetchImpl, "/api/org/settings", { method: "GET" });
+  const settings = parseOrgSettings(await readJson(response));
+  if (!settings) {
+    throw new ApiProblemError({
+      title: "Invalid settings",
+      status: response.status,
+      detail: "Organization settings did not match the expected shape.",
+      code: "invalid_org_settings",
+    });
+  }
+  return settings;
+}
+
+export async function saveOrgSettings(
+  update: OrgSettingsUpdate,
+  fetchImpl?: FetchLike,
+): Promise<OrgSettings> {
+  const response = await apiRequest(fetchImpl, "/api/org/settings", {
+    method: "PUT",
+    body: update,
+  });
+  const settings = parseOrgSettings(await readJson(response));
+  if (!settings) {
+    throw new ApiProblemError({
+      title: "Invalid settings",
+      status: response.status,
+      detail: "Organization settings did not match the expected shape.",
+      code: "invalid_org_settings",
+    });
+  }
+  return settings;
+}
+
+export async function loadBranches(fetchImpl?: FetchLike): Promise<Branch[]> {
+  const response = await apiRequest(fetchImpl, "/api/org/branches", { method: "GET" });
+  const branches = parseBranches(await readJson(response));
+  if (!branches) {
+    throw new ApiProblemError({
+      title: "Invalid branches",
+      status: response.status,
+      detail: "The branch list did not match the expected shape.",
+      code: "invalid_branches",
+    });
+  }
+  return branches;
+}
diff --git a/frontend/src/proxy.ts b/frontend/src/proxy.ts
new file mode 100644
index 0000000..1d33d8e
--- /dev/null
+++ b/frontend/src/proxy.ts
@@ -0,0 +1,29 @@
+import { NextResponse, type NextRequest } from "next/server";
+
+const accessCookie = "tindafy_access";
+const refreshCookie = "tindafy_refresh";
+
+function hasCookie(request: NextRequest, name: string): boolean {
+  const value = request.cookies.get(name)?.value;
+  return typeof value === "string" && value.length > 0;
+}
+
+export function proxy(request: NextRequest) {
+  const { pathname } = request.nextUrl;
+  const inWorkspace = pathname === "/app" || pathname.startsWith("/app/");
+  const signedIn = hasCookie(request, accessCookie) || hasCookie(request, refreshCookie);
+
+  if (inWorkspace && !signedIn) {
+    const url = request.nextUrl.clone();
+    url.pathname = "/login";
+    url.search = "";
+    url.searchParams.set("next", pathname);
+    return NextResponse.redirect(url);
+  }
+
+  return NextResponse.next();
+}
+
+export const config = {
+  matcher: ["/app", "/app/:path*"],
+};
diff --git a/frontend/tsconfig.json b/frontend/tsconfig.json
new file mode 100644
index 0000000..cf9c65d
--- /dev/null
+++ b/frontend/tsconfig.json
@@ -0,0 +1,34 @@
+{
+  "compilerOptions": {
+    "target": "ES2017",
+    "lib": ["dom", "dom.iterable", "esnext"],
+    "allowJs": true,
+    "skipLibCheck": true,
+    "strict": true,
+    "noEmit": true,
+    "esModuleInterop": true,
+    "module": "esnext",
+    "moduleResolution": "bundler",
+    "resolveJsonModule": true,
+    "isolatedModules": true,
+    "jsx": "react-jsx",
+    "incremental": true,
+    "plugins": [
+      {
+        "name": "next"
+      }
+    ],
+    "paths": {
+      "@/*": ["./src/*"]
+    }
+  },
+  "include": [
+    "next-env.d.ts",
+    "**/*.ts",
+    "**/*.tsx",
+    ".next/types/**/*.ts",
+    ".next/dev/types/**/*.ts",
+    "**/*.mts"
+  ],
+  "exclude": ["node_modules"]
+}
diff --git a/frontend/vercel.json b/frontend/vercel.json
new file mode 100644
index 0000000..1fcac5e
--- /dev/null
+++ b/frontend/vercel.json
@@ -0,0 +1,8 @@
+{
+  "rewrites": [
+    {
+      "source": "/api/:path*",
+      "destination": "https://tindafy-api.example.com/api/:path*"
+    }
+  ]
+}
diff --git a/frontend/vitest.config.mts b/frontend/vitest.config.mts
new file mode 100644
index 0000000..d9b123d
--- /dev/null
+++ b/frontend/vitest.config.mts
@@ -0,0 +1,17 @@
+import path from "node:path";
+import { fileURLToPath } from "node:url";
+import { defineConfig } from "vitest/config";
+
+const root = path.dirname(fileURLToPath(import.meta.url));
+
+export default defineConfig({
+  test: {
+    environment: "node",
+    include: ["src/**/*.test.ts"],
+  },
+  resolve: {
+    alias: {
+      "@": path.resolve(root, "./src"),
+    },
+  },
+});

