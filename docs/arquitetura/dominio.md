# Modelo de domínio (Fase 1)

```mermaid
classDiagram
  direction LR
  class Campaign {
    CampaignId Id
    string Name
    CampaignDetails Details
    string? CoverImage
    bool IsArchived
    long Version
    Create() UpdateDetails() SetCoverImage()
    Archive() Restore() Duplicate()
  }
  class Room {
    RoomId Id
    CampaignId CampaignId
    string Name
    RoomCode AccessCode
    RoomStatus Status
    int MaxPlayers
    RoomVisibility Visibility
    bool RequireApproval
    bool AllowSpectators
    string? PasswordHash
    long Version
    RequestJoin() Approve() Reject() Kick() Block() Unblock()
    ChangeRole() SetPermission() Pause() Resume() Close() RegenerateCode()
  }
  class Participant {
    ParticipantId Id
    IdentityId IdentityId
    ParticipantRole Role
    ParticipantStatus Status
    int AccessGeneration
    PermissionOverride[] Overrides
    Can(permission) EffectivePermissions()
  }
  class PlayerIdentity {
    IdentityId Id
    string DisplayName
    string SecretHash
    bool IsHost
    bool IsRevoked
    Rename() Revoke()
  }
  class AuditEntry {
    DateTimeOffset At
    IdentityId Actor
    string Action
    string Target
    string? Details
  }
  Campaign "1" --> "*" Room : salas
  Room "1" *-- "*" Participant : participantes
  Participant --> PlayerIdentity : identidade
```

## Agregados e invariantes

**Campaign** — nome obrigatório (até 120 caracteres); campanha arquivada não é editada nem recebe salas novas; duplicar copia os detalhes, nunca as salas nem os participantes.

**Room** — a raiz que protege tudo que envolve acesso:

- Código de 8 caracteres sem ambiguidades visuais (alfabeto `ABCDEFGHJKMNPQRSTUVWXYZ23456789`), exibido como `XXXX-XXXX`, único no servidor.
- Limite de jogadores conta apenas aprovados com papel `Player`; espectadores não ocupam vaga. Não é possível reduzir o limite abaixo do número de aprovados.
- Sala pausada não aceita novos participantes; sala encerrada não aceita nada e desconecta todos, exceto o mestre.
- O papel `GameMaster` é exclusivo da identidade do anfitrião e não pode ser alterado nem expulso.
- Expulsar, bloquear e gerar novo código incrementam a **geração de acesso**, invalidando tokens de sala já emitidos.
- Pedido de alguém bloqueado é recusado na hora.

**Participant** — permissões efetivas = padrão do papel + sobrescritas individuais, com **negar vencendo permitir**. Só permissões do catálogo atribuível podem ser sobrescritas; `campanha.gerenciar` e `sala.gerenciar` são do mestre.

**PlayerIdentity** — identidade persistente sem cadastro: um segredo aleatório guardado no navegador (hash PBKDF2 no servidor). A identidade do anfitrião não pode ser revogada.

## Catálogo de permissões

| Permissão | Mestre | Jogador | Espectador |
| --- | :-: | :-: | :-: |
| `campanha.gerenciar` | ✔ | | |
| `sala.gerenciar` | ✔ | | |
| `sala.visualizar` | ✔ | ✔ | ✔ |
| `sala.participantes.ver` | ✔ | ✔ | ✔ |
| `chat.enviar` | ✔ | ✔ | |
| `dados.rolar` | ✔ | ✔ | |
| `mapa.visualizar` | ✔ | ✔ | ✔ |
| `token.mover.proprio` | ✔ | ✔ | |

Chat, dados, mapa e tokens já estão no catálogo para que o mestre possa configurá-los, mas os recursos em si chegam na Fase 2.

## Eventos de domínio

`CampaignCreated`, `CampaignArchived`, `RoomCreated`, `RoomCodeRegenerated`, `RoomStatusChanged`, `ParticipantJoinRequested`, `ParticipantDecided`, `ParticipantPermissionsChanged`, `IdentityRevoked`. São coletados pelos agregados e despachados só depois do commit.
