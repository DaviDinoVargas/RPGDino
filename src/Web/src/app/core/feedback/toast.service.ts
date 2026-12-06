import { Injectable, signal } from '@angular/core';

export type ToastKind = 'info' | 'sucesso' | 'erro';

export interface Toast {
  id: number;
  kind: ToastKind;
  message: string;
}

/** Notificações discretas, anunciadas por leitores de tela via região aria-live. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly toasts = signal<Toast[]>([]);
  private next = 1;

  show(message: string, kind: ToastKind = 'info', durationMs = 4500): void {
    const id = this.next++;
    this.toasts.update((list) => [...list.slice(-3), { id, kind, message }]);
    setTimeout(() => this.dismiss(id), durationMs);
  }

  dismiss(id: number): void {
    this.toasts.update((list) => list.filter((t) => t.id !== id));
  }
}
