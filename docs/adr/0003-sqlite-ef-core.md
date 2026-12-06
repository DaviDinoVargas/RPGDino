# ADR 0003 — SQLite com EF Core e pasta de dados própria

**Status:** aceito · **Data:** 2026-12-04

## Contexto
Os dados precisam sobreviver a reinícios e quedas, sem instalar um banco separado.

## Decisão
SQLite em modo WAL (`nexus.db`) via EF Core com migrações versionadas. Arquivos binários (capas, futuramente mapas e assets) ficam em pastas ao lado do banco, em `%LOCALAPPDATA%\NexusTabletop` ou no caminho de `--data-dir`. Objetos de valor e coleções pequenas (ex.: sobrescritas de permissão) são mapeados como *owned types*.

## Alternativas
- **LiteDB / arquivos JSON**: sem transações e migrações robustas.
- **PostgreSQL embutido**: pesado para distribuir e manter.

## Consequências
- Backup = copiar a pasta (exportação/restauração formal na Fase 8).
- Migrações aplicadas na inicialização, com trava do EF para evitar execução concorrente.
