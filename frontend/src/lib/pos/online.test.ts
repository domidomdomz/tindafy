import { describe, expect, it, vi } from "vitest";
import { getOnlineStatus, subscribeOnlineStatus } from "./online";

describe("getOnlineStatus", () => {
  it("reads navigator.onLine when available", () => {
    expect(getOnlineStatus({ onLine: true })).toBe(true);
    expect(getOnlineStatus({ onLine: false })).toBe(false);
  });

  it("defaults to online when navigator is missing", () => {
    expect(getOnlineStatus(undefined)).toBe(true);
  });
});

describe("subscribeOnlineStatus", () => {
  it("notifies on online and offline events", () => {
    const listeners = new Map<string, Set<() => void>>();
    const target = {
      addEventListener(type: string, listener: () => void) {
        const set = listeners.get(type) ?? new Set();
        set.add(listener);
        listeners.set(type, set);
      },
      removeEventListener(type: string, listener: () => void) {
        listeners.get(type)?.delete(listener);
      },
    };
    const navigatorLike = { onLine: true };
    const onChange = vi.fn();

    const unsubscribe = subscribeOnlineStatus(onChange, {
      target: target as unknown as Window,
      navigator: navigatorLike,
    });

    expect(onChange).toHaveBeenCalledWith(true);

    navigatorLike.onLine = false;
    for (const listener of listeners.get("offline") ?? []) listener();
    expect(onChange).toHaveBeenCalledWith(false);

    navigatorLike.onLine = true;
    for (const listener of listeners.get("online") ?? []) listener();
    expect(onChange).toHaveBeenCalledWith(true);

    unsubscribe();
    expect(listeners.get("online")?.size ?? 0).toBe(0);
    expect(listeners.get("offline")?.size ?? 0).toBe(0);
  });
});
