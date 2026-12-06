# ADR 0006 — Comandos por HTTP e SignalR para notificações após o commit

**Status:** aceito · **Data:** 2026-12-04

## Contexto
A mesa precisa de tempo real sem comprometer consistência e auditoria.

## Decisão
Comandos que alteram estado vão pela API HTTP (validação, versão, idempotência, auditoria). Após o commit, eventos de domínio são despachados para assinantes que publicam no hub `/hubs/mesa` por grupos (`identidade`, `sala`, `sala:mestre`). Clientes tratam eventos como avisos e, após reconectar, consultam o estado atual em vez de confiar em eventos perdidos.

## Alternativas
- **Comandos pelo hub**: menos latência, mas duplica validação/erros e dificulta idempotência e testes. Será reavaliado para ações de alta frequência (movimento de tokens) na Fase 2.
- **Outbox persistente**: garantia de entrega, desnecessária enquanto servidor e banco estão no mesmo processo.

## Consequências
- Nenhum cliente é notificado de algo que não foi gravado.
- Um evento pode se perder numa queda de conexão; a recarga do estado resolve.
