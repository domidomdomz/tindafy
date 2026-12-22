import type { Metadata, Viewport } from "next";
import { IBM_Plex_Mono, Schibsted_Grotesk } from "next/font/google";
import { ColdStartBannerHost } from "@/components/shell/ColdStartBanner";
import { siteUrl } from "@/lib/public/seo";
import "./globals.css";

const sans = Schibsted_Grotesk({
  subsets: ["latin"],
  variable: "--font-schibsted",
  display: "swap",
});

const mono = IBM_Plex_Mono({
  subsets: ["latin"],
  weight: ["400", "500"],
  variable: "--font-plex-mono",
  display: "swap",
});

export const metadata: Metadata = {
  metadataBase: new URL(siteUrl()),
  title: {
    default: "Tindafy",
    template: "%s · Tindafy",
  },
  description:
    "Mobile-first retail workspace for Philippine shops. Sales, stock, and customers priced in PHP.",
  manifest: "/manifest.webmanifest",
  applicationName: "Tindafy",
  appleWebApp: {
    capable: true,
    title: "Tindafy",
    statusBarStyle: "default",
  },
};

export const viewport: Viewport = {
  themeColor: "#1f2a24",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="en" className={`${sans.variable} ${mono.variable} h-full`}>
      <body className="min-h-full bg-paper font-sans text-ink antialiased">
        <ColdStartBannerHost>{children}</ColdStartBannerHost>
      </body>
    </html>
  );
}
