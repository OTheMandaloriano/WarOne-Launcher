using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace WarOne.Nucleo;

/// <summary>
/// O que o launcher sabe sobre quem entrou.
///
/// Hoje sabemos apenas o login: nome e patente vivem no perfil do jogo,
/// que só existe depois que a pessoa cria o personagem, e virão pela API.
/// Por isso os campos são anuláveis, e a interface trata a ausência em vez
/// de mostrar espaço vazio.
/// </summary>
public sealed class Perfil
{
    public required string Login { get; init; }

    /// <summary>Nome no jogo. Nulo enquanto a API não existir.</summary>
    public string? Nome { get; init; }

    /// <summary>Número da patente, de 1 a 100. Nulo enquanto não soubermos.</summary>
    public int? Patente { get; init; }

    public bool TemPerfilDoJogo => !string.IsNullOrWhiteSpace(Nome);
}

/// <summary>
/// Imagens do perfil: insígnia da patente e avatar.
///
/// Todas ficam em Recursos, fora do controle de versão, e são montadas
/// pelo script ferramentas\baixar-assets.ps1. Sem elas o launcher abre
/// igual, apenas sem as imagens.
/// </summary>
public static class ImagensDoPerfil
{
    /// <summary>
    /// Onde mora cada família de imagem: <c>Recursos/avatares</c>,
    /// <c>Recursos/patentes</c>, e assim por diante.
    ///
    /// <para>É público porque a abertura também precisa da convenção, para
    /// ler essas imagens antes das telas pedirem. Duas cópias do mesmo
    /// <c>Path.Combine</c> em arquivos diferentes é o tipo de coisa que
    /// diverge no dia em que a pasta mudar de nome.</para>
    /// </summary>
    public static string Pasta(string qual) =>
        Path.Combine(AppContext.BaseDirectory, "Recursos", qual);

    /// <summary>
    /// Insígnia da patente. Devolve nulo se a patente for desconhecida ou
    /// se o arquivo não estiver na máquina.
    /// </summary>
    public static BitmapImage? Insignia(int? patente)
    {
        if (patente is not int n || n < 1 || n > 100) return null;
        var arquivo = Path.Combine(Pasta("patentes"), $"rank{n}.png");
        return Tema.CarregarImagem(arquivo);
    }

    /// <summary>
    /// Avatar do jogador.
    ///
    /// Enquanto não há avatar de verdade, sorteamos um da pasta, mas de
    /// forma estável: o mesmo login sempre recebe o mesmo avatar. Um avatar
    /// que muda a cada abertura pareceria defeito, não sorteio.
    /// </summary>
    public static BitmapImage? Avatar(string login)
    {
        try
        {
            var pasta = Pasta("avatares");
            if (!Directory.Exists(pasta)) return null;

            var arquivos = Directory.GetFiles(pasta)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (arquivos.Length == 0) return null;

            // Hash do login em vez de sorteio: dá o mesmo resultado toda vez,
            // nesta e em qualquer outra máquina.
            var bytes = MD5.HashData(Encoding.UTF8.GetBytes(login ?? ""));
            var indice = BitConverter.ToUInt32(bytes, 0) % (uint)arquivos.Length;

            return Tema.CarregarImagem(arquivos[indice]);
        }
        catch
        {
            return null;
        }
    }

    public static BitmapImage? Moeda(string nome) =>
        Tema.CarregarImagem(Path.Combine(Pasta("moedas"), $"{nome}.png"));

    /// <summary>
    /// Bandeira do idioma. O nome do arquivo vem da própria lista de
    /// idiomas, e não de um <c>if</c>: acrescentar uma língua passa a ser
    /// acrescentar uma linha lá e um arquivo aqui, sem tocar neste método.
    /// </summary>
    public static BitmapImage? Bandeira(string idioma) =>
        Tema.CarregarImagem(Path.Combine(Pasta("bandeiras"),
            Idioma.Descrever(idioma).Bandeira));
}

/// <summary>
/// Nomes das patentes, de um arquivo opcional Recursos\patentes.json.
///
/// Os nomes vivem nos arquivos de localização do cliente, que são
/// protegidos e não abrem em ferramenta comum. Em vez de inventá-los,
/// deixamos o arquivo de fora: sem ele, a interface mostra "Patente N",
/// que é verdade. Com ele, mostra o nome.
///
/// Formato:  { "1": "Recruta", "50": "Sargento", ... }
/// </summary>
public static class NomesDePatente
{
    private static Dictionary<string, string>? _tabela;
    private static string _idiomaDaTabela = "";

    public static string Descrever(int? patente)
    {
        if (patente is not int n) return "";

        Carregar();
        if (_tabela is not null && _tabela.TryGetValue(n.ToString(), out var nome) &&
            !string.IsNullOrWhiteSpace(nome))
        {
            return nome;
        }
        return string.Format(Idioma.T("perfil.patenteNumero"), n);
    }

    private static void Carregar()
    {
        // Recarrega quando o idioma muda: a tabela é de um idioma só, e a
        // que está em memória pode ser a de antes da troca.
        if (_tabela is not null && _idiomaDaTabela == Idioma.Atual) return;

        _idiomaDaTabela = Idioma.Atual;
        _tabela = new Dictionary<string, string>();

        try
        {
            // Uma tabela por idioma. Os nomes das patentes vivem nos
            // arquivos de localização do jogo, um por língua, e não há
            // como traduzi-los aqui: "Sargento de 2ª Classe" é o nome que
            // a Crytek deu àquela patente em português, e o equivalente
            // russo é outro nome, não uma tradução dele.
            //
            // Sem a tabela do idioma em uso, a patente aparece como
            // número. É pior que o nome e melhor que o nome errado: uma
            // interface em russo mostrando "Sargento" diz à pessoa que
            // aquela parte do launcher não foi traduzida.
            var pasta = Path.Combine(AppContext.BaseDirectory, "Recursos");
            var arquivo = Path.Combine(pasta, $"patentes.{Idioma.Atual}.json");

            // O arquivo sem idioma no nome é o formato antigo, e vale
            // como português: quem já tinha um não fica sem nomes.
            if (!File.Exists(arquivo) && Idioma.Atual == Idioma.Portugues)
                arquivo = Path.Combine(pasta, "patentes.json");

            if (!File.Exists(arquivo)) return;

            var lida = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(arquivo));
            if (lida is not null) _tabela = lida;
        }
        catch
        {
            // Arquivo mal formado não pode derrubar o launcher: fica sem
            // nomes e mostra o número.
        }
    }
}
