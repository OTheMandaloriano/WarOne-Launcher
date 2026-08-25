# =====================================================================
#  Warface Server - cria a conta de um jogador
#
#  Uso:   .\CRIAR-CONTA.ps1 -Numero 2 -Apelido "Joao"
#         .\CRIAR-CONTA.ps1 -Numero 3 -Apelido "Ana" -Senha "minhasenha"
#
#  Cada jogador precisa de um NÚMERO único (é o -uid do cliente) e de
#  uma senha. A conta é gravada em XmppServerTcp\config.js, na seção
#  localAccounts, restrita ao listener 1, que é a porta pública 5222.
#
#  Esse detalhe do listener é o que impede um jogador de se autenticar
#  como "masterserver" ou "dedicated": essas duas contas internas são
#  restritas ao listener 0, que só escuta em 127.0.0.1.
#
#  O script também gera a pasta do jogador em _contas\<Apelido>\ com o
#  atalho de conexão pronto para enviar a ele.
# =====================================================================
param(
    [Parameter(Mandatory=$true)][int]$Numero,
    [Parameter(Mandatory=$true)][string]$Apelido,
    [string]$Senha
)
. (Join-Path $PSScriptRoot '_comum.ps1')

if ($Numero -lt 1) { Write-Falha "O número do jogador precisa ser 1 ou maior."; exit 1 }
if ($Apelido -notmatch '^[A-Za-z0-9_-]{1,20}$') { Write-Falha "Apelido inválido. Use apenas letras, números, hífen e sublinhado."; exit 1 }

if (-not $Senha) {
    $alfabeto = 'abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'.ToCharArray()
    $bytes = New-Object byte[] 12
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $Senha = -join ($bytes | ForEach-Object { $alfabeto[$_ % $alfabeto.Length] })
}

# A senha viaja dentro do parâmetro -token, separada da versão por "~",
# e é gravada entre aspas no config.js. Estes três caracteres quebrariam
# um dos dois formatos.
$proibidos = @('~', '"', [string][char]92)
foreach ($c in $proibidos) {
    if ($Senha.Contains($c)) { Write-Falha "A senha não pode conter o caractere $c"; exit 1 }
}

$configJs = Join-Path $WFEmu 'XmppServerTcp\config.js'
if (-not (Test-Path $configJs)) { Write-Falha "config.js não encontrado em $configJs"; exit 1 }

$texto = Get-Content $configJs -Raw -Encoding UTF8

if ($texto -match ('(?m)^\s*"' + $Numero + '"\s*:')) {
    Write-Falha "O número $Numero já está em uso. Escolha outro."
    exit 1
}
if ($texto -notmatch '"localAccounts"\s*:\s*\{') {
    Write-Falha "Não encontrei a seção localAccounts no config.js."
    exit 1
}

# Backup antes de qualquer alteração
$backup = "$configJs.bak"
if (-not (Test-Path $backup)) { Copy-Item $configJs $backup }

$aspas = [string][char]34
$campos = @(
    ($aspas + 'password' + $aspas + ': ' + $aspas + $Senha + $aspas)
    ($aspas + 'allowBindCustomResource' + $aspas + ': false')
    ($aspas + 'admin' + $aspas + ': false')
    ($aspas + 'allowAuthorizationFromListenersId' + $aspas + ': [1]')
) -join ', '
$linha = "`t`t" + $aspas + $Numero + $aspas + ': { ' + $campos + ' },'

$novo = $texto -replace '("localAccounts"\s*:\s*\{)', "`$1`r`n$linha"
Set-Content -Path $configJs -Value $novo -Encoding UTF8 -NoNewline

# Confere se o arquivo continua válido para o Node antes de dar por feito
$caminhoNode = $configJs.Replace([char]92, '/')
$teste = & $WFNode -e "require('$caminhoNode'); console.log('config-ok')" 2>&1
if ("$teste" -notmatch 'config-ok') {
    Copy-Item $backup $configJs -Force
    Write-Falha "A edição quebrou o config.js. Restaurei o backup, nada foi perdido."
    Write-Info  "$teste"
    exit 1
}

# --- Gera a pasta do jogador -------------------------------------------
$arquivoIp = Join-Path $PSScriptRoot 'servidor-ip.txt'
$ip = if (Test-Path $arquivoIp) { (Get-Content $arquivoIp -Raw).Trim() } else { 'IP_DA_VPS' }

$pasta = Join-Path $WFRoot "_contas\$Apelido"
New-Item -ItemType Directory -Path $pasta -Force | Out-Null

$vbs = @"
' Conexao de $Apelido ao servidor Warface
' Coloque este arquivo dentro da pasta Warface\Bin32Release e clique duas vezes.
CreateObject("WScript.Shell").Run("Game.exe -devmode -uid $Numero -token $WFVersao~$Senha +online_server $ip +online_server_port $WFPortaPublica +online_check_certificate 0 +online_use_tls 1 +online_use_protect 0")
"@
Set-Content -Path (Join-Path $pasta 'CONECTAR.vbs') -Value $vbs -Encoding ASCII

$dados = @"
Servidor Warface - dados de acesso de $Apelido
==================================================

  Servidor : $ip
  Porta    : $WFPortaPublica
  Login    : $Numero
  Senha    : $Senha
  Versão   : $WFVersao

Como entrar:
  1. Coloque CONECTAR.vbs dentro de Warface\Bin32Release\
  2. Clique duas vezes nele.

Não compartilhe esta senha. Se precisar trocar, peça ao dono do servidor.
"@
Set-Content -Path (Join-Path $pasta 'DADOS-DE-ACESSO.txt') -Value $dados -Encoding UTF8

Write-Host ""
Write-Ok "Conta criada para $Apelido"
Write-Info "Login: $Numero"
Write-Info "Senha: $Senha"
Write-Info "Arquivos em: $pasta"
Write-Host ""
Write-Aviso "Reinicie o servidor para a conta passar a valer (PARAR + INICIAR)."
Write-Host ""
