import { ParticipantRole, ParticipantStatus, RoomStatus } from '../../core/api/models';
import { TranslationKey } from '../../core/i18n/pt-br';
import { BadgeTone } from '../../ui/badge';

export const ROOM_STATUS: Record<RoomStatus, { key: TranslationKey; tone: BadgeTone }> = {
  Open: { key: 'sala.status.Open', tone: 'sucesso' },
  Paused: { key: 'sala.status.Paused', tone: 'alerta' },
  Closed: { key: 'sala.status.Closed', tone: 'neutro' },
};

export const PARTICIPANT_STATUS: Record<ParticipantStatus, { key: TranslationKey; tone: BadgeTone }> = {
  Pending: { key: 'participante.status.Pending', tone: 'destaque' },
  Approved: { key: 'participante.status.Approved', tone: 'sucesso' },
  Rejected: { key: 'participante.status.Rejected', tone: 'neutro' },
  Kicked: { key: 'participante.status.Kicked', tone: 'alerta' },
  Blocked: { key: 'participante.status.Blocked', tone: 'perigo' },
};

export const ROLE: Record<ParticipantRole, TranslationKey> = {
  GameMaster: 'participante.papel.GameMaster',
  Player: 'participante.papel.Player',
  Spectator: 'participante.papel.Spectator',
};
