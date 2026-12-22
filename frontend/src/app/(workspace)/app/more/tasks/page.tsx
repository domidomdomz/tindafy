import type { Metadata } from "next";
import { TaskList } from "@/components/crm/TaskList";

export const metadata: Metadata = { title: "Follow-up tasks" };

export default function TasksPage() {
  return <TaskList />;
}
