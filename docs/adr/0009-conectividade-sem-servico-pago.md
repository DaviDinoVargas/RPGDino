# ADR 0009 — Conectividade remota sem serviço pago obrigatório

**Status:** aceito · **Data:** 2026-12-04

## Contexto
Jogadores remotos precisam alcançar o servidor do mestre, muitas vezes atrás de CGNAT.

## Decisão
Na Fase 1, o convite lista automaticamente endereços de LAN e Tailscale detectados, um endereço público configurável e um QR Code por link. Adaptadores virtuais (WSL, Hyper-V, VMs) aparecem nas configurações, mas não no convite. O guia recomenda Tailscale (gratuito para uso pessoal) para jogo remoto.

## Alternativas
- **Relay próprio na nuvem**: resolve CGNAT, mas exige infraestrutura paga — fica como modo opcional futuro, nunca obrigatório.
- **UPnP automático**: frequentemente desativado e com riscos de segurança.

## Consequências
- O código da sala sozinho não localiza o servidor pela internet; o jogador precisa do link completo.
- Sem TLS na conexão direta (ver modelo de ameaças).
