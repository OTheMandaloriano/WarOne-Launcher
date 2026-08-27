using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WarOne.Nucleo;

/// <summary>
/// Aparência do launcher. Tudo aqui é opcional: sem nenhum arquivo de
/// imagem o launcher usa o visual embutido e funciona igual.
///
/// Os caminhos podem ser relativos à pasta do launcher, o que permite
/// distribuir o tema junto com o programa.
/// </summary>
public sealed class Aparencia
{
    /// <summary>Imagem de fundo da tela de abertura (a splash).</summary>
    [JsonPropertyName("imagemDaAbertura")]
    public string ImagemDaAbertura { get; set; } = "";

    /// <summary>Imagem de fundo da janela principal.</summary>
    [JsonPropertyName("imagemDeFundo")]
    public string ImagemDeFundo { get; set; } = "";

    /// <summary>Logo mostrado na abertura, no lugar do nome em texto.</summary>
    [JsonPropertyName("logo")]
    public string Logo { get; set; } = "";

    /// <summary>Cor dos destaques e do botão principal.</summary>
    [JsonPropertyName("corDeDestaque")]
    public string CorDeDestaque { get; set; } = "#00D96A";

    /// <summary>Cor do fundo das janelas.</summary>
    [JsonPropertyName("corDeFundo")]
    public string CorDeFundo { get; set; } = "#0D1012";

    /// <summary>Frase mostrada na abertura enquanto o servidor é consultado.</summary>
    [JsonPropertyName("fraseDaAbertura")]
    public string FraseDaAbertura { get; set; } = "";

    /// <summary>Quanto a imagem de fundo escurece, de 0 a 1, para o texto continuar legível.</summary>
    [JsonPropertyName("escurecerFundo")]
    public double EscurecerFundo { get; set; } = 0.55;
}

/// <summary>
/// Configuração do launcher, lida de launcher.config.json ao lado do
/// executável.
///
/// Nada aqui fica escrito dentro do código: trocar de servidor, de tema ou
/// de versão do jogo tem que ser editar um arquivo de texto, e não
/// recompilar e redistribuir o programa para todo mundo de novo.
/// </summary>
/// <summary>
/// Endereços do servidor fora do jogo: site, Discord, suporte.
///
/// <para>Cada um vira um botão na tela inicial, e <b>o que estiver vazio
/// não vira botão nenhum</b>. Um ícone que abre uma página em branco é
/// pior que ícone nenhum, porque a pessoa clica, não acontece nada, e ela
/// fica achando que o launcher travou.</para>
/// </summary>
public sealed class Links
{
    public string Site { get; set; } = "";
    public string Discord { get; set; } = "";
    public string Suporte { get; set; } = "";
}

public sealed class Configuracao
{
    [JsonPropertyName("nomeDoServidor")]
    public string NomeDoServidor { get; set; } = "Servidor Warface";

    [JsonPropertyName("endereco")]
    public string Endereco { get; set; } = "127.0.0.1";

    [JsonPropertyName("porta")]
    public int Porta { get; set; } = 5222;

    [JsonPropertyName("versaoDoJogo")]
    public string VersaoDoJogo { get; set; } = "1.11700.452.21500";

    /// <summary>
    /// Pasta do jogo. Vazio significa "descobrir sozinho", que é o
    /// comportamento normal: o launcher fica dentro da pasta do jogo.
    /// </summary>
    [JsonPropertyName("pastaDoJogo")]
    public string PastaDoJogo { get; set; } = "";

    /// <summary>
    /// Endereço da nossa API. Enquanto ela não existe, fica vazio e o
    /// launcher esconde o que depende dela, sem quebrar nada.
    /// </summary>
    [JsonPropertyName("api")]
    public string Api { get; set; } = "";

    /// <summary>
    /// Idioma da interface: "pt", "en", ou vazio.
    ///
    /// <para><b>Vazio significa "ainda não escolheram"</b>, e aí vale o
    /// idioma do sistema. Não é o mesmo que "português": gravar "pt" como
    /// padrão faria toda instalação nova nascer em português, inclusive na
    /// máquina de quem nunca leu português, e a pessoa teria que descobrir
    /// onde se troca o idioma lendo uma tela que não entende.</para>
    /// </summary>
    [JsonPropertyName("idioma")]
    public string Idioma { get; set; } = "";

    
    /// <summary>
    /// Numero de patente usado so para conferir o visual enquanto a API
    /// nao existe. Zero desliga: o launcher mostra o perfil como
    /// realmente esta, sem patente. Nao inventa dado em producao.
    /// </summary>
    [JsonPropertyName("patenteDeDemonstracao")]
    public int PatenteDeDemonstracao { get; set; } = 0;

