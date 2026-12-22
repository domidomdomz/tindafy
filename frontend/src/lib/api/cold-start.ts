import type { FetchLike } from "./http";

/** Spec §8: non-blocking “Waking demo server…” when API calls exceed ~2.5s. */
export const COLD_START_THRESHOLD_MS = 2500;

export type ColdStartListener = (visible: boolean) => void;

type TimerHandle = ReturnType<typeof setTimeout>;

export class ColdStartMonitor {
  private inFlight = 0;
  private visibleState = false;
  private showTimer: TimerHandle | null = null;
  private readonly listeners = new Set<ColdStartListener>();

  get visible(): boolean {
    return this.visibleState;
  }

  subscribe(listener: ColdStartListener): () => void {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  }

  begin(): () => void {
    this.inFlight += 1;
    if (this.inFlight === 1 && this.showTimer === null && !this.visibleState) {
      this.showTimer = setTimeout(() => {
        this.showTimer = null;
        if (this.inFlight > 0) {
          this.setVisible(true);
        }
      }, COLD_START_THRESHOLD_MS);
    }

    let ended = false;
    return () => {
      if (ended) return;
      ended = true;
      this.inFlight = Math.max(0, this.inFlight - 1);
      if (this.inFlight === 0) {
        if (this.showTimer !== null) {
          clearTimeout(this.showTimer);
          this.showTimer = null;
        }
        this.setVisible(false);
      }
    };
  }

  private setVisible(next: boolean): void {
    if (this.visibleState === next) return;
    this.visibleState = next;
    for (const listener of this.listeners) {
      listener(next);
    }
  }
}

/** Shared monitor used by instrumented fetch / apiRequest. */
export const coldStartMonitor = new ColdStartMonitor();

export function createInstrumentedFetch(
  fetchImpl: FetchLike,
  monitor: ColdStartMonitor = coldStartMonitor,
): FetchLike {
  return (input, init) => {
    const end = monitor.begin();
    return Promise.resolve(fetchImpl(input, init)).finally(end);
  };
}
