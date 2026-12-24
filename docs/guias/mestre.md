# Guia do mestre (Fase 1)

## Campanhas

Em **Campanhas**, crie uma campanha com nome e, se quiser, sistema de regras, ambientação e descrição. Na página da campanha você pode editar os detalhes, a história, trocar a capa (PNG, JPEG ou WebP até 5 MB), duplicar ou arquivar. Campanhas arquivadas saem da lista principal (ligue *Arquivadas* no topo da estante) e podem ser restauradas sem perda de dados.

## Salas

Uma campanha pode ter várias salas (ex.: "Mesa principal" e "Sessão extra"). Ao criar uma sala você define:

- **Limite de jogadores**: espectadores não contam.
- **Senha**: pedida só na primeira entrada de cada jogador.
- **Sala pública**: aparece na lista da tela de entrada deste servidor.
- **Aprovar cada entrada**: novos jogadores esperam sua decisão; quem já foi aprovado volta direto.
- **Permitir espectadores**.

## Convidando jogadores

No console da sala, a seção **Convite** mostra o código (ex.: `ABCD-2345`), os links por rede e um QR Code. Envie o link completo: pela internet, o código sozinho não encontra o seu computador. *Gerar novo código* invalida o convite anterior sem derrubar quem já está na sala.

## Durante a sessão

- **Pedidos de entrada** chegam em tempo real com um aviso. Aprove ou recuse.
- **Participantes** mostra quem está online. Para cada jogador você pode mudar o papel (jogador/espectador), ajustar permissões individuais, expulsar (pode pedir para voltar) ou bloquear (pedidos futuros são recusados).
- **Pausar** impede novas entradas; **Encerrar** desconecta todos os jogadores. A sala pode ser reaberta depois.

## Permissões

Cada papel tem um conjunto padrão (veja a tabela em [domínio](../arquitetura/dominio.md#catálogo-de-permissões)). Em *Permissões* você pode permitir ou negar cada uma para um jogador específico; negar sempre vence. O servidor confere a permissão a cada ação.

## Auditoria e identidades

**Auditoria** lista as ações administrativas (quem, o quê, quando) e as identidades de jogadores que já usaram o servidor. *Revogar identidade* corta o acesso daquela pessoa a todas as salas imediatamente.

## Ainda não disponível

Mapas, tokens, fichas, dados, chat, combate e automações chegam nas próximas fases (veja o [roadmap](../roadmap.md)).
