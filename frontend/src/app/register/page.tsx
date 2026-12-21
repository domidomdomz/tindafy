import type { Metadata } from "next";
import { AuthFrame } from "@/components/auth/AuthFrame";
import { RegisterForm } from "@/components/auth/RegisterForm";

export const metadata: Metadata = {
  title: "Register",
};

export default function RegisterPage() {
  return (
    <AuthFrame
      title="Register your shop"
      lede="Creates the organization, a Main branch, and your Owner login. Default currency is PHP."
      alternateHref="/login"
      alternateLabel="Already have a shop? Sign in"
    >
      <RegisterForm />
    </AuthFrame>
  );
}
