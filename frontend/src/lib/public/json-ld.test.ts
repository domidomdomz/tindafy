import { describe, expect, it } from "vitest";
import { homeJsonLdGraph, homeSoftwareApplicationJsonLd } from "./json-ld";

describe("homeSoftwareApplicationJsonLd", () => {
  it("describes Tindafy as a SoftwareApplication with product terms and API help", () => {
    const ld = homeSoftwareApplicationJsonLd();
    expect(ld["@type"]).toBe("SoftwareApplication");
    expect(ld.name).toBe("Tindafy");
    expect(JSON.stringify(ld.keywords)).toMatch(/Philippine retail POS/);
    expect(JSON.stringify(ld.keywords)).toMatch(/Tindafy API/);
    expect(JSON.stringify(ld.knowsAbout)).toMatch(/multi-branch inventory/);
    expect(ld.sameAs).toEqual(["https://github.com/domidomdomz/tindafy"]);
    const help = ld.softwareHelp as Record<string, unknown>;
    expect(help.name).toBe("Tindafy API documentation");
    expect(String(help.url)).toMatch(/\/developers$/);
  });
});

describe("homeJsonLdGraph", () => {
  it("includes Organization contact and address for trust checks", () => {
    const graph = homeJsonLdGraph();
    expect(graph["@graph"]).toEqual(expect.any(Array));
    const nodes = graph["@graph"] as Array<Record<string, unknown>>;
    const org = nodes.find((node) => node["@type"] === "Organization");
    expect(org).toBeTruthy();
    expect(org?.email).toBeUndefined();
    expect(org?.contactPoint).toEqual(
      expect.arrayContaining([
        expect.objectContaining({
          url: expect.stringMatching(/\/contact$/),
          contactType: "customer support",
        }),
      ]),
    );
    expect(org?.address).toEqual(
      expect.objectContaining({
        "@type": "PostalAddress",
        addressCountry: "PH",
      }),
    );
  });
});
