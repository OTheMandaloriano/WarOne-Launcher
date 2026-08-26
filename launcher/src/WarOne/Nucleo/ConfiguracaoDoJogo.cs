using System.IO;
using System.Runtime.InteropServices;

namespace WarOne.Nucleo;

/// <summary>
/// Impede que o jogo se derrube com o próprio arquivo de configuração.
///
/// <para><b>O problema.</b> Ao sair, o jogo grava
/// <c>Saved Games\My Games\Warface\game.cfg</c>. Nesta build o arquivo é
/// gravado cifrado, e o jogo <b>não consegue lê-lo de volta</b>: na abertura
/// seguinte ele morre com violação de acesso, sempre no mesmo endereço
/// (<c>0x00adc259</c>), antes de tocar na rede.</para>
///
/// <para>O efeito se realimenta e por isso confunde: o travamento também
/// interrompe a gravação, o arquivo é reescrito, e a próxima abertura falha
/// de novo. Quem passa por isso vê o jogo parar de abrir "do nada", com uma
/// caixa pedindo para enviar um relatório de erro que não vai a lugar
/// nenhum, porque o servidor da Level Up não existe mais.</para>
///
/// <para><b>O que foi testado.</b> Com o arquivo presente, três aberturas
/// seguidas travaram. Apagando-o antes de cada abertura, três funcionaram.
/// Deixando-o vazio e somente-leitura, três funcionaram e ele continuou
/// vazio: o jogo não consegue estragá-lo de novo.</para>
///
/// <para><b>O custo.</b> O que iria para esse arquivo deixa de persistir
/// entre sessões. É um custo real e pequeno perto da alternativa, que é o
/// jogo não abrir. As contas, os perfis e o progresso não passam por aqui:
/// vivem no servidor.</para>
/// </summary>
public static class ConfiguracaoDoJogo
{
    // FOLDERID_SavedGames. A pasta "Saved Games" não tem entrada em
    // Environment.SpecialFolder, e pode ter sido movida pelo usuário, então
    // perguntar ao Windows é mais confiável do que montar o caminho.
    private static readonly Guid SavedGames = new("4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4");

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(
        in Guid id, uint flags, IntPtr token, out IntPtr caminho);

    /// <summary>
    /// Deixa o <c>game.cfg</c> vazio e somente-leitura. Silencioso de
    /// propósito: falhar aqui não deve impedir o jogo de abrir, e o pior
    /// caso é voltar ao comportamento antigo.
    /// </summary>
    /// <returns>true se o arquivo ficou neutralizado.</returns>
    public static bool Neutralizar()
    {
        try
        {
            var pasta = PastaDeConfiguracao();
            if (pasta is null || !Directory.Exists(pasta)) return false;

            var arquivo = Path.Combine(pasta, "game.cfg");

            var info = new FileInfo(arquivo);
            if (info.Exists)
            {
                // Já neutralizado numa abertura anterior: nada a fazer.
                if (info.Length == 0 && info.IsReadOnly) return true;

                // O somente-leitura precisa sair antes de apagar.
                if (info.IsReadOnly) info.IsReadOnly = false;
                info.Delete();
            }

            using (File.Create(arquivo)) { }
            new FileInfo(arquivo).IsReadOnly = true;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? PastaDeConfiguracao()
    {
        var raiz = PastaSavedGames();
        if (raiz is null) return null;
        return Path.Combine(raiz, "My Games", "Warface");
    }

    private static string? PastaSavedGames()
    {
        var ponteiro = IntPtr.Zero;
        try
        {
            if (SHGetKnownFolderPath(SavedGames, 0, IntPtr.Zero, out ponteiro) == 0)
            {
                var caminho = Marshal.PtrToStringUni(ponteiro);
                if (!string.IsNullOrEmpty(caminho)) return caminho;
            }
        }
        catch
        {
            // Cai no caminho montado à mão, logo abaixo.
        }
        finally
        {
            if (ponteiro != IntPtr.Zero) Marshal.FreeCoTaskMem(ponteiro);
        }

        var perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(perfil) ? null : Path.Combine(perfil, "Saved Games");
    }
}
