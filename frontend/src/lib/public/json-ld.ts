import { siteUrl } from "./seo";

/** Homepage SoftwareApplication JSON-LD for agent / search identity parsing. */
export function homeSoftwareApplicationJsonLd(): Record<string, unknown> {
  const url = siteUrl();
  return {
    "@context": "https://schema.org",
    "@type": "SoftwareApplication",
    name: "Tindafy",
    alternateName: "Tindafy retail POS",
    applicationCategory: "BusinessApplication",
    operatingSystem: "Web",
    url,
    description:
      "Tindafy is a mobile-first Philippine retail POS, multi-branch inventory, and retail CRM for small shops. Sell in PHP with online and offline checkout, lots/FEFO stock, suppliers and purchase orders, customers and loyalty, and operational receipts.",
    keywords: [
      "Tindafy",
      "Philippine retail POS",
      "multi-branch inventory",
      "offline checkout",
      "retail CRM",
      "PHP POS",
      "Tindafy API",
    ],
    offers: {
      "@type": "Offer",
      price: "0",
      priceCurrency: "PHP",
      description: "Public demo and free-tier trial hosting",
      url: `${url}/demo`,
    },
    featureList: [
      "Point of sale with operational receipts in PHP",
      "Multi-branch inventory with lots and FEFO",
      "Offline checkout sync",
      "Suppliers and purchase orders",
      "Retail CRM customers, loyalty, and tasks",
      "OpenAPI 3.1 HTTP API",
    ],
    softwareHelp: {
      "@type": "WebPage",
      name: "Tindafy API",
      url: `${url}/developers`,
    },
    sameAs: ["https://github.com/domidomdomz/tindafy"],
  };
}
