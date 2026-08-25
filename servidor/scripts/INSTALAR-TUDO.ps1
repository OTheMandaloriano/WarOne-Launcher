# =====================================================================
#  WarOne - instalador automático do servidor
#
#  Faz tudo de uma vez: confere a máquina, configura o endereço, aplica
#  o firewall, cria as contas dos jogadores e liga o servidor.
#
#  É seguro rodar de novo. Nada é apagado, e o que já estiver feito é
#  apenas conferido.
# =====================================================================
. (Join-Path $PSScriptRoot '_comum.ps1')

function Perguntar {
    param([string]$Texto, [string]$Padrao = '')
    if ($Padrao) { $r = Read-Host "  $Texto [$Padrao]"; if (-not $r) { return $Padrao }; return $r }
    return (Read-Host "  $Texto")
}

function Confirmar {
    param([string]$Texto, [bool]$PadraoSim = $true)
    $dica = if ($PadraoSim) { 'S/n' } else { 's/N' }
    $r = Read-Host "  $Texto ($dica)"
    if (-not $r) { return $PadraoSim }
    return ($r -match '^[sSyY]')
}

Clear-Host
Write-Host ""
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host "    WARONE - INSTALADOR DO SERVIDOR" -ForegroundColor White
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host ""
Write-Host "    Vou preparar este computador para hospedar o servidor." -ForegroundColor Gray
Write-Host "    São 6 etapas e você só precisa responder algumas perguntas." -ForegroundColor Gray
Write-Host ""

# =====================================================================
Write-Passo "ETAPA 1 de 6  ·  Conferindo o computador"
# =====================================================================
$impedimentos = 0

$so = (Get-CimInstance Win32_OperatingSystem)
Write-Info "Sistema: $($so.Caption)"

$ramGB = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB, 1)
if ($ramGB -ge 4)      { Write-Ok "Memória: $ramGB GB" }
elseif ($ramGB -ge 2)  { Write-Aviso "Memória: $ramGB GB. Funciona, mas pode engasgar com várias partidas." }
else                   { Write-Falha "Memória: $ramGB GB. Muito pouco, o servidor não vai aguentar."; $impedimentos++ }

$disco = Get-PSDrive ($WFRoot.Substring(0,1))
$livreGB = [math]::Round($disco.Free / 1GB, 1)
if ($livreGB -ge 5) { Write-Ok "Espaço livre: $livreGB GB" }
else { Write-Aviso "Espaço livre: $livreGB GB. Os perfis dos jogadores crescem com o tempo." }

$nucleos = (Get-CimInstance Win32_ComputerSystem).NumberOfLogicalProcessors
if ($nucleos -ge 2) { Write-Ok "Processador: $nucleos núcleos" }
else { Write-Aviso "Processador: $nucleos núcleo. Pode travar durante partidas." }

foreach ($item in @(
    @{ p = $WFNode;  n = 'Node (IgEmulator\NodeJs)' }
    @{ p = $WFMongo; n = 'MongoDB (IgEmulator\MongoDb)' }
    @{ p = (Join-Path $WFBin 'Game.exe');            n = 'Jogo (Warface\Bin32Release)' }
    @{ p = (Join-Path $WFBin 'DedicatedServer.exe'); n = 'Servidor dedicado' }
    @{ p = (Join-Path $WFGame 'Game\Levels');        n = 'Mapas do jogo' }
)) {
    if (Test-Path $item.p) { Write-Ok $item.n }
    else { Write-Falha "$($item.n) não encontrado"; $impedimentos++ }
}

if ($impedimentos -gt 0) {
    Write-Host ""
    Write-Falha "Faltam $impedimentos item(ns) essenciais."
    Write-Info "Confira se os dois pacotes foram extraídos na MESMA pasta:"
    Write-Info "  $WFRoot\IgEmulator\   (do WarOne-Servidor.zip)"
    Write-Info "  $WFRoot\Warface\      (do WarOne-Cliente.zip, renomeando a pasta WarOne)"
    Write-Host ""
    Read-Host "  Pressione Enter para sair"
    exit 1
}

# =====================================================================
Write-Passo "ETAPA 2 de 6  ·  Endereço do servidor"
# =====================================================================
Write-Info "É o endereço que seus amigos vão usar para entrar."
Write-Host ""

