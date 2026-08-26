# =====================================================================
#  Warface - instalador do jogador
#
#  Coloca cada coisa no lugar certo dentro da pasta do jogo, ajusta o
#  Windows e testa a conexão com o servidor. Você só precisa ter o jogo
#  extraído em algum lugar e os três dados que o dono do servidor mandou.
#
#  É seguro rodar de novo quantas vezes quiser.
# =====================================================================
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch {}

function Passo  { param($t) Write-Host ""; Write-Host "  $t" -ForegroundColor Cyan }
function Ok     { param($t) Write-Host "    [ OK ] $t" -ForegroundColor Green }
function Falha  { param($t) Write-Host "    [FALHA] $t" -ForegroundColor Red }
function Aviso  { param($t) Write-Host "    [AVISO] $t" -ForegroundColor Yellow }
function Info   { param($t) Write-Host "    $t" -ForegroundColor Gray }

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
Write-Host "    WARFACE - INSTALADOR DO JOGADOR" -ForegroundColor White
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor White
Write-Host ""
Write-Host "    Vou deixar o jogo pronto para você entrar no servidor." -ForegroundColor Gray
Write-Host "    Tenha em mãos o endereço, o login e a senha que te passaram." -ForegroundColor Gray
Write-Host ""

# =====================================================================
Passo "ETAPA 1 de 5  ·  Encontrando o jogo"
# =====================================================================
$candidatos = @()
foreach ($raiz in @('C:\Warface', 'C:\Games\Warface', 'D:\Warface', 'D:\Games\Warface',
                    "$env:USERPROFILE\Desktop\Warface", "$env:USERPROFILE\Downloads\Warface")) {
    if (Test-Path (Join-Path $raiz 'Bin32Release\Game.exe')) { $candidatos += $raiz }
}
# a pasta do próprio instalador pode estar ao lado do jogo
$aoLado = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (Test-Path (Join-Path $aoLado 'Warface\Bin32Release\Game.exe')) { $candidatos += (Join-Path $aoLado 'Warface') }

$pastaJogo = $null
if ($candidatos.Count -gt 0) {
    $pastaJogo = $candidatos[0]
    Ok "Encontrei o jogo em: $pastaJogo"
    Write-Host ""
    if (-not (Confirmar "É essa a pasta correta?")) { $pastaJogo = $null }
}

while (-not $pastaJogo) {
    Write-Host ""
    Info "Preciso da pasta onde você extraiu o jogo."
    Info "É a pasta que tem dentro dela a subpasta 'Bin32Release'."
    Write-Host ""
    $tentativa = Perguntar "Caminho da pasta Warface"
    $tentativa = $tentativa.Trim('"', ' ')
    if (Test-Path (Join-Path $tentativa 'Bin32Release\Game.exe')) {
        $pastaJogo = $tentativa
        Ok "Jogo encontrado."
    } else {
        Falha "Não achei o Game.exe em '$tentativa\Bin32Release'."
        if (-not (Confirmar "Tentar outro caminho?")) { exit 1 }
    }
}
$binJogo = Join-Path $pastaJogo 'Bin32Release'

# Aviso sobre pastas problemáticas
if ($pastaJogo -match '(?i)Program Files|OneDrive') {
    Aviso "O jogo está em '$pastaJogo'."
    Info  "Essa pasta costuma bloquear gravação e o jogo pode falhar."
    Info  "O ideal é mover para algo como C:\Warface antes de continuar."
    Write-Host ""
    if (-not (Confirmar "Continuar mesmo assim?" $false)) { exit 1 }
}

