# Modelo de ameaças (Fase 1)

Escopo: servidor local do mestre, cliente web, aplicativo desktop e dados em disco. Método: STRIDE por fronteira de confiança.

## Ativos

- Campanhas e conteúdo do mestre (no futuro: segredos de mapa, fichas, vida de monstros).
- Controle da mesa: quem é mestre, quem entra, quem é expulso.
- Identidades dos jogadores e seus segredos.
- O computador do mestre (o servidor roda nele).

## Fronteiras de confiança

```mermaid
flowchart LR
  subgraph PC["Computador do mestre (confiável)"]
    D[Desktop] --> S[nexus-server]
    S --> DB[(nexus.db + Settings/signing.key)]
  end
  subgraph Rede["Rede (não confiável)"]
    J[Navegadores dos jogadores]
  end
  J -- HTTP/WebSocket --> S
```

Tudo que chega pela rede é tratado como hostil, inclusive de jogadores aprovados.

## Ameaças e mitigações

| # | STRIDE | Ameaça | Mitigação | Estado |
| --- | --- | --- | --- | --- |
| T1 | Spoofing | Jogador se passar pelo mestre | Sessão de anfitrião só para requisições de loopback, com `Host` local e **sem** `X-Forwarded-*`/`Forwarded` (um túnel instalado no PC do mestre não vira mestre). Testado com endereços remotos simulados. | ✔ |
| T2 | Spoofing | Jogador se passar por outro jogador | Identidade = id + segredo aleatório de 256 bits; servidor guarda só o hash PBKDF2-SHA256 (120 mil iterações). | ✔ |
| T3 | Spoofing | Token roubado continuar válido após expulsão | Token de sala carrega a geração de acesso; expulsar/bloquear/novo código incrementam a geração; o hub revalida no banco a cada conexão. Tokens de sala duram 2 h. | ✔ |
| T4 | Spoofing | Identidade revogada seguir usando um token válido | `OnTokenValidated` consulta o banco e rejeita identidades revogadas em toda requisição. | ✔ |
| T5 | Tampering | Alterações concorrentes sobrescreverem dados | Versão por agregado como token de concorrência; `X-Expected-Version` nos comandos; `409` em conflito. | ✔ |
| T6 | Tampering | Repetição de comandos (duplo clique, reenvio) | `Idempotency-Key` com registro da operação na mesma transação. | ✔ |
| T7 | Tampering | Upload malicioso (ex.: HTML/SVG como "imagem") | Tipo detectado pela assinatura binária (PNG/JPEG/WebP), limite de 5 MB, nome de arquivo gerado pelo servidor, caminho protegido contra *path traversal*, `X-Content-Type-Options: nosniff`. | ✔ |
| T8 | Repudiation | Mestre não saber quem fez o quê | Auditoria de ações administrativas com ator, alvo e horário, visível na tela de auditoria. | ✔ |
| T9 | Information disclosure | Jogador ver dados que não deveria | O servidor filtra o estado por permissão (`GetState`); visão administrativa só para o grupo `sala:{id}:mestre`; permissões revalidadas a cada ação. | ✔ |
| T10 | Information disclosure | Tráfego legível na rede | Sem TLS nesta fase. Recomendado: Tailscale (cifrado ponta a ponta) para jogo remoto. | ⚠ pendente |
| T11 | Information disclosure | Chave de assinatura exposta | `Settings/signing.key` (64 bytes aleatórios) fica na pasta de dados do usuário; nunca sai do servidor. | ✔ |
| T12 | Denial of service | Força bruta em códigos/senhas de sala | Código com ~40 bits de entropia, limite de 12 tentativas/min por IP na entrada e 20/min na criação de identidades. | ✔ |
| T13 | Denial of service | Flood de conexões | Limites de taxa nos endpoints públicos; upload de capa limitado; mensagens SignalR até 64 KB. Limite de mensagens por conexão: pendente (Fase 2, com os eventos de jogo). | ⚠ parcial |
| T14 | Elevation of privilege | Jogador executar ação de mestre | Políticas de autorização em todos os endpoints administrativos; papel `GameMaster` exclusivo do anfitrião; permissões efetivas com negar vencendo. | ✔ |
| T15 | Elevation of privilege | Página remota acessar APIs nativas do desktop | A janela carrega a interface por HTTP e nenhuma capacidade Tauri é concedida a ela. | ✔ |
| T16 | Elevation of privilege | XSS no cliente | Angular escapa conteúdo por padrão; CSP `script-src 'self'` sem `unsafe-inline`; sem `innerHTML` com dados de usuário. | ✔ |
| T17 | Clickjacking | Interface embutida em outro site | `X-Frame-Options: DENY` e `frame-ancestors 'none'`. | ✔ |

## Riscos aceitos nesta fase

- **Sem HTTPS na rede local**: certificados confiáveis para IPs privados exigem uma CA local instalada nos jogadores. Será tratado junto do modo relay/túnel.
- **Quem tem acesso ao PC do mestre tem acesso à mesa**: é o modelo local-first; o sistema operacional protege a pasta de dados.
- **Firewall do Windows**: o servidor nasce escutando só em `127.0.0.1`, sem expor portas. Só ao ligar *Aceitar conexões da rede* o Windows pergunta se ele pode aceitar conexões; recusar impede jogadores na rede, sem afetar o uso local.

## Revisão

Este documento é revisado a cada fase. Próximos itens: eventos de jogo com validação no servidor (Fase 2), exposição seletiva de vida e segredos (Fase 4), automações em sandbox (Fase 6), exportação e restauração assinadas (Fase 8).
