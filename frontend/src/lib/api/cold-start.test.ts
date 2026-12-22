import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  COLD_START_THRESHOLD_MS,
  ColdStartMonitor,
  createInstrumentedFetch,
} from "./cold-start";

describe("ColdStartMonitor", () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("stays hidden when a request finishes under the threshold", () => {
    const monitor = new ColdStartMonitor();
    const seen: boolean[] = [];
    monitor.subscribe((visible) => seen.push(visible));

    const end = monitor.begin();
    vi.advanceTimersByTime(COLD_START_THRESHOLD_MS - 1);
    expect(monitor.visible).toBe(false);
    end();
    vi.advanceTimersByTime(COLD_START_THRESHOLD_MS);
    expect(monitor.visible).toBe(false);
    expect(seen).toEqual([]);
  });

  it("shows after the threshold while a request is still in flight", () => {
    const monitor = new ColdStartMonitor();
    const seen: boolean[] = [];
    monitor.subscribe((visible) => seen.push(visible));

    monitor.begin();
    vi.advanceTimersByTime(COLD_START_THRESHOLD_MS);
    expect(monitor.visible).toBe(true);
    expect(seen).toEqual([true]);
  });

  it("hides when the last in-flight request ends", () => {
    const monitor = new ColdStartMonitor();
    const seen: boolean[] = [];
    monitor.subscribe((visible) => seen.push(visible));

    const endA = monitor.begin();
    const endB = monitor.begin();
    vi.advanceTimersByTime(COLD_START_THRESHOLD_MS);
    expect(monitor.visible).toBe(true);

    endA();
    expect(monitor.visible).toBe(true);
    endB();
    expect(monitor.visible).toBe(false);
    expect(seen).toEqual([true, false]);
  });

  it("does not flash visible when overlapping requests keep finishing early", () => {
    const monitor = new ColdStartMonitor();
    const endA = monitor.begin();
    vi.advanceTimersByTime(1000);
    endA();
    const endB = monitor.begin();
    vi.advanceTimersByTime(1000);
    endB();
    vi.advanceTimersByTime(COLD_START_THRESHOLD_MS);
    expect(monitor.visible).toBe(false);
  });
});

describe("createInstrumentedFetch", () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("tracks slow fetches through the shared monitor", async () => {
    const monitor = new ColdStartMonitor();
    const fetchImpl = vi.fn(async () => {
      await vi.advanceTimersByTimeAsync(COLD_START_THRESHOLD_MS);
      return new Response("{}", { status: 200 });
    });
    const instrumented = createInstrumentedFetch(fetchImpl, monitor);

    const pending = instrumented("/api/health", { method: "GET" });
    expect(monitor.visible).toBe(false);
    await vi.advanceTimersByTimeAsync(COLD_START_THRESHOLD_MS);
    expect(monitor.visible).toBe(true);
    await pending;
    expect(monitor.visible).toBe(false);
  });
});