$ipDetectado = $null
foreach ($servico in @('https://api.ipify.org', 'https://ifconfig.me/ip', 'https://icanhazip.com')) {
    try {
        $ipDetectado = (Invoke-WebRequest -Uri $servico -UseBasicParsing -TimeoutSec 8).Content.Trim()
        if ($ipDetectado) { break }
    } catch { }
}

if ($ipDetectado) {
    Write-Ok "Encontrei o endereço público: $ipDetectado"
    Write-Host ""
    if (Confirmar "Usar este endereço?") { $ip = $ipDetectado }
    else { $ip = Perguntar "Digite o endereço correto" }
} else {
    Write-Aviso "Não consegui descobrir o endereço público sozinho."
    Write-Info "Você encontra no painel da sua VPS, como 'IP público' ou 'IPv4'."
    Write-Host ""
    $ip = Perguntar "Digite o endereço IP do servidor"
}

$ipOk = $null
if (-not [System.Net.IPAddress]::TryParse($ip, [ref]$ipOk)) {
    Write-Falha "'$ip' não parece um endereço válido."
    Read-Host "  Pressione Enter para sair"
    exit 1
}

if ($ip -eq '127.0.0.1') {
    Write-Aviso "127.0.0.1 só funciona para jogar nesta própria máquina."
    if (-not (Confirmar "É isso mesmo que você quer?" $false)) {
        Read-Host "  Pressione Enter para sair"
        exit 1
    }
}

Set-Content -Path (Join-Path $PSScriptRoot 'servidor-ip.txt') -Value $ip -Encoding ASCII -NoNewline

# Sem isto o lobby funciona mas as partidas nunca abrem
$nomeMaquina = $env:COMPUTERNAME
$configMs = Join-Path $WFEmu 'Masterserver\config.json'
$backupMs = "$configMs.bak"
if (-not (Test-Path $backupMs)) { Copy-Item $configMs $backupMs }

$json = Get-Content $configMs -Raw -Encoding UTF8 | ConvertFrom-Json
$mapa = @{}
if ($json.dedicated_hosts) { foreach ($p in $json.dedicated_hosts.PSObject.Properties) { $mapa[$p.Name] = $p.Value } }
$mapa[$nomeMaquina] = $ip
$json.dedicated_hosts = [PSCustomObject]$mapa
$json | ConvertTo-Json -Depth 10 | Set-Content -Path $configMs -Encoding UTF8

$caminhoNode = $configMs.Replace([char]92, '/')
$teste = & $WFNode -e "JSON.parse(require('fs').readFileSync('$caminhoNode','utf8')); console.log('json-ok')" 2>&1
if ("$teste" -notmatch 'json-ok') {
    Copy-Item $backupMs $configMs -Force
    Write-Falha "A configuração ficou inválida. Restaurei o backup."
    Read-Host "  Pressione Enter para sair"
    exit 1
}
Write-Ok "Endereço gravado: $nomeMaquina aponta para $ip"

# O launcher do jogador precisa apontar para o mesmo endereço
$configLauncher = Join-Path $WFGame 'launcher.config.json'
if (Test-Path $configLauncher) {
    try {
        $lj = Get-Content $configLauncher -Raw -Encoding UTF8 | ConvertFrom-Json
        $lj.endereco = $ip
        $lj | ConvertTo-Json -Depth 10 | Set-Content -Path $configLauncher -Encoding UTF8
        Write-Ok "launcher.config.json atualizado para $ip"
    } catch {
        Write-Aviso "Não consegui atualizar o launcher.config.json. Edite o campo 'endereco' à mão."
    }
}

