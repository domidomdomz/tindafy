import type { MetadataRoute } from "next";
import { siteUrl } from "@/lib/public/seo";

const paths = [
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
] as const;

export default function sitemap(): MetadataRoute.Sitemap {
  const base = siteUrl();
  return paths.map((path) => ({
    url: path === "/" ? `${base}/` : `${base}${path}`,
    changeFrequency: "weekly",
    priority: path === "/" ? 1 : 0.7,
  }));
}
