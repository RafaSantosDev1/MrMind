import { Injectable, signal } from '@angular/core';

export type ToastTone = 'info' | 'success' | 'warning' | 'error';

export interface ToastMessage {
  readonly id: number;
  readonly tone: ToastTone;
  readonly message: string;
}

@Injectable({
  providedIn: 'root',
})
export class ToastService {
  private nextId = 1;
  private readonly timers = new Map<number, ReturnType<typeof setTimeout>>();

  readonly toasts = signal<readonly ToastMessage[]>([]);

  show(message: string, tone: ToastTone = 'info', durationMs = 5000): number {
    const id = this.nextId++;
    const item: ToastMessage = { id, tone, message };

    this.toasts.update((prev) => [...prev.slice(-3), item]);

    if (durationMs > 0 && typeof setTimeout !== 'undefined') {
      const timer = setTimeout(() => this.dismiss(id), durationMs);
      this.timers.set(id, timer);
    }

    return id;
  }

  info(message: string, durationMs = 4500): number {
    return this.show(message, 'info', durationMs);
  }

  success(message: string, durationMs = 4000): number {
    return this.show(message, 'success', durationMs);
  }

  warning(message: string, durationMs = 5500): number {
    return this.show(message, 'warning', durationMs);
  }

  error(message: string, durationMs = 6500): number {
    return this.show(message, 'error', durationMs);
  }

  dismiss(id: number): void {
    const timer = this.timers.get(id);
    if (timer !== undefined) {
      clearTimeout(timer);
      this.timers.delete(id);
    }
    this.toasts.update((prev) => prev.filter((item) => item.id !== id));
  }

  clear(): void {
    for (const timer of this.timers.values()) {
      clearTimeout(timer);
    }
    this.timers.clear();
    this.toasts.set([]);
  }
}
