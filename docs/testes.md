# Testes

| Projeto | Tipo | Cobre |
| --- | --- | --- |
| `tests/Nexus.UnitTests` | Unidade (xUnit v3) | Agregados (campanhas, salas, código, permissões), hash de segredos, assinatura de imagens, classificação de rede. |
| `tests/Nexus.IntegrationTests` | Integração | Persistência real em SQLite temporário; API completa em memória (`WebApplicationFactory`) com clientes "remotos" simulados; SignalR via long polling; entrega do cliente web; desligamento pelo processo pai. |
| `tests/Nexus.ArchitectureTests` | Arquitetura (NetArchTest) | Dependências entre camadas. |
| `src/Web/**/*.spec.ts` | Unidade (Vitest) | Formatação de código de sala, paridade dos dicionários de idioma, sobreposição de presença. |

## Executar

```powershell
dotnet test --solution NexusTabletop.slnx        # usa Microsoft Testing Platform (global.json)
cd src/Web; npx ng test --watch=false
```

## Fluxos cobertos de ponta a ponta (servidor)

- Mestre só por loopback; requisições com cabeçalhos de proxy são recusadas.
- Jogador cria identidade, consulta a sala, entra com senha, aguarda aprovação e recebe a decisão por SignalR.
- Expulsão e bloqueio invalidam tokens antigos e derrubam conexões; identidade revogada perde acesso imediato.
- Conflito de versão retorna 409; repetição com a mesma `Idempotency-Key` não duplica efeitos.
- Reiniciar o servidor sobre a mesma pasta preserva campanhas, salas e aprovações.

## Validação manual da Fase 1

Sessão real com o servidor publicado, mestre em `localhost` e jogadores por endereços de rede: criação de campanha e sala, entrada com aprovação em tempo real, presença, expulsão, encerramento e reconexão. Problemas encontrados nessa sessão (arquivos estáticos capturados pelo fallback do SPA, CSS crítico bloqueado pela CSP, presença sobrescrita por recarga) viraram correções com teste.

## Próximos passos

Testes de interface ponta a ponta com Playwright (Fase 2) cobrindo mestre e dois jogadores simultâneos.
