using System.ComponentModel;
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
/// Um aviso publicado pelo servidor, e também um dos banners do topo.
///
/// <para>São a mesma coisa de propósito. Manter duas listas separadas
/// significaria publicar a novidade duas vezes, e é questão de tempo até
/// uma delas ficar para trás e o launcher anunciar um evento que já
/// acabou ao lado do aviso de que ele acabou.</para>
/// </summary>
public sealed class Noticia : INotifyPropertyChanged
{
    [JsonPropertyName("data")]      public string Data { get; set; } = "";
    [JsonPropertyName("categoria")] public string Categoria { get; set; } = "";
    [JsonPropertyName("titulo")]    public string Titulo { get; set; } = "";
    [JsonPropertyName("texto")]     public string Texto { get; set; } = "";
    [JsonPropertyName("destaque")]  public bool Destaque { get; set; }

    /// <summary>
    /// Arte do banner: nome de arquivo em <c>Recursos/banners/</c> ou um
    /// endereço http. Vazio mostra o banner só com texto, que continua
    /// legível porque o fundo não depende da imagem.
    /// </summary>
    [JsonPropertyName("imagem")] public string Imagem { get; set; } = "";

    /// <summary>A tela usa isto direto, para não precisar de conversor.</summary>
    [JsonIgnore]
    public System.Windows.Visibility VisibilidadeDestaque =>
        Destaque ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;

    /// <summary>Preenchida pela tela ao carregar. Null quando não há arte.</summary>
    [JsonIgnore] public System.Windows.Media.ImageSource? Arte { get; set; }

    [JsonIgnore]
    public System.Windows.Visibility VisibilidadeDaArte =>
        Arte is null ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;

    /// <summary>
    /// Qual banner está no ar. É a única propriedade que muda depois de
    /// carregada, e por isso é a única que avisa a tela.
    /// </summary>
    private bool _ativo;
    [JsonIgnore]
    public bool Ativo
    {
        get => _ativo;
        set
        {
            if (_ativo == value) return;
            _ativo = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ativo)));
        }
    }

    /// <summary>
    /// Quanto falta do tempo deste banner, de 0 a 100.
    ///
    /// <para>Vira a barrinha na base do cartão. Sem ela, o carrossel troca
    /// sem aviso: a pessoa começa a ler e o texto muda embaixo dos olhos
    /// sem que nada tivesse indicado que ia mudar.</para>
    /// </summary>
    private double _andamento;
    [JsonIgnore]
    public double Andamento
    {
        get => _andamento;
        set
        {
            if (Math.Abs(_andamento - value) < 0.01) return;
            _andamento = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Andamento)));
        }
    }

    /// <summary>
    /// O rótulo de destaque, já traduzido.
    ///
    /// <para>Ele vive dentro de um <c>DataTemplate</c>, onde não há
    /// <c>x:Name</c> para o code-behind alcançar na troca de idioma. Sai
    /// daqui pelo mesmo caminho da <see cref="Etiqueta"/>.</para>
    /// </summary>
    [JsonIgnore]
    public static string RotuloDestaque => Idioma.T("noticias.destaque");

    /// <summary>A categoria em maiúsculas, ou "AVISO" quando não vier.</summary>
    [JsonIgnore]
    public string Etiqueta => string.IsNullOrWhiteSpace(Categoria)
        ? "AVISO"
        : Categoria.ToUpperInvariant();

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Uma posição do ranking, de jogador ou de clã.</summary>
public sealed class LinhaDeRanking
{
    public int Posicao { get; set; }
    public string Nome { get; set; } = "";
    public string Detalhe { get; set; } = "";
    public string Valor { get; set; } = "";
}

internal sealed class RespostaNoticias
{
    [JsonPropertyName("noticias")] public List<Noticia>? Noticias { get; set; }
}

