import { signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';

export type ConnectionState = 'conectando' | 'conectado' | 'reconectando' | 'desconectado';

const RETRY_DELAYS = [0, 1000, 2000, 5000, 10000, 15000, 30000];

/**
 * Conexão SignalR com reconexão automática, indicador de estado e medição de latência.
 * Depois de esgotar as tentativas, continua tentando a cada 30 s até ser encerrada.
 */
export class RealtimeChannel {
  readonly state = signal<ConnectionState>('desconectado');
  readonly latencyMs = signal<number | null>(null);

  private readonly connection: HubConnection;
  private readonly reconnectedHandlers: Array<() => void> = [];
  private stopped = false;
  private pingTimer: ReturnType<typeof setInterval> | null = null;
  private retryTimer: ReturnType<typeof setTimeout> | null = null;

  constructor(tokenFactory: () => Promise<string>) {
    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/mesa', { accessTokenFactory: tokenFactory })
      .withAutomaticReconnect(RETRY_DELAYS)
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.onreconnecting(() => this.state.set('reconectando'));
    this.connection.onreconnected(() => {
      this.state.set('conectado');
      this.reconnectedHandlers.forEach((h) => h());
    });
    this.connection.onclose(() => {
      this.state.set('desconectado');
      this.latencyMs.set(null);
      if (!this.stopped) {
        this.retryTimer = setTimeout(() => void this.start(true), 30000);
      }
    });
  }

  on<T>(event: string, handler: (payload: T) => void): void {
    this.connection.on(event, handler);
  }

  /** Executado após cada reconexão: o cliente descarta a projeção antiga e busca o estado autorizado. */
  onReconnected(handler: () => void): void {
    this.reconnectedHandlers.push(handler);
  }

  invoke<T>(method: string, ...args: unknown[]): Promise<T> {
    return this.connection.invoke<T>(method, ...args);
  }

  async start(isRetry = false): Promise<void> {
    if (this.stopped || this.connection.state !== HubConnectionState.Disconnected) {
      return;
    }
    this.state.set(isRetry ? 'reconectando' : 'conectando');
    try {
      await this.connection.start();
      this.state.set('conectado');
      if (isRetry) {
        this.reconnectedHandlers.forEach((h) => h());
      }
      this.startPing();
    } catch {
      this.state.set('desconectado');
      if (!this.stopped) {
        this.retryTimer = setTimeout(() => void this.start(true), 5000);
      }
    }
  }

  async stop(): Promise<void> {
    this.stopped = true;
    if (this.pingTimer) {
      clearInterval(this.pingTimer);
    }
    if (this.retryTimer) {
      clearTimeout(this.retryTimer);
    }
    await this.connection.stop();
    this.state.set('desconectado');
  }

  private startPing(): void {
    if (this.pingTimer) {
      return;
    }
    const ping = async () => {
      if (this.connection.state !== HubConnectionState.Connected) {
        return;
      }
      const started = performance.now();
      try {
        await this.connection.invoke('Ping');
        this.latencyMs.set(Math.round(performance.now() - started));
      } catch {
        this.latencyMs.set(null);
      }
    };
    void ping();
    this.pingTimer = setInterval(ping, 15000);
  }
}
