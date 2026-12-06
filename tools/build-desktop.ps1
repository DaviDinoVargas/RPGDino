<#
.SYNOPSIS
  Gera o aplicativo desktop do Nexus Tabletop (Windows).

.DESCRIPTION
  1. Compila o cliente Angular (src/Web/dist).
  2. Publica o servidor .NET como executável único e autocontido em src/Desktop/src-tauri/server,
     com a interface em server/wwwroot.
  3. Compila o shell Tauri. Sem -SemInstalador, gera também o instalador NSIS.

  Saídas:
    src/Desktop/src-tauri/target/release/nexus-tabletop.exe   (executável, usa server/ ao lado)
    src/Desktop/src-tauri/target/release/bundle/nsis/*.exe    (instalador)

.EXAMPLE
  ./tools/build-desktop.ps1
  ./tools/build-desktop.ps1 -SemInstalador
#>
[CmdletBinding()]
param(
    [switch]$SemInstalador
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$web = Join-Path $raiz 'src/Web'
$desktop = Join-Path $raiz 'src/Desktop'
$servidor = Join-Path $desktop 'src-tauri/server'

function Invoke-Etapa([string]$titulo, [scriptblock]$acao) {
    Write-Host "`n==> $titulo" -ForegroundColor Cyan
    # cargo, npm e dotnet escrevem progresso no stderr; no PowerShell 5.1 isso viraria erro com 'Stop'.
    $ErrorActionPreference = 'Continue'
    & $acao
    if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw "Falhou: $titulo (código $LASTEXITCODE)" }
}

# A toolchain Rust pode estar fora do perfil padrão (CARGO_HOME/RUSTUP_HOME definidos para o usuário).
if (-not (Get-Command cargo -ErrorAction SilentlyContinue)) {
    foreach ($nome in 'CARGO_HOME', 'RUSTUP_HOME') {
        $valor = [Environment]::GetEnvironmentVariable($nome, 'User')
        if ($valor) { Set-Item "env:$nome" $valor }
    }
    $cargoHome = if ($env:CARGO_HOME) { $env:CARGO_HOME } else { Join-Path $HOME '.cargo' }
    $env:Path = "$(Join-Path $cargoHome 'bin');$env:Path"
    if (-not (Get-Command cargo -ErrorAction SilentlyContinue)) {
        throw 'Rust (cargo) não encontrado. Instale pelo rustup e defina CARGO_HOME, se não usar o padrão.'
    }
}

Invoke-Etapa 'Cliente web (Angular)' {
    Push-Location $web
    try {
        if (-not (Test-Path 'node_modules')) { npm ci --no-fund --no-audit }
        npx ng build
    } finally { Pop-Location }
}

Invoke-Etapa 'Servidor local (.NET, executável único)' {
    if (Test-Path $servidor) { Remove-Item $servidor -Recurse -Force }
    dotnet publish (Join-Path $raiz 'src/Server/Nexus.Api/Nexus.Api.csproj') `
        -c Release -r win-x64 --self-contained `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none `
        -o $servidor
    if ($LASTEXITCODE -ne 0) { return }
    # Arquivos de hospedagem que não se aplicam ao executável local.
    Get-ChildItem $servidor -File | Where-Object { $_.Name -in 'web.config', 'appsettings.Development.json' -or $_.Name -like '*.staticwebassets.*' } | Remove-Item
    Copy-Item (Join-Path $web 'dist') (Join-Path $servidor 'wwwroot') -Recurse
}

Invoke-Etapa 'Aplicativo desktop (Tauri)' {
    Push-Location $desktop
    try {
        if (-not (Test-Path 'node_modules')) { npm ci --no-fund --no-audit }
        if ($SemInstalador) { npx tauri build --no-bundle } else { npx tauri build }
    } finally { Pop-Location }
}

$exe = Join-Path $desktop 'src-tauri/target/release/nexus-tabletop.exe'
Write-Host "`nPronto: $exe" -ForegroundColor Green
$instalador = Get-ChildItem (Join-Path $desktop 'src-tauri/target/release/bundle/nsis') -Filter '*.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($instalador) { Write-Host "Instalador: $($instalador.FullName)" -ForegroundColor Green }
