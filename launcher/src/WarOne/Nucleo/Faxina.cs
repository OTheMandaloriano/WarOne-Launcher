using System.IO;

namespace WarOne.Nucleo;

/// <summary>
/// Tira da pasta do jogo o que se acumula sozinho.
///
/// <para><b>O jogo não limpa nada.</b> A cada execução ele escreve um
/// <c>Game.log</c> novo e empurra o anterior para <c>LogBackups</c>, e
/// cada servidor dedicado deixa o seu. Nada disso é apagado depois, então
/// a pasta cresce para sempre: quem joga todo dia acumula centenas de
/// arquivos que ninguém vai ler.</para>
///
/// <para><b>Por que o launcher faz isso e não um script.</b> Um script
/// precisa de alguém que lembre de rodá-lo. O launcher abre toda vez que
/// alguém vai jogar, que é exatamente a hora em que a limpeza importa.</para>
///
/// <para><b>O que ela nunca toca.</b> Arquivo do jogo, arte, configuração,
/// save, captura de tela. A lista do que sai é fechada e por nome: um
/// filtro por "o que não parece importante" apagaria a primeira coisa que
/// alguém guardasse ali.</para>
/// </summary>
public static class Faxina
{
    /// <summary>Quantos registros de execução ficam.</summary>
    private const int QuantosGuardar = 5;

    /// <summary>
    /// Registros de execução: fica o mais recente de cada, saem os outros.
    ///
    /// <para>O último é o que alguém abre quando algo deu errado, e
    /// apagá-lo junto com os antigos tiraria justamente o que interessa.</para>
    /// </summary>
    private static readonly string[] GuardarOMaisRecente =
    {
        "Game.log",
        "dedicated_*.log",
    };

    /// <summary>
    /// Sai sempre: o jogo recria na próxima execução e o conteúdo não
    /// serve para nada depois que ele fecha.
    ///
    /// <para>O <c>imgui.ini</c> <b>não</b> está aqui de propósito. Ele é de
    /// uma ferramenta de terceiros que alguém instalou nesta máquina, e
    /// apagar a configuração de um programa que não é nosso, sem pedir,
    /// não é faxina: é mexer no que é do outro.</para>
    /// </summary>
    private static readonly string[] SaiSempre =
    {
        "server_profile.txt",
    };

    /// <summary>
    /// Roda a faxina e devolve quantos arquivos saíram.
    ///
    /// <para>Nunca lança. Uma limpeza que impede o launcher de abrir é
    /// muito pior que uma pasta cheia, e um arquivo em uso é o caso
    /// normal, não a exceção: o jogo pode estar rodando.</para>
    /// </summary>
    public static int Limpar(string? pastaDoJogo)
    {
        if (string.IsNullOrWhiteSpace(pastaDoJogo) || !Directory.Exists(pastaDoJogo))
            return 0;

        var saiu = 0;
        saiu += LimparRaiz(pastaDoJogo);
        saiu += LimparBackups(pastaDoJogo);
        return saiu;
    }

    /// <summary>
    /// Apaga da raiz o que o jogo recria na próxima execução.
    ///
    /// <para>Guarda o mais recente de cada tipo. O log da última partida é
    /// o que alguém abre quando algo deu errado, e apagá-lo junto com os
    /// antigos tiraria justamente o único que interessa.</para>
    /// </summary>
    private static int LimparRaiz(string pasta)
    {
        var saiu = 0;

        foreach (var padrao in GuardarOMaisRecente)
            foreach (var arquivo in Achar(pasta, padrao).Skip(1))
                if (Apagar(arquivo)) saiu++;

        foreach (var padrao in SaiSempre)
            foreach (var arquivo in Achar(pasta, padrao))
                if (Apagar(arquivo)) saiu++;

        return saiu;
    }

    private static FileInfo[] Achar(string pasta, string padrao)
    {
        try
        {
            return new DirectoryInfo(pasta)
                .GetFiles(padrao, SearchOption.TopDirectoryOnly)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .ToArray();
        }
        catch
        {
            return Array.Empty<FileInfo>();
        }
    }

    /// <summary>
    /// Poda o <c>LogBackups</c>, deixando os mais recentes.
    ///
    /// <para>A pasta continua existindo: o jogo espera encontrá-la, e
    /// recriá-la a cada execução é trabalho que não precisa ser feito.</para>
    /// </summary>
    private static int LimparBackups(string pasta)
    {
        var backups = Path.Combine(pasta, "LogBackups");
        if (!Directory.Exists(backups)) return 0;

        try
        {
            var antigos = new DirectoryInfo(backups)
                .GetFiles("*", SearchOption.TopDirectoryOnly)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Skip(QuantosGuardar)
                .ToArray();

            return antigos.Count(Apagar);
        }
        catch
        {
            return 0;
        }
    }

    private static bool Apagar(FileInfo arquivo)
    {
        try
        {
            arquivo.Delete();
            return true;
        }
        catch
        {
            // Em uso pelo jogo, ou sem permissão. Fica para a próxima
            // abertura, quando provavelmente estará livre.
            return false;
        }
    }
}
