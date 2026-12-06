# Arquitetura

O Nexus Tabletop é **local-first**: o computador do mestre roda o servidor, guarda todos os dados e entrega a interface. Jogadores usam apenas o navegador. Não há nuvem obrigatória, conta online nem serviço pago.

## C4 — Contexto

```mermaid
C4Context
  title Nexus Tabletop — contexto
  Person(mestre, "Mestre", "Prepara campanhas e conduz a sessão")
  Person(jogador, "Jogador", "Participa pelo navegador, sem instalar nada")
  System(nexus, "Nexus Tabletop", "Aplicativo desktop + servidor local + cliente web")
  System_Ext(tailscale, "Tailscale (opcional)", "Rede privada para jogar à distância sem abrir portas")
  Rel(mestre, nexus, "Usa o aplicativo desktop")
  Rel(jogador, nexus, "HTTP + WebSocket", "LAN, Tailscale ou IP público")
  Rel(jogador, tailscale, "Conecta-se à rede do mestre")
```

## C4 — Contêineres

```mermaid
C4Container
  title Nexus Tabletop — contêineres (computador do mestre)
  Person(mestre, "Mestre")
  Person(jogador, "Jogador")
  Container(desktop, "Aplicativo desktop", "Tauri 2 / Rust + WebView2", "Janela do mestre; inicia e acompanha o servidor")
  Container(servidor, "nexus-server", "ASP.NET Core 10", "API HTTP, SignalR, regras de negócio, entrega do cliente web")
  Container(web, "Cliente web", "Angular 22 + Tailwind", "Mesma interface para mestre e jogadores")
  ContainerDb(db, "nexus.db", "SQLite (WAL)", "Campanhas, salas, identidades, auditoria, idempotência")
  Container(arquivos, "Pasta de dados", "Sistema de arquivos", "Capas e futuros mapas, fichas, backups, logs, chave de assinatura")
  Rel(mestre, desktop, "Usa")
  Rel(desktop, servidor, "Processo filho; lê NEXUS_READY; --parent-pid")
  Rel(desktop, web, "Exibe http://127.0.0.1:47110")
  Rel(jogador, web, "Navegador")
  Rel(web, servidor, "REST + SignalR (/hubs/mesa)")
  Rel(servidor, db, "EF Core")
  Rel(servidor, arquivos, "Leitura e escrita")
```

## C4 — Componentes do servidor

```mermaid
flowchart LR
  subgraph Api["Nexus.Api (nexus-server)"]
    EP[Endpoints REST] --> SVC
    HUB[TableHub /hubs/mesa] --> SVC
    SEC[JWT, políticas, limites de taxa, CSP]
    NOT[Assinantes de eventos → SignalR]
    WD[ParentProcessWatchdog]
  end
  subgraph App["Nexus.Application"]
    SVC[Serviços: Identity, Campaign, Room, Invite, Administration]
    VAL[Validadores FluentValidation]
    ABS[Portas: repositórios, UoW, hasher, tokens, arquivos, rede]
  end
  subgraph Dom["Nexus.Domain"]
    AGG[Agregados: Campaign, Room/Participant, PlayerIdentity]
    PERM[Catálogo de permissões]
  end
  subgraph Infra["Nexus.Infrastructure"]
    EF[EF Core SQLite + migrações]
    REPO[Repositórios, UnitOfWork, OperationLog, despachante de eventos]
    STO[Arquivos, host.json, chave de assinatura]
    NET[Endereços de rede, QR Code, PBKDF2]
  end
  SVC --> AGG
  SVC --> ABS
  REPO -.implementa.-> ABS
  REPO --> EF
  REPO -- eventos pós-commit --> NOT
```

## Camadas

Monólito modular com Clean Architecture. As dependências apontam para dentro e são verificadas por testes de arquitetura (`tests/Nexus.ArchitectureTests`).

| Projeto | Responsabilidade | Pode depender de |
| --- | --- | --- |
| `Nexus.SharedKernel` | `Entity`, `AggregateRoot` (versão + eventos), exceções, `Guard` | — |
| `Nexus.Domain` | Regras de negócio puras, sem I/O | SharedKernel |
| `Nexus.Application` | Casos de uso, contratos, validação, portas | Domain |
| `Nexus.Infrastructure` | EF Core, arquivos, segurança, rede | Application |
| `Nexus.Api` | HTTP, SignalR, autenticação, hospedagem | todos |

Por que monólito: um único processo no computador do mestre, sem rede entre módulos, com transações locais. Os módulos das próximas fases (mapas, fichas, combate, automações) entram como novas pastas de domínio e aplicação, com seus próprios agregados.

## Fluxo de um comando

1. Endpoint recebe o comando; lê `X-Expected-Version` e `Idempotency-Key`.
2. Se a chave já foi usada, devolve o resultado gravado (`OperationLog`).
3. O serviço carrega o agregado, confere a versão e as permissões do ator e aplica o método de domínio.
4. O `UnitOfWork` grava agregado, auditoria e registro de idempotência **numa transação**; a coluna `Version` é token de concorrência.
5. Após o commit, os eventos de domínio são despachados para os assinantes, que notificam os clientes por SignalR.

## Dados locais

`%LOCALAPPDATA%\NexusTabletop` (ou `--data-dir` / `NEXUS_DATA_DIR`):

```
nexus.db            SQLite em modo WAL
Campaigns/{id}/     capa e, nas próximas fases, conteúdo da campanha
Maps/ Characters/ Creatures/ Systems/ Assets/ Sessions/
Backups/            reservado para a Fase 8 (exportação e restauração)
Logs/               nexus-AAAAMMDD.log, 14 dias
Settings/           host.json (configurações) e signing.key (assinatura dos tokens)
```

## Aplicativo desktop

O shell Tauri abre uma tela de abertura, inicia `server/nexus-server.exe` sem console, com `--parent-pid` e `--web-root`, e lê a saída padrão até a linha `NEXUS_READY http://127.0.0.1:<porta>`. Então navega a janela para a mesa. Se o servidor falhar, a tela de abertura mostra o motivo (porta ocupada, por exemplo). Ao fechar o aplicativo, o servidor percebe o fim do processo pai e desliga de forma ordenada. Uma segunda abertura apenas traz a janela existente para frente.

A janela carrega a interface pelo mesmo endereço que os jogadores usam; nenhuma API nativa do Tauri é exposta a essa página.

## Rede

| Modo | Como o jogador chega | Observações |
| --- | --- | --- |
| Rede local | `http://192.168.x.x:47110/entrar/CODIGO` | Exige ligar *Aceitar conexões da rede* e liberar o servidor no firewall do Windows. |
| Tailscale | `http://100.x.y.z:47110/...` | Recomendado à distância: sem abrir portas, funciona atrás de CGNAT. |
| IP público / domínio | Endereço configurado + redirecionamento de porta no roteador | Sem TLS nesta fase: prefira Tailscale. |
| Somente este computador | `ListenOnLan = false` | Padrão. O servidor escuta apenas em 127.0.0.1. |

Pendente: modo relay/túnel com TLS para quem não pode usar Tailscale (ver [roadmap](../roadmap.md)).
