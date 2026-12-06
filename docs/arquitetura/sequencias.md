# Diagramas de sequência

## Abertura do aplicativo do mestre

```mermaid
sequenceDiagram
  actor M as Mestre
  participant D as Desktop (Tauri)
  participant S as nexus-server
  participant W as Cliente web
  M->>D: Abre pelo atalho
  D->>D: Mostra tela de abertura
  D->>S: Inicia processo (--parent-pid, --web-root)
  S->>S: Migra o banco, carrega host.json e chave de assinatura
  S-->>D: stdout "NEXUS_READY http://127.0.0.1:47110"
  D->>W: Navega a janela para a mesa
  W->>S: POST /api/anfitriao/sessao (loopback)
  S-->>W: Token de anfitrião
  Note over D,S: Ao fechar, o servidor vê o fim do processo pai e desliga
```

## Entrada de um jogador com aprovação

```mermaid
sequenceDiagram
  actor J as Jogador
  participant B as Navegador do jogador
  participant S as Servidor
  participant H as Hub /hubs/mesa
  participant M as Console do mestre
  J->>B: Abre o link /entrar/ABCD-2345
  B->>S: POST /api/identidades {displayName}
  S-->>B: identityId + secret + token (guardados no IndexedDB)
  B->>S: GET /api/entrada/ABCD-2345
  S-->>B: Nome da sala, campanha, exige senha?
  B->>S: POST /api/entrada {code, password?}
  S->>S: Room.RequestJoin → Pending; commit
  S->>H: pedidoDeEntrada → sala:{id}:mestre
  H-->>M: Notificação + console atualizado
  B->>H: Conecta com token de identidade (grupo identidade:{id})
  M->>S: POST .../participantes/{pid}/aprovar
  S->>S: Room.Approve; commit
  S->>H: decisaoDeEntrada → identidade:{id}
  H-->>B: Approved
  B->>S: POST /api/salas/{id}/sessao
  S-->>B: Token de sala (participante + geração)
  B->>H: Conecta com token de sala
  H->>H: Revalida participante e geração
  H-->>M: presencaAlterada (online)
  B->>H: GetState()
  H-->>B: Estado filtrado pelas permissões
```

## Expulsão

```mermaid
sequenceDiagram
  participant M as Console do mestre
  participant S as Servidor
  participant H as Hub
  participant B as Navegador do jogador
  M->>S: POST .../expulsar (X-Expected-Version)
  S->>S: Room.Kick: status Kicked, geração++ ; commit + auditoria
  S->>H: decisaoDeEntrada + acessoRevogado → identidade:{id}
  S->>H: Aborta as conexões de sala do participante
  H-->>B: acessoRevogado {reason: "Kicked"}
  B->>B: Esquece o token da sala e mostra "Sem acesso"
  Note over B,S: Tokens antigos falham: a geração não confere
```

## Reconexão

```mermaid
sequenceDiagram
  participant B as Cliente
  participant H as Hub
  B--xH: Conexão cai
  loop espera crescente
    B->>H: Tenta reconectar (token renovado se necessário)
  end
  H->>H: Valida participante e geração
  H-->>B: Conectado
  B->>H: GetState() — descarta a projeção local
  H-->>B: Estado atual
```
