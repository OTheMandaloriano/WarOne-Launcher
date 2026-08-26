# =====================================================================
#  Warface Server - inicia todos os serviços na ordem correta
#
#  A ordem importa: Mongo e XMPP primeiro (todo o resto depende deles),
#  depois os componentes, e só então os Masterservers. Os Masterservers
#  travam em laço infinito se os caches do jogo não existirem no banco,
#  por isso o passo 5 confere e gera o que faltar antes de subi-los.
# =====================================================================
. (Join-Path $PSScriptRoot '_comum.ps1')

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host "    WARFACE SERVER - INICIANDO" -ForegroundColor White
Write-Host "  ==================================================================" -ForegroundColor White
Write-Info "Instalação: $WFRoot"

if (-not (Test-Path $WFNode))  { Write-Falha "Node não encontrado em $WFNode";  exit 1 }
if (-not (Test-Path $WFMongo)) { Write-Falha "MongoDB não encontrado em $WFMongo"; exit 1 }
if (-not (Test-Path $WFBin))   { Write-Falha "Pasta do jogo não encontrada em $WFBin"; exit 1 }

if (-not (Test-Path $WFLogs)) { New-Item -ItemType Directory -Path $WFLogs -Force | Out-Null }

# --- Já está rodando? ---------------------------------------------------
$jaRodando = @(Get-WFProcessos)
if ($jaRodando.Count -gt 0) {
    Write-Aviso "Já existem $($jaRodando.Count) processos desta instalação rodando."
    Write-Info  "Rode PARAR-SERVIDOR.bat primeiro."
    exit 1
}

# --- Conflito de porta com OUTRO servidor -------------------------------
$conflito = @()
foreach ($p in ($WFPortasInternas + $WFPortaPublica)) { if (Test-PortaEmUso $p) { $conflito += $p } }
if ($conflito.Count -gt 0) {
    Write-Falha "As portas $($conflito -join ', ') já estão ocupadas por outro programa."
    Write-Info  "Outro emulador de Warface está no ar? Só um pode rodar por vez."
    exit 1
}

function Start-Servico {
    param($Nome, $Exe, $Dir, $Argumentos, $Log, $Marcador, $Espera = 30)
    Start-Process -FilePath $Exe -WorkingDirectory $Dir -ArgumentList $Argumentos -NoNewWindow `
        -RedirectStandardOutput (Join-Path $WFLogs "$Log.log") `
        -RedirectStandardError  (Join-Path $WFLogs "$Log.err")
    if (Wait-ParaLog (Join-Path $WFLogs "$Log.log") $Marcador $Espera) {
        Write-Ok $Nome
        return $true
    }
    Write-Falha "$Nome não ficou pronto. Veja $WFLogs\$Log.log"
    return $false
}

# --- 1. Banco de dados --------------------------------------------------
Write-Passo "[1/6] Banco de dados (MongoDB)"
if (-not (Start-Servico 'MongoDB' $WFMongo (Split-Path $WFMongo) @('--dbpath','db','--config','mongod.cfg') 'mongo' 'waiting for connections' 45)) { exit 1 }

# --- 2. Login e conexão -------------------------------------------------
Write-Passo "[2/6] Login e conexão (XmppServerTcp)"
if (-not (Start-Servico 'XmppServerTcp' $WFNode (Join-Path $WFEmu 'XmppServerTcp') @('--tls-min-v1.0','index.js') 'xmpp' 'Listen' 25)) { exit 1 }

# --- 3 e 4. Componentes -------------------------------------------------
Write-Passo "[3/6] Salas e clãs (ComponentConference)"
if (-not (Start-Servico 'ComponentConference' $WFNode (Join-Path $WFEmu 'ComponentConference') @('index.js') 'conference' 'Online' 25)) { exit 1 }

Write-Passo "[4/6] Componente interno (ComponentWFC)"
if (-not (Start-Servico 'ComponentWFC' $WFNode (Join-Path $WFEmu 'ComponentWFC') @('index.js') 'wfc' 'Online' 25)) { exit 1 }

# --- 5. Caches (pré-requisito dos Masterservers) ------------------------
Write-Passo "[5/6] Conferindo os caches do jogo"
$verificador = Join-Path $WFEmu '_verificar-cache.js'
$saida = & $WFNode $verificador $WFLocale $WFVersao 2>&1
$faltando = @()
foreach ($linha in $saida) {
    if ("$linha" -match '^(\w+)=faltando$') { $faltando += $matches[1] }
    elseif ("$linha" -match '^(\w+)=ok$')   { Write-Ok "cache $($matches[1])" }
}
if ($faltando.Count -gt 0) {
    Write-Aviso "Faltam os caches: $($faltando -join ', '). Vou gerar agora."
    Write-Info  "O cache missions_pve leva vários minutos na primeira vez. Aguarde."
    $pastaCache = Join-Path $WFEmu 'Tools\Cache'
    foreach ($c in @('shop','clan_list','missions_pve')) {
        if ($faltando -notcontains $c) { continue }
        $loc = if ($c -eq 'clan_list') { 'all' } else { $WFLocale }
        $ver = if ($c -eq 'clan_list') { 'all' } else { $WFVersao }
        Write-Info "gerando cache '$c' ..."
        $p = Start-Process -FilePath $WFNode -WorkingDirectory $pastaCache `
             -ArgumentList @('index.js',"modules=$c","version=$ver","locale=$loc") -NoNewWindow -Wait -PassThru `
             -RedirectStandardOutput (Join-Path $WFLogs "cache_$c.log") -RedirectStandardError (Join-Path $WFLogs "cache_$c.err")
        if ($p.ExitCode -eq 0) { Write-Ok "cache $c gerado" }
        else { Write-Falha "cache $c falhou (veja $WFLogs\cache_$c.log)"; exit 1 }
    }
}

