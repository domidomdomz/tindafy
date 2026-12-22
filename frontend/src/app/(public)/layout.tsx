import type { Metadata } from "next";

export const metadata: Metadata = {
  other: {
    "is-agentic-site-type": "app",
  },
};

export default function PublicLayout({ children }: { children: React.ReactNode }) {
  return children;
}
