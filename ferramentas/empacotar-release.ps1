[CmdletBinding(SupportsShouldProcess = $true)]
param([string]$Destino = '')

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$projeto = Join-Path $raiz 'launcher\src\WarOne\WarOne.csproj'
$manifesto = [xml](Get-Content -LiteralPath $projeto -Raw -Encoding UTF8)
$versao = [string]$manifesto.Project.PropertyGroup.Version
if ([string]::IsNullOrWhiteSpace($versao)) { throw 'WarOne.csproj não declara Version.' }

$recursos = Join-Path $raiz 'launcher\src\WarOne\Recursos'
if (Test-Path -LiteralPath $recursos) {
    $arquivosRecursos = @(Get-ChildItem -LiteralPath $recursos -File -Recurse -Force)
    $permitidos = @('bandeiras\br.png','bandeiras\us.png','bandeiras\ru.png')
    $extras = @($arquivosRecursos | Where-Object {
        $relativo = $_.FullName.Substring($recursos.Length).TrimStart('\')
        $relativo -ne 'app.ico' -and $permitidos -notcontains $relativo
    })
    if ($extras.Count -gt 0) {
        throw 'O pacote inclui somente as três bandeiras locais aprovadas; remova recursos de jogo ou arquivos da máquina antes de publicar.'
    }
}

$destinoFinal = if ([string]::IsNullOrWhiteSpace($Destino)) { Join-Path $raiz 'pacotes' } else { [System.IO.Path]::GetFullPath($Destino) }
New-Item -ItemType Directory -Path $destinoFinal -Force | Out-Null
$nome = "WarOne-Launcher-$versao-win-x64"
$zip = Join-Path $destinoFinal "$nome.zip"
$shaArquivo = Join-Path $destinoFinal "$nome.sha256.txt"
if (Test-Path -LiteralPath $zip) { throw "O pacote já existe: $zip" }
if (Test-Path -LiteralPath $shaArquivo) { throw "O hash já existe: $shaArquivo" }

$temporaria = Join-Path ([System.IO.Path]::GetTempPath()) ("warone-release-" + [guid]::NewGuid().ToString('N'))
$publish = Join-Path $temporaria 'publish'
$stage = Join-Path $temporaria 'stage'
New-Item -ItemType Directory -Path $publish,$stage -Force | Out-Null

try {
    if ($PSCmdlet.ShouldProcess($zip, 'Publicar e empacotar WarOne Launcher')) {
        & dotnet publish $projeto -c Release -r win-x64 --self-contained true `
            -p:ApplicationIcon= -p:DebugType=None -p:DebugSymbols=false -o $publish
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou com código $LASTEXITCODE." }

        $executavel = Join-Path $publish 'WarOne.exe'
        if (-not (Test-Path -LiteralPath $executavel)) { throw 'WarOne.exe não foi gerado.' }
        Copy-Item -LiteralPath $executavel -Destination $stage
        Copy-Item -LiteralPath (Join-Path $raiz 'launcher\exemplos\launcher.config.json') -Destination (Join-Path $stage 'launcher.config.json')
        $bandeiras = Join-Path $stage 'Recursos\bandeiras'
        New-Item -ItemType Directory -Path $bandeiras -Force | Out-Null
        foreach ($codigo in @('br','us','ru')) {
            Copy-Item -LiteralPath (Join-Path $recursos "bandeiras\$codigo.png") -Destination $bandeiras
        }
        Copy-Item -LiteralPath (Join-Path $raiz 'distribuicao\LEIA-ME.txt') -Destination $stage
        Copy-Item -LiteralPath (Join-Path $raiz 'LICENSE') -Destination $stage
        Copy-Item -LiteralPath (Join-Path $raiz 'NOTICE.md') -Destination $stage
        $licencaBandeiras = Join-Path $stage 'docs\assets\flags'
        New-Item -ItemType Directory -Path $licencaBandeiras -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $raiz 'docs\assets\flags\LICENSE.txt') -Destination (Join-Path $licencaBandeiras 'LICENSE.txt')
        $licencaIcones = Join-Path $stage 'docs\assets\icons'
        New-Item -ItemType Directory -Path $licencaIcones -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $raiz 'docs\assets\icons\LICENSE.txt') -Destination (Join-Path $licencaIcones 'LICENSE.txt')

        $versoes = [ordered]@{
            produto = 'WarOne Launcher'
            versao = $versao
            sistema = 'Windows x64'
            jogo = 'Warface BR 1.11700.452.21500'
            estado = 'pré-lançamento'
        }
        [System.IO.File]::WriteAllText((Join-Path $stage 'versao.json'), ($versoes | ConvertTo-Json -Depth 4), (New-Object System.Text.UTF8Encoding($false)))
        Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
        $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        [System.IO.File]::WriteAllText($shaArquivo, "$hash  $nome.zip`r`n", (New-Object System.Text.UTF8Encoding($false)))
        Write-Host "PACOTE: $zip" -ForegroundColor Green
        Write-Host "SHA-256: $hash"
    }
} finally {
    if (Test-Path -LiteralPath $temporaria) {
        $temporariaCompleta = [System.IO.Path]::GetFullPath($temporaria)
        $tempCompleto = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath()).TrimEnd('\') + '\'
        if ($temporariaCompleta.StartsWith($tempCompleto, [System.StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $temporaria -Recurse -Force -Confirm:$false
        }
    }
}
