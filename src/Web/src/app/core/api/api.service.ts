import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  AuditEntry,
  Campaign,
  CampaignDashboard,
  CampaignSummary,
  CreateRoom,
  Health,
  HostSettings,
  HostSettingsView,
  IdentityCredentials,
  IdentitySession,
  JoinResult,
  KnownIdentity,
  NetworkAddress,
  Problem,
  PublicRoom,
  RoomAdmin,
  RoomInvite,
  RoomLookup,
  RoomSession,
  RoomState,
  SaveCampaign,
  UpdateRoom,
} from './models';

/** Erro de API com o código estável enviado pelo servidor. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
    readonly fieldErrors?: Record<string, string[]>,
  ) {
    super(message);
  }

  static from(error: unknown): ApiError {
    if (error instanceof ApiError) {
      return error;
    }
    if (error instanceof HttpErrorResponse) {
      const body = error.error as Partial<Problem> | null;
      const code = body?.code ?? (error.status === 0 ? 'sem_conexao' : error.status === 429 ? 'muitas_tentativas' : 'erro');
      return new ApiError(error.status, code, body?.title ?? error.message, body?.errors);
    }
    return new ApiError(0, 'erro', String(error));
  }
}

/** Cliente tipado da API. Converte respostas de erro em ApiError. */
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  // ----- Servidor e identidade -----
  health = () => this.get<Health>('/api/health');
  openHostSession = () => this.post<IdentitySession>('/api/anfitriao/sessao', {});
  register = (displayName: string) => this.post<IdentityCredentials>('/api/identidades', { displayName });
  authenticate = (identityId: string, secret: string) =>
    this.post<IdentitySession>('/api/identidades/token', { identityId, secret });
  rename = (displayName: string) => this.put<{ displayName: string }>('/api/identidades/eu', { displayName });

  // ----- Campanhas (mestre) -----
  campaigns = (includeArchived = false) =>
    this.get<CampaignSummary[]>(`/api/campanhas${includeArchived ? '?incluirArquivadas=true' : ''}`);
  campaign = (id: string) => this.get<Campaign>(`/api/campanhas/${id}`);
  dashboard = (id: string) => this.get<CampaignDashboard>(`/api/campanhas/${id}/painel`);
  createCampaign = (body: SaveCampaign) => this.post<Campaign>('/api/campanhas', body);
  updateCampaign = (id: string, body: SaveCampaign) => this.put<Campaign>(`/api/campanhas/${id}`, body);
  archiveCampaign = (id: string) => this.post<Campaign>(`/api/campanhas/${id}/arquivar`, {});
  restoreCampaign = (id: string) => this.post<Campaign>(`/api/campanhas/${id}/restaurar`, {});
  duplicateCampaign = (id: string, name: string | null) => this.post<Campaign>(`/api/campanhas/${id}/duplicar`, { name });
  uploadCover = (id: string, file: File) => {
    const form = new FormData();
    form.append('arquivo', file);
    return this.put<Campaign>(`/api/campanhas/${id}/capa`, form);
  };
  coverUrl = (id: string, version: number) => `/api/campanhas/${id}/capa?v=${version}`;

  // ----- Salas (mestre) -----
  rooms = (campaignId: string) => this.get<RoomAdmin[]>(`/api/campanhas/${campaignId}/salas`);
  createRoom = (campaignId: string, body: CreateRoom) => this.post<RoomAdmin>(`/api/campanhas/${campaignId}/salas`, body);
  room = (id: string) => this.get<RoomAdmin>(`/api/salas/${id}`);
  updateRoom = (id: string, body: UpdateRoom) => this.put<RoomAdmin>(`/api/salas/${id}`, body);
  setRoomPassword = (id: string, password: string | null) => this.put<RoomAdmin>(`/api/salas/${id}/senha`, { password });
  invite = (id: string) => this.get<RoomInvite>(`/api/salas/${id}/convite`);
  roomCommand = (id: string, command: 'codigo' | 'pausar' | 'retomar' | 'encerrar', version?: number) =>
    this.command<RoomAdmin>(`/api/salas/${id}/${command}`, version);
  participantCommand = (
    roomId: string,
    participantId: string,
    command: 'aprovar' | 'rejeitar' | 'expulsar' | 'bloquear' | 'desbloquear',
  ) => this.command<RoomAdmin>(`/api/salas/${roomId}/participantes/${participantId}/${command}`);
  changeRole = (roomId: string, participantId: string, role: 'Player' | 'Spectator') =>
    this.put<RoomAdmin>(`/api/salas/${roomId}/participantes/${participantId}/papel`, { role });
  setPermission = (roomId: string, participantId: string, permission: string, allowed: boolean | null) =>
    this.put<RoomAdmin>(`/api/salas/${roomId}/participantes/${participantId}/permissoes`, { permission, allowed });

  // ----- Entrada e sessão (jogadores) -----
  publicRooms = () => this.get<PublicRoom[]>('/api/entrada/salas-publicas');
  lookup = (code: string) => this.get<RoomLookup>(`/api/entrada/${encodeURIComponent(code)}`);
  join = (code: string, password: string | null, asSpectator: boolean) =>
    this.post<JoinResult>('/api/entrada', { code, password, asSpectator });
  openRoomSession = (roomId: string) => this.post<RoomSession>(`/api/salas/${roomId}/sessao`, {});
  roomState = (roomId: string) => this.get<RoomState>(`/api/salas/${roomId}/estado`);

  // ----- Anfitrião e administração -----
  hostSettings = () => this.get<HostSettingsView>('/api/anfitriao/configuracoes');
  saveHostSettings = (settings: HostSettings) => this.put<HostSettingsView>('/api/anfitriao/configuracoes', settings);
  network = () => this.get<NetworkAddress[]>('/api/anfitriao/rede');
  audit = (campaignId?: string) =>
    this.get<AuditEntry[]>(`/api/administracao/auditoria${campaignId ? `?campanha=${campaignId}` : ''}`);
  identities = () => this.get<KnownIdentity[]>('/api/administracao/identidades');
  revokeIdentity = (id: string) => this.post<void>(`/api/administracao/identidades/${id}/revogar`, {});

  private get<T>(url: string): Promise<T> {
    return this.run(this.http.get<T>(url));
  }

  private post<T>(url: string, body: unknown): Promise<T> {
    return this.run(this.http.post<T>(url, body));
  }

  private put<T>(url: string, body: unknown): Promise<T> {
    return this.run(this.http.put<T>(url, body));
  }

  /** Comandos administrativos levam um identificador de operação para reenvio seguro. */
  private command<T>(url: string, expectedVersion?: number): Promise<T> {
    let headers = new HttpHeaders({ 'Idempotency-Key': crypto.randomUUID() });
    if (expectedVersion !== undefined) {
      headers = headers.set('X-Expected-Version', String(expectedVersion));
    }
    return this.run(this.http.post<T>(url, {}, { headers }));
  }

  private async run<T>(request: import('rxjs').Observable<T>): Promise<T> {
    try {
      return await firstValueFrom(request);
    } catch (error) {
      throw ApiError.from(error);
    }
  }
}
