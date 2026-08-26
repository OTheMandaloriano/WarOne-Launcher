# =====================================================================
#  WarOne - baixa as imagens usadas pelo launcher
#
#  Uso:  .\baixar-assets.ps1
#        .\baixar-assets.ps1 -Avatares "C:\caminho\dos\avatares"
#        .\baixar-assets.ps1 -Refazer          (rebaixa o que ja existe)
#
#  Por que um script e nao arquivos no repositorio: sao imagens de
#  terceiros (patentes e icones de moeda do Warface, arte da Crytek).
#  Elas ficam fora do controle de versao, e quem clonar roda isto para
#  montar a pasta local. O launcher funciona sem elas, apenas sem as
#  imagens.
# =====================================================================
param(
    [string]$Avatares = "",
    [switch]$Refazer
)

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch {}

# A pasta de recursos fica ao lado do projeto
$raiz = Split-Path -Parent $PSScriptRoot
$destino = Join-Path $raiz 'launcher\src\WarOne\Recursos'

function Passo { param($t) Write-Host ""; Write-Host "  $t" -ForegroundColor Cyan }
function Ok    { param($t) Write-Host "    [ OK ] $t" -ForegroundColor Green }
function Aviso { param($t) Write-Host "    [AVISO] $t" -ForegroundColor Yellow }
function Falha { param($t) Write-Host "    [FALHA] $t" -ForegroundColor Red }
function Info  { param($t) Write-Host "    $t" -ForegroundColor Gray }

function Baixar {
    param([string]$Url, [string]$Arquivo)

    if ((Test-Path $Arquivo) -and -not $Refazer) { return 'existia' }

    try {
        Invoke-WebRequest -Uri $Url -OutFile $Arquivo -UseBasicParsing -TimeoutSec 25
        # Um arquivo minusculo costuma ser pagina de erro, nao imagem
        if ((Get-Item $Arquivo).Length -lt 200) {
            [System.IO.File]::Delete($Arquivo)
            return 'invalido'
        }
        return 'baixado'
    } catch {
        return 'erro'
    }
}

Write-Host ""
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host "    WARONE - IMAGENS DO LAUNCHER" -ForegroundColor White
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor White
Info "Destino: $destino"

foreach ($p in @('patentes','avatares','moedas','bandeiras')) {
    New-Item -ItemType Directory -Path (Join-Path $destino $p) -Force | Out-Null
}

# =====================================================================
Passo "Patentes (1 a 100)"
# =====================================================================
$pastaPatentes = Join-Path $destino 'patentes'
$novas = 0; $tinha = 0; $falhas = @()

foreach ($n in 1..100) {
    $r = Baixar "https://cdn.warchaos.xyz/uploads/assets/ranks/rank$n.png" (Join-Path $pastaPatentes "rank$n.png")
    switch ($r) {
        'baixado'  { $novas++ }
        'existia'  { $tinha++ }
        default    { $falhas += $n }
    }
    if ($n % 20 -eq 0) { Info "$n de 100..." }
}

if ($novas -gt 0) { Ok "$novas patentes baixadas" }
if ($tinha -gt 0) { Info "$tinha ja estavam aqui" }
if ($falhas.Count -gt 0) { Aviso "falharam: $($falhas -join ', ')" }

# =====================================================================
Passo "Icones de moeda"
# =====================================================================
$pastaMoedas = Join-Path $destino 'moedas'
$moedas = @(
    @{ nome = 'gp.png';    url = 'https://wf.warchaos.com.br/assets/images/icons/game_money_icon.png' }
    @{ nome = 'cash.png';  url = 'https://wf.warchaos.com.br/assets/images/icons/cry_money_icon.png' }
    @{ nome = 'coroa.png'; url = 'https://wf.warchaos.com.br/assets/images/icons/crown_money_icon.png' }
)
foreach ($m in $moedas) {
    $r = Baixar $m.url (Join-Path $pastaMoedas $m.nome)
    if ($r -eq 'baixado' -or $r -eq 'existia') { Ok "$($m.nome) ($r)" } else { Falha "$($m.nome): $r" }
}

# =====================================================================
Passo "Bandeiras dos idiomas"
# =====================================================================
# O flag-icons publica SVG, e o WPF nao renderiza SVG sem biblioteca.
# O flagcdn e a versao PNG do mesmo projeto, e resolve sem dependencia.
$pastaBandeiras = Join-Path $destino 'bandeiras'
foreach ($b in @(@{ n='br.png'; c='br' }, @{ n='us.png'; c='us' })) {
    $r = Baixar "https://flagcdn.com/w80/$($b.c).png" (Join-Path $pastaBandeiras $b.n)
    if ($r -eq 'baixado' -or $r -eq 'existia') { Ok "$($b.n) ($r)" } else { Falha "$($b.n): $r" }
}

# =====================================================================
Passo "Avatares"
# =====================================================================
$pastaAvatares = Join-Path $destino 'avatares'

if (-not $Avatares) {
    foreach ($tentativa in @(
        (Join-Path $env:USERPROFILE 'Downloads\avatares'),
        (Join-Path $env:USERPROFILE 'Downloads\avatars')
    )) {
        if (Test-Path $tentativa) { $Avatares = $tentativa; break }
    }
}

if ($Avatares -and (Test-Path $Avatares)) {
    $copiados = 0
    foreach ($f in Get-ChildItem $Avatares -File | Where-Object { $_.Extension -match '(?i)\.(png|jpg|jpeg)$' }) {
        # Nomes com espaco e parentese complicam caminho em XAML;
        # numeramos para ficar previsivel.
        $novo = Join-Path $pastaAvatares ("avatar{0}{1}" -f (++$copiados), $f.Extension.ToLower())
        if ((Test-Path $novo) -and -not $Refazer) { continue }
        Copy-Item $f.FullName $novo -Force
    }
    Ok "$copiados avatares copiados de $Avatares"
} else {
    Aviso "pasta de avatares nao encontrada"
    Info  "informe com: .\baixar-assets.ps1 -Avatares 'C:\caminho'"
}

# =====================================================================
Passo "Resumo"
# =====================================================================
foreach ($p in @('patentes','avatares','moedas','bandeiras')) {
    $pasta = Join-Path $destino $p
    $n = @(Get-ChildItem $pasta -File -ErrorAction SilentlyContinue).Count
    $mb = (Get-ChildItem $pasta -File -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum
    Info ("{0,-11} {1,4} arquivos  {2,7} MB" -f $p, $n, [math]::Round($mb/1MB, 1))
}
Write-Host ""
Info "Estas imagens ficam fora do repositorio: sao arte de terceiros."
Info "Rode este script de novo em outra maquina para reconstruir a pasta."
Write-Host ""
