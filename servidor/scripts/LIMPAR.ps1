# =====================================================================
#  LIMPAR - tira o que sobra de uso, sem tocar no que importa
#
#  O jogo e o servidor espalham log por onde passam, e nada limpa isso.
#  Em poucas semanas a pasta do jogo fica cheia de arquivo que ninguem
#  vai ler, e o que interessa se perde no meio.
#
#  Este script separa as duas coisas de proposito, e a lista do que NAO
#  se apaga vem primeiro porque e a mais importante:
#
#    NUNCA sai:  o banco (contas, perfis, progresso), as contas em
#                _contas, os recursos do launcher, os arquivos do jogo,
#                os scripts e a configuracao
#
#    Sai:        log de execucao do jogo, backup de log, log do
#                servidor, arquivos vazios que o jogo cria e nunca usa
#
#  Roda em modo de conferencia por padrao. Para apagar de verdade:
#      .\LIMPAR.ps1 -Apagar
#
#  Uso:
#      .\LIMPAR.ps1                  mostra o que sairia
#      .\LIMPAR.ps1 -Apagar          apaga
#      .\LIMPAR.ps1 -Apagar -Dias 7  mantem os ultimos 7 dias de log
# =====================================================================

param(
    [switch]$Apagar,
    [int]$Dias = 3
)

. "$PSScriptRoot\_comum.ps1"

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor Cyan
Write-Host "    WARONE - LIMPEZA" -ForegroundColor Cyan
Write-Host "  ==================================================================" -ForegroundColor Cyan
Write-Host ""

if (-not $Apagar) {
    Write-Info "Modo de conferencia: nada sera apagado."
    Write-Info "Para apagar de verdade: .\LIMPAR.ps1 -Apagar"
    Write-Host ""
}

$limite = (Get-Date).AddDays(-$Dias)
$total = 0L
$quantos = 0

function EstaEmUso {
    param([System.IO.FileInfo]$Arquivo)
    # Filtrar por data nao serve: um .err vazio fica aberto o tempo todo
    # sem nunca ser escrito. A unica resposta confiavel e tentar abrir
    # em modo exclusivo e ver se o sistema deixa.
    try {
        $f = [System.IO.File]::Open($Arquivo.FullName, 'Open', 'ReadWrite', 'None')
        $f.Close()
        return $false
    } catch {
        return $true
    }
}

function Considerar {
    param([string]$Rotulo, [object[]]$Arquivos)

    # Arquivo aberto por um processo vivo nao sai, e insistir so gera
    # aviso. Some da lista antes de contar, para o numero mostrado ser o
    # que realmente vai acontecer.
    $lista = @($Arquivos | Where-Object { $_ -and $_.Exists -and -not (EstaEmUso $_) })
    if ($lista.Count -eq 0) {
        Write-Host ("    {0,-38} nada a fazer" -f $Rotulo) -ForegroundColor DarkGray
        return
    }

    $bytes = ($lista | Measure-Object Length -Sum).Sum
    $script:total += $bytes
    $script:quantos += $lista.Count

    $tamanho = if ($bytes -ge 1MB) { "{0:N1} MB" -f ($bytes / 1MB) } else { "{0:N0} KB" -f ($bytes / 1KB) }
    Write-Host ("    {0,-38} {1,5} arquivos, {2}" -f $Rotulo, $lista.Count, $tamanho)

    if ($Apagar) {
        foreach ($a in $lista) {
            try { Remove-Item -LiteralPath $a.FullName -Force -ErrorAction Stop }
            catch { Write-Aviso "nao consegui apagar $($a.Name)" }
        }
    }
}

Write-Passo "Pasta do jogo"

# Logs de execucao do CryEngine. O jogo recria a cada abertura.
Considerar "log de execucao do jogo" @(
    Get-ChildItem (Join-Path $WFGame "Game*.log") -File -ErrorAction SilentlyContinue
)

# Backups de log: o jogo guarda um por abertura, e nunca limpa.
Considerar "backups de log (mais de $Dias dias)" @(
    Get-ChildItem (Join-Path $WFGame "LogBackups") -File -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTime -lt $limite }
)

# Arquivos que o jogo cria vazios e nunca usa.
Considerar "arquivos vazios do jogo" @(
    @("logg.txt", "server_profile.txt", "imgui.ini", "warone_debug.log") |
        ForEach-Object { Get-Item (Join-Path $WFGame $_) -ErrorAction SilentlyContinue } |
        Where-Object { $_ -and ($_.Length -eq 0 -or $_.Name -in @("imgui.ini", "warone_debug.log")) }
)

# Registro de falha do launcher, se houver.
Considerar "erro.log do launcher" @(
    Get-Item (Join-Path $WFGame "erro.log") -ErrorAction SilentlyContinue
)

Write-Passo "Servidor"

# Com o servidor no ar, os logs estao abertos: apagar falha, e os que
# cedem levam junto o rastro de uma sessao que ainda esta acontecendo.
# Nesse caso mexemos so no que ja foi rotacionado.
$noAr = @(Get-WFProcessos).Count -gt 0
if ($noAr) {
    Write-Aviso "O servidor esta no ar: os logs em uso ficam."
    Write-Info  "Para limpar tudo, pare o servidor antes (PARAR-SERVIDOR.bat)."
    Considerar "logs antigos, fora de uso" @(
        Get-ChildItem $WFLogs -File -ErrorAction SilentlyContinue |
            Where-Object { $_.LastWriteTime -lt $limite -and -not (EstaEmUso $_) }
    )
} else {
    Considerar "logs do servidor (mais de $Dias dias)" @(
        Get-ChildItem $WFLogs -File -ErrorAction SilentlyContinue |
            Where-Object { $_.LastWriteTime -lt $limite }
    )
}

Write-Passo "O que NAO sai"
Write-Host "    banco de dados (contas, perfis, progresso)" -ForegroundColor Green
Write-Host "    contas em _contas" -ForegroundColor Green
Write-Host "    recursos do launcher" -ForegroundColor Green
Write-Host "    arquivos do jogo, scripts e configuracao" -ForegroundColor Green

Write-Host ""
if ($quantos -eq 0) {
    Write-Ok "Nada para limpar: a estrutura ja esta em ordem."
} else {
    $mb = "{0:N1} MB" -f ($total / 1MB)
    if ($Apagar) {
        Write-Ok "$quantos arquivos removidos, $mb liberados."
    } else {
        Write-Info "$quantos arquivos ocupando $mb sairiam."
        Write-Info "Rode com -Apagar para limpar."
    }
}
Write-Host ""
