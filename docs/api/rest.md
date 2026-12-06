# API HTTP

Base: `http://<host>:47110`. JSON em camelCase; enums como texto. Erros seguem **Problem Details** (RFC 9457) com a extensão `code`:

| Status | `code` | Origem |
| --- | --- | --- |
| 400 | `dados_invalidos` | Corpo inválido (FluentValidation), com `errors` por campo. |
| 401 | `nao_autenticado` | Token ausente, expirado, ou identidade revogada. |
| 403 | `proibido` | Sem permissão (ex.: senha da sala incorreta, sala de outra pessoa). |
| 404 | `nao_encontrado` | Recurso inexistente. |
| 409 | código da regra | Regras de domínio: `conflito_de_versao`, `sala_cheia`, `sala_pausada`, `sala_encerrada`, `participante_bloqueado`, `espectadores_desativados`, `campanha_arquivada`, `codigo_invalido`… |
| 429 | — | Limite de taxa excedido. |

A referência interativa (OpenAPI + Scalar) fica em **`/api/docs`** quando o servidor roda em `Development` ou com `Nexus:ExposeApiDocs=true`.

## Convenções

| Cabeçalho | Uso |
| --- | --- |
| `Authorization: Bearer <token>` | Token de identidade, de anfitrião ou de sala. |
| `X-Expected-Version: <n>` | Concorrência otimista em comandos sobre campanhas e salas. Versão divergente → `409` com `code = conflito_de_versao`. |
| `Idempotency-Key: <uuid>` | Repetir o mesmo comando com a mesma chave devolve o resultado original sem reaplicá-lo. |

Políticas de autorização:

- **Anfitrião** — token emitido por `POST /api/anfitriao/sessao`, que só responde a requisições do próprio computador (loopback, `Host` local e sem cabeçalhos de proxy).
- **Autenticado** — qualquer identidade válida e não revogada.
- **Limites de taxa** — `identidade` (20/min por IP) e `entrada` (12/min por IP).

## Servidor

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/health` | público | `{ status, version, productName, language }` |

## Identidades

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| POST | `/api/identidades` | público, limite `identidade` | Cria identidade de jogador. Devolve `identityId`, `secret` (guardado pelo navegador) e um token. |
| POST | `/api/identidades/token` | público, limite `identidade` | Troca `identityId` + `secret` por um novo token. |
| GET | `/api/identidades/eu` | autenticado | Dados da identidade atual. |
| PUT | `/api/identidades/eu` | autenticado | Altera o nome exibido. |
| POST | `/api/anfitriao/sessao` | só do computador do mestre | Sessão do mestre (identidade de anfitrião criada na primeira vez). |

## Campanhas (anfitrião)

| Método | Rota | Descrição |
| --- | --- | --- |
| GET | `/api/campanhas?incluirArquivadas=true` | Lista. |
| POST | `/api/campanhas` | Cria. |
| GET | `/api/campanhas/{id}` | Detalhes. |
| PUT | `/api/campanhas/{id}` | Edita detalhes. |
| GET | `/api/campanhas/{id}/painel` | Campanha + salas + atividade recente. |
| POST | `/api/campanhas/{id}/arquivar` · `/restaurar` · `/duplicar` | Ciclo de vida. |
| GET · PUT | `/api/campanhas/{id}/capa` | Capa (PNG, JPEG ou WebP até 5 MB; o tipo é conferido pela assinatura do arquivo, não pela extensão). |

## Salas (anfitrião)

| Método | Rota | Descrição |
| --- | --- | --- |
| GET · POST | `/api/campanhas/{campaignId}/salas` | Lista e cria salas da campanha. |
| GET · PUT | `/api/salas/{id}` | Visão administrativa e configurações (nome, limite, pública, aprovação, espectadores). |
| PUT | `/api/salas/{id}/senha` | Define ou remove a senha (guardada com PBKDF2). |
| GET | `/api/salas/{id}/convite` | Código e links por endereço de rede (LAN, Tailscale, público, local). |
| POST | `/api/salas/{id}/codigo` | Gera novo código e invalida o anterior. |
| POST | `/api/salas/{id}/pausar` · `/retomar` · `/encerrar` | Status da sala. |
| POST | `/api/salas/{id}/participantes/{pid}/aprovar` · `/rejeitar` · `/expulsar` · `/bloquear` · `/desbloquear` | Moderação. |
| PUT | `/api/salas/{id}/participantes/{pid}/papel` | `Player` ou `Spectator`. |
| PUT | `/api/salas/{id}/participantes/{pid}/permissoes` | `{ permission, allowed }` com `true`, `false` ou `null` (volta ao padrão do papel). Negar vence. |

## Entrada de jogadores

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| GET | `/api/entrada/salas-publicas` | público, limite `entrada` | Salas públicas abertas. |
| GET | `/api/entrada/{codigo}` | público, limite `entrada` | Consulta a sala pelo código (com ou sem hífen). |
| POST | `/api/entrada` | autenticado, limite `entrada` | `{ code, password?, asSpectator }` → participação (`Pending` ou `Approved`). |
| POST | `/api/salas/{id}/sessao` | autenticado | Token de sala para o participante aprovado. |
| GET | `/api/salas/{id}/estado` | autenticado | Projeção da sala segundo as permissões do participante. |

## Anfitrião e administração

| Método | Rota | Descrição |
| --- | --- | --- |
| GET · PUT | `/api/anfitriao/configuracoes` | Porta, rede local, endereço público, idioma e nome exibido (`Settings/host.json`). |
| GET | `/api/anfitriao/rede` | Endereços IPv4 do computador classificados (LAN, Tailscale, virtual, outro). |
| GET | `/api/administracao/auditoria` | Registro de ações administrativas. |
| GET | `/api/administracao/identidades` | Jogadores conhecidos e as salas em que participam. |
| POST | `/api/administracao/identidades/{id}/revogar` | Revoga a identidade em todo o servidor. |
