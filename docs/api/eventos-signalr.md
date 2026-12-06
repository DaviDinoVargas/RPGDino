# Eventos SignalR

Hub único: **`/hubs/mesa`** (`TableHub`). Transporte preferencial WebSocket, com fallback automático do cliente SignalR. Enums trafegam como texto (`"Approved"`, `"Player"`…).

## Autenticação da conexão

O token vai na query string `access_token` (padrão do SignalR para WebSocket). Dois tipos de token abrem conexão:

| Token | Obtido em | Escopo |
| --- | --- | --- |
| Identidade | `POST /api/identidades/token` ou `POST /api/anfitriao/sessao` | Só o grupo `identidade:{id}` — usado pelo jogador enquanto aguarda aprovação. |
| Sala | `POST /api/salas/{id}/sessao` | Grupos da sala. Carrega `nexus:room`, `nexus:participant` e `nexus:gen`. |

Na conexão com token de sala o servidor revalida, contra o banco, se o participante continua aprovado e se a **geração de acesso** (`nexus:gen`) é a atual. Expulsão, bloqueio e troca de código incrementam a geração: tokens antigos deixam de abrir conexão mesmo antes de expirar. Se a validação falhar, o servidor envia `acessoRevogado` com motivo `sem_acesso` e encerra a conexão.

## Grupos

| Grupo | Quem entra |
| --- | --- |
| `identidade:{identityId}` | Toda conexão autenticada. |
| `sala:{roomId}` | Participantes aprovados da sala. |
| `sala:{roomId}:mestre` | Participantes com a permissão `sala.gerenciar`. |

## Eventos servidor → cliente

| Evento | Grupo | Carga | Quando |
| --- | --- | --- | --- |
| `presencaAlterada` | `sala:{id}` | `{ roomId, participantId, online }` | Primeira conexão ou última desconexão de um participante (várias abas contam como uma presença). |
| `salaAlterada` | `sala:{id}` | `{ roomId, version, reason }` | Mudança visível aos jogadores (participantes, status, permissões). O cliente chama `GetState()` para obter a projeção autorizada. |
| `salaAdministrativaAtualizada` | `sala:{id}:mestre` | `RoomAdmin` completo | Qualquer mudança na sala. O cliente aplica apenas se `version` for maior ou igual à atual. |
| `pedidoDeEntrada` | `sala:{id}:mestre` | `{ roomId, participantId, displayName, role }` | Jogador pediu para entrar numa sala com aprovação. |
| `decisaoDeEntrada` | `identidade:{id}` | `{ roomId, participantId, status }` | O mestre aprovou, recusou, expulsou ou bloqueou. |
| `acessoRevogado` | `identidade:{id}` ou `sala:{id}` | `{ roomId, reason }` | `Rejected`, `Kicked`, `Blocked`, `sala_encerrada`, `sem_acesso` ou `identidade_revogada` (este com `roomId` vazio). As conexões afetadas são abortadas em seguida. |

Os eventos são publicados **depois** do commit da transação (eventos de domínio despachados pelo `UnitOfWork`), então nenhum cliente recebe notícia de algo que não foi gravado.

## Métodos cliente → servidor

| Método | Retorno | Uso |
| --- | --- | --- |
| `Ping()` | `DateTimeOffset` (UTC) | Medir latência; o indicador de conexão da interface usa este valor. |
| `GetState()` | `RoomState` | Estado da sala filtrado pelas permissões do participante (ex.: sem `sala.participantes.ver`, a lista de membros vem vazia). |

## Reconexão

O cliente usa reconexão automática com espera crescente. Ao reconectar, ele **descarta a projeção local** e chama `GetState()` (jogador) ou recarrega a sala por HTTP (mestre). Eventos de presença recebidos durante uma recarga têm prioridade sobre a resposta, que pode ter sido calculada antes deles.

## Garantias e limites

- Toda ação que altera estado passa pela API HTTP, que valida permissão e versão (`X-Expected-Version`) e é idempotente com `Idempotency-Key`. O hub apenas distribui notificações e leituras.
- Não há reenvio de eventos perdidos: a fonte da verdade é o estado consultado após reconectar.
- Eventos de jogo (tokens, rolagens, chat) entram a partir da Fase 2 e seguirão o mesmo modelo: comando validado no servidor, evento após persistência.
