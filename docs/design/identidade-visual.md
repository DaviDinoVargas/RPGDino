# Identidade visual

O Nexus se apresenta como o material de trabalho de um mestre: livro de regras, fichas, cartas de convite. Cada metáfora tem uma função na tela; nenhuma está ali só como enfeite.

## Princípios

1. **Linhas antes de caixas.** Seções se separam por fios e espaço, como página impressa. Caixa (`nx-panel`) só onde há um grupo de controles.
2. **Um título por bloco.** Nada de rótulo em caixa alta acima de cada título. Quando é preciso situar a pessoa, um cabeço corrido curto em versalete.
3. **Objetos com função.** Campanha é um tomo (capa vertical), o código da sala é um canhoto destacável, estado é carimbo.
4. **Cor com significado.** Âmbar é ação; lacre é marca e alerta grave; aço é informação. Verde, amarelo e vermelho só para estado.
5. **Texto curto.** Uma frase de ajuda quando a opção não se explica sozinha; nenhuma quando se explica.

## Tokens

Definidos em `src/Web/src/styles.css` como variáveis `--nx-*`, trocadas por `[data-theme]` e expostas ao Tailwind (`bg-surface`, `text-muted`, `border-line`...).

| Token | Abismo | Uso |
| --- | --- | --- |
| `bg` | `#141210` | Fundo da página |
| `surface` / `surface-2` | `#1b1815` / `#221e1a` | Lombada, caixas, hover de linhas |
| `sunken` | `#100e0c` | Campos de formulário |
| `line` / `line-strong` | `#342e27` / `#4d443a` | Fios e bordas |
| `ink` / `muted` | `#ece3d3` / `#a39885` | Texto principal e secundário |
| `accent` | `#e0a04a` | Botão principal, foco, seleção |
| `seal` | `#a8402f` | Marca, fita da navegação, ações destrutivas |
| `secondary` | `#86a3c6` | Informação |

Os temas Pergaminho (claro) e Alto contraste definem as mesmas variáveis. Cantos: 3 px em caixas e controles, 2 px em carimbos.

## Tipografia

| Classe / família | Uso |
| --- | --- |
| `nx-title` (Alegreya 500) | Títulos de página e de seção |
| Alegreya Sans | Texto da interface |
| `nx-sc` (Alegreya Sans SC) | Rótulos curtos, cabeço corrido, carimbos |
| `nx-code`, `nx-num` (Cascadia Mono) | Códigos de sala, endereços, horários |

## Peças próprias

| Componente | Onde |
| --- | --- |
| `nx-brand-mark` | Monograma (face de d10 com o N nas arestas). Lombada, favicon, abertura do desktop, ícones. |
| `nx-page-header` | Título da página com fio inferior e ações à direita. |
| `nx-rule-head` (classe) | Título de seção com fio até a margem. |
| `nx-tomo` | Capa vertical de campanha. Sem imagem, compõe capa tipográfica com cor de encadernação estável por campanha. |
| `nx-canhoto` (classe) | Convite da sala com picote entre o código e os endereços. |
| `nx-setting-row` | Linha de ficha: rótulo e ajuda à esquerda, controle à direita. |
| `nx-badge` | Carimbo de estado em versalete. Sempre com texto. |

## Evitar

- Gradientes decorativos, brilho, pulsação contínua.
- Ícone antes de todo rótulo. Ícones ficam nos botões de ação.
- Estado vazio centralizado com ícone grande. Prefira uma linha com a próxima ação.
- Texto que explica o óbvio ou fala de fases de desenvolvimento.
