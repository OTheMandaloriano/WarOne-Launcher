# =====================================================================
#  EMPACOTAR - monta os pacotes de distribuicao sem levar o que e nosso
#
#  Ate agora os pacotes eram montados a mao, copiando a pasta do jogo e
#  tirando o que se lembrava de tirar. Lembrar nao e um metodo: basta uma
#  distracao para um log, uma senha ou o nome da maquina sair junto.
#
#  Este script tem uma lista fechada do que NAO sai daqui, e a aplica
#  sempre. O que ele produz e o que pode ser publicado.
#
#  ----------------------------------------------------------------
#  O QUE FICA DE FORA, E POR QUE
#
#  Credenciais
#    O autoexec.cfg do jogo carrega online_dedicated_id e
#    online_dedicated_pwd. Sao as credenciais que o DedicatedServer.exe
#    usa para se registrar no emulador. O Game.exe de quem joga NAO
#    precisa delas: o launcher passa o que o jogador precisa por linha de
#    comando. Deixa-las no pacote e entregar a senha de um servico a todo
#    mundo que baixa o cliente.
#
#    Elas so nao sao um desastre hoje porque a conta dedicated e limitada
#    ao listener 0 (porta 5224, interna). Se um dia essa porta for
#    exposta, a senha ja estara publicada.
#
#  Registros de execucao
#    Game.log, dedicated_*.log e LogBackups contam o que foi jogado, em
#    que maquina e por quem. Nao servem a quem recebe o pacote e dizem
#    coisas sobre quem o montou.
#
#  Ferramentas de terceiros
#    ddraw.dll e imgui.ini sao de um overlay instalado nesta maquina. Nao
#    sao do jogo, e um deles ja foi medido como causa de travamento.
#
#  Configuracao pessoal
#    launcher.config.json guarda o endereco do servidor e as preferencias
#    de quem montou. O pacote leva o modelo, e nao a copia usada aqui.
#    game.cfg guarda resolucao e volume: o jogo recria no primeiro uso.
#
#  Perfis e capturas
#    O que a pessoa jogou e o que ela fotografou sao dela.
#
#  ----------------------------------------------------------------
#  Uso:
#      .\EMPACOTAR.ps1                 mostra o que entraria e o que sairia
#      .\EMPACOTAR.ps1 -Gravar         monta os dois pacotes
#      .\EMPACOTAR.ps1 -Gravar -So cliente
#      .\EMPACOTAR.ps1 -Gravar -So servidor
# =====================================================================

param(
    [switch]$Gravar,
    [ValidateSet('ambos', 'cliente', 'servidor')]
    [string]$So = 'ambos',
    [string]$Destino = ''
)

. "$PSScriptRoot\_comum.ps1"

if ([string]::IsNullOrWhiteSpace($Destino)) {
    $raizRepositorio = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
    $Destino = Join-Path $raizRepositorio 'pacotes'
}

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor Cyan
Write-Host "    WARONE - EMPACOTAR PARA DISTRIBUICAO" -ForegroundColor Cyan
Write-Host "  ==================================================================" -ForegroundColor Cyan
Write-Host ""

if (-not $Gravar) {
    Write-Info "Modo de conferencia: nada sera escrito."
    Write-Info "Para montar de verdade: .\EMPACOTAR.ps1 -Gravar"
    Write-Host ""
}

# ---------------------------------------------------------------------
#  A lista fechada
# ---------------------------------------------------------------------

# Nomes exatos que nunca entram no pacote do cliente.
$ClienteForaPorNome = @(
    'ddraw.dll',            # overlay de terceiros
    'imgui.ini',            # configuracao do mesmo overlay
    'server_profile.txt',   # estado do servidor dedicado
    'Game.log',
    'erro.log',
    'launcher.config.json'  # entra depois, a partir do modelo
)

# Padroes que nunca entram no pacote do cliente.
$ClienteForaPorPadrao = @(
    'dedicated_*.log',
    '*.pdb',
    '*.map'
)

# Pastas inteiras que nao entram.
$ClienteForaPastas = @(
    'LogBackups',
    'ScreenShots',
    'USER',
    'Profiles',
    '_logs',
    '_diag_logs'
)

