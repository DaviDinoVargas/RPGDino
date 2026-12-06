/**
 * Presença recebida por evento vence a lida numa resposta HTTP/hub que pode ter sido calculada antes dele.
 * Sem isso, uma recarga disparada pela aprovação de um jogador pode chegar depois do evento
 * "presencaAlterada" e marcá-lo como offline. Limpe ao reconectar: o estado buscado passa a ser a verdade.
 */
export class PresenceOverlay {
  private readonly known = new Map<string, boolean>();

  record(participantId: string, online: boolean): void {
    this.known.set(participantId, online);
  }

  reset(): void {
    this.known.clear();
  }

  apply<T extends { online: boolean }>(items: readonly T[], idOf: (item: T) => string): T[] {
    return items.map((item) => {
      const online = this.known.get(idOf(item));
      return online === undefined || online === item.online ? item : { ...item, online };
    });
  }
}
