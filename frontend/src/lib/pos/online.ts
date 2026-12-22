export type NavigatorOnline = { onLine: boolean };

export function getOnlineStatus(navigatorLike: NavigatorOnline | undefined = globalThis.navigator): boolean {
  if (!navigatorLike || typeof navigatorLike.onLine !== "boolean") return true;
  return navigatorLike.onLine;
}

export function subscribeOnlineStatus(
  onChange: (online: boolean) => void,
  options?: {
    target?: Pick<Window, "addEventListener" | "removeEventListener">;
    navigator?: NavigatorOnline;
  },
): () => void {
  const target = options?.target ?? (typeof window !== "undefined" ? window : undefined);
  const navigatorLike = options?.navigator ?? globalThis.navigator;

  onChange(getOnlineStatus(navigatorLike));

  if (!target) return () => undefined;

  const handleOnline = () => onChange(true);
  const handleOffline = () => onChange(false);
  target.addEventListener("online", handleOnline);
  target.addEventListener("offline", handleOffline);

  return () => {
    target.removeEventListener("online", handleOnline);
    target.removeEventListener("offline", handleOffline);
  };
}
