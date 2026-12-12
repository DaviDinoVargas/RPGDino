import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LucideX } from '@lucide/angular';
import { ToastService } from '../core/feedback/toast.service';
import { TranslatePipe } from '../core/i18n/i18n.service';

const EDGE = { sucesso: 'border-l-success', erro: 'border-l-danger', info: 'border-l-secondary' } as const;

@Component({
  selector: 'nx-toast-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LucideX, TranslatePipe],
  host: { class: 'pointer-events-none fixed bottom-4 right-4 z-50 flex w-[min(22rem,calc(100vw-2rem))] flex-col gap-2' },
  template: `
    <div aria-live="polite" class="flex flex-col gap-2">
      @for (toast of toasts.toasts(); track toast.id) {
        <div class="nx-fade-in pointer-events-auto flex items-start gap-2 rounded-[3px] border border-l-[3px] border-line bg-raised py-2.5 pl-3 pr-2 text-[0.95rem] shadow-[0_8px_20px_-12px_rgb(0_0_0/0.8)]"
          [class]="edge[toast.kind] ?? edge.info" [attr.role]="toast.kind === 'erro' ? 'alert' : 'status'">
          <p class="min-w-0 flex-1">{{ toast.message }}</p>
          <button type="button" class="p-0.5 text-muted hover:text-ink" (click)="toasts.dismiss(toast.id)" [attr.aria-label]="'comum.fechar' | t">
            <svg lucideX [size]="15"></svg>
          </button>
        </div>
      }
    </div>
  `,
})
export class NxToastHost {
  protected readonly toasts = inject(ToastService);
  protected readonly edge: Record<string, string> = EDGE;
}