internal sealed class JogadorDoRanking
{
    [JsonPropertyName("posicao")]     public int Posicao { get; set; }
    [JsonPropertyName("nick")]        public string Nick { get; set; } = "";
    [JsonPropertyName("experiencia")] public long Experiencia { get; set; }
    [JsonPropertyName("patente")]     public int Patente { get; set; }
    [JsonPropertyName("cla")]         public string Cla { get; set; } = "";
}

internal sealed class ClaDoRanking
{
    [JsonPropertyName("posicao")] public int Posicao { get; set; }
    [JsonPropertyName("nome")]    public string Nome { get; set; } = "";
    [JsonPropertyName("pontos")]  public long Pontos { get; set; }
    [JsonPropertyName("membros")] public int Membros { get; set; }
}

internal sealed class RespostaRanking
{
    [JsonPropertyName("jogadores")] public List<JogadorDoRanking>? Jogadores { get; set; }
}

internal sealed class RespostaClas
{
    [JsonPropertyName("clas")] public List<ClaDoRanking>? Clas { get; set; }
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
    /// Monta o endereço em claro. Notícias e ranking não pedem senha,
    /// então não precisam da porta cifrada: são os mesmos dados que
    /// qualquer jogador já vê no lobby.
    /// </summary>
    private static string? EnderecoPublico(Configuracao config, string rota)
    {
        var bruto = (config.Api ?? "").Trim();
        if (bruto.Length == 0) return null;

        try
        {
            if (!bruto.Contains("://")) bruto = "http://" + bruto;
            var uri = new Uri(bruto);
            return $"{uri.Scheme}://{uri.Host}:{uri.Port}{rota}";
        }
        catch
        {
            return null;
        }
    }

    private static async Task<T?> BuscarAsync<T>(Configuracao config, string rota,
                                                 CancellationToken ct) where T : class
    {
        var endereco = EnderecoPublico(config, rota);
        if (endereco is null) return null;

        try
        {
            return await Cliente.GetFromJsonAsync<T>(endereco, ct).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Os avisos publicados. Lista vazia quando não há nenhum.</summary>
    public static async Task<List<Noticia>> NoticiasAsync(
        Configuracao config, CancellationToken ct = default)
    {
        var r = await BuscarAsync<RespostaNoticias>(config, "/noticias", ct);
        return r?.Noticias ?? new List<Noticia>();
    }

    /// <summary>O ranking de jogadores, já pronto para a tela.</summary>
    public static async Task<List<LinhaDeRanking>> RankingDeJogadoresAsync(
        Configuracao config, CancellationToken ct = default)
    {
        var r = await BuscarAsync<RespostaRanking>(config, "/ranking", ct);
        if (r?.Jogadores is null) return new List<LinhaDeRanking>();

        return r.Jogadores.Select(j => new LinhaDeRanking
        {
            Posicao = j.Posicao,
            Nome = string.IsNullOrWhiteSpace(j.Nick) ? "—" : j.Nick,
            Detalhe = string.IsNullOrWhiteSpace(j.Cla)
                ? NomesDePatente.Descrever(j.Patente)
                : $"{NomesDePatente.Descrever(j.Patente)}  ·  {j.Cla}",
            Valor = $"{j.Experiencia:N0} XP",
        }).ToList();
    }

    /// <summary>O ranking de clãs, já pronto para a tela.</summary>
    public static async Task<List<LinhaDeRanking>> RankingDeClasAsync(
        Configuracao config, CancellationToken ct = default)
    {
        var r = await BuscarAsync<RespostaClas>(config, "/clas", ct);
        if (r?.Clas is null) return new List<LinhaDeRanking>();

        return r.Clas.Select(c => new LinhaDeRanking
        {
            Posicao = c.Posicao,
            Nome = string.IsNullOrWhiteSpace(c.Nome) ? "—" : c.Nome,
            Detalhe = c.Membros == 1 ? "1 membro" : $"{c.Membros} membros",
            Valor = $"{c.Pontos:N0} pts",
        }).ToList();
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
