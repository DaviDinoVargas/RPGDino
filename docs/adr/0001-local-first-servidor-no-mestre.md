# ADR 0001 — Local-first com servidor no computador do mestre

**Status:** aceito · **Data:** 2026-12-04

## Contexto
A especificação exige funcionar sem serviços pagos, com dados sob controle do mestre e jogadores entrando apenas pelo navegador.

## Decisão
O aplicativo do mestre inicia um servidor HTTP local que guarda os dados, aplica as regras e entrega a interface web. Jogadores conectam-se a ele pela rede (LAN, Tailscale ou IP público).

## Alternativas
- **Servidor na nuvem**: simplifica a conectividade, mas cria custo recorrente, dependência externa e dados fora do controle do mestre.
- **P2P via WebRTC**: sem servidor central, porém com sinalização externa, NAT traversal frágil e autoridade distribuída difícil de proteger.

## Consequências
- O mestre precisa estar com o aplicativo aberto para os jogadores jogarem.
- Conectividade remota depende de rede privada (Tailscale) ou redirecionamento de porta; um modo relay opcional fica no roadmap.
- Toda regra de negócio tem um único árbitro: o servidor do mestre.
