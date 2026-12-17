import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, ApiError } from '../../core/api/api.service';
import { HostSettings, HostSettingsView, NetworkAddress } from '../../core/api/models';
import { BrandStore } from '../../core/brand.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxPageHeader } from '../../ui/page-header';
import { NxSettingRow } from '../../ui/setting-row';
import { NxSwitch } from '../../ui/switch';

@Component({
  selector: 'nx-settings-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NxPageHeader, NxSettingRow, NxSwitch, NxButton, NxBadge, TranslatePipe],
  template: `
    <nx-page-header [titulo]="'config.titulo' | t" />

    @if (view(); as v) {
      @if (v.restartRequired) {
        <p class="mt-6 border-l-[3px] border-warning bg-warning/10 py-3 pl-4 pr-3 text-warning" role="status">
          {{ 'config.reiniciar' | t: { porta: v.activePort } }}
        </p>
      }
      <div class="mt-8 grid gap-x-14 gap-y-12 xl:grid-cols-[minmax(0,1fr)_20rem]">
        <form (ngSubmit)="save()">
          <h2 class="nx-title nx-rule-head text-2xl">{{ 'config.servidor' | t }}</h2>
          <div class="mt-1">
            <nx-setting-row [rotulo]="'config.porta' | t" para="config-porta" [dica]="'config.portaDica' | t">
              <input id="config-porta" name="porta" type="number" min="1024" max="65535" class="nx-input nx-num w-32" [(ngModel)]="form.port" />
            </nx-setting-row>
            <nx-setting-row [rotulo]="'config.rede' | t" [dica]="'config.redeDica' | t">
              <nx-switch id="config-lan" [rotulo]="'config.lan' | t" [descricao]="'config.lanDica' | t" [(ligado)]="form.listenOnLan" />
            </nx-setting-row>
            <nx-setting-row [rotulo]="'config.enderecoPublico' | t" para="config-publico" [dica]="'config.enderecoPublicoDica' | t">
              <input id="config-publico" name="publico" class="nx-input max-w-sm" [(ngModel)]="publicAddress" placeholder="mesa.exemplo.com" maxlength="253" />
            </nx-setting-row>
          </div>

          <h2 class="nx-title nx-rule-head mt-10 text-2xl">{{ 'config.apresentacao' | t }}</h2>
          <div class="mt-1">
            <nx-setting-row [rotulo]="'config.nomeProduto' | t" para="config-produto" [dica]="'config.nomeProdutoDica' | t">
              <input id="config-produto" name="produto" class="nx-input max-w-sm" [(ngModel)]="form.productName" maxlength="60" />
            </nx-setting-row>
            <nx-setting-row [rotulo]="'config.idiomaPadrao' | t" para="config-idioma" [dica]="'config.idiomaPadraoDica' | t">
              <select id="config-idioma" name="idioma" class="nx-input max-w-xs" [(ngModel)]="form.language">
                <option value="pt-BR">Português (Brasil)</option>
                <option value="en">English</option>
              </select>
            </nx-setting-row>
          </div>

          <div class="mt-6 sm:pl-[15rem]">
            <button nxButton variante="primario" type="submit" [disabled]="busy()">{{ 'comum.salvar' | t }}</button>
          </div>
        </form>

        <aside aria-labelledby="enderecos-titulo">
          <h2 id="enderecos-titulo" class="nx-title nx-rule-head text-2xl">{{ 'config.enderecos' | t }}</h2>
          @if (addresses().length === 0) {
            <p class="mt-3 text-sm text-muted">{{ 'config.semEnderecos' | t }}</p>
          } @else {
            <ul class="mt-2">
              @for (a of addresses(); track a.address) {
                <li class="border-b border-line py-2.5 last:border-b-0">
                  <div class="flex items-center justify-between gap-3">
                    <span class="nx-num">{{ a.address }}:{{ v.activePort }}</span>
                    <nx-badge [tom]="a.kind === 'Tailscale' ? 'secundario' : a.kind === 'Lan' ? 'sucesso' : 'neutro'">{{ i18n.t('config.tipo.' + a.kind) }}</nx-badge>
                  </div>
                  <p class="truncate text-sm text-muted">{{ a.interfaceName }}</p>
                </li>
              }
            </ul>
          }
          <dl class="mt-6 space-y-3 text-sm">
            <div><dt class="font-medium">{{ 'config.tipo.Lan' | t }}</dt><dd class="text-muted">{{ 'config.ajudaLan' | t }}</dd></div>
            <div><dt class="font-medium">Tailscale</dt><dd class="text-muted">{{ 'config.ajudaTailscale' | t }}</dd></div>
            <div><dt class="font-medium">{{ 'config.enderecoPublico' | t }}</dt><dd class="text-muted">{{ 'config.ajudaInternet' | t }}</dd></div>
          </dl>
        </aside>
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
