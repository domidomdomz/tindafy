"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { errorMessage } from "@/lib/api/problem";
import { loadDemoOutbox, type DemoOutboxMessage } from "@/lib/demo/client";
import { useWorkspace } from "@/components/shell/workspace";

export function DemoOutboxPanel() {
  const router = useRouter();
  const { session } = useWorkspace();
  const [messages, setMessages] = useState<DemoOutboxMessage[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!session.isDemo) {
      router.replace("/app/more");
      return;
    }

    let cancelled = false;
    loadDemoOutbox()
      .then((rows) => {
        if (!cancelled) setMessages(rows);
      })
      .catch((caught) => {
        if (!cancelled) setError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [router, session.isDemo]);

  if (!session.isDemo) {
    return <p className="text-sm text-muted">Demo outbox is only available in the demo shop.</p>;
  }

  return (
    <section className="border border-line bg-panel p-4">
      <p className="text-sm text-muted">
        <Link href="/app/more" className="underline">
          More
        </Link>
      </p>
      <h1 className="mt-2 text-2xl font-semibold tracking-tight">Demo outbox</h1>
      <p className="mt-2 text-sm leading-6 text-muted">
        Outbound email for this demo organization is stored here instead of Resend.
      </p>
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {messages === null && !error ? (
        <p className="mt-4 text-sm text-muted">Loading…</p>
      ) : null}
      {messages && messages.length === 0 ? (
        <p className="mt-4 text-sm text-muted">No messages yet.</p>
      ) : null}
      {messages && messages.length > 0 ? (
        <ul className="mt-4 flex flex-col gap-3">
          {messages.map((message) => (
            <li key={message.id} className="border border-line p-3">
              <p className="text-sm font-medium">{message.subject}</p>
              <p className="mt-1 text-xs text-muted">
                To {message.toAddress} · {new Date(message.createdAt).toLocaleString()}
              </p>
              <p className="mt-2 whitespace-pre-wrap text-sm leading-6">
                {message.bodyText ?? message.bodyHtml}
              </p>
            </li>
          ))}
        </ul>
      ) : null}
    </section>
  );
}
