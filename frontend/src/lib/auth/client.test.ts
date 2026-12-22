import { describe, expect, it, vi } from "vitest";
import { ApiProblemError } from "@/lib/api/problem";
import {
  demoLogin,
  fieldError,
  loadSession,
  login,
  logout,
  refreshSession,
  registerOrg,
  selectBranch,
} from "./client";

const session = {
  userId: "6f1c0b4e-1c2d-4a3b-9f0e-111111111111",
  organizationId: "7a2d1c5f-2d3e-4b4c-8a1f-222222222222",
  email: "owner@shop.test",
  role: "Owner",
  isDemo: false,
  branchId: null,
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("loadSession", () => {
  it("loads the current session from GET /api/auth/me", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, session));

    await expect(loadSession(fetchImpl)).resolves.toEqual(session);
    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/me", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });

  it("returns null on 401 without throwing", async () => {
    const fetchImpl = vi.fn(async () =>
      jsonResponse(401, {
        title: "Unauthorized",
        status: 401,
        detail: "Sign in required.",
      }),
    );

    await expect(loadSession(fetchImpl)).resolves.toBeNull();
  });

  it("throws the parsed problem for other error statuses", async () => {
    const fetchImpl = vi.fn(async () =>
      jsonResponse(403, {
        title: "Forbidden",
        status: 403,
        detail: "You cannot open this shop.",
        code: "auth.forbidden",
      }),
    );

    await expect(loadSession(fetchImpl)).rejects.toBeInstanceOf(ApiProblemError);
    await expect(loadSession(fetchImpl)).rejects.toMatchObject({
      problem: {
        status: 403,
        code: "auth.forbidden",
        detail: "You cannot open this shop.",
      },
    });
  });

  it("rejects a 200 body that is not a session", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, { email: "only-email" }));

    await expect(loadSession(fetchImpl)).rejects.toMatchObject({
      problem: { code: "invalid_session" },
    });
  });
});

describe("auth mutations", () => {
  it("posts login credentials and returns the session", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, session));

    await expect(
      login({ email: "owner@shop.test", password: "secret123" }, fetchImpl),
    ).resolves.toEqual(session);

    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/login", {
      method: "POST",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ email: "owner@shop.test", password: "secret123" }),
    });
  });

  it("posts demo-login role and returns the session", async () => {
    const demoSession = { ...session, isDemo: true, role: "Cashier", email: "cashier@demo.tindafy.local" };
    const fetchImpl = vi.fn(async () => jsonResponse(200, demoSession));

    await expect(demoLogin("Cashier", fetchImpl)).resolves.toEqual(demoSession);
    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/demo-login", {
      method: "POST",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ role: "Cashier" }),
    });
  });

  it("surfaces field errors from a failed login", async () => {
    const fetchImpl = vi.fn(async () =>
      jsonResponse(400, {
        title: "Bad Request",
        status: 400,
        detail: "One or more validation errors occurred.",
        code: "validation_error",
        errors: { Email: ["Email is required."] },
      }),
    );

    try {
      await login({ email: "", password: "" }, fetchImpl);
      throw new Error("expected login to fail");
    } catch (error) {
      expect(error).toBeInstanceOf(ApiProblemError);
      expect(fieldError((error as ApiProblemError).problem, "email")).toBe(
        "Email is required.",
      );
    }
  });

  it("registers an organization and returns the session", async () => {
    const created = { ...session, branchId: "8b3e2d60-3e4f-4c5d-9b20-333333333333" };
    const fetchImpl = vi.fn(async () => jsonResponse(201, created));

    await expect(
      registerOrg(
        {
          organizationName: "Mercado Uno",
          email: "owner@shop.test",
          password: "secret123",
        },
        fetchImpl,
      ),
    ).resolves.toEqual(created);

    expect(fetchImpl).toHaveBeenCalledWith(
      "/api/auth/register-org",
      expect.objectContaining({
        method: "POST",
        credentials: "include",
        body: JSON.stringify({
          organizationName: "Mercado Uno",
          email: "owner@shop.test",
          password: "secret123",
        }),
      }),
    );
  });

  it("logs out with an empty POST and accepts 204", async () => {
    const fetchImpl = vi.fn(async () => new Response(null, { status: 204 }));
    await expect(logout(fetchImpl)).resolves.toBeUndefined();
    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/logout", {
      method: "POST",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });

  it("refreshes a session and treats 401 as signed out", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, session));
    await expect(refreshSession(fetchImpl)).resolves.toEqual(session);
    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/refresh", {
      method: "POST",
      credentials: "include",
      headers: { Accept: "application/json" },
    });

    const denied = vi.fn(async () => new Response(null, { status: 401 }));
    await expect(refreshSession(denied)).resolves.toBeNull();
  });

  it("selects a branch and returns the updated session", async () => {
    const switched = { ...session, branchId: "branch-1" };
    const fetchImpl = vi.fn(async () => jsonResponse(200, switched));

    await expect(selectBranch("branch-1", fetchImpl)).resolves.toEqual(switched);
    expect(fetchImpl).toHaveBeenCalledWith("/api/auth/select-branch", {
      method: "POST",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ branchId: "branch-1" }),
    });
  });
});
