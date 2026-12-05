import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LucideCircleAlert, LucideCircleCheck, LucideInfo, LucideX } from '@lucide/angular';
import { ToastService } from '../core/feedback/toast.service';
import { TranslatePipe } from '../core/i18n/i18n.service';

@Component({
  selector: 'nx-toast-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LucideCircleCheck, LucideCircleAlert, LucideInfo, LucideX, TranslatePipe],
  host: { class: 'pointer-events-none fixed bottom-4 right-4 z-50 flex w-[min(24rem,calc(100vw-2rem))] flex-col gap-2' },
  template: `
    <div aria-live="polite" class="flex flex-col gap-2">
      @for (toast of toasts.toasts(); track toast.id) {
        <div class="nx-panel nx-fade-in pointer-events-auto flex items-start gap-3 px-4 py-3 text-sm" [attr.role]="toast.kind === 'erro' ? 'alert' : 'status'">
          @switch (toast.kind) {
            @case ('sucesso') { <svg lucideCircleCheck [size]="18" class="mt-0.5 shrink-0 text-success"></svg> }
            @case ('erro') { <svg lucideCircleAlert [size]="18" class="mt-0.5 shrink-0 text-danger"></svg> }
            @default { <svg lucideInfo [size]="18" class="mt-0.5 shrink-0 text-secondary"></svg> }
          }
          <p class="min-w-0 flex-1">{{ toast.message }}</p>
          <button type="button" class="text-muted hover:text-ink" (click)="toasts.dismiss(toast.id)" [attr.aria-label]="'comum.fechar' | t">
            <svg lucideX [size]="16"></svg>
          </button>
        </div>
      }
    </div>
  `,
})
export class NxToastHost {
  protected readonly toasts = inject(ToastService);
}
