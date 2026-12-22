import { describe, expect, it } from "vitest";
import { homeSoftwareApplicationJsonLd } from "./json-ld";

describe("homeSoftwareApplicationJsonLd", () => {
  it("describes Tindafy as a SoftwareApplication with product terms and API help", () => {
    const ld = homeSoftwareApplicationJsonLd();
    expect(ld["@type"]).toBe("SoftwareApplication");
    expect(ld.name).toBe("Tindafy");
    expect(JSON.stringify(ld.keywords)).toMatch(/Philippine retail POS/);
    expect(JSON.stringify(ld.keywords)).toMatch(/Tindafy API/);
    expect(ld.sameAs).toEqual(["https://github.com/domidomdomz/tindafy"]);
    const help = ld.softwareHelp as Record<string, unknown>;
    expect(help.name).toBe("Tindafy API");
    expect(String(help.url)).toMatch(/\/developers$/);
  });
});
