# =====================================================================
#  Warface Server - diagnóstico
#
#  Mostra num relance o que está de pé, o que caiu e o que impede um
#  jogador de entrar. Rode sempre que alguém reclamar que não conecta.
# =====================================================================
. (Join-Path $PSScriptRoot '_comum.ps1')

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host "    WARFACE SERVER - DIAGNÓSTICO" -ForegroundColor White
Write-Host "  ==================================================================" -ForegroundColor White

$problemas = 0

# --- Processos ----------------------------------------------------------
Write-Passo "Serviços"
$procs = @(Get-WFProcessos)
if ($procs.Count -eq 0) {
    Write-Falha "Nenhum serviço rodando. Rode INICIAR-SERVIDOR.bat."
    $problemas++
} else {
    $mongo = @($procs | Where-Object { $_.Name -eq 'mongod.exe' }).Count
    $xmpp  = @($procs | Where-Object { $_.CommandLine -like '*tls-min*' }).Count
    $ms    = @($procs | Where-Object { $_.CommandLine -like '*server_id=*' }).Count
    # O renovador tambem e node.exe e nao tem marca de xmpp nem de
    # masterserver. Sem exclui-lo aqui, ele virava um terceiro
    # "componente" e a checagem acusava falha com tudo funcionando.
    $renov = @($procs | Where-Object { $_.CommandLine -like '*_renovar-cache*' }).Count
    $api   = @($procs | Where-Object { $_.CommandLine -like '*_api.js*' }).Count
    $comp  = @($procs | Where-Object { $_.Name -eq 'node.exe' -and $_.CommandLine -notlike '*tls-min*' -and $_.CommandLine -notlike '*server_id=*' -and $_.CommandLine -notlike '*_renovar-cache*' -and $_.CommandLine -notlike '*_api.js*' }).Count
    $ded   = @($procs | Where-Object { $_.Name -eq 'DedicatedServer.exe' }).Count

    if ($mongo -eq 1) { Write-Ok "MongoDB" } else { Write-Falha "MongoDB ($mongo de 1)"; $problemas++ }
    if ($xmpp  -eq 1) { Write-Ok "XmppServerTcp" } else { Write-Falha "XmppServerTcp ($xmpp de 1)"; $problemas++ }
    if ($comp  -eq 2) { Write-Ok "Componentes (Conference e WFC)" } else { Write-Falha "Componentes ($comp de 2)"; $problemas++ }
    if ($ms -eq $WFCanais.Count) { Write-Ok "Masterservers ($ms canais)" } else { Write-Falha "Masterservers ($ms de $($WFCanais.Count))"; $problemas++ }
    if ($renov -eq 1) { Write-Ok "Renovador de caches" }
    else { Write-Aviso "Renovador de caches parado: o ranking de clãs congela no estado atual" }
    if ($api -eq 1) { Write-Ok "API do launcher" }
    else { Write-Aviso "API do launcher parada: o launcher fica sem online, contas e notícias" }
    if ($ded -eq $WFCanais.Count) { Write-Ok "Servidores dedicados ($ded)" } else { Write-Aviso "Servidores dedicados ($ded de $($WFCanais.Count))" }
}

# --- Portas -------------------------------------------------------------
Write-Passo "Portas"
if (Test-PortaEmUso $WFPortaPublica) { Write-Ok "TCP $WFPortaPublica escutando (login dos jogadores)" }
else { Write-Falha "TCP $WFPortaPublica fechada. Ninguém consegue entrar."; $problemas++ }

if (Test-PortaEmUso $WFPortaApi) { Write-Ok "TCP $WFPortaApi escutando (API do launcher)" }
else { Write-Aviso "TCP $WFPortaApi fechada: o launcher fica sem online, contas e notícias" }

foreach ($p in $WFPortasInternas) {
    $conexoes = Get-NetTCPConnection -State Listen -LocalPort $p -ErrorAction SilentlyContinue
    if (-not $conexoes) { Write-Aviso "porta $p não está escutando"; continue }
    $exposta = @($conexoes | Where-Object { $_.LocalAddress -eq '0.0.0.0' -or $_.LocalAddress -eq '::' }).Count -gt 0
    if ($exposta) { Write-Falha "porta $p escutando em TODAS as interfaces. Deveria ser só 127.0.0.1."; $problemas++ }
    else { Write-Ok "porta $p restrita ao próprio servidor" }
}

