import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LucideNetwork, LucideTriangleAlert } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { HostSettings, HostSettingsView, NetworkAddress } from '../../core/api/models';
import { BrandStore } from '../../core/brand.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxField } from '../../ui/field';
import { NxPanel } from '../../ui/panel';
import { NxSwitch } from '../../ui/switch';

@Component({
  selector: 'nx-settings-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NxPanel, NxField, NxSwitch, NxButton, NxBadge, TranslatePipe, LucideNetwork, LucideTriangleAlert],
  template: `
    <p class="nx-eyebrow">{{ 'config.sobrelinha' | t }}</p>
    <h1 class="nx-title mt-1 text-4xl">{{ 'config.titulo' | t }}</h1>

    @if (view(); as v) {
      @if (v.restartRequired) {
        <p class="mt-6 flex items-start gap-3 rounded-lg border border-warning/40 bg-warning/10 p-4 text-sm text-warning" role="status">
          <svg lucideTriangleAlert [size]="18" class="mt-0.5 shrink-0" aria-hidden="true"></svg>
          {{ 'config.reiniciar' | t: { porta: v.activePort } }}
        </p>
      }
      <div class="mt-6 grid gap-6 lg:grid-cols-2">
        <nx-panel [titulo]="'config.servidor' | t" [sobrelinha]="'config.servidorSobrelinha' | t">
          <form class="grid gap-4" (ngSubmit)="save()">
            <nx-field [rotulo]="'config.porta' | t" para="config-porta" [dica]="'config.portaDica' | t">
              <input id="config-porta" name="porta" type="number" min="1024" max="65535" class="nx-input" [(ngModel)]="form.port" />
            </nx-field>
            <nx-switch id="config-lan" [rotulo]="'config.lan' | t" [descricao]="'config.lanDica' | t" [(ligado)]="form.listenOnLan" />
            <nx-field [rotulo]="'config.enderecoPublico' | t" para="config-publico" [opcional]="'comum.opcional' | t" [dica]="'config.enderecoPublicoDica' | t">
              <input id="config-publico" name="publico" class="nx-input" [(ngModel)]="publicAddress" placeholder="mesa.exemplo.com" maxlength="253" />
            </nx-field>
            <div class="grid gap-4 sm:grid-cols-2">
              <nx-field [rotulo]="'config.nomeProduto' | t" para="config-produto" [dica]="'config.nomeProdutoDica' | t">
                <input id="config-produto" name="produto" class="nx-input" [(ngModel)]="form.productName" maxlength="60" />
              </nx-field>
              <nx-field [rotulo]="'config.idiomaPadrao' | t" para="config-idioma">
                <select id="config-idioma" name="idioma" class="nx-input" [(ngModel)]="form.language">
                  <option value="pt-BR">Português (Brasil)</option>
                  <option value="en">English</option>
                </select>
              </nx-field>
            </div>
            <div class="flex justify-end">
              <button nxButton variante="primario" type="submit" [disabled]="busy()">{{ 'comum.salvar' | t }}</button>
            </div>
          </form>
        </nx-panel>

        <nx-panel [titulo]="'config.rede' | t" [sobrelinha]="'config.redeSobrelinha' | t">
          @if (addresses().length === 0) {
            <p class="text-sm text-muted">{{ 'config.semEnderecos' | t }}</p>
          } @else {
            <ul class="divide-y divide-line">
              @for (a of addresses(); track a.address) {
                <li class="flex items-center gap-3 py-2.5">
                  <svg lucideNetwork [size]="16" class="text-muted" aria-hidden="true"></svg>
                  <span class="nx-code text-sm">{{ a.address }}:{{ v.activePort }}</span>
                  <span class="min-w-0 flex-1 truncate text-xs text-muted">{{ a.interfaceName }}</span>
                  <nx-badge [tom]="a.kind === 'Tailscale' ? 'secundario' : a.kind === 'Lan' ? 'sucesso' : 'neutro'">{{ i18n.t('config.tipo.' + a.kind) }}</nx-badge>
                </li>
              }
            </ul>
          }
          <div class="mt-5 space-y-2 text-sm text-muted">
            <p>{{ 'config.ajudaLan' | t }}</p>
            <p>{{ 'config.ajudaTailscale' | t }}</p>
            <p>{{ 'config.ajudaInternet' | t }}</p>
          </div>
        </nx-panel>
      </div>
    }
  `,
})
export class SettingsPage {
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly brand = inject(BrandStore);

  protected readonly view = signal<HostSettingsView | null>(null);
  protected readonly addresses = signal<NetworkAddress[]>([]);
  protected readonly busy = signal(false);
  protected form: HostSettings = { port: 47110, listenOnLan: false, publicAddress: null, language: 'pt-BR', productName: 'Nexus Tabletop' };
  protected publicAddress = '';

  constructor() {
    void this.load();
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    try {
      const view = await this.api.saveHostSettings({ ...this.form, port: Number(this.form.port), publicAddress: this.publicAddress.trim() || null });
      this.view.set(view);
      this.brand.productName.set(view.settings.productName);
      this.toast.show(this.i18n.t('config.salvas'), 'sucesso');
    } catch (e) {
      const error = ApiError.from(e);
      const details = error.fieldErrors ? Object.values(error.fieldErrors).flat().join(' ') : error.message;
      this.toast.show(details, 'erro');
    } finally {
      this.busy.set(false);
    }
  }

  private async load(): Promise<void> {
    const [view, addresses] = await Promise.all([this.api.hostSettings(), this.api.network()]);
    this.view.set(view);
    this.form = { ...view.settings };
    this.publicAddress = view.settings.publicAddress ?? '';
    this.addresses.set(addresses);
  }
}
