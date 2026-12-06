# Guia de contribuição

## Fluxo de branches

- `main` — versões publicadas (uma tag por fase: `v0.1.0`, `v0.2.0`…).
- `develop` — integração.
- `feature/<modulo>` — um módulo por branch, com vários commits pequenos; entra em `develop` com `merge --no-ff`.

## Commits

Mensagens em português, no padrão *Conventional Commits*:

```
feat(salas): console do mestre com convites e QR Code
fix(web): resolve dependências do inicializador antes do primeiro await
test(dominio): cobre expulsão e geração de acesso
docs(adr): registra decisão sobre o shell desktop
```

Tipos: `feat`, `fix`, `test`, `docs`, `refactor`, `perf`, `chore`, `ci`, `build`.

## Antes de abrir um PR

```powershell
dotnet build NexusTabletop.slnx -c Release     # analisadores tratam avisos como erro
dotnet test --solution NexusTabletop.slnx
cd src/Web; npx ng test --watch=false; npx ng build
```

## Convenções de código

- **Servidor**: regras de negócio no domínio (métodos dos agregados), nunca nos endpoints. Serviços da aplicação orquestram, validam e auditam. Toda alteração de agregado passa pelo `UnitOfWork`.
- **Cliente**: componentes standalone com signals e `OnPush`; telas compostas com os componentes `nx-*` de `src/app/ui`; todo texto visível vem do i18n (`pt-br.ts` define as chaves, `en.ts` precisa cobrir todas).
- **Segurança**: nenhuma decisão de permissão no cliente é confiável; o servidor sempre revalida.
- Novas decisões arquiteturais ganham um ADR em `docs/adr`.
