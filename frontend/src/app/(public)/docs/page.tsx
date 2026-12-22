import DevelopersPage from "../developers/page";
import { publicPageMetadata } from "@/lib/public/seo";

export const metadata = publicPageMetadata({
  title: "Tindafy API documentation",
  description:
    "Tindafy API documentation: OpenAPI 3.1, llms.txt, RFC 9727 API catalog, ProblemDetails JSON errors, and agent discovery for the Philippine retail POS trial.",
  path: "/docs",
});

/** Search-friendly docs URL that serves the official Tindafy API portal. */
export default DevelopersPage;
