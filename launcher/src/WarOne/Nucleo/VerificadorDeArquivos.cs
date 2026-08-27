using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace WarOne.Nucleo;

/// <summary>Um arquivo do jogo, como o servidor diz que ele deve estar.</summary>
public sealed class ItemDoManifesto
{
    [JsonPropertyName("caminho")] public string Caminho { get; set; } = "";
    [JsonPropertyName("tamanho")] public long Tamanho { get; set; }
    [JsonPropertyName("hash")]    public string Hash { get; set; } = "";
}

/// <summary>
/// A lista do que o cliente deveria ter.
///
/// <para><b>BaseDeDownload</b> é o endereço de onde os arquivos saem. Fica
/// no manifesto, e não na configuração do launcher, porque quem muda o
/// servidor de arquivos é quem publica a atualização, não quem joga.</para>
/// </summary>
public sealed class Manifesto
{
    [JsonPropertyName("versao")]         public string Versao { get; set; } = "";
    [JsonPropertyName("geradoEm")]       public string GeradoEm { get; set; } = "";
    [JsonPropertyName("baseDeDownload")] public string? BaseDeDownload { get; set; }
    [JsonPropertyName("arquivos")]       public List<ItemDoManifesto> Arquivos { get; set; } = new();
}

/// <summary>Por que um arquivo não confere.</summary>
public enum MotivoDaDivergencia
{
    Faltando,
    TamanhoDiferente,
    ConteudoDiferente,
}

public sealed record Divergencia(string Caminho, MotivoDaDivergencia Motivo, long TamanhoEsperado);

/// <summary>Andamento, para a barra e o texto da tela.</summary>
public sealed record AndamentoDaVerificacao(int Feitos, int Total, string Arquivo)
{
    public double Fracao => Total <= 0 ? 0 : (double)Feitos / Total;
}

/// <summary>O que a verificação concluiu.</summary>
public sealed record RelatorioDaVerificacao(
    bool TeveManifesto,
    int Conferidos,
    IReadOnlyList<Divergencia> Divergencias)
{
    public bool EstaIntacto => TeveManifesto && Divergencias.Count == 0;
    public long TotalABaixar => Divergencias.Sum(d => d.TamanhoEsperado);
}

