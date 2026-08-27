# =====================================================================
#  GERAR-MANIFESTO - a lista do que o cliente deveria ter
#
#  O launcher confere os arquivos do jogo contra esta lista. Sem ela nao
#  ha verificacao possivel: o botao REPARAR fica desligado e nenhuma
#  atualizacao automatica acontece, porque nao existe com o que comparar.
#
#  O manifesto guarda caminho, tamanho e SHA-256 de cada arquivo. O
#  launcher usa os dois primeiros na verificacao rapida da abertura, que
#  roda em segundos porque nao le o conteudo de nada. O hash so entra na
#  verificacao completa, a do REPARAR, que le byte por byte e por isso
#  demora.
#
#  ----------------------------------------------------------------
#  O QUE ENTRA E O QUE FICA DE FORA
#
#  Entra o que precisa ser identico em todas as maquinas: executaveis,
#  bibliotecas e os .pak com o conteudo do jogo.
#
#  Fica de fora, de proposito:
#
#    - o que cada maquina tem o direito de ter diferente. O game.cfg
#      guarda resolucao e volume; entrar no manifesto faria o launcher
#      chamar de "corrompido" o ajuste que a pessoa escolheu, e o reparo
#      desfaria a escolha dela a cada verificacao.
#
#    - o que nasce do uso: log, cache, captura de tela, save.
#
#    - o proprio launcher. Ele nao pode se substituir enquanto esta em
#      execucao, e o Windows nem deixaria. Atualizar o launcher e outro
#      mecanismo, com outro nome, ainda por fazer.
#
#  ----------------------------------------------------------------
#  QUANTO DEMORA
#
#  O hash le todos os bytes da pasta do jogo. Sao alguns gigabytes, e num
#  disco mecanico isso passa de dez minutos. Rode uma vez a cada
#  publicacao, e nao a cada inicio do servidor.
#
#  Uso:
#      .\GERAR-MANIFESTO.ps1                mostra o que entraria
#      .\GERAR-MANIFESTO.ps1 -Gravar        escreve o _manifesto.json
#      .\GERAR-MANIFESTO.ps1 -Gravar -SemHash    so tamanho, bem mais rapido
# =====================================================================

param(
    [switch]$Gravar,
    [switch]$SemHash
)

. "$PSScriptRoot\_comum.ps1"

Write-Host ""
Write-Host "  ==================================================================" -ForegroundColor Cyan
Write-Host "    WARONE - MANIFESTO DE ARQUIVOS" -ForegroundColor Cyan
Write-Host "  ==================================================================" -ForegroundColor Cyan
Write-Host ""

if (-not $Gravar) {
    Write-Info "Modo de conferencia: nada sera escrito."
    Write-Info "Para gravar de verdade: .\GERAR-MANIFESTO.ps1 -Gravar"
    Write-Host ""
}

if (-not (Test-Path $WFGame)) {
    Write-Falha "Pasta do jogo nao encontrada: $WFGame"
    exit 1
}

# ---------------------------------------------------------------------
#  O que entra
# ---------------------------------------------------------------------

# Extensoes que valem versionar. Uma lista fechada, e nao uma lista de
# exclusoes: assim um tipo de arquivo novo aparecendo na pasta do jogo
# fica de fora ate alguem decidir inclui-lo, em vez de entrar sozinho.
$extensoes = @('.exe', '.dll', '.pak', '.cfg', '.xml', '.lua', '.ini')

# Nomes e pastas que nunca entram, mesmo com extensao da lista acima.
$forasDeSerie = @(
    'game.cfg',           # ajustes de quem joga
    'attributes.xml',     # idem
    'system.cfg',         # idem
    'WarOne.exe',         # o launcher nao se atualiza sozinho
    'WarOne.dll',
    'launcher.config.json',

    # Sobra de ferramenta de terceiros instalada nesta maquina de
    # desenvolvimento. NAO SAO DO JOGO, e a diferenca importa: entrando no
    # manifesto, o launcher passaria a instala-los em toda maquina que
    # rodasse a verificacao. Um deles e o hook de overlay que ja foi
    # medido como causa de travamento.
    'ddraw.dll',
    'imgui.ini'
)
$pastasDeFora = @('_logs', 'USER', 'Profiles', 'ScreenShots', 'Cache', 'logbackups')

