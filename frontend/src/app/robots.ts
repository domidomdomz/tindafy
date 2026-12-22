import type { MetadataRoute } from "next";
import { siteUrl } from "@/lib/public/seo";

export default function robots(): MetadataRoute.Robots {
  const base = siteUrl();
  return {
    rules: [
      {
        userAgent: "*",
        // The anonymous API stays open to agents; longer Allow rules win over the /api/ Disallow.
        allow: ["/", "/api/v1", "/api/health"],
        disallow: ["/app/", "/api/"],
      },
    ],
    sitemap: `${base}/sitemap.xml`,
    host: base,
  };
}
