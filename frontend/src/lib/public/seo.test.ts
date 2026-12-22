import { describe, expect, it } from "vitest";
import { publicPageMetadata, siteUrl } from "./seo";

describe("publicPageMetadata", () => {
  it("uses an absolute title on the home page", () => {
    const metadata = publicPageMetadata({
      title: "Tindafy",
      description: "Retail POS for Philippine shops.",
      path: "/",
    });

    expect(metadata.title).toEqual({
      absolute: "Tindafy Philippine retail POS · Tindafy multi branch inventory",
    });
    expect(metadata.alternates?.canonical).toBe("/");
    expect(metadata.openGraph?.title).toBe(
      "Tindafy Philippine retail POS · Tindafy multi branch inventory",
    );
    expect(metadata.keywords).toEqual(
      expect.arrayContaining(["Tindafy", "Philippine retail POS", "Tindafy API"]),
    );
    expect(metadata.openGraph).toEqual(
      expect.objectContaining({
        type: "website",
        images: expect.arrayContaining([
          expect.objectContaining({ url: "/opengraph-image", width: 1200, height: 630 }),
        ]),
      }),
    );
  });

  it("applies the template-friendly title on nested pages", () => {
    const metadata = publicPageMetadata({
      title: "Features",
      description: "Feature list.",
      path: "features",
    });

    expect(metadata.title).toBe("Features");
    expect(metadata.alternates?.canonical).toBe("/features");
    expect(metadata.openGraph?.title).toBe("Features · Tindafy");
  });
});

describe("siteUrl", () => {
  it("defaults to localhost when unset", () => {
    const previous = process.env.NEXT_PUBLIC_SITE_URL;
    delete process.env.NEXT_PUBLIC_SITE_URL;
    expect(siteUrl()).toBe("http://localhost:3000");
    if (previous === undefined) {
      delete process.env.NEXT_PUBLIC_SITE_URL;
    } else {
      process.env.NEXT_PUBLIC_SITE_URL = previous;
    }
  });
});
