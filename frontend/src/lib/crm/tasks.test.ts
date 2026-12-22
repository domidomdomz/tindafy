import { describe, expect, it, vi } from "vitest";
import {
  TASK_STATUSES,
  TASK_TITLE_SUGGESTIONS,
  createTask,
  parseTasks,
  updateTask,
} from "./tasks";

const task = {
  id: "t1",
  customerId: "c1",
  customerName: "Ana Reyes",
  title: "Courtesy follow-up",
  notes: null,
  dueDate: "2026-12-25",
  status: "Open",
  createdByUserId: "u1",
  createdAt: "2026-12-22T01:00:00Z",
  updatedAt: "2026-12-22T01:00:00Z",
  completedAt: null,
};

function jsonResponse(status: number, body?: unknown) {
  if (body === undefined) return new Response(null, { status });
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("TASK_TITLE_SUGGESTIONS", () => {
  it("includes non-medical retail follow-up titles", () => {
    expect(TASK_TITLE_SUGGESTIONS).toContain("Courtesy follow-up");
    expect(TASK_TITLE_SUGGESTIONS).toContain("Restock check");
    const joined = TASK_TITLE_SUGGESTIONS.join(" ").toLowerCase();
    expect(joined).not.toMatch(/diagnos|prescri|dosage|medication|medical advice/);
  });
});

describe("parseTasks", () => {
  it("parses follow-up task rows", () => {
    expect(parseTasks([task])).toEqual([task]);
  });

  it("rejects invalid shapes", () => {
    expect(parseTasks([{ ...task, dueDate: "not-a-date" }])).toBeNull();
  });
});

describe("createTask / updateTask", () => {
  it("posts create and puts update payloads", async () => {
    const fetchImpl = vi
      .fn()
      .mockResolvedValueOnce(jsonResponse(201, task))
      .mockResolvedValueOnce(
        jsonResponse(200, { ...task, status: TASK_STATUSES.Completed, completedAt: "2026-12-22T02:00:00Z" }),
      );

    await expect(
      createTask(
        {
          customerId: "c1",
          title: "Courtesy follow-up",
          dueDate: "2026-12-25",
        },
        fetchImpl,
      ),
    ).resolves.toMatchObject({ id: "t1" });

    await expect(
      updateTask(
        "t1",
        {
          title: "Courtesy follow-up",
          dueDate: "2026-12-25",
          status: TASK_STATUSES.Completed,
        },
        fetchImpl,
      ),
    ).resolves.toMatchObject({ status: "Completed" });
  });
});
