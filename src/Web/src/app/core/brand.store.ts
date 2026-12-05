import { Injectable, inject, signal } from '@angular/core';
import { Api } from './api/api.service';

/** Identidade visual configurável: o nome do produto vem das configurações do anfitrião. */
@Injectable({ providedIn: 'root' })
export class BrandStore {
  private readonly api = inject(Api);
  readonly productName = signal('Nexus Tabletop');
  readonly version = signal('');
  readonly online = signal(true);

  async load(): Promise<void> {
    try {
      const health = await this.api.health();
      this.productName.set(health.productName || 'Nexus Tabletop');
      this.version.set(health.version);
      document.title = this.productName();
    } catch {
      this.online.set(false);
    }
  }
}
