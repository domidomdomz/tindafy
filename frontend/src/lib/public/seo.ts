import type { Metadata } from "next";

const DEFAULT_SITE_URL = "http://localhost:3000";

export function siteUrl(): string {
  const raw = process.env.NEXT_PUBLIC_SITE_URL?.trim();
  if (!raw) return DEFAULT_SITE_URL;
  return raw.replace(/\/$/, "");
}

export function publicPageMetadata({
  title,
  description,
  path,
}: {
  title: string;
  description: string;
  path: string;
}): Metadata {
  const canonicalPath = path === "/" ? "/" : path.startsWith("/") ? path : `/${path}`;
  const url = `${siteUrl()}${canonicalPath === "/" ? "" : canonicalPath}`;
  const isHome = canonicalPath === "/";
  const documentTitle = isHome ? { absolute: "Tindafy" } : title;
  const socialTitle = isHome ? "Tindafy" : `${title} · Tindafy`;

  return {
    title: documentTitle,
    description,
    alternates: {
      canonical: canonicalPath,
    },
    openGraph: {
      title: socialTitle,
      description,
      url,
      siteName: "Tindafy",
      locale: "en_PH",
      type: "website",
    },
    twitter: {
      card: "summary",
      title: socialTitle,
      description,
    },
  };
}