# =====================================================================
Passo "ETAPA 2 de 5  ·  Conferindo o que o jogo precisa"
# =====================================================================
# Visual C++ 2010 x86: o jogo é 32 bits, então precisa da versão x86
# mesmo em Windows 64 bits.
$vc2010 = $false
foreach ($chave in @(
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\10.0\VC\VCRedist\x86',
    'HKLM:\SOFTWARE\Microsoft\VisualStudio\10.0\VC\VCRedist\x86')) {
    if (Test-Path $chave) { $vc2010 = $true; break }
}
if (-not $vc2010) {
    $dll = Join-Path $env:SystemRoot 'SysWOW64\msvcr100.dll'
    if (-not (Test-Path $dll)) { $dll = Join-Path $env:SystemRoot 'System32\msvcr100.dll' }
    if (Test-Path $dll) { $vc2010 = $true }
}
if ($vc2010) { Ok "Visual C++ 2010 (x86)" }
else {
    Aviso "Visual C++ 2010 (x86) não encontrado"
    Info  "Sem ele o jogo fecha sozinho ao abrir."
    Info  "Baixe 'Microsoft Visual C++ 2010 Redistributable (x86)' e instale."
}

# DirectX 9 (d3dx9_42.dll é a que o CryEngine desta build usa)
$dx = (Test-Path (Join-Path $env:SystemRoot 'SysWOW64\d3dx9_42.dll')) -or
      (Test-Path (Join-Path $env:SystemRoot 'System32\d3dx9_42.dll'))
if ($dx) { Ok "DirectX 9" }
else {
    Aviso "DirectX 9 não encontrado"
    Info  "Sem ele o jogo fecha ao carregar o vídeo."
    Info  "Procure por 'DirectX End-User Runtime Web Installer' no site da Microsoft."
    $preReq = Join-Path $pastaJogo 'PreReqs'
    if (Test-Path $preReq) { Info "Pode ser que já venha em: $preReq" }
}

# =====================================================================
Passo "ETAPA 3 de 5  ·  Seus dados de acesso"
# =====================================================================
# Se o dono mandou um CONECTAR.vbs pronto, aproveita os dados dele.
$vbsExistente = @(Get-ChildItem (Split-Path -Parent $PSScriptRoot) -Filter 'CONECTAR.vbs' -Recurse -ErrorAction SilentlyContinue |
                  Select-Object -First 1)
$ip = $null; $login = $null; $senha = $null; $versao = '1.11700.452.21500'

if ($vbsExistente.Count -gt 0) {
    $conteudo = Get-Content $vbsExistente[0].FullName -Raw
    if ($conteudo -match '-uid (\S+) -token (\S+)~(\S+) \+online_server (\S+)') {
        $login = $matches[1]; $versao = $matches[2]; $senha = $matches[3]; $ip = $matches[4]
        Ok "Achei um CONECTAR.vbs pronto (login $login, servidor $ip)"
        Write-Host ""
        if (-not (Confirmar "Usar esses dados?")) { $ip = $null; $login = $null; $senha = $null }
    }
}

if (-not $ip) {
    Write-Host ""
    Info "Digite os três dados que o dono do servidor te passou."
    Write-Host ""
    $ip    = (Perguntar "Endereço do servidor").Trim()
    $login = (Perguntar "Seu login (um número)").Trim()
    $senha = (Perguntar "Sua senha").Trim()
}

if (-not $ip -or -not $login -or -not $senha) {
    Falha "Os três dados são obrigatórios."
    Read-Host "  Pressione Enter para sair"
    exit 1
}
if ($login -notmatch '^\d+$') {
    Aviso "O login normalmente é um número. Você digitou '$login'."
    if (-not (Confirmar "Está certo?" $false)) { Read-Host "  Enter para sair"; exit 1 }
}

# Grava o atalho dentro de Bin32Release, ao lado do Game.exe, que é onde
# ele precisa estar para o jogo encontrar seus arquivos.
$destinoVbs = Join-Path $binJogo 'CONECTAR.vbs'
$vbs = @"
' Conexao ao servidor Warface
CreateObject("WScript.Shell").Run("Game.exe -devmode -uid $login -token $versao~$senha +online_server $ip +online_server_port 5222 +online_check_certificate 0 +online_use_tls 1 +online_use_protect 0")
"@
Set-Content -Path $destinoVbs -Value $vbs -Encoding ASCII
Ok "Atalho criado em: $destinoVbs"

# =====================================================================
Passo "ETAPA 4 de 5  ·  Ajustando o Windows"
# =====================================================================
# O cliente tenta falar com os servidores oficiais da Level Up ao abrir.
# Eles não existem mais, então a chamada fica pendurada e o jogo demora
# ou trava. Apontar para 127.0.0.1 faz falhar na hora e seguir em frente.
$ehAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()
           ).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

