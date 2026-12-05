# Nexus Web

Cliente web do Nexus Tabletop (Angular, Tailwind e SignalR). É a mesma interface usada pelo mestre no aplicativo desktop e pelos jogadores no navegador.

## Desenvolvimento

```powershell
npm install
npm start          # http://localhost:4200, com proxy de /api e /hubs para o servidor em 47110
npm test           # testes unitários (Vitest)
npm run build      # gera dist/, servido pelo nexus-server
```

O servidor local precisa estar rodando (`dotnet run --project src/Server/Nexus.Api`).

## Estrutura

- `src/app/ui` — design system: botões, painéis, campos, badges, diálogos, notificações.
- `src/app/core` — API, sessão, tempo real, i18n e preferências.
- `src/app/features/master` — telas do mestre (campanhas, salas, convites, configurações, auditoria).
- `src/app/features/player` — entrada por código e lobby da sala.
- `src/app/features/shared` — preferências e páginas comuns.
