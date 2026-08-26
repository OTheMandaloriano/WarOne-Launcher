# =====================================================================
#  Warface - ajusta o arquivo hosts do Windows
#
#  Uso:  .\AJUSTAR-HOSTS.ps1            (adiciona as entradas)
#        .\AJUSTAR-HOSTS.ps1 -Desfazer  (restaura o arquivo original)
#
#  Por que isto é necessário: o cliente do Warface tenta falar com os
#  servidores oficiais da Level Up ao iniciar. Esses servidores foram
#  desligados anos atrás, então as chamadas ficam esperando resposta e
#  o jogo demora a abrir ou trava na tela inicial. Apontar os domínios
#  para 127.0.0.1 faz a chamada falhar na hora, e o cliente segue em
#  frente para o servidor privado.
#
#  Repare que o destino é 127.0.0.1 mesmo, e não o IP do servidor. Não
#  estamos redirecionando nada para lá: estamos cortando a chamada.
# =====================================================================
param(
    [switch]$Desfazer
)
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch {}

$ehAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()
           ).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $ehAdmin) {
    Write-Host "  Este script precisa ser executado como Administrador." -ForegroundColor Red
    Write-Host "  Clique com o botão direito em AJUSTAR-HOSTS.bat e escolha" -ForegroundColor Gray
    Write-Host "  'Executar como administrador'." -ForegroundColor Gray
    exit 1
}

$arquivo = Join-Path $env:SystemRoot 'System32\drivers\etc\hosts'
$backup  = "$arquivo.warface.bak"

$dominios = @(
    'game.warface.levelup.com.br'
    'game.warface.levelupgames.com.br'
    'auth.warface.levelupgames.com.br'
    'www.levelup.com.br'
)

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host "    WARFACE - ARQUIVO HOSTS" -ForegroundColor White
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host ""

if ($Desfazer) {
    if (Test-Path $backup) {
        Copy-Item $backup $arquivo -Force
        Write-Host "  Arquivo hosts restaurado a partir do backup." -ForegroundColor Green
    } else {
        Write-Host "  Não há backup para restaurar." -ForegroundColor Yellow
    }
    Write-Host ""
    exit 0
}

if (-not (Test-Path $backup)) { Copy-Item $arquivo $backup }

$texto = Get-Content $arquivo -Raw
$novas = @()
foreach ($d in $dominios) {
    if ($texto -notmatch [regex]::Escape($d)) { $novas += "127.0.0.1`t$d" }
}

if ($novas.Count -eq 0) {
    Write-Host "  Nada a fazer: as entradas já existem." -ForegroundColor Green
} else {
    Add-Content -Path $arquivo -Value ("`r`n# Warface - servidor privado`r`n" + ($novas -join "`r`n"))
    Write-Host "  $($novas.Count) entrada(s) adicionada(s):" -ForegroundColor Green
    foreach ($n in $novas) { Write-Host "    $n" -ForegroundColor Gray }
}

Write-Host ""
Write-Host "  Backup do arquivo original em:" -ForegroundColor Gray
Write-Host "    $backup" -ForegroundColor Gray
Write-Host ""
Write-Host "  Para desfazer: AJUSTAR-HOSTS.bat -Desfazer" -ForegroundColor Gray
Write-Host ""