# =====================================================================
Write-Passo "ETAPA 3 de 6  ·  Firewall"
# =====================================================================
$ehAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()
           ).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $ehAdmin) {
    Write-Aviso "Este instalador não está como administrador, então não posso mexer no firewall."
    Write-Info "Depois que ele terminar, clique com o botão direito em FIREWALL.bat"
    Write-Info "e escolha 'Executar como administrador'."
} else {
    $prefixo = 'WarOne'
    $antigas = Get-NetFirewallRule -DisplayName "$prefixo*" -ErrorAction SilentlyContinue
    if ($antigas) { $antigas | Remove-NetFirewallRule -ErrorAction SilentlyContinue }

    New-NetFirewallRule -DisplayName "$prefixo - Login (TCP $WFPortaPublica)" -Direction Inbound -Action Allow `
        -Protocol TCP -LocalPort $WFPortaPublica -Profile Any -ErrorAction Stop | Out-Null
    Write-Ok "Porta $WFPortaPublica liberada (entrada dos jogadores)"

    $portasJogo = ($WFCanais | ForEach-Object { $_.porta })
    New-NetFirewallRule -DisplayName "$prefixo - Partidas (UDP)" -Direction Inbound -Action Allow `
        -Protocol UDP -LocalPort $portasJogo -Profile Any -ErrorAction Stop | Out-Null
    Write-Ok "Portas $($portasJogo -join ', ') liberadas (partidas)"

    foreach ($p in $WFPortasInternas) {
        New-NetFirewallRule -DisplayName "$prefixo - BLOQUEIO $p" -Direction Inbound -Action Block `
            -Protocol TCP -LocalPort $p -Profile Any -ErrorAction Stop | Out-Null
    }
    Write-Ok "Portas internas bloqueadas ($($WFPortasInternas -join ', '))"
    Write-Host ""
    Write-Aviso "Se a sua VPS tiver firewall no painel do provedor, repita lá:"
    Write-Info  "liberar TCP $WFPortaPublica e UDP $($portasJogo -join ', ')."
}

# =====================================================================
Write-Passo "ETAPA 4 de 6  ·  Contas dos jogadores"
# =====================================================================
Write-Info "Cada pessoa precisa de uma conta própria: é o que separa o"
Write-Info "personagem, os itens e o progresso de cada um."
Write-Host ""

$configJs = Join-Path $WFEmu 'XmppServerTcp\config.js'
$backupJs = "$configJs.bak"
if (-not (Test-Path $backupJs)) { Copy-Item $configJs $backupJs }

$jaExistem = @()
$textoJs = Get-Content $configJs -Raw -Encoding UTF8
foreach ($m in [regex]::Matches($textoJs, '(?m)^\s*"(\d+)"\s*:')) { $jaExistem += [int]$m.Groups[1].Value }
if ($jaExistem.Count -gt 0) { Write-Info "Contas que já existem: $($jaExistem -join ', ')" }

$criadas = @()
$proximo = 1
while ($jaExistem -contains $proximo) { $proximo++ }

if (Confirmar "Quer criar contas agora?") {
    do {
        Write-Host ""
        $apelido = Perguntar "Apelido da pessoa (só letras e números, sem espaço)"
        if ($apelido -notmatch '^[A-Za-z0-9_-]{1,20}$') {
            Write-Falha "Apelido inválido. Use letras, números, hífen ou sublinhado."
            continue
        }

        $numero = [int](Perguntar "Número de login desta pessoa" "$proximo")
        if ($jaExistem -contains $numero) {
            Write-Falha "O número $numero já está em uso."
            continue
        }

        $alfabeto = 'abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'.ToCharArray()
        $bytes = New-Object byte[] 12
        [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
        $senha = -join ($bytes | ForEach-Object { $alfabeto[$_ % $alfabeto.Length] })

        $aspas = [string][char]34
        $campos = @(
            ($aspas + 'password' + $aspas + ': ' + $aspas + $senha + $aspas)
            ($aspas + 'allowBindCustomResource' + $aspas + ': false')
            ($aspas + 'admin' + $aspas + ': false')
            ($aspas + 'allowAuthorizationFromListenersId' + $aspas + ': [1]')
        ) -join ', '
        $linha = "`t`t" + $aspas + $numero + $aspas + ': { ' + $campos + ' },'

        $textoJs = Get-Content $configJs -Raw -Encoding UTF8
        $novo = $textoJs -replace '("localAccounts"\s*:\s*\{)', "`$1`r`n$linha"
        Set-Content -Path $configJs -Value $novo -Encoding UTF8 -NoNewline

        $caminhoJs = $configJs.Replace([char]92, '/')
        $ver = & $WFNode -e "require('$caminhoJs'); console.log('config-ok')" 2>&1
        if ("$ver" -notmatch 'config-ok') {
            Copy-Item $backupJs $configJs -Force
            Write-Falha "Deu errado ao gravar a conta. Restaurei o backup."
            continue
        }

        $pasta = Join-Path $WFRoot "_contas\$apelido"
        New-Item -ItemType Directory -Path $pasta -Force | Out-Null

        $dados = @"
WarOne - acesso de $apelido
==================================================

  Servidor : $ip
  Porta    : $WFPortaPublica
  Login    : $numero
  Senha    : $senha

Como entrar:
  1. Extraia o WarOne-Cliente.zip
  2. Rode o AJUSTAR-HOSTS.bat uma vez, como administrador
  3. Abra o WarOne.exe e informe os dados acima

Não compartilhe esta senha com ninguém.
"@
        Set-Content -Path (Join-Path $pasta 'DADOS-DE-ACESSO.txt') -Value $dados -Encoding UTF8

        Write-Ok "Conta de $apelido criada (login $numero, senha $senha)"
        $criadas += [PSCustomObject]@{ Apelido = $apelido; Numero = $numero; Senha = $senha }
        $jaExistem += $numero
        $proximo = $numero + 1
        while ($jaExistem -contains $proximo) { $proximo++ }

    } while (Confirmar "Criar mais uma conta?" $false)
} else {
    Write-Info "Nenhuma conta criada. Você pode criar depois com CRIAR-CONTA.ps1."
}