$dominios = @(
    'game.warface.levelup.com.br'
    'game.warface.levelupgames.com.br'
    'auth.warface.levelupgames.com.br'
    'config.warface.levelupgames.com.br'
    'download.warface.levelupgames.com.br'
    'minhaconta.levelupgames.com.br'
    'www.levelup.com.br'
)

if ($ehAdmin) {
    $arquivoHosts = Join-Path $env:SystemRoot 'System32\drivers\etc\hosts'
    $backupHosts  = "$arquivoHosts.warface.bak"
    if (-not (Test-Path $backupHosts)) { Copy-Item $arquivoHosts $backupHosts }
    $textoHosts = Get-Content $arquivoHosts -Raw
    $novas = @()
    foreach ($d in $dominios) {
        if ($textoHosts -notmatch [regex]::Escape($d)) { $novas += "127.0.0.1`t$d" }
    }
    if ($novas.Count -gt 0) {
        Add-Content -Path $arquivoHosts -Value ("`r`n# Warface - servidor privado`r`n" + ($novas -join "`r`n"))
        Ok "$($novas.Count) ajuste(s) aplicados (o jogo abre mais rápido)"
    } else {
        Ok "Ajustes já estavam aplicados"
    }
    Info "Backup do original em: $backupHosts"
} else {
    Aviso "Não estou como administrador, então pulei este ajuste."
    Info  "O jogo ainda funciona, mas pode demorar na tela inicial."
    Info  "Para aplicar: botão direito em INSTALAR.bat, 'Executar como administrador'."
}

# =====================================================================
Passo "ETAPA 5 de 5  ·  Testando a conexão"
# =====================================================================
Info "Vendo se o servidor $ip responde na porta 5222..."
$conectou = $false
try {
    $cliente = New-Object System.Net.Sockets.TcpClient
    $tarefa = $cliente.BeginConnect($ip, 5222, $null, $null)
    if ($tarefa.AsyncWaitHandle.WaitOne(6000, $false) -and $cliente.Connected) {
        $conectou = $true
        $cliente.EndConnect($tarefa)
    }
    $cliente.Close()
} catch { }

if ($conectou) {
    Ok "O servidor respondeu. Está no ar."
} else {
    Aviso "O servidor não respondeu agora."
    Info  "Isso pode ser: o servidor está desligado no momento, o endereço"
    Info  "está errado, ou a porta 5222 não foi liberada lá."
    Info  "Confirme o endereço com o dono. O jogo já está instalado de qualquer forma."
}

# --- atalho na área de trabalho ---
Write-Host ""
if (Confirmar "Criar um atalho na área de trabalho?") {
    try {
        $shell = New-Object -ComObject WScript.Shell
        $lnk = $shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'Warface.lnk'))
        $lnk.TargetPath = $destinoVbs
        $lnk.WorkingDirectory = $binJogo
        $icone = Join-Path $pastaJogo 'Warface.ico'
        if (Test-Path $icone) { $lnk.IconLocation = $icone }
        $lnk.Description = 'Warface - servidor privado'
        $lnk.Save()
        Ok "Atalho criado na área de trabalho"
    } catch {
        Aviso "Não consegui criar o atalho: $($_.Exception.Message)"
    }
}

Write-Host ""
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host "    PRONTO PARA JOGAR" -ForegroundColor Green
Write-Host "  ══════════════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host ""
Info "Para entrar, clique no atalho da área de trabalho, ou no arquivo:"
Info "  $destinoVbs"
Write-Host ""
Info "Na primeira vez o jogo demora um pouco e você cria seu personagem."
Write-Host ""

if (Confirmar "Abrir o jogo agora?" $false) {
    Start-Process -FilePath 'wscript.exe' -ArgumentList "`"$destinoVbs`"" -WorkingDirectory $binJogo
    Info "Abrindo... pode levar um minuto."
    Start-Sleep -Milliseconds 3000
} else {
    Read-Host "  Pressione Enter para fechar"
}
