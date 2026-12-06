# Roadmap

Entrega por fases (seção 36 da especificação). Cada fase termina com testes automatizados, sessão multiplayer real, merge em `main` e tag.

| Fase | Tema | Status |
| --- | --- | --- |
| 1 | **Fundação** — arquitetura, repositório, banco, desktop, servidor local, campanhas, salas, multiplayer, autenticação, permissões, design system | ✔ v0.1.0 |
| 2 | Mesa virtual — mapa, grade, tokens em tempo real, dados, chat | próxima |
| 3 | Sistemas e personagens — editor de sistemas, atributos, fichas, inventário | |
| 4 | Combate — iniciativa, ataques, dano, condições, vida oculta, áreas | |
| 5 | Editor de mapas avançado — terrenos com propriedades, camadas, iluminação, neblina | |
| 6 | Automação — gatilhos e efeitos | |
| 7 | Narrativa e ambientação — atlas, escudo do mestre, áudio | |
| 8 | Refinamento — exportação/restauração, backups, desempenho | |

## Pendências conhecidas (backlog)

| Item | Fase prevista |
| --- | --- |
| Exportar e restaurar campanha; backups automáticos na pasta `Backups/` | 8 |
| Modo relay/túnel opcional com TLS para quem não pode usar Tailscale | 8 |
| HTTPS na rede local (CA local opcional) | 8 |
| Limite de mensagens por conexão SignalR | 2 |
| Comandos de alta frequência pelo hub (movimento de tokens) | 2 |
| Editor de sistemas (o campo "sistema" é só rótulo) | 3 |
| Assinatura de código do instalador | 8 |
| Atualização automática do aplicativo | 8 |
| Testes de interface ponta a ponta automatizados (Playwright) | 2 |
