<#
.SYNOPSIS
  Cria o atalho "Nexus Tabletop" na Área de Trabalho.

.DESCRIPTION
  Por padrão aponta para o executável gerado por tools/build-desktop.ps1, de modo que cada
  nova compilação já é aberta pelo mesmo atalho. Use -Alvo para apontar para outra cópia
  (por exemplo, uma instalação feita pelo instalador NSIS).

.EXAMPLE
  ./tools/criar-atalho.ps1
  ./tools/criar-atalho.ps1 -Alvo "$env:LOCALAPPDATA\Nexus Tabletop\nexus-tabletop.exe"
#>
[CmdletBinding()]
param(
    [string]$Alvo = (Join-Path (Split-Path $PSScriptRoot -Parent) 'src/Desktop/src-tauri/target/release/nexus-tabletop.exe'),
    [string]$Nome = 'Nexus Tabletop'
)

$ErrorActionPreference = 'Stop'
$resolvido = Resolve-Path $Alvo -ErrorAction SilentlyContinue
if (-not $resolvido) {
    throw 'Executável não encontrado. Rode ./tools/build-desktop.ps1 antes.'
}
$Alvo = $resolvido.Path

$areaDeTrabalho = [Environment]::GetFolderPath('Desktop')
$caminho = Join-Path $areaDeTrabalho "$Nome.lnk"

$shell = New-Object -ComObject WScript.Shell
$atalho = $shell.CreateShortcut($caminho)
$atalho.TargetPath = $Alvo
$atalho.WorkingDirectory = Split-Path $Alvo -Parent
$atalho.IconLocation = "$Alvo,0"
$atalho.Description = 'Abrir a mesa do mestre no Nexus Tabletop'
$atalho.Save()

Write-Host "Atalho criado: $caminho -> $Alvo" -ForegroundColor Green
