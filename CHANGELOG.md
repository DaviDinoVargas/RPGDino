# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/); versões seguem [SemVer](https://semver.org/lang/pt-BR/).

## [Não lançado]

### Alterado
- Nova identidade visual: paleta quente, família Alegreya, monograma próprio, navegação do mestre em coluna lateral, campanhas em estante de tomos, convite em canhoto e configurações em ficha. Detalhes em [identidade visual](docs/design/identidade-visual.md).
- Textos da interface revisados em português e inglês, com plural correto.
- Tela de abertura e ícones do aplicativo desktop com a marca nova.
- O servidor passa a escutar apenas neste computador (`127.0.0.1`) por padrão; a rede local é ligada pelo mestre em Configurações. Instalações novas não disparam o aviso do firewall do Windows.

## [0.1.0] - 2026-12-06 (Fase 1: Fundação)

### Adicionado
- Servidor local ASP.NET Core 10 com SQLite (WAL), migrações, pasta de dados própria e logs diários.
- Domínio de campanhas (criar, editar, capa, arquivar, restaurar, duplicar) e salas (código de convite, senha, limite, sala pública, aprovação, espectadores, pausar, retomar, encerrar).
- Identidade de jogador sem cadastro, sessão do mestre restrita ao próprio computador, tokens JWT com geração de acesso.
- Permissões por papel com sobrescritas individuais (negar vence) e auditoria de ações administrativas.
- Tempo real com SignalR: pedidos de entrada, aprovação, presença, expulsão e encerramento.
- Convites com links por rede (LAN, Tailscale, endereço público) e QR Code.
- Concorrência otimista por versão e comandos idempotentes.
- Cliente Angular com design system próprio (temas Abismo, Pergaminho e Alto contraste), i18n pt-BR/en e preferências de acessibilidade.
- Aplicativo desktop Tauri 2 que inicia e acompanha o servidor, com instalador NSIS e script de atalho na Área de Trabalho.
- CI com build e testes do servidor e do cliente.
- Documentação: arquitetura (C4), domínio, sequências, API, eventos SignalR, modelo de ameaças, ADRs e guias.