# --- Firewall -----------------------------------------------------------
Write-Passo "Firewall"
$regras = @(Get-NetFirewallRule -DisplayName 'WarfaceServer*' -ErrorAction SilentlyContinue)
if ($regras.Count -eq 0) { Write-Aviso "nenhuma regra criada. Rode FIREWALL.bat como administrador." }
else { Write-Ok "$($regras.Count) regras ativas" }

# --- Caches -------------------------------------------------------------
Write-Passo "Caches do jogo"
$verificador = Join-Path $WFEmu '_verificar-cache.js'
if (Test-Path $verificador) {
    $saida = & $WFNode $verificador $WFLocale $WFVersao 2>&1
    foreach ($linha in $saida) {
        if ("$linha" -match '^(\w+)=ok$')           { Write-Ok "$($matches[1])" }
        elseif ("$linha" -match '^(\w+)=faltando$') { Write-Falha "$($matches[1]) faltando: os canais não ficam online sem ele"; $problemas++ }
        elseif ("$linha" -match 'inacessivel')      { Write-Falha "MongoDB inacessível"; $problemas++ }
    }
}

# --- Jogadores online ---------------------------------------------------
Write-Passo "Jogadores"
try {
    $r = Invoke-WebRequest -Uri "http://127.0.0.1:8081/getonline" -UseBasicParsing -TimeoutSec 5
    $txt = if ($r.Content -is [byte[]]) { [System.Text.Encoding]::UTF8.GetString($r.Content) } else { "$($r.Content)" }
    if ($txt -match '"online"\s*:\s*(\d+)') { Write-Ok "$($matches[1]) online agora" } else { Write-Info $txt }
} catch { Write-Aviso "não consegui consultar (o XmppServerTcp está de pé?)" }

# --- Erros recentes -----------------------------------------------------
Write-Passo "Erros nos logs"
$comErro = @()
if (Test-Path $WFLogs) {
    $comErro = @(Get-ChildItem $WFLogs -Filter '*.err' -ErrorAction SilentlyContinue | Where-Object { $_.Length -gt 0 })
}
if ($comErro.Count -eq 0) { Write-Ok "nenhum erro registrado" }
else {
    foreach ($f in $comErro) {
        Write-Falha "$($f.Name)"
        Get-Content $f.FullName -Tail 3 -ErrorAction SilentlyContinue | ForEach-Object { Write-Info "  $_" }
        $problemas++
    }
}

# --- Endereço -----------------------------------------------------------
Write-Passo "Endereço divulgado aos jogadores"
$arquivoIp = Join-Path $PSScriptRoot 'servidor-ip.txt'
$ipCfg = if (Test-Path $arquivoIp) { (Get-Content $arquivoIp -Raw).Trim() } else { $null }
$configMs = Join-Path $WFEmu 'Masterserver\config.json'
if (Test-Path $configMs) {
    $json = Get-Content $configMs -Raw -Encoding UTF8 | ConvertFrom-Json
    $meu = $json.dedicated_hosts.PSObject.Properties | Where-Object { $_.Name -eq $env:COMPUTERNAME }
    if (-not $meu) {
        Write-Falha "'$env:COMPUTERNAME' não está em dedicated_hosts. O lobby funciona, mas as partidas não abrem."
        Write-Info  "Rode CONFIGURAR.ps1."
        $problemas++
    } elseif ($meu.Value -eq '127.0.0.1') {
        Write-Aviso "'$env:COMPUTERNAME' aponta para 127.0.0.1."
        Write-Info  "Isso é o certo para jogar sozinho nesta máquina, mas jogadores"
        Write-Info  "de fora vão tentar conectar em si mesmos e a partida não abre."
        Write-Info  "Para servir amigos: CONFIGURAR.ps1 -Ip SEU.IP.PUBLICO"
    } else {
        Write-Ok "$($meu.Name) -> $($meu.Value)"
        if ($ipCfg -and $meu.Value -ne $ipCfg) { Write-Aviso "servidor-ip.txt diz $ipCfg. Os dois deveriam bater." }
    }
}

Write-Host ""
if ($problemas -eq 0) { Write-Host "  Tudo certo." -ForegroundColor Green }
else { Write-Host "  $problemas ponto(s) precisam de atenção." -ForegroundColor Yellow }
Write-Host ""
