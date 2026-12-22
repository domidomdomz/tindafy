import { siteUrl } from "./seo";

/** Homepage JSON-LD graph: SoftwareApplication + Organization for agent identity. */
export function homeJsonLdGraph(): Record<string, unknown> {
  const url = siteUrl();
  return {
    "@context": "https://schema.org",
    "@graph": [softwareApplicationNode(url), organizationNode(url)],
  };
}

/** @deprecated Prefer homeJsonLdGraph — kept for focused unit assertions. */
export function homeSoftwareApplicationJsonLd(): Record<string, unknown> {
  return softwareApplicationNode(siteUrl());
}

function softwareApplicationNode(url: string): Record<string, unknown> {
  return {
    "@type": "SoftwareApplication",
    "@id": `${url}/#app`,
    name: "Tindafy",
    alternateName: ["Tindafy retail POS", "Tindafy Philippine retail POS"],
    applicationCategory: "BusinessApplication",
    operatingSystem: "Web",
    url,
    description:
      "Tindafy is a mobile-first Philippine retail POS, multi-branch inventory, and retail CRM for small shops. Sell in PHP with online and offline checkout, lots/FEFO stock, suppliers and purchase orders, customers and loyalty, and operational receipts.",
    keywords: [
      "Tindafy",
      "Philippine retail POS",
      "multi-branch inventory",
      "Tindafy Philippine retail POS",
      "Tindafy multi branch inventory",
      "offline checkout",
      "retail CRM",
      "PHP POS",
      "Tindafy API",
    ],
    knowsAbout: [
      "Philippine retail POS",
      "multi-branch inventory",
      "offline checkout sync",
      "retail CRM",
      "Tindafy API",
    ],
    offers: {
      "@type": "Offer",
      name: "Tindafy public demo",
      price: "0",
      priceCurrency: "PHP",
      description: "Public demo and free-tier trial hosting for Philippine retail POS",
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
      name: "Tindafy API documentation",
      url: `${url}/developers`,
    },
    sameAs: ["https://github.com/domidomdomz/tindafy"],
    provider: { "@id": `${url}/#organization` },
  };
}

function organizationNode(url: string): Record<string, unknown> {
  return {
    "@type": "Organization",
    "@id": `${url}/#organization`,
    name: "Tindafy",
    url,
    email: "hello@tindafy.app",
    description:
      "Tindafy builds operational Philippine retail POS, multi-branch inventory, and retail CRM software for small shops.",
    logo: `${url}/icons/tindafy-192.png`,
    sameAs: ["https://github.com/domidomdomz/tindafy"],
    contactPoint: [
      {
        "@type": "ContactPoint",
        contactType: "customer support",
        email: "hello@tindafy.app",
        url: `${url}/contact`,
        availableLanguage: ["en", "fil"],
      },
    ],
    address: {
      "@type": "PostalAddress",
      addressCountry: "PH",
      addressRegion: "Metro Manila",
      addressLocality: "Manila",
    },
    knowsAbout: ["Philippine retail POS", "multi-branch inventory", "Tindafy API"],
  };
}
