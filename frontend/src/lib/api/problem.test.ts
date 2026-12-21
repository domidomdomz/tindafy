import { describe, expect, it } from "vitest";
import { parseProblemDetails, readProblem } from "./problem";

describe("parseProblemDetails", () => {
  it("parses an RFC 7807 body including code and field errors", () => {
    const problem = parseProblemDetails({
      type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
      title: "Bad Request",
      status: 400,
      detail: "One or more validation errors occurred.",
      instance: "/api/auth/login",
      code: "validation_error",
      errors: {
        Email: ["Email is required."],
        Password: ["Password is required."],
      },
    });

    expect(problem).toEqual({
      type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
      title: "Bad Request",
      status: 400,
      detail: "One or more validation errors occurred.",
      instance: "/api/auth/login",
      code: "validation_error",
      errors: {
        email: ["Email is required."],
        password: ["Password is required."],
      },
    });
  });

  it("keeps already-camelCase field names and drops malformed entries", () => {
    const problem = parseProblemDetails({
      title: "Bad Request",
      status: 400,
      errors: {
        accentColorHex: ["Accent color must be in #RRGGBB format."],
        taxPercent: "not-an-array",
        address: [12, "Address is too long."],
        empty: [],
      },
    });

    expect(problem.errors).toEqual({
      accentColorHex: ["Accent color must be in #RRGGBB format."],
      address: ["Address is too long."],
    });
  });

  it("falls back when the payload is not a problem object", () => {
    expect(parseProblemDetails(null, 502)).toEqual({
      title: "Request failed",
      status: 502,
    });
    expect(parseProblemDetails("nope", 500).status).toBe(500);
    expect(parseProblemDetails({ status: "400", title: "" }, 418)).toMatchObject({
      title: "Request failed",
      status: 418,
    });
  });
});

describe("readProblem", () => {
  it("parses a JSON problem response", async () => {
    const response = new Response(
      JSON.stringify({
        title: "Conflict",
        status: 409,
        detail: "Email is already registered.",
        code: "auth.email_taken",
      }),
      { status: 409, headers: { "Content-Type": "application/problem+json" } },
    );

    await expect(readProblem(response)).resolves.toMatchObject({
      title: "Conflict",
      status: 409,
      detail: "Email is already registered.",
      code: "auth.email_taken",
    });
  });

  it("uses response text when the body is not JSON", async () => {
    const response = new Response("gateway timed out", { status: 504 });
    const problem = await readProblem(response);
    expect(problem.status).toBe(504);
    expect(problem.detail).toBe("gateway timed out");
    expect(problem.title).toBe("Request failed");
  });

  it("returns a status-only problem for an empty body", async () => {
    const response = new Response(null, { status: 401 });
    await expect(readProblem(response)).resolves.toEqual({
      title: "Request failed",
      status: 401,
    });
  });
});
