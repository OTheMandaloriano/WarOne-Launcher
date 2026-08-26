# =====================================================================
#  Warface Server - definições compartilhadas por todos os scripts
#  Este arquivo não faz nada sozinho: os outros scripts o carregam.
# =====================================================================

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch {}

# Raiz da instalação = pasta pai de _scripts
$Global:WFRoot      = Split-Path -Parent $PSScriptRoot
$Global:WFEmu       = Join-Path $WFRoot 'IgEmulator'
$Global:WFGame      = Join-Path $WFRoot 'Warface'
$Global:WFBin       = Join-Path $WFGame 'Bin32Release'
$Global:WFNode      = Join-Path $WFEmu  'NodeJs\node.exe'
$Global:WFMongo     = Join-Path $WFEmu  'MongoDb\mongod.exe'
$Global:WFLogs      = Join-Path $WFRoot '_logs'

# Versão e locale desta build. Se trocar de build, muda aqui e mais nada.
$Global:WFVersao    = '1.11700.452.21500'
$Global:WFLocale    = 'br'

# Os quatro canais. A porta é a do servidor dedicado correspondente.
# ATENÇÃO: porta válida vai até 65535. Valores acima disso sofrem
# truncamento de 16 bits (66001 vira 465) e furam o firewall.
$Global:WFCanais = @(
    @{ tag='pve';         id=1;   minRank=1;  maxRank=76; canal='pve';         recurso='pve_001';         porta=64001 }
    @{ tag='pvp_newbie';  id=101; minRank=1;  maxRank=10; canal='pvp_newbie';  recurso='pvp_newbie_001';  porta=64002 }
    @{ tag='pvp_skilled'; id=201; minRank=11; maxRank=25; canal='pvp_skilled'; recurso='pvp_skilled_001'; porta=64003 }
    @{ tag='pvp_pro';     id=301; minRank=26; maxRank=76; canal='pvp_pro';     recurso='pvp_pro_001';     porta=64004 }
)

# Portas internas. NENHUMA delas pode ser exposta na internet.
$Global:WFPortasInternas = @(27017, 5224, 5347, 8081)
# Única porta TCP que o jogador precisa alcançar.
$Global:WFPortaPublica   = 5222

# A API do launcher e a segunda porta que precisa ser alcancavel de fora.
# Ela existe justamente para NAO expor a 8081, que nao tem autenticacao
# nenhuma: serve so numeros e avisos, e nunca senha, token ou login.
$Global:WFPortaApi       = 8095

function Write-Passo   { param($t) Write-Host ""; Write-Host "  $t" -ForegroundColor Cyan }
function Write-Ok      { param($t) Write-Host "    [ OK ] $t" -ForegroundColor Green }
function Write-Falha   { param($t) Write-Host "    [FALHA] $t" -ForegroundColor Red }
function Write-Aviso   { param($t) Write-Host "    [AVISO] $t" -ForegroundColor Yellow }
function Write-Info    { param($t) Write-Host "    $t" -ForegroundColor Gray }

function Test-PortaEmUso {
    param([int]$Porta)
    $null -ne (Get-NetTCPConnection -State Listen -LocalPort $Porta -ErrorAction SilentlyContinue)
}

# Processos que pertencem a ESTA instalação. A comparação é pelo caminho
# do executável, então nunca encerramos o Node ou o Mongo de outro
# programa da máquina.
function Get-WFProcessos {
    Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
        Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($WFRoot, [StringComparison]::OrdinalIgnoreCase) }
}

function Wait-ParaLog {
    param([string]$Arquivo, [string]$Marcador, [int]$Segundos = 30)
    for ($i = 0; $i -lt $Segundos; $i++) {
        Start-Sleep -Milliseconds 1000
        if (Test-Path $Arquivo) {
            if (Select-String -Path $Arquivo -Pattern $Marcador -Quiet -ErrorAction SilentlyContinue) { return $true }
        }
    }
    return $false
}
