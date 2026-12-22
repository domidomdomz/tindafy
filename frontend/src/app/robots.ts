import type { MetadataRoute } from "next";
import { siteUrl } from "@/lib/public/seo";

export default function robots(): MetadataRoute.Robots {
  const base = siteUrl();
  return {
    rules: [
      {
        userAgent: "*",
        allow: [
          "/",
          "/features",
          "/demo",
          "/developers",
          "/docs",
          "/cli",
          "/mcp",
          "/contact",
          "/about",
          "/privacy",
        ],
        disallow: ["/app/", "/api/"],
      },
    ],
    sitemap: `${base}/sitemap.xml`,
    host: base,
  };
}
