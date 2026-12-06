# ADR 0007 — Concorrência otimista por versão e comandos idempotentes

**Status:** aceito · **Data:** 2026-12-04

## Contexto
O mestre pode ter várias abas abertas; redes instáveis causam reenvios.

## Decisão
Cada agregado tem `Version` (token de concorrência do EF). Comandos enviam `X-Expected-Version`; divergência retorna `409 conflito_de_versao` e o cliente recarrega. `Idempotency-Key` registra o resultado do comando na mesma transação; repetir a chave devolve o resultado gravado.

## Consequências
- Nenhuma alteração silenciosa sobre dados desatualizados.
- O cliente gera uma chave por intenção de ação (não por tentativa de rede).
