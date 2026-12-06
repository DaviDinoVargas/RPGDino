# ADR 0002 — Monólito modular com Clean Architecture em .NET

**Status:** aceito · **Data:** 2026-12-04

## Contexto
O produto terá muitos módulos (mapas, fichas, combate, automações) evoluindo por fases, todos rodando num único computador.

## Decisão
ASP.NET Core 10 em um único processo, dividido em SharedKernel, Domain, Application, Infrastructure e Api. Domínio sem dependências de I/O; regras de dependência verificadas por testes de arquitetura (NetArchTest). Analisadores com `TreatWarningsAsErrors`.

## Alternativas
- **Microsserviços**: complexidade operacional sem benefício num único PC.
- **Node.js/TypeScript no servidor**: compartilharia a linguagem com o cliente, mas .NET oferece desempenho, tipagem forte de ponta a ponta no servidor, EF Core maduro e publicação em executável único.

## Consequências
- Novos módulos entram como pastas de domínio/aplicação com agregados próprios, sem quebrar os existentes.
- Um único deploy, uma transação local por comando.
