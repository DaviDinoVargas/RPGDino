# ADR 0008: Angular com signals, Tailwind e design system próprio

**Status:** aceito · **Data:** 2026-12-04

## Contexto
A interface precisa parecer um produto comercial com identidade própria, ser acessível e servir mestre e jogadores.

## Decisão
Angular 22 (componentes standalone, signals, sem zone.js), Tailwind 4 com tokens CSS próprios (temas Abismo, Pergaminho e Alto contraste), Angular CDK para overlays e foco, ícones Lucide, fontes Alegreya, Alegreya Sans e Alegreya Sans SC empacotadas localmente (nada de CDN; ver [identidade visual](../design/identidade-visual.md)). i18n em tempo de execução (pt-BR e en), preferências locais (tema, tamanho do texto, redução de movimento).

## Alternativas
- **React/Vue**: equivalentes; Angular foi escolhido pela estrutura opinativa, DI e formulários robustos para os editores das próximas fases.
- **Biblioteca de componentes pronta (Material, PrimeNG)**: aceleraria telas, mas imporia a aparência de terceiros.

## Consequências
- Componentes base (`nx-*`) são a única forma de compor telas, mantendo consistência visual.
- CSP estrita: nada de scripts inline, inclusive no carregamento de CSS crítico.
