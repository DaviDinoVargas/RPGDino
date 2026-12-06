# ADR 0004 — Tauri 2 para o aplicativo desktop

**Status:** aceito · **Data:** 2026-12-04

## Contexto
O mestre precisa de um aplicativo instalável, com atalho, que suba o servidor e mostre a interface.

## Decisão
Shell Tauri 2 (Rust + WebView2). O shell inicia `nexus-server.exe` (executável único autocontido) como processo filho sem console, espera a linha `NEXUS_READY` e navega a janela para o servidor local. O servidor recebe `--parent-pid` e desliga quando o shell termina. Instalador NSIS por usuário.

## Alternativas
- **Electron**: pacote de ~150 MB a mais, Chromium próprio e maior superfície de ataque.
- **.NET MAUI/WPF com WebView2**: viável, mas acopla a UI desktop ao Windows e duplica caminhos de navegação.
- **Só o servidor + navegador padrão**: experiência pior (aba solta, sem atalho dedicado, servidor órfão).

## Consequências
- Exige Rust e WebView2 para compilar/rodar (WebView2 já vem no Windows 10/11).
- A interface do mestre é a mesma dos jogadores, servida pelo mesmo endereço; nenhuma API nativa é exposta à página.
