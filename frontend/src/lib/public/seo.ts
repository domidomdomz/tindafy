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
  const documentTitle = isHome
    ? { absolute: "Tindafy Philippine retail POS · Tindafy multi branch inventory" }
    : title;
  const socialTitle = isHome
    ? "Tindafy Philippine retail POS · Tindafy multi branch inventory"
    : `${title} · Tindafy`;

  return {
    title: documentTitle,
    description,
    keywords: isHome
      ? [
          "Tindafy",
          "Philippine retail POS",
          "multi-branch inventory",
          "offline checkout",
          "retail CRM",
          "Tindafy API",
          "PHP POS",
        ]
      : undefined,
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
      images: [
        {
          url: "/opengraph-image",
          width: 1200,
          height: 630,
          alt: "Tindafy — Philippine retail POS & inventory",
        },
      ],
    },
    twitter: {
      card: "summary_large_image",
      title: socialTitle,
      description,
      images: ["/opengraph-image"],
    },
  };
}
