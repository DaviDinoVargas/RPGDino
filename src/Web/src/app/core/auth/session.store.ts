import { Injectable, computed, inject, signal } from '@angular/core';
import { del, get, set } from 'idb-keyval';
import { Api, ApiError } from '../api/api.service';
import { IdentitySession, RoomSession } from '../api/models';

export type SessionMode = 'carregando' | 'mestre' | 'jogador';

interface StoredIdentity {
  identityId: string;
  secret: string;
  displayName: string;
}

const IDENTITY_KEY = 'nexus:identidade';
const REFRESH_MARGIN_MS = 2 * 60 * 1000;

/**
 * Sessão do navegador. No computador anfitrião abre a sessão do mestre; em outro
 * computador usa a identidade persistente do jogador guardada no IndexedDB.
 */
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly api = inject(Api);
  private readonly roomSessions = new Map<string, RoomSession>();
  private refreshing: Promise<IdentitySession | null> | null = null;

  readonly mode = signal<SessionMode>('carregando');
  readonly identity = signal<IdentitySession | null>(null);
  readonly isHost = computed(() => this.mode() === 'mestre');
  readonly displayName = computed(() => this.identity()?.displayName ?? '');

  async initialize(): Promise<void> {
    try {
      this.identity.set(await this.api.openHostSession());
      this.mode.set('mestre');
      return;
    } catch {
      // Não está no computador anfitrião: segue como jogador.
    }

    this.mode.set('jogador');
    const stored = await this.readStored();
    if (stored) {
      try {
        this.identity.set(await this.api.authenticate(stored.identityId, stored.secret));
      } catch (error) {
        if (ApiError.from(error).status === 401) {
          // Identidade revogada ou banco do mestre recriado: começa do zero.
          await del(IDENTITY_KEY).catch(() => undefined);
        }
      }
    }
  }

  /** Cria a identidade persistente do jogador. O segredo fica apenas neste navegador. */
  async registerPlayer(displayName: string): Promise<void> {
    const credentials = await this.api.register(displayName);
    await set(IDENTITY_KEY, {
      identityId: credentials.identityId,
      secret: credentials.secret,
      displayName: credentials.displayName,
    } satisfies StoredIdentity).catch(() => undefined);
    this.identity.set({ ...credentials, isHost: false });
  }

  async rename(displayName: string): Promise<void> {
    await this.api.rename(displayName);
    this.identity.update((i) => (i ? { ...i, displayName } : i));
    const stored = await this.readStored();
    if (stored) {
      await set(IDENTITY_KEY, { ...stored, displayName }).catch(() => undefined);
    }
  }

  /** Token de identidade válido, renovado silenciosamente perto do vencimento. */
  async identityToken(): Promise<string | null> {
    const current = this.identity();
    if (current && Date.parse(current.expiresAt) - Date.now() > REFRESH_MARGIN_MS) {
      return current.accessToken;
    }
    return (await this.refreshIdentity())?.accessToken ?? null;
  }

  currentToken(): string | null {
    return this.identity()?.accessToken ?? null;
  }

  refreshIdentity(): Promise<IdentitySession | null> {
    this.refreshing ??= this.doRefresh().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  /** Token de sala, emitido pelo servidor só enquanto o participante estiver aprovado. */
  async roomToken(roomId: string, force = false): Promise<string> {
    const cached = this.roomSessions.get(roomId);
    if (!force && cached && Date.parse(cached.expiresAt) - Date.now() > REFRESH_MARGIN_MS) {
      return cached.accessToken;
    }
    const session = await this.api.openRoomSession(roomId);
    this.roomSessions.set(roomId, session);
    return session.accessToken;
  }

  forgetRoom(roomId: string): void {
    this.roomSessions.delete(roomId);
  }

  private async doRefresh(): Promise<IdentitySession | null> {
    try {
      if (this.mode() === 'mestre') {
        this.identity.set(await this.api.openHostSession());
      } else {
        const stored = await this.readStored();
        if (!stored) {
          return null;
        }
        this.identity.set(await this.api.authenticate(stored.identityId, stored.secret));
      }
      return this.identity();
    } catch {
      return null;
    }
  }

  private async readStored(): Promise<StoredIdentity | undefined> {
    try {
      return await get<StoredIdentity>(IDENTITY_KEY);
    } catch {
      return undefined;
    }
  }
}