/// <summary>
/// Confere os arquivos do cliente contra o manifesto publicado pelo servidor.
///
/// <para><b>Dois níveis, e a diferença entre eles importa.</b> A verificação
/// rápida olha existência e tamanho, e roda em segundos mesmo num jogo de
/// vários gigabytes, porque não lê o conteúdo de nada: pergunta ao sistema
/// de arquivos o que ele já sabe. É ela que roda sozinha na abertura.</para>
///
/// <para>A completa calcula o hash de cada arquivo, o que significa ler
/// todos os bytes do disco. Pega corrupção que o tamanho não pega, e por
/// isso é o que o botão REPARAR usa. Também é lenta o bastante para
/// justificar a barra de progresso, e é por isso que ela nunca roda
/// sozinha.</para>
///
/// <para><b>Sem manifesto, nada acontece.</b> Se o servidor não publica a
/// lista, não há com o que comparar, e inventar uma verificação local que
/// só confere se o executável existe daria uma falsa sensação de checagem.
/// O relatório diz <c>TeveManifesto = false</c> e a tela mostra isso.</para>
/// </summary>
public static class VerificadorDeArquivos
{
    private static readonly HttpClient Cliente = new() { Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>Busca o manifesto. Null quando o servidor não publica um.</summary>
    public static async Task<Manifesto?> BaixarManifestoAsync(
        Configuracao config, CancellationToken ct = default)
    {
        var bruto = (config.Api ?? "").Trim();
        if (bruto.Length == 0) return null;

        try
        {
            if (!bruto.Contains("://")) bruto = "http://" + bruto;
            var uri = new Uri(bruto);
            var endereco = $"{uri.Scheme}://{uri.Host}:{uri.Port}/manifesto";

            var m = await Cliente.GetFromJsonAsync<Manifesto>(endereco, ct).ConfigureAwait(false);
            return m?.Arquivos.Count > 0 ? m : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Resolve o caminho de um item dentro da pasta do jogo, recusando
    /// qualquer coisa que aponte para fora dela.
    ///
    /// <para>O manifesto vem pela rede. Um caminho como
    /// <c>..\..\Windows\System32\algo.dll</c> faria a atualização escrever
    /// fora do jogo, e é exatamente assim que se transforma um launcher em
    /// ferramenta de instalar o que o servidor quiser na máquina de quem
    /// joga. Comparar o caminho absoluto com a raiz depois de normalizar é
    /// o que fecha isso.</para>
    /// </summary>
    public static string? ResolverDentroDaPasta(string raiz, string relativo)
    {
        if (string.IsNullOrWhiteSpace(relativo)) return null;
        if (Path.IsPathRooted(relativo)) return null;

        try
        {
            var raizCompleta = Path.GetFullPath(raiz);
            var alvo = Path.GetFullPath(Path.Combine(raizCompleta, relativo));

            var prefixo = raizCompleta.EndsWith(Path.DirectorySeparatorChar)
                ? raizCompleta
                : raizCompleta + Path.DirectorySeparatorChar;

            return alvo.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase) ? alvo : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Confere os arquivos. Com <paramref name="completa"/> em false olha
    /// só tamanho; em true calcula o hash de cada um.
    /// </summary>
    public static async Task<RelatorioDaVerificacao> VerificarAsync(
        Manifesto manifesto,
        string pastaDoJogo,
        IProgress<AndamentoDaVerificacao>? andamento = null,
        bool completa = false,
        CancellationToken ct = default)
    {
        var divergentes = new List<Divergencia>();
        var total = manifesto.Arquivos.Count;
        var feitos = 0;

        foreach (var item in manifesto.Arquivos)
        {
            ct.ThrowIfCancellationRequested();

            var caminho = ResolverDentroDaPasta(pastaDoJogo, item.Caminho);
            if (caminho is null)
            {
                // Caminho recusado por apontar para fora da pasta. Não é
                // divergência de arquivo, é manifesto malformado ou
                // malicioso: ignoramos a entrada e seguimos.
                feitos++;
                continue;
            }

            var informacao = new FileInfo(caminho);

            if (!informacao.Exists)
            {
                divergentes.Add(new Divergencia(item.Caminho, MotivoDaDivergencia.Faltando, item.Tamanho));
            }
            else if (item.Tamanho > 0 && informacao.Length != item.Tamanho)
            {
                divergentes.Add(new Divergencia(item.Caminho, MotivoDaDivergencia.TamanhoDiferente, item.Tamanho));
            }
            else if (completa && item.Hash.Length > 0)
            {
                var hash = await CalcularHashAsync(caminho, ct).ConfigureAwait(false);
                if (!string.Equals(hash, item.Hash, StringComparison.OrdinalIgnoreCase))
                    divergentes.Add(new Divergencia(item.Caminho, MotivoDaDivergencia.ConteudoDiferente, item.Tamanho));
            }

            feitos++;
            andamento?.Report(new AndamentoDaVerificacao(feitos, total, item.Caminho));
        }

        return new RelatorioDaVerificacao(true, total, divergentes);
    }

    /// <summary>
    /// SHA-256 de um arquivo, lido aos pedaços.
    ///
    /// Os <c>.pak</c> do Warface passam de um gigabyte. Carregar um deles
    /// inteiro na memória para tirar o hash funcionaria na máquina de
    /// desenvolvimento e falharia na de quem tem 4 GB de RAM.
    /// </summary>
    private static async Task<string> CalcularHashAsync(string caminho, CancellationToken ct)
    {
        await using var fluxo = new FileStream(
            caminho, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 1 << 20, useAsync: true);

        using var sha = SHA256.Create();
        var bytes = await sha.ComputeHashAsync(fluxo, ct).ConfigureAwait(false);
        return Convert.ToHexString(bytes);
    }

    /// <summary>
    /// Baixa os arquivos divergentes, um a um, e os põe no lugar.
    ///
    /// <para><b>Grava em arquivo temporário e só então substitui.</b> Se a
    /// conexão cair no meio, o que ficou pela metade é o temporário, e o
    /// arquivo antigo continua inteiro. Gravando direto por cima, uma queda
    /// de rede deixaria o cliente pior do que estava antes da tentativa de
    /// reparo.</para>
    /// </summary>
    public static async Task<int> BaixarAsync(
        Manifesto manifesto,
        IReadOnlyList<Divergencia> divergencias,
        string pastaDoJogo,
        IProgress<AndamentoDaVerificacao>? andamento = null,
        CancellationToken ct = default)
    {
        var baseUrl = (manifesto.BaseDeDownload ?? "").TrimEnd('/');
        if (baseUrl.Length == 0) return 0;

        var total = divergencias.Count;
        var feitos = 0;

        foreach (var divergente in divergencias)
        {
            ct.ThrowIfCancellationRequested();

            var destino = ResolverDentroDaPasta(pastaDoJogo, divergente.Caminho);
            if (destino is null) { feitos++; continue; }

            var url = $"{baseUrl}/{divergente.Caminho.Replace('\\', '/')}";
            var temporario = destino + ".baixando";

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destino)!);

                using (var resposta = await Cliente.GetAsync(
                           url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                {
                    resposta.EnsureSuccessStatusCode();
                    await using var entrada = await resposta.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                    await using var saida = new FileStream(
                        temporario, FileMode.Create, FileAccess.Write, FileShare.None,
                        bufferSize: 1 << 20, useAsync: true);
                    await entrada.CopyToAsync(saida, ct).ConfigureAwait(false);
                }

                File.Move(temporario, destino, overwrite: true);
                feitos++;
                andamento?.Report(new AndamentoDaVerificacao(feitos, total, divergente.Caminho));
            }
            catch
            {
                // Um arquivo que não veio não impede os outros. O relatório
                // seguinte vai apontá-lo de novo.
                try { if (File.Exists(temporario)) File.Delete(temporario); } catch { }
                feitos++;
                andamento?.Report(new AndamentoDaVerificacao(feitos, total, divergente.Caminho));
            }
        }

        return feitos;
    }
}
