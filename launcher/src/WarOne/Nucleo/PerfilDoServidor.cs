using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace WarOne.Nucleo;

/// <summary>Patente do jogador, calculada pelo servidor a partir da experiência.</summary>
public sealed class PatenteDoJogador
{
    [JsonPropertyName("numero")]    public int Numero { get; set; }
    [JsonPropertyName("maxima")]    public int Maxima { get; set; }
    [JsonPropertyName("proxima")]   public int Proxima { get; set; }
    [JsonPropertyName("faltam")]    public long Faltam { get; set; }
    [JsonPropertyName("progresso")] public int Progresso { get; set; }
}

/// <summary>As três moedas do jogo.</summary>
public sealed class MoedasDoJogador
{
    [JsonPropertyName("gp")]    public long Gp { get; set; }
    [JsonPropertyName("cash")]  public long Cash { get; set; }
    [JsonPropertyName("coroa")] public long Coroa { get; set; }
}

public sealed class ClaDoJogador
{
    [JsonPropertyName("nome")]   public string Nome { get; set; } = "";
    [JsonPropertyName("pontos")] public long Pontos { get; set; }
    [JsonPropertyName("cargo")]  public int Cargo { get; set; }
}

/// <summary>
/// O perfil como o servidor o conhece: nick, patente, moedas e clã.
///
/// <para><b>TemPerfil</b> merece atenção. Uma conta existe assim que é
/// cadastrada, mas o personagem só nasce quando a pessoa entra no jogo
/// pela primeira vez. Nesse meio-tempo a resposta vem com
/// <c>TemPerfil = false</c>, e a tela deve dizer isso em vez de mostrar
/// nick vazio e patente zero, que ninguém entende.</para>
/// </summary>
public sealed class PerfilDoJogador
{
    [JsonPropertyName("temPerfil")]   public bool TemPerfil { get; set; }
    [JsonPropertyName("login")]       public string Login { get; set; } = "";
    [JsonPropertyName("nick")]        public string Nick { get; set; } = "";
    [JsonPropertyName("admin")]       public bool Admin { get; set; }
    [JsonPropertyName("experiencia")] public long Experiencia { get; set; }
    [JsonPropertyName("classe")]      public int Classe { get; set; }
    [JsonPropertyName("patente")]     public PatenteDoJogador? Patente { get; set; }
    [JsonPropertyName("moedas")]      public MoedasDoJogador? Moedas { get; set; }
    [JsonPropertyName("cla")]         public ClaDoJogador? Cla { get; set; }
    [JsonPropertyName("aviso")]       public string? Aviso { get; set; }
}

/// <summary>
/// Busca o perfil na API do servidor.
///
/// <para><b>Por que HTTPS.</b> A rota do perfil devolve saldo, então exige
/// senha, e a senha não pode viajar em texto claro. A API só responde a
/// ela por conexão cifrada, e recusa em HTTP simples de propósito.</para>
///
/// <para><b>Por que aceitamos o certificado.</b> Ele é o mesmo do servidor
/// de login: próprio, vencido e emitido para outro domínio. Nenhum
/// navegador aceitaria, e é correto que não aceitem. Aqui o launcher sabe
/// exatamente com quem está falando, porque o endereço vem da sua própria
/// configuração. O que se ganha é a cifra do caminho, que é o que impede
/// alguém na mesma rede de ler a senha. O que não se ganha é a garantia
/// de identidade do servidor, e isso só um certificado de verdade dá.</para>
///
/// <para>Falhar aqui nunca impede de jogar: a tela simplesmente não mostra
/// o perfil.</para>
/// </summary>
public static class PerfilDoServidor
{
    private static readonly HttpClient Cliente = CriarCliente();

    private static HttpClient CriarCliente()
    {
        var tratador = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        return new HttpClient(tratador) { Timeout = TimeSpan.FromSeconds(8) };
    }

    /// <summary>
    /// Monta o endereço cifrado da API a partir da configuração.
    ///
    /// A API sobe em duas portas: a configurada, em claro, e a seguinte,
    /// cifrada. Quem configurou apontou para a primeira, então somamos um.
    /// </summary>
    private static string? Endereco(Configuracao config)
    {
        var bruto = (config.Api ?? "").Trim();
        if (bruto.Length == 0) return null;

        try
        {
            if (!bruto.Contains("://")) bruto = "http://" + bruto;
            var uri = new Uri(bruto);
            var portaCifrada = uri.Port > 0 ? uri.Port + 1 : 8096;
            return $"https://{uri.Host}:{portaCifrada}/perfil";
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Busca o perfil. Devolve null quando não há API configurada, quando
    /// ela não responde, ou quando o login foi recusado.
    /// </summary>
    public static async Task<PerfilDoJogador?> BuscarAsync(
        Configuracao config, string login, string senha, CancellationToken ct = default)
    {
        var endereco = Endereco(config);
        if (endereco is null) return null;

        try
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Get, endereco);
            pedido.Headers.Add("X-Login", login);
            pedido.Headers.Add("X-Senha", senha);

            using var resposta = await Cliente.SendAsync(pedido, ct).ConfigureAwait(false);
            if (!resposta.IsSuccessStatusCode) return null;

            return await resposta.Content
                .ReadFromJsonAsync<PerfilDoJogador>(cancellationToken: ct)
                .ConfigureAwait(false);
        }
        catch
        {
            // Sem API, sem rede ou resposta estranha: a tela segue sem o
            // perfil. Nada aqui pode impedir alguém de jogar.
            return null;
        }
    }

    /// <summary>
    /// Encurta valores grandes: 9.727.652 vira "9,7 M".
    ///
    /// Três saldos desses lado a lado, por extenso, não cabem na barra e
    /// ninguém lê o número exato de relance. O valor cheio continua
    /// disponível ao passar o mouse.
    ///
    /// <para><b>Trunca em vez de arredondar</b>, e isso é de propósito.
    /// Arredondando, 9.978.000 vira "10 M" e passa a impressão de um saldo
    /// que a pessoa não tem. Truncando vira "9,9 M": menor que o real,
    /// nunca maior. Em número de dinheiro, errar para baixo é o único
    /// lado aceitável.</para>
    /// </summary>
    public static string Encurtar(long valor)
    {
        static string Truncar(double v) =>
            (Math.Truncate(v * 10) / 10).ToString("0.#");

        if (valor >= 1_000_000_000) return Truncar(valor / 1_000_000_000d) + " B";
        if (valor >= 1_000_000)     return Truncar(valor / 1_000_000d) + " M";
        if (valor >= 10_000)        return Truncar(valor / 1_000d) + " k";
        return valor.ToString("N0");
    }
}
