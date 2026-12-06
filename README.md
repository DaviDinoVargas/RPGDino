# Nexus Tabletop

Mesa virtual para RPG de mesa, **local-first** e independente de sistema. O mestre instala o aplicativo no próprio computador, que passa a hospedar a mesa; os jogadores entram pelo navegador, sem instalar nada e sem criar conta. Nenhum serviço pago ou nuvem obrigatória.

> **Versão 0.1.0 — Fase 1 (Fundação).** Campanhas, salas, convites, entrada de jogadores em tempo real, permissões e aplicativo desktop. Mapas, fichas e combate chegam nas próximas fases — veja o [roadmap](docs/roadmap.md).

## O que já funciona

- **Aplicativo desktop** (Windows) que inicia o servidor local, abre a mesa do mestre e desliga tudo junto ao fechar.
- **Campanhas** com capa, detalhes e história; arquivar, restaurar e duplicar.
- **Salas** com código de convite, senha, limite de jogadores, sala pública, aprovação de entrada e espectadores; pausar, retomar e encerrar.
- **Convites** com links por rede detectada (rede local, Tailscale, endereço público) e QR Code.
- **Jogadores pelo navegador**, com identidade persistente sem cadastro e reconexão automática.
- **Tempo real**: pedidos de entrada, aprovação, presença online, expulsão e encerramento chegam na hora.
- **Permissões** por papel (mestre, jogador, espectador) com ajustes individuais, e **auditoria** das ações administrativas.
- **Interface** com identidade visual própria, três temas (incluindo alto contraste), tamanho de texto ajustável, redução de movimento e idiomas pt-BR e inglês.

## Começando

**Mestre:** instale `Nexus Tabletop_0.1.0_x64-setup.exe`, abra o aplicativo, crie uma campanha e uma sala e envie o link do convite. Detalhes em [instalação](docs/guias/instalacao.md) e [configuração](docs/guias/configuracao.md).

**Jogador:** abra o link recebido e informe seu nome. Veja o [guia do jogador](docs/guias/jogador.md).

**Desenvolvedor:**

```powershell
./tools/build-desktop.ps1     # cliente web + servidor + aplicativo desktop + instalador
./tools/criar-atalho.ps1      # atalho na Área de Trabalho
```

## Tecnologia

| Parte | Stack |
| --- | --- |
| Servidor | .NET 10, ASP.NET Core, SignalR, EF Core + SQLite, FluentValidation, Serilog |
| Cliente | Angular 22 (signals, sem zone.js), Tailwind 4, Angular CDK, Lucide |
| Desktop | Tauri 2 (Rust + WebView2), instalador NSIS |
| Qualidade | xUnit v3, NetArchTest, Vitest, analisadores com avisos tratados como erro, GitHub Actions |

## Documentação

| Tema | Documento |
| --- | --- |
| Arquitetura e C4 | [docs/arquitetura/visao-geral.md](docs/arquitetura/visao-geral.md) |
| Domínio | [docs/arquitetura/dominio.md](docs/arquitetura/dominio.md) |
| Sequências | [docs/arquitetura/sequencias.md](docs/arquitetura/sequencias.md) |
| API HTTP | [docs/api/rest.md](docs/api/rest.md) |
| Eventos SignalR | [docs/api/eventos-signalr.md](docs/api/eventos-signalr.md) |
| Modelo de ameaças | [docs/seguranca/modelo-de-ameacas.md](docs/seguranca/modelo-de-ameacas.md) |
| Decisões (ADRs) | [docs/adr](docs/adr/README.md) |
| Guias | [mestre](docs/guias/mestre.md) · [jogador](docs/guias/jogador.md) · [instalação](docs/guias/instalacao.md) · [configuração](docs/guias/configuracao.md) · [sistemas](docs/guias/sistemas.md) |
| Testes | [docs/testes.md](docs/testes.md) |
| Roadmap e changelog | [docs/roadmap.md](docs/roadmap.md) · [CHANGELOG.md](CHANGELOG.md) |
| Contribuição | [CONTRIBUTING.md](CONTRIBUTING.md) |

## Estrutura

```
src/Server/   Nexus.SharedKernel · Domain · Application · Infrastructure · Api (nexus-server)
src/Web/      cliente Angular (mestre e jogadores)
src/Desktop/  shell Tauri e tela de abertura
tests/        unidade, integração e arquitetura
tools/        build do aplicativo e criação do atalho
docs/         documentação
```

## Licença

Todos os direitos reservados © DaviDinoVargas.