$raizCompleta = (Resolve-Path $WFGame).Path
$prefixo = $raizCompleta.TrimEnd('\') + '\'

Write-Info "Varrendo $raizCompleta"
Write-Host ""

$candidatos = Get-ChildItem -Path $raizCompleta -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object {
        $ext = $_.Extension.ToLowerInvariant()
        if ($extensoes -notcontains $ext) { return $false }
        if ($forasDeSerie -contains $_.Name) { return $false }

        $relativo = $_.FullName.Substring($prefixo.Length)
        foreach ($pasta in $pastasDeFora) {
            if ($relativo -like "$pasta\*" -or $relativo -like "*\$pasta\*") { return $false }
        }
        return $true
    }

$total = @($candidatos).Count
if ($total -eq 0) {
    Write-Falha "Nenhum arquivo se qualificou. Confira as extensoes da lista."
    exit 1
}

$tamanhoTotal = ($candidatos | Measure-Object -Property Length -Sum).Sum
Write-Ok "$total arquivos, $([math]::Round($tamanhoTotal / 1GB, 2)) GB"

if ($SemHash) {
    Write-Aviso "Sem hash: a verificacao completa nao vai pegar corrupcao,"
    Write-Aviso "so arquivo faltando ou de tamanho diferente."
} else {
    Write-Info "Calculando SHA-256. Isso le todos os bytes e demora."
}
Write-Host ""

# ---------------------------------------------------------------------
#  Montagem
# ---------------------------------------------------------------------

$arquivos = New-Object System.Collections.Generic.List[object]
$feitos = 0
$comecou = Get-Date

foreach ($arquivo in $candidatos) {
    $feitos++
    $relativo = $arquivo.FullName.Substring($prefixo.Length)

    $hash = ''
    if (-not $SemHash) {
        try {
            $hash = (Get-FileHash -Path $arquivo.FullName -Algorithm SHA256 -ErrorAction Stop).Hash
        } catch {
            # Um arquivo aberto por outro processo nao para a geracao: ele
            # entra so com o tamanho, e a verificacao rapida ainda o cobre.
            Write-Aviso "Sem hash (em uso?): $relativo"
        }
    }

    $arquivos.Add([ordered]@{
        caminho = $relativo
        tamanho = $arquivo.Length
        hash    = $hash
    })

    if ($feitos % 25 -eq 0 -or $feitos -eq $total) {
        $pct = [math]::Round(($feitos / $total) * 100)
        Write-Host "`r    $feitos de $total  ($pct%)          " -NoNewline -ForegroundColor Gray
    }
}
Write-Host ""
Write-Host ""

$demorou = [math]::Round(((Get-Date) - $comecou).TotalSeconds)
Write-Ok "Montado em $demorou s"

# ---------------------------------------------------------------------
#  Gravacao
# ---------------------------------------------------------------------

# Ao lado do _noticias.json, dentro do IgEmulator. E ali que a API le,
# porque ela resolve os caminhos a partir da propria pasta. Gravar em
# _scripts geraria um manifesto que ninguem le, e o mais enganoso disso e
# que o script diria "gravado" e a API continuaria devolvendo 404.
$destino = Join-Path $WFEmu '_manifesto.json'

$manifesto = [ordered]@{
    versao   = $WFVersao
    geradoEm = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')
    # A API precisa deste caminho para achar os arquivos, e o remove antes
    # de responder a quem consulta. Ver o comentario no api.js.
    raiz     = $raizCompleta
    arquivos = $arquivos
}

if (-not $Gravar) {
    Write-Host ""
    Write-Info "Primeiros cinco, para conferencia:"
    $arquivos | Select-Object -First 5 | ForEach-Object {
        $kb = [math]::Round($_.tamanho / 1KB)
        Write-Host "      $($_.caminho)  ($kb KB)" -ForegroundColor DarkGray
    }
    Write-Host ""
    Write-Info "Gravaria em: $destino"
    Write-Info "Para gravar: .\GERAR-MANIFESTO.ps1 -Gravar"
    Write-Host ""
    exit 0
}

# Sem BOM, e nao por gosto. O Out-File -Encoding utf8 do PowerShell 5.1
# escreve os tres bytes de marca no comeco do arquivo, e o JSON.parse do
# Node trata esses bytes como lixo antes do JSON e falha. O sintoma e
# cruel: o script diz "gravado", o arquivo esta la e legivel a olho nu, e
# a API responde 404 como se nao existisse.
try {
    $json = $manifesto | ConvertTo-Json -Depth 4 -Compress
    [System.IO.File]::WriteAllText($destino, $json,
        (New-Object System.Text.UTF8Encoding($false)))
} catch {
    Write-Falha "Falha ao gravar: $($_.Exception.Message)"
    exit 1
}

$kb = [math]::Round((Get-Item $destino).Length / 1KB)
Write-Ok "Gravado: $destino ($kb KB)"
Write-Host ""
Write-Info "A API le este arquivo sozinha, com ate 30 s de atraso."
Write-Info "Confira em: http://127.0.0.1:$WFPortaApi/manifesto"
Write-Host ""
