# =====================================================================
#  Warface Server - regras de firewall
#
#  Uso:  .\FIREWALL.ps1            (cria as regras)
#        .\FIREWALL.ps1 -Remover   (apaga as regras criadas aqui)
#
#  Abre apenas o que o jogador precisa alcançar e fecha explicitamente
#  as portas internas. O Windows já bloqueia o que não tem regra, mas o
#  MongoDB e o Node costumam criar regras de liberação sozinhos na
#  primeira execução (aquele aviso do firewall que aparece na tela), e é
#  justamente isso que este script desfaz.
# =====================================================================
param(
    [switch]$Remover
)
. (Join-Path $PSScriptRoot '_comum.ps1')

$prefixo = 'WarfaceServer'

$ehAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()
           ).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $ehAdmin) {
    Write-Falha "Este script precisa ser executado como Administrador."
    Write-Info  "Clique com o botão direito em FIREWALL.bat e escolha 'Executar como administrador'."
    exit 1
}

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor White
Write-Host "    WARFACE SERVER - FIREWALL" -ForegroundColor White
Write-Host "  ==================================================================" -ForegroundColor White

# --- Limpa regras anteriores deste script -------------------------------
$antigas = Get-NetFirewallRule -DisplayName "$prefixo*" -ErrorAction SilentlyContinue
if ($antigas) {
    $antigas | Remove-NetFirewallRule -ErrorAction SilentlyContinue
    Write-Info "regras anteriores removidas ($(@($antigas).Count))"
}
if ($Remover) {
    Write-Host ""
    Write-Ok "Regras removidas. O firewall voltou ao estado anterior."
    Write-Host ""
    exit 0
}

# --- Libera o que o jogador precisa -------------------------------------
Write-Passo "Liberando o acesso dos jogadores"

New-NetFirewallRule -DisplayName "$prefixo - Login (TCP $WFPortaPublica)" `
    -Direction Inbound -Action Allow -Protocol TCP -LocalPort $WFPortaPublica `
    -Profile Any -ErrorAction Stop | Out-Null
Write-Ok "TCP $WFPortaPublica liberada (login e lobby)"

# A API serve numeros e avisos ao launcher. Ela e liberada de proposito,
# e a 8081 do emulador continua bloqueada logo abaixo: e justamente para
# nao precisar abrir aquela que esta existe.
New-NetFirewallRule -DisplayName "$prefixo - API do launcher (TCP $WFPortaApi)" `
    -Direction Inbound -Action Allow -Protocol TCP -LocalPort $WFPortaApi `
    -Profile Any -ErrorAction Stop | Out-Null
Write-Ok "TCP $WFPortaApi liberada (API do launcher)"

$portasJogo = ($WFCanais | ForEach-Object { $_.porta })
New-NetFirewallRule -DisplayName "$prefixo - Partidas (UDP $($portasJogo[0])-$($portasJogo[-1]))" `
    -Direction Inbound -Action Allow -Protocol UDP -LocalPort $portasJogo `
    -Profile Any -ErrorAction Stop | Out-Null
Write-Ok "UDP $($portasJogo -join ', ') liberadas (partidas)"

# --- Fecha o que nunca pode sair da máquina -----------------------------
Write-Passo "Fechando as portas internas"
foreach ($p in $WFPortasInternas) {
    $rotulo = switch ($p) {
        27017 { 'MongoDB' }
        5224  { 'XMPP interno' }
        5347  { 'componentes' }
        8081  { 'API sem autenticação' }
        default { "porta $p" }
    }
    New-NetFirewallRule -DisplayName "$prefixo - BLOQUEIO $p ($rotulo)" `
        -Direction Inbound -Action Block -Protocol TCP -LocalPort $p `
        -Profile Any -ErrorAction Stop | Out-Null
    Write-Ok "TCP $p bloqueada ($rotulo)"
}

# --- Conferência --------------------------------------------------------
Write-Passo "Regras ativas"
Get-NetFirewallRule -DisplayName "$prefixo*" -ErrorAction SilentlyContinue |
    Sort-Object DisplayName |
    ForEach-Object { Write-Info "$($_.Action.ToString().PadRight(5)) $($_.DisplayName)" }

Write-Host ""
Write-Aviso "O acesso remoto (RDP, porta 3389) não foi tocado."
Write-Info  "Se a sua VPS deixa o RDP aberto para a internet inteira, vale"
Write-Info  "restringi-lo ao seu próprio IP no painel do provedor. É o alvo"
Write-Info  "mais atacado de uma máquina Windows exposta."
Write-Host ""
