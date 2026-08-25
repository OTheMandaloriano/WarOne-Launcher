# =====================================================================
#  Warface Server - configuração inicial da máquina (rode UMA vez)
#
#  Uso:  .\CONFIGURAR.ps1                 (detecta o IP público sozinho)
#        .\CONFIGURAR.ps1 -Ip 203.0.113.9 (usa o IP que você informar)
#
#  O ponto crítico é o dedicated_hosts do Masterserver. Quando um
#  jogador entra em partida, o Masterserver responde a ele com o
#  endereço do servidor dedicado, e esse endereço sai do dedicated_hosts.
#  Se o nome desta máquina não estiver mapeado para o IP público, o
#  jogador recebe "127.0.0.1" ou o nome cru da máquina, tenta conectar
#  em si mesmo e a partida nunca abre. O lobby continua funcionando
#  normalmente, o que faz o problema parecer outra coisa.
# =====================================================================
param(
    [string]$Ip
)
. (Join-Path $PSScriptRoot '_comum.ps1')

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host "    WARFACE SERVER - CONFIGURAÇÃO INICIAL" -ForegroundColor White
Write-Host "  ==================================================================" -ForegroundColor White

# --- 1. Descobrir o IP público ------------------------------------------
Write-Passo "[1/5] Endereço público desta máquina"
if (-not $Ip) {
    foreach ($servico in @('https://api.ipify.org', 'https://ifconfig.me/ip', 'https://icanhazip.com')) {
        try {
            $Ip = (Invoke-WebRequest -Uri $servico -UseBasicParsing -TimeoutSec 8).Content.Trim()
            if ($Ip) { break }
        } catch { }
    }
}
if (-not $Ip) {
    Write-Falha "Não consegui descobrir o IP público automaticamente."
    Write-Info  "Rode de novo informando: .\CONFIGURAR.ps1 -Ip SEU.IP.AQUI"
    exit 1
}
$ipValido = $null
if (-not [System.Net.IPAddress]::TryParse($Ip, [ref]$ipValido)) {
    Write-Falha "'$Ip' não é um endereço IP válido."
    exit 1
}
Write-Ok "IP público: $Ip"
Set-Content -Path (Join-Path $PSScriptRoot 'servidor-ip.txt') -Value $Ip -Encoding ASCII -NoNewline

# --- 2. dedicated_hosts -------------------------------------------------
Write-Passo "[2/5] Mapeando esta máquina no Masterserver"
$nomeMaquina = $env:COMPUTERNAME
$configMs = Join-Path $WFEmu 'Masterserver\config.json'
if (-not (Test-Path $configMs)) { Write-Falha "Não encontrei $configMs"; exit 1 }

$backupMs = "$configMs.bak"
if (-not (Test-Path $backupMs)) { Copy-Item $configMs $backupMs }

$json = Get-Content $configMs -Raw -Encoding UTF8 | ConvertFrom-Json
$mapa = @{}
if ($json.dedicated_hosts) {
    foreach ($p in $json.dedicated_hosts.PSObject.Properties) { $mapa[$p.Name] = $p.Value }
}
$mapa[$nomeMaquina] = $Ip
$json.dedicated_hosts = [PSCustomObject]$mapa
$json | ConvertTo-Json -Depth 10 | Set-Content -Path $configMs -Encoding UTF8

# Confere que o Node ainda lê o arquivo
$caminhoNode = $configMs.Replace([char]92, '/')
$teste = & $WFNode -e "JSON.parse(require('fs').readFileSync('$caminhoNode','utf8')); console.log('json-ok')" 2>&1
if ("$teste" -notmatch 'json-ok') {
    Copy-Item $backupMs $configMs -Force
    Write-Falha "A edição quebrou o config.json. Restaurei o backup."
    Write-Info  "$teste"
    exit 1
}
Write-Ok "$nomeMaquina -> $Ip"

# --- 3. Conferir os listeners do XMPP -----------------------------------
Write-Passo "[3/5] Conferindo as portas do XmppServerTcp"
$configXmpp = Join-Path $WFEmu 'XmppServerTcp\config.js'
$textoXmpp = Get-Content $configXmpp -Raw -Encoding UTF8

if ($textoXmpp -match '"host"\s*:\s*"0\.0\.0\.0"\s*,\s*\r?\n\s*"port"\s*:\s*5222') {
    Write-Ok "porta 5222 aceita conexões externas (0.0.0.0)"
} else {
    Write-Aviso "A porta 5222 pode não estar aberta para fora."
    Write-Info  "Confira em XmppServerTcp\config.js: o listener da 5222 precisa de host 0.0.0.0"
}
if ($textoXmpp -match '"api"\s*:\s*\{\s*\r?\n\s*"host"\s*:\s*"127\.0\.0\.1"') {
    Write-Ok "API interna (8081) restrita ao próprio servidor"
} else {
    Write-Falha "A API da porta 8081 NÃO está restrita a 127.0.0.1."
    Write-Info  "Essa API não tem autenticação nenhuma: quem a alcança consegue entrar"
    Write-Info  "como qualquer jogador, derrubar quem está online e ler senhas."
    Write-Info  "Deixe o host dela como 127.0.0.1 em XmppServerTcp\config.js."
}

# --- 4. Portas dos servidores dedicados ---------------------------------
Write-Passo "[4/5] Portas dos servidores dedicados"
$batDed = Join-Path $WFBin 'DedicatedServersStart.bat'
if (Test-Path $batDed) {
    $conteudo = Get-Content $batDed -Raw
    $invalidas = @()
    foreach ($m in [regex]::Matches($conteudo, 'sv_port (\d+)')) {
        $v = [int]$m.Groups[1].Value
        if ($v -gt 65535) { $invalidas += $v }
    }
    if ($invalidas.Count -gt 0) {
        Write-Aviso "O .bat original pede as portas $($invalidas -join ', '), acima do máximo (65535)."
        Write-Info  "Elas sofrem truncamento de 16 bits (66001 vira 465) e furam o firewall."
        Write-Info  "Use INICIAR-SERVIDOR.bat, que já usa as portas corretas 64001-64004."
    } else {
        Write-Ok "portas do .bat dentro da faixa válida"
    }
}
Write-Ok "portas usadas pelo INICIAR-SERVIDOR: $(($WFCanais | ForEach-Object { $_.porta }) -join ', ') (UDP)"

# --- 5. Resumo ----------------------------------------------------------
Write-Passo "[5/5] Resumo"
Write-Info "Endereço a passar aos jogadores : $Ip"
Write-Info "Porta de conexão (TCP)          : $WFPortaPublica"
Write-Info "Portas de partida (UDP)         : $(($WFCanais | ForEach-Object { $_.porta }) -join ', ')"
Write-Info "Portas que NÃO podem sair da máquina: $($WFPortasInternas -join ', ')"
Write-Host ""
Write-Host "  Próximos passos:" -ForegroundColor Cyan
Write-Host "    1. FIREWALL.bat          (abre só o necessário)" -ForegroundColor Gray
Write-Host "    2. CRIAR-CONTA.ps1       (uma conta por amigo)" -ForegroundColor Gray
Write-Host "    3. INICIAR-SERVIDOR.bat  (sobe tudo)" -ForegroundColor Gray
Write-Host ""
