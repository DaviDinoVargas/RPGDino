# Guia de configuração

As configurações ficam em **Mestre → Configurações** e são gravadas em `%LOCALAPPDATA%\NexusTabletop\Settings\host.json`.

| Opção | Padrão | Efeito |
| --- | --- | --- |
| Porta | 47110 | Porta HTTP do servidor. Exige reiniciar o aplicativo. |
| Aceitar conexões da rede | desligado | Desligado, o servidor escuta só em `127.0.0.1` (apenas este computador). Ligado, aceita jogadores de outros computadores. Exige reiniciar. |
| Endereço público | vazio | IP ou domínio incluído nos convites para conexão direta pela internet. |
| Nome exibido | Nexus Tabletop | Aparece no topo e na aba do navegador de todos. |
| Idioma padrão | pt-BR | Idioma inicial de quem ainda não escolheu um nas preferências. |

## Jogando pela rede local

Por padrão o servidor atende só este computador e o Windows não pergunta nada sobre o firewall. Para receber jogadores, ligue **Aceitar conexões da rede** e reinicie o aplicativo; o Windows então pede permissão para o `nexus-server` (permita em redes privadas). Depois compartilhe o link de **Rede local** do convite (ou o QR Code). Se ninguém conseguir entrar, verifique se o Windows liberou o `nexus-server` em redes privadas: *Segurança do Windows → Firewall → Permitir um aplicativo*.

## Jogando à distância

**Recomendado: Tailscale.** Instale no seu computador e no de cada jogador, entrem na mesma rede (gratuito para uso pessoal) e use o link **Tailscale** do convite. Funciona atrás de CGNAT, sem abrir portas, e o tráfego é cifrado.

**Alternativa: IP público.** Redirecione a porta 47110 (TCP) do roteador para o seu computador e informe o IP público ou um domínio em *Endereço público*. Não funciona atrás de CGNAT e o tráfego não é cifrado nesta versão.

## Opções de linha de comando do servidor

Usadas pelo aplicativo desktop e úteis em desenvolvimento:

| Opção | Variável de ambiente | Descrição |
| --- | --- | --- |
| `--data-dir <pasta>` | `NEXUS_DATA_DIR` | Pasta de dados. |
| `--web-root <pasta>` | — | Pasta com o cliente web compilado. |
| `--port <n>` | — | Porta (sobrepõe `host.json`). |
| `--parent-pid <pid>` | — | Encerra o servidor quando o processo indicado terminar. |

Logs: `%LOCALAPPDATA%\NexusTabletop\Logs\nexus-AAAAMMDD.log` (14 dias).