    /// <summary>
    /// Força o jogo a abrir em tela cheia.
    ///
    /// Desligado por padrão: o jogo respeita a própria preferência, e o
    /// modo janela funciona normalmente.
    ///
    /// Existe como contorno. Num diagnóstico aqui, o modo janela parecia
    /// derrubar o jogo em 5 de 7 aberturas, e a medida estava contaminada:
    /// havia um hook de overlay (um `ddraw.dll` de terceiros) no meio das
    /// chamadas de vídeo. Removido o hook, os dois modos funcionaram em 14
    /// de 14 aberturas. Fica aqui porque outra máquina, com outra placa,
    /// pode precisar, e ligar isto é mais barato que investigar de novo.
    /// </summary>
    [JsonPropertyName("abrirEmTelaCheia")]
    public bool AbrirEmTelaCheia { get; set; } = false;

    [JsonPropertyName("aparencia")]
    public Aparencia Aparencia { get; set; } = new();

    /// <summary>Site, Discord e suporte. Vazios não aparecem na tela.</summary>
    public Links Links { get; set; } = new();

    private static readonly JsonSerializerOptions Opcoes = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string CaminhoDoArquivo =>
        Path.Combine(AppContext.BaseDirectory, "launcher.config.json");

    public static Configuracao Carregar()
    {
        try
        {
            if (File.Exists(CaminhoDoArquivo))
            {
                var texto = File.ReadAllText(CaminhoDoArquivo);
                var lida = JsonSerializer.Deserialize<Configuracao>(texto, Opcoes);
                if (lida is not null)
                {
                    lida.Aparencia ??= new Aparencia();
                    return lida;
                }
            }
        }
        catch
        {
            // Arquivo corrompido ou mal formado não pode impedir o launcher
            // de abrir. Cai no padrão e a pessoa corrige nas configurações.
        }

        var padrao = new Configuracao();
        padrao.Salvar();
        return padrao;
    }

    public void Salvar()
    {
        try
        {
            File.WriteAllText(CaminhoDoArquivo, JsonSerializer.Serialize(this, Opcoes));
        }
        catch
        {
            // Sem permissão de escrita (jogo instalado em Arquivos de
            // Programas, por exemplo). Não é motivo para derrubar o app.
        }
    }

    /// <summary>
    /// Resolve um caminho da aparência. Aceita caminho completo ou
    /// relativo à pasta do launcher, e devolve null se o arquivo não
    /// existir, para quem chamou simplesmente ignorar a imagem.
    /// </summary>
    public static string? ResolverArquivo(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return null;
        try
        {
            if (Path.IsPathRooted(caminho))
                return File.Exists(caminho) ? caminho : null;

            var junto = Path.Combine(AppContext.BaseDirectory, caminho);
            return File.Exists(junto) ? junto : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Encontra a pasta do jogo: a configurada, ou procurando a partir de
    /// onde o launcher está. O normal é o launcher morar dentro da pasta
    /// do jogo, então subir alguns níveis resolve.
    /// </summary>
    public string? DescobrirPastaDoJogo()
    {
        if (!string.IsNullOrWhiteSpace(PastaDoJogo) && ExisteJogoEm(PastaDoJogo))
            return PastaDoJogo;

        var atual = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 4 && atual is not null; i++)
        {
            if (ExisteJogoEm(atual.FullName)) return atual.FullName;
            atual = atual.Parent;
        }

        foreach (var candidato in new[]
                 {
                     @"C:\Warface", @"C:\Games\Warface",
                     @"D:\Warface", @"D:\Games\Warface"
                 })
        {
            if (ExisteJogoEm(candidato)) return candidato;
        }

        return null;
    }

    public static bool ExisteJogoEm(string pasta)
    {
        try
        {
            return File.Exists(Path.Combine(pasta, "Bin32Release", "Game.exe"));
        }
        catch
        {
            return false;
        }
    }
}
