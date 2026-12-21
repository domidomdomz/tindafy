import type { Metadata } from "next";
import { Suspense } from "react";
import { AuthFrame } from "@/components/auth/AuthFrame";
import { LoginForm } from "@/components/auth/LoginForm";

export const metadata: Metadata = {
  title: "Sign in",
};

export default function LoginPage() {
  return (
    <AuthFrame
      title="Sign in"
      lede="Open your shop workspace. Prices and receipts stay in PHP unless the owner changes the currency."
      alternateHref="/register"
      alternateLabel="Register a new shop"
    >
      <Suspense fallback={<p className="text-sm text-muted">Loading sign in…</p>}>
        <LoginForm />
      </Suspense>
    </AuthFrame>
  );
}
