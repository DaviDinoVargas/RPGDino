// Contratos da API do servidor do mestre (espelham os records do .NET).

export type CampaignStatus = 'Active' | 'Archived';
export type RoomStatus = 'Open' | 'Paused' | 'Closed';
export type RoomVisibility = 'Private' | 'Public';
export type ParticipantRole = 'GameMaster' | 'Player' | 'Spectator';
export type ParticipantStatus = 'Pending' | 'Approved' | 'Rejected' | 'Kicked' | 'Blocked';

export interface Health {
  status: string;
  version: string;
  productName: string;
  language: string;
}

export interface IdentitySession {
  identityId: string;
  displayName: string;
  isHost: boolean;
  accessToken: string;
  expiresAt: string;
}

export interface IdentityCredentials {
  identityId: string;
  displayName: string;
  secret: string;
  accessToken: string;
  expiresAt: string;
}

export interface CampaignSummary {
  id: string;
  name: string;
  gameSystem: string;
  setting: string;
  status: CampaignStatus;
  hasCover: boolean;
  updatedAt: string;
  roomCount: number;
  version: number;
}

export interface Campaign {
  id: string;
  name: string;
  description: string;
  gameSystem: string;
  setting: string;
  story: string;
  status: CampaignStatus;
  hasCover: boolean;
  createdAt: string;
  updatedAt: string;
  version: number;
}

export interface SaveCampaign {
  name: string;
  description?: string;
  gameSystem?: string;
  setting?: string;
  story?: string;
  expectedVersion?: number;
}

export interface DashboardRoom {
  id: string;
  name: string;
  status: RoomStatus;
  accessCode: string;
  approvedPlayers: number;
  maxPlayers: number;
  pendingRequests: number;
}

export interface Activity {
  occurredAt: string;
  action: string;
  targetType: string;
  details: string | null;
}

export interface CampaignDashboard {
  campaign: Campaign;
  rooms: DashboardRoom[];
  recentActivity: Activity[];
}

export interface ParticipantAdmin {
  id: string;
  identityId: string;
  displayName: string;
  role: ParticipantRole;
  status: ParticipantStatus;
  requestedAt: string;
  decidedAt: string | null;
  online: boolean;
  effectivePermissions: string[];
  permissionOverrides: Record<string, boolean>;
}

export interface RoomAdmin {
  id: string;
  campaignId: string;
  name: string;
  accessCode: string;
  accessCodeGeneratedAt: string;
  hasPassword: boolean;
  maxPlayers: number;
  visibility: RoomVisibility;
  allowSpectators: boolean;
  requireApproval: boolean;
  status: RoomStatus;
  version: number;
  participants: ParticipantAdmin[];
}

export interface CreateRoom {
  name: string;
  maxPlayers: number;
  visibility: RoomVisibility;
  allowSpectators: boolean;
  requireApproval: boolean;
  password?: string | null;
}

export interface UpdateRoom {
  name: string;
  maxPlayers: number;
  visibility: RoomVisibility;
  allowSpectators: boolean;
  requireApproval: boolean;
  expectedVersion?: number;
}

export interface InviteLink {
  kind: 'lan' | 'tailscale' | 'direto' | 'local' | 'outro';
  label: string;
  url: string;
  qrSvg: string;
}

export interface RoomInvite {
  accessCode: string;
  accessCodeDisplay: string;
  listeningOnLan: boolean;
  links: InviteLink[];
}

export interface RoomLookup {
  name: string;
  campaignName: string;
  status: RoomStatus;
  requiresPassword: boolean;
  allowSpectators: boolean;
}

export interface PublicRoom {
  name: string;
  campaignName: string;
  accessCode: string;
  requiresPassword: boolean;
  players: number;
  maxPlayers: number;
}

export interface JoinResult {
  roomId: string;
  participantId: string;
  status: ParticipantStatus;
  role: ParticipantRole;
}

export interface RoomSession {
  roomId: string;
  participantId: string;
  role: ParticipantRole;
  permissions: string[];
  accessToken: string;
  expiresAt: string;
}

export interface Member {
  participantId: string;
  displayName: string;
  role: ParticipantRole;
  online: boolean;
}

export interface RoomState {
  roomId: string;
  roomName: string;
  campaignName: string;
  status: RoomStatus;
  version: number;
  me: {
    participantId: string;
    displayName: string;
    role: ParticipantRole;
    status: ParticipantStatus;
    permissions: string[];
  };
  members: Member[];
}

export interface HostSettings {
  port: number;
  listenOnLan: boolean;
  publicAddress: string | null;
  language: string;
  productName: string;
}

export interface HostSettingsView {
  settings: HostSettings;
  activePort: number;
  activeListenOnLan: boolean;
  restartRequired: boolean;
}

export interface NetworkAddress {
  address: string;
  kind: 'Lan' | 'Tailscale' | 'Other' | 'Virtual';
  interfaceName: string;
}

export interface AuditEntry {
  id: number;
  occurredAt: string;
  actorId: string;
  action: string;
  targetType: string;
  targetId: string;
  details: string | null;
  campaignId: string | null;
}

export interface KnownIdentity {
  identityId: string;
  displayName: string;
  createdAt: string;
  lastSeenAt: string;
  revoked: boolean;
  rooms: string[];
}

/** Corpo de erro (ProblemDetails) devolvido pelo servidor. */
export interface Problem {
  status: number;
  title: string;
  code?: string;
  errors?: Record<string, string[]>;
}

export const ASSIGNABLE_PERMISSIONS = [
  'sala.visualizar',
  'sala.participantes.ver',
  'chat.enviar',
  'dados.rolar',
  'mapa.visualizar',
  'token.mover.proprio',
] as const;
