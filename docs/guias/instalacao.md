# Guia de instalação

## Para o mestre (Windows 10/11)

1. Execute o instalador `Nexus Tabletop_0.1.0_x64-setup.exe`. A instalação é por usuário e não pede administrador.
2. Abra **Nexus Tabletop** pelo menu Iniciar ou pelo atalho da Área de Trabalho.
3. Na primeira abertura, o Windows pode perguntar se o `nexus-server` pode se comunicar em redes. Permita em **redes privadas** para que jogadores da sua rede entrem.

Requisitos: Windows 10 ou 11 de 64 bits com WebView2 (já incluso nas versões atuais). Nenhum outro programa é necessário.

Os dados ficam em `%LOCALAPPDATA%\NexusTabletop`. Desinstalar o aplicativo **não** apaga essa pasta.

## Para jogadores

Nada a instalar. Abra o link enviado pelo mestre em um navegador atualizado (Chrome, Edge, Firefox ou Safari).

## A partir do código-fonte

Pré-requisitos:

| Ferramenta | Versão |
| --- | --- |
| .NET SDK | 10.0.4xx (fixado em `global.json`) |
| Node.js | 24 |
| Rust (rustup, toolchain MSVC) | estável |
| Visual Studio Build Tools | carga "Desenvolvimento para desktop com C++" |

```powershell
git clone https://github.com/DaviDinoVargas/RPGDino.git
cd RPGDino
./tools/build-desktop.ps1          # cliente web + servidor + aplicativo + instalador
./tools/criar-atalho.ps1           # atalho na Área de Trabalho para o executável gerado
```

Se o Rust estiver instalado fora do perfil padrão, defina `CARGO_HOME` e `RUSTUP_HOME` como variáveis de usuário; o script as encontra.

Para desenvolver sem o aplicativo desktop:

```powershell
dotnet run --project src/Server/Nexus.Api     # servidor em http://localhost:47110
cd src/Web; npm install; npm start            # interface com recarga em http://localhost:4200
```