# Linhas de configuracao que sao apagadas do que entra.
# Cada entrada e um par: arquivo (relativo a raiz do jogo) e o padrao da
# linha a remover.
$LinhasARemover = @(
    @{ Arquivo = 'Game\config\autoexec.cfg'; Padrao = '^\s*online_dedicated_id\b' },
    @{ Arquivo = 'Game\config\autoexec.cfg'; Padrao = '^\s*online_dedicated_pwd\b' }
)

# ---------------------------------------------------------------------
#  Conferencia
# ---------------------------------------------------------------------

if (-not (Test-Path $WFGame)) {
    Write-Falha "Pasta do jogo nao encontrada: $WFGame"
    exit 1
}

$raiz = (Resolve-Path $WFGame).Path
$prefixo = $raiz.TrimEnd('\') + '\'

Write-Passo "Conferindo a pasta do jogo"
Write-Info $raiz
Write-Host ""

$tudo = Get-ChildItem -Path $raiz -Recurse -File -ErrorAction SilentlyContinue
$fora = New-Object System.Collections.Generic.List[object]
$dentro = New-Object System.Collections.Generic.List[object]

foreach ($arquivo in $tudo) {
    $relativo = $arquivo.FullName.Substring($prefixo.Length)
    $motivo = $null

    if ($ClienteForaPorNome -contains $arquivo.Name) {
        $motivo = 'nome na lista de exclusao'
    }
    if (-not $motivo) {
        foreach ($padrao in $ClienteForaPorPadrao) {
            if ($arquivo.Name -like $padrao) { $motivo = "padrao $padrao"; break }
        }
    }
    if (-not $motivo) {
        foreach ($pasta in $ClienteForaPastas) {
            if ($relativo -like "$pasta\*" -or $relativo -like "*\$pasta\*") {
                $motivo = "pasta $pasta"; break
            }
        }
    }

    if ($motivo) {
        $fora.Add([PSCustomObject]@{ Caminho = $relativo; Motivo = $motivo; Bytes = $arquivo.Length })
    } else {
        $dentro.Add($arquivo)
    }
}

$mbDentro = [math]::Round((($dentro | Measure-Object -Property Length -Sum).Sum) / 1GB, 2)
$kbFora = [math]::Round((($fora | Measure-Object -Property Bytes -Sum).Sum) / 1KB, 1)

Write-Ok  ("{0} arquivos entram  ({1} GB)" -f $dentro.Count, $mbDentro)
Write-Aviso ("{0} arquivos ficam de fora  ({1} KB)" -f $fora.Count, $kbFora)
Write-Host ""

if ($fora.Count -gt 0) {
    Write-Info "O que fica de fora:"
    $fora | Group-Object Motivo | Sort-Object Count -Descending | ForEach-Object {
        Write-Host ("      {0,-28} {1} arquivo(s)" -f $_.Name, $_.Count) -ForegroundColor DarkGray
        $_.Group | Select-Object -First 3 | ForEach-Object {
            Write-Host ("          {0}" -f $_.Caminho) -ForegroundColor DarkGray
        }
        if ($_.Count -gt 3) {
            Write-Host ("          ... e mais {0}" -f ($_.Count - 3)) -ForegroundColor DarkGray
        }
    }
    Write-Host ""
}

# ---------------------------------------------------------------------
#  Linhas de credencial
# ---------------------------------------------------------------------

Write-Passo "Conferindo linhas de credencial"
$aLimpar = New-Object System.Collections.Generic.List[object]

foreach ($regra in $LinhasARemover) {
    $caminho = Join-Path $raiz $regra.Arquivo
    if (-not (Test-Path $caminho)) { continue }
    $linhas = Get-Content $caminho -ErrorAction SilentlyContinue
    $achadas = @($linhas | Where-Object { $_ -match $regra.Padrao })
    foreach ($l in $achadas) {
        $aLimpar.Add([PSCustomObject]@{ Arquivo = $regra.Arquivo; Linha = $l.Trim() })
    }
}

if ($aLimpar.Count -eq 0) {
    Write-Ok "Nenhuma credencial encontrada nos arquivos de configuracao."
} else {
    Write-Aviso "$($aLimpar.Count) linha(s) com credencial serao removidas do pacote:"
    foreach ($l in $aLimpar) {
        # Mostra a chave e esconde o valor: este script tambem gera log.
        $chave = ($l.Linha -split '\s+')[0]
        Write-Host ("      {0}  ->  {1} <valor oculto>" -f $l.Arquivo, $chave) -ForegroundColor Yellow
    }
}
Write-Host ""

if (-not $Gravar) {
    Write-Info "Nada foi escrito. Para montar: .\EMPACOTAR.ps1 -Gravar"
    Write-Host ""
    exit 0
}

# ---------------------------------------------------------------------
#  Montagem
# ---------------------------------------------------------------------

$sete = 'C:\Program Files\7-Zip\7z.exe'
if (-not (Test-Path $sete)) {
    Write-Falha "7-Zip nao encontrado em $sete"
    Write-Info "Instale o 7-Zip ou ajuste o caminho no topo deste script."
    exit 1
}

New-Item -ItemType Directory -Path $Destino -Force | Out-Null
$temporaria = Join-Path $env:TEMP ("warone-pacote-" + [System.Guid]::NewGuid().ToString('N').Substring(0, 8))

try {
    if ($So -eq 'ambos' -or $So -eq 'cliente') {
        Write-Passo "Montando o pacote do cliente"
        $palco = Join-Path $temporaria 'WarOne'
        New-Item -ItemType Directory -Path $palco -Force | Out-Null

        $feitos = 0
        foreach ($arquivo in $dentro) {
            $relativo = $arquivo.FullName.Substring($prefixo.Length)
            $alvo = Join-Path $palco $relativo
            $pastaAlvo = Split-Path -Parent $alvo
            if (-not (Test-Path $pastaAlvo)) { New-Item -ItemType Directory -Path $pastaAlvo -Force | Out-Null }
            Copy-Item $arquivo.FullName $alvo -Force
            $feitos++
            if ($feitos % 50 -eq 0) {
                Write-Host ("`r    copiando {0} de {1}   " -f $feitos, $dentro.Count) -NoNewline -ForegroundColor Gray
            }
        }
        Write-Host ("`r    copiados {0} arquivos          " -f $feitos) -ForegroundColor Gray

        # As linhas de credencial saem da COPIA, nunca do original.
        foreach ($regra in $LinhasARemover) {
            $copia = Join-Path $palco $regra.Arquivo
            if (-not (Test-Path $copia)) { continue }
            $linhas = Get-Content $copia
            $limpas = $linhas | Where-Object { $_ -notmatch $regra.Padrao }
            Set-Content -Path $copia -Value $limpas -Encoding utf8
        }
        Write-Ok "Credenciais removidas da copia"

        # O modelo de configuracao, e nao o arquivo desta maquina.
        $modelo = Join-Path $WFRoot 'launcher.config.exemplo.json'
        if (Test-Path $modelo) {
            Copy-Item $modelo (Join-Path $palco 'launcher.config.json') -Force
            Write-Ok "launcher.config.json veio do modelo"
        } else {
            Write-Aviso "Modelo de configuracao nao encontrado; o pacote vai sem ele."
            Write-Info "O launcher cria um na primeira execucao."
        }

        $zip = Join-Path $Destino 'WarOne-Cliente.zip'
        if (Test-Path $zip) { Remove-Item $zip -Force }
        Push-Location $temporaria
        & $sete a -tzip $zip 'WarOne' -mx1 | Out-Null
        Pop-Location

        $gb = [math]::Round((Get-Item $zip).Length / 1GB, 2)
        Write-Ok "Pacote do cliente: $zip ($gb GB)"
        Write-Host ""
    }

    if ($So -eq 'ambos' -or $So -eq 'servidor') {
        Write-Passo "Pacote do servidor"
        Write-Aviso "O pacote do servidor leva o config.js com as senhas das contas."
        Write-Info "Isso e necessario: sem elas o emulador nao sobe."
        Write-Info "Ele so deve ir para quem vai HOSPEDAR, nunca para quem vai jogar."
        Write-Host ""
        Write-Info "Este script ainda nao monta o do servidor. Use o procedimento"
        Write-Info "manual descrito em servidor/docs/, e troque as senhas de servico"
        Write-Info "antes de entregar a alguem."
        Write-Host ""
    }
}
finally {
    if (Test-Path $temporaria) {
        Remove-Item $temporaria -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Ok "Pronto."
Write-Host ""