# =====================================================================
Write-Passo "ETAPA 5 de 6  ·  Ligando o servidor"
# =====================================================================
$jaRodando = @(Get-WFProcessos)
if ($jaRodando.Count -gt 0) {
    Write-Info "O servidor já estava rodando. Vou reiniciar para valer as contas novas."
    & (Join-Path $PSScriptRoot 'PARAR-SERVIDOR.ps1') | Out-Null
    Start-Sleep -Milliseconds 2000
}

Write-Info "Isto leva alguns minutos na primeira vez, porque o jogo precisa"
Write-Info "preparar os dados das missões. Não feche a janela."
Write-Host ""
& (Join-Path $PSScriptRoot 'INICIAR-SERVIDOR.ps1')

# =====================================================================
Write-Passo "ETAPA 6 de 6  ·  Conferindo"
# =====================================================================
Start-Sleep -Milliseconds 3000
$procs = @(Get-WFProcessos)
$noAr = (Test-PortaEmUso $WFPortaPublica)

Write-Host ""
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor $(if ($noAr) { 'Green' } else { 'Red' })
if ($noAr) { Write-Host "    PRONTO. O SERVIDOR ESTÁ NO AR." -ForegroundColor Green }
else { Write-Host "    O SERVIDOR NÃO SUBIU COMPLETAMENTE" -ForegroundColor Red }
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor $(if ($noAr) { 'Green' } else { 'Red' })
Write-Host ""

if ($noAr) {
    Write-Info "$($procs.Count) serviços rodando. Endereço: $ip na porta $WFPortaPublica"
    Write-Host ""
    if ($criadas.Count -gt 0) {
        Write-Host "  O que enviar para cada pessoa:" -ForegroundColor Cyan
        Write-Host ""
        foreach ($c in $criadas) {
            Write-Host "    $($c.Apelido)" -ForegroundColor White
            Write-Host "      servidor $ip  ·  login $($c.Numero)  ·  senha $($c.Senha)" -ForegroundColor Gray
        }
        Write-Host ""
        Write-Info "Os mesmos dados estão em: $WFRoot\_contas\"
        Write-Host ""
        Write-Host "  Cada pessoa precisa receber:" -ForegroundColor Cyan
        Write-Info "  1. WarOne-Cliente.zip   (o jogo com o launcher dentro)"
        Write-Info "  2. Os dados de acesso dela (acima)"
    }
    Write-Host ""
    Write-Info "Para desligar: PARAR-SERVIDOR.bat"
    Write-Info "Para conferir: VERIFICAR-SAUDE.bat"
} else {
    Write-Info "Rode VERIFICAR-SAUDE.bat para ver o que faltou."
    Write-Info "Os logs estão em: $WFLogs"
}
Write-Host ""
Read-Host "  Pressione Enter para fechar"
