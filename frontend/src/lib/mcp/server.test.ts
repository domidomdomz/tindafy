import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StreamableHTTPClientTransport } from "@modelcontextprotocol/sdk/client/streamableHttp.js";
import { describe, expect, it, vi } from "vitest";
import { isMcpProtocolRequest } from "./routing";
import { handleMcpPost, isAllowedMcpOrigin, mcpError } from "./server";

const product = {
  id: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee3",
  name: "Alcohol 70%",
  sku: "ALC-70",
  category: null,
  unitOfMeasure: "bottle",
  price: 45,
  currencyCode: "PHP",
};

async function connect(fetchImpl: typeof fetch) {
  const client = new Client({ name: "test", version: "1.0.0" });
  await client.connect(
    new StreamableHTTPClientTransport(new URL("https://site.test/mcp"), {
      fetch: async (url, init) => {
        const request = new Request(url, init);
        return request.method === "POST"
          ? handleMcpPost(request, {
              apiOrigin: "https://api.test",
              clientAddress: "203.0.113.9",
              fetchImpl,
            })
          : mcpError(405, "Method not allowed");
      },
    }),
  );
  return client;
}

describe("Tindafy MCP server", () => {
  it("initializes and lists described, read-only tools", async () => {
    const client = await connect(vi.fn());
    expect(client.getServerVersion()?.name).toBe("tindafy");
    expect(client.getInstructions()).toMatch(/search_demo_products/);

    const { tools } = await client.listTools();
    expect(tools.map((tool) => tool.name).sort()).toEqual([
      "check_api_health",
      "get_api_operation",
      "get_demo_product",
      "search_api_operations",
      "search_demo_products",
    ]);
    for (const tool of tools) {
      expect(tool.description?.length, tool.name).toBeGreaterThan(20);
      expect(tool.annotations?.readOnlyHint, tool.name).toBe(true);
      expect(tool.outputSchema, tool.name).toBeDefined();
    }
  });

  it("searches products through the public API and forwards the caller address", async () => {
    const fetchImpl = vi.fn<typeof fetch>(async () =>
      Response.json({ items: [product], totalCount: 1, limit: 5 }),
    );
    const client = await connect(fetchImpl);
    const result = await client.callTool({
      name: "search_demo_products",
      arguments: { query: "70% & up", limit: 5 },
    });

    expect(result.structuredContent).toEqual({ items: [product], totalCount: 1, limit: 5 });
    const [url, init] = fetchImpl.mock.calls[0];
    expect(url).toBe("https://api.test/api/v1/demo/products?limit=5&q=70%25+%26+up");
    expect(init?.headers).toMatchObject({ "X-Forwarded-For": "203.0.113.9" });
  });

  it("fetches a product by its seeded demo id", async () => {
    const client = await connect(async () => Response.json(product));
    const result = await client.callTool({
      name: "get_demo_product",
      arguments: { productId: product.id },
    });
    expect(result.isError).toBeFalsy();
    expect(result.structuredContent).toEqual(product);
  });

  it("returns API problems and outages as actionable tool errors", async () => {
    const missing = await connect(async () =>
      Response.json({ detail: "Not found.", resolution: "Check the id." }, { status: 404 }),
    );
    const notFound = await missing.callTool({
      name: "get_demo_product",
      arguments: { productId: product.id },
    });
    expect(notFound.isError).toBe(true);
    expect(JSON.stringify(notFound.content)).toMatch(/404.*Check the id/);

    const down = await connect(async () => {
      throw new TypeError("fetch failed");
    });
    const outage = await down.callTool({ name: "check_api_health", arguments: {} });
    expect(outage.isError).toBe(true);
    expect(JSON.stringify(outage.content)).toMatch(/retry in about a minute/);
  });

  it("finds operations and returns self-contained details", async () => {
    const client = await connect(vi.fn());
    const search = await client.callTool({
      name: "search_api_operations",
      arguments: { query: "post demo-login" },
    });
    const { operations } = search.structuredContent as {
      operations: Array<{ operationId: string; path: string }>;
    };
    expect(operations.map((operation) => operation.path)).toEqual(["/api/auth/demo-login"]);

    const detail = await client.callTool({
      name: "get_api_operation",
      arguments: { operationId: operations[0].operationId },
    });
    expect(detail.isError).toBeFalsy();
    expect(JSON.stringify(detail.structuredContent)).not.toContain("$ref");
    expect(JSON.stringify(detail.structuredContent)).toContain('"role"');
  });

  it("rejects invalid arguments, unknown tools, and malformed JSON", async () => {
    const fetchImpl = vi.fn();
    const client = await connect(fetchImpl);
    const invalid = await client
      .callTool({ name: "get_demo_product", arguments: { productId: "../auth/me" } })
      .catch((error: unknown) => error);
    expect(invalid instanceof Error || (invalid as { isError?: boolean }).isError).toBe(true);
    expect(fetchImpl).not.toHaveBeenCalled();

    const unknown = await client
      .callTool({ name: "no_such_tool", arguments: {} })
      .catch((error: unknown) => error);
    expect(unknown instanceof Error || (unknown as { isError?: boolean }).isError).toBe(true);

    const malformed = await handleMcpPost(
      new Request("https://site.test/mcp", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Accept: "application/json, text/event-stream",
        },
        body: "{",
      }),
      { apiOrigin: "https://api.test" },
    );
    expect(malformed.status).toBe(400);
    expect(await malformed.json()).toMatchObject({ error: { code: -32700 } });
  });
});

describe("MCP routing", () => {
  it("keeps the page for browsers and routes protocol traffic", () => {
    expect(isMcpProtocolRequest("/mcp", "GET", "text/html,*/*")).toBe(false);
    expect(isMcpProtocolRequest("/mcp", "GET", "text/markdown")).toBe(false);
    expect(isMcpProtocolRequest("/mcp", "GET", "text/event-stream")).toBe(true);
    expect(isMcpProtocolRequest("/mcp", "POST", null)).toBe(true);
    expect(isMcpProtocolRequest("/features", "POST", null)).toBe(false);
  });

  it("allows missing or listed origins only", () => {
    expect(isAllowedMcpOrigin(null, ["https://site.test"])).toBe(true);
    expect(isAllowedMcpOrigin("https://site.test", ["https://site.test"])).toBe(true);
    expect(isAllowedMcpOrigin("https://evil.test", ["https://site.test"])).toBe(false);
  });
});
