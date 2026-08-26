# =====================================================================
#  Warface Server - para os serviços DESTA instalação
#
#  Importante: este script identifica os processos pelo caminho do
#  executável. Ele nunca encerra node.exe ou mongod.exe de outros
#  programas da máquina. Um "taskkill /im node.exe" faria isso e
#  derrubaria qualquer outra coisa que use Node.
# =====================================================================
. (Join-Path $PSScriptRoot '_comum.ps1')

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host "    WARFACE SERVER - DESLIGANDO" -ForegroundColor White
Write-Host "  ==================================================================" -ForegroundColor White

$procs = @(Get-WFProcessos)
if ($procs.Count -eq 0) { Write-Info "Nenhum processo desta instalação está rodando."; Write-Host ""; exit 0 }

# Ordem inversa da subida: jogo e dedicados primeiro, banco por último.
function Get-Prioridade {
    param($p)
    if ($p.Name -eq 'Game.exe' -and $p.CommandLine -notlike '*-dedicated*') { return 0 }  # cliente
    if ($p.Name -eq 'DedicatedServer.exe' -or $p.Name -eq 'Game.exe')       { return 1 }  # dedicados
    # O renovador sai cedo: ele dispara processos filhos que escrevem no
    # banco, e um filho nascido durante o desligamento fica orfao.
    if ($p.CommandLine -like '*_renovar-cache*')                            { return 2 }  # renovador
    if ($p.CommandLine -like '*server_id=*')                                { return 3 }  # masterservers
    if ($p.Name -eq 'node.exe' -and $p.CommandLine -notlike '*tls-min*')    { return 4 }  # componentes
    if ($p.CommandLine -like '*tls-min*')                                   { return 5 }  # xmpp
    if ($p.Name -eq 'mongod.exe')                                           { return 6 }  # banco
    return 7
}

$parados = 0
foreach ($p in ($procs | Sort-Object { Get-Prioridade $_ })) {
    $rotulo = if ($p.CommandLine -match 'resource=(\S+)') { "Masterserver $($matches[1])" }
              elseif ($p.CommandLine -match 'sv_port (\d+)') { "Dedicado $($matches[1])" }
              elseif ($p.Name -eq 'mongod.exe') { 'MongoDB' }
              elseif ($p.CommandLine -like '*tls-min*') { 'XmppServerTcp' }
              elseif ($p.CommandLine -like '*_renovar-cache*') { 'Renovador de caches' }
              else { $p.Name }
    try {
        $obj = Get-Process -Id $p.ProcessId -ErrorAction Stop
        $null = $obj.CloseMainWindow()
        if (-not $obj.WaitForExit(5000)) { Stop-Process -Id $p.ProcessId -Force -ErrorAction Stop }
        Write-Ok $rotulo
        $parados++
    } catch {
        if (Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue) { Write-Falha "$rotulo : $($_.Exception.Message)" }
        else { Write-Ok $rotulo; $parados++ }
    }
}

Start-Sleep -Milliseconds 1500
$restam = @(Get-WFProcessos).Count
Write-Host ""
if ($restam -eq 0) { Write-Host "  Servidor desligado ($parados serviços)." -ForegroundColor Green }
else { Write-Aviso "$restam processos ainda de pé. Rode de novo se necessário." }
Write-Host ""