# --- 5b. Renovacao continua dos caches ----------------------------------
#  Gerar uma vez nao basta: o clan_list reflete o ranking, que muda a cada
#  partida de cla. O Masterserver rele o banco a cada 10 segundos, entao
#  regravar o cache e suficiente para ele recarregar sozinho.
#
#  O material original fazia isso com os TimerCache*.bat, uma janela de
#  terminal por cache. Aqui e um processo so, que o PARAR-SERVIDOR ja
#  encerra porque roda com o node.exe desta instalacao.
$renovador = Join-Path $WFEmu '_renovar-cache.js'
if (Test-Path $renovador) {
    if (Start-Servico 'Renovador de caches' $WFNode $WFEmu @('_renovar-cache.js', $WFLocale, $WFVersao) 'renovador' 'Renovador\] Online' 15) {
        Write-Info "clan_list a cada 4 min, missions_pve a cada 2 h"
    } else {
        Write-Aviso "O renovador nao subiu. O servidor funciona, mas o ranking de clas fica congelado."
    }
} else {
    Write-Aviso "_renovar-cache.js nao encontrado: os caches nao serao renovados."
}

# --- 6. Masterservers ---------------------------------------------------
Write-Passo "[6/6] Canais de jogo (Masterservers)"
foreach ($c in $WFCanais) {
    $argsMs = @('index.js', "server_id=$($c.id)", "min_rank=$($c.minRank)", "max_rank=$($c.maxRank)",
                "channel=$($c.canal)", "resource=$($c.recurso)", 'rank_group=all', 'bootstrap=',
                "ver=$WFVersao", "locale=$WFLocale", 'max_users=1000', 'bootstrap_name=row')
    if (-not (Start-Servico "Masterserver $($c.tag)" $WFNode (Join-Path $WFEmu 'Masterserver') $argsMs "ms_$($c.tag)" 'Masterserver.*Online' 240)) { exit 1 }
}

# --- Servidores dedicados ----------------------------------------------
# --- 6b. API do launcher ------------------------------------------------
#  Serve ao launcher o numero de jogadores online, as contas cadastradas
#  e os avisos. Ela existe para NAO expor a 8081 do emulador, que nao tem
#  autenticacao nenhuma: quem alcanca aquela porta entra como qualquer
#  jogador e le senhas. Esta so devolve numeros e texto publico.
$api = Join-Path $WFEmu '_api.js'
if (Test-Path $api) {
    if (Start-Servico 'API do launcher' $WFNode $WFEmu @('_api.js', "$WFPortaApi", $WFLocale, $WFVersao) 'api' 'API\]:Online' 15) {
        Write-Info "http://<endereco>:$WFPortaApi/status"
    } else {
        Write-Aviso "A API nao subiu. O servidor funciona; o launcher e que fica sem numeros."
    }
} else {
    Write-Aviso "_api.js nao encontrado: o launcher fica sem online, contas e noticias."
}

Write-Passo "Servidores dedicados (onde as partidas rodam)"
foreach ($c in $WFCanais) {
    $nome = "$($c.recurso)_$($c.porta)"
    Start-Process -FilePath (Join-Path $WFBin 'DedicatedServer.exe') -WorkingDirectory $WFBin -ArgumentList @(
        '-inject', 'CryDedicatedPatch.dll', '-server', $nome, '+sv_port', "$($c.porta)",
        '+online_masterserver_resource', $c.recurso)
    Start-Sleep -Milliseconds 1500
}
Start-Sleep -Milliseconds 12000
$nDed = @(Get-Process -Name DedicatedServer -ErrorAction SilentlyContinue).Count
if ($nDed -ge $WFCanais.Count) { Write-Ok "$nDed servidores dedicados no ar" }
else { Write-Aviso "$nDed de $($WFCanais.Count) dedicados subiram" }

# --- Resumo -------------------------------------------------------------
Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor Green
Write-Host "    SERVIDOR NO AR" -ForegroundColor Green
Write-Host "  ==================================================================" -ForegroundColor Green
$arquivoIp = Join-Path $PSScriptRoot 'servidor-ip.txt'
if (Test-Path $arquivoIp) { Write-Info "Endereço divulgado aos jogadores: $((Get-Content $arquivoIp -Raw).Trim())" }
Write-Info "Seus amigos conectam na porta $WFPortaPublica (TCP)."
Write-Info "Logs em: $WFLogs"
Write-Info "Para desligar: PARAR-SERVIDOR.bat"
Write-Host ""
