using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace WarOne.Nucleo;

/// <summary>
/// A pasta onde o jogo guarda ajustes, perfis e caches do jogador.
///
/// <para><b>Por que ela merece um botão.</b> Ela é a explicação de uma
/// classe inteira de problemas que parecem não ter causa: o jogo começa a
/// travar ao abrir, sempre no mesmo ponto, e nada na instalação está
/// errado. Medido aqui: com essa pasta carregando arquivos antigos, 6 de 6
/// aberturas travaram; com ela recriada do zero, 7 de 7 funcionaram.</para>
///
/// <para>Ela acumula porque não é limpa por ninguém. Nesta máquina tinha
/// 1096 arquivos, o mais antigo de dois meses antes, misturando ajustes de
/// outras instalações do mesmo jogo, cache de shaders de outra placa e
/// respostas antigas do servidor.</para>
///
/// <para><b>Nada aqui é insubstituível.</b> O jogo recria tudo na próxima
/// abertura, e conta, perfil e progresso vivem no servidor, não aqui. O
/// que se perde são preferências locais, como volume e resolução.</para>
///
/// <para><b>Onde ela fica.</b> O <c>system.cfg</c> do jogo manda usar
/// <c>My Games\GameK01-452BR</c>, mas o jogo grava em <c>My Games\Warface</c>:
/// naquela linha o valor vem colado no sinal de igual, ao contrário de
/// todas as outras, e o jogo parece descartá-la. Quem procurar pela pasta
/// que o arquivo indica não vai achar nada.</para>
/// </summary>
public static class AjustesDoJogo
{
    // FOLDERID_SavedGames. "Saved Games" não tem entrada em
    // Environment.SpecialFolder e pode ter sido movida, então perguntamos
    // ao Windows em vez de montar o caminho na mão.
    private static readonly Guid SavedGames = new("4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4");

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath(
        in Guid id, uint flags, IntPtr token, out IntPtr caminho);

    /// <summary>Caminho da pasta, exista ela ou não. Nulo se nem a raiz existir.</summary>
    public static string? Caminho()
    {
        var raiz = PastaSavedGames();
        return raiz is null ? null : Path.Combine(raiz, "My Games", "Warface");
    }

    /// <summary>Quantos arquivos e quantos bytes ela ocupa hoje.</summary>
    public static (int Arquivos, long Bytes) Medir()
    {
        var pasta = Caminho();
        if (pasta is null || !Directory.Exists(pasta)) return (0, 0);

        try
        {
            var arquivos = Directory.GetFiles(pasta, "*", SearchOption.AllDirectories);
            long total = 0;
            foreach (var a in arquivos)
            {
                try { total += new FileInfo(a).Length; } catch { }
            }
            return (arquivos.Length, total);
        }
        catch
        {
            return (0, 0);
        }
    }

    /// <summary>
    /// Data do arquivo mais antigo. É o que revela acúmulo: uma pasta
    /// saudável tem a idade da instalação, não de meses atrás.
    /// </summary>
    public static DateTime? MaisAntigo()
    {
        var pasta = Caminho();
        if (pasta is null || !Directory.Exists(pasta)) return null;

        try
        {
            DateTime? menor = null;
            foreach (var a in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories))
            {
                try
                {
                    var q = new FileInfo(a).LastWriteTime;
                    if (menor is null || q < menor) menor = q;
                }
                catch { }
            }
            return menor;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Abre a pasta no Explorador, para quem quiser ver antes de mexer.</summary>
    public static bool Abrir()
    {
        var pasta = Caminho();
        if (pasta is null) return false;

        try
        {
            // Se ainda não existe, abrimos a pasta de cima: melhor que uma
            // mensagem de erro para quem só quer dar uma olhada.
            var alvo = Directory.Exists(pasta) ? pasta : Path.GetDirectoryName(pasta);
            if (alvo is null || !Directory.Exists(alvo)) return false;

            Process.Start(new ProcessStartInfo { FileName = alvo, UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Move a pasta para o lado, em vez de apagar.
    ///
    /// O jogo recria o que precisa na próxima abertura, e quem se arrepender
    /// tem para onde voltar. Uma limpeza anterior é substituída: guardar
    /// várias só ocuparia disco sem servir para nada.
    /// </summary>
    /// <returns>Para onde foi movida, ou nulo se não deu.</returns>
    public static string? Limpar()
    {
        var pasta = Caminho();
        if (pasta is null || !Directory.Exists(pasta)) return null;

        try
        {
            var guardada = pasta + ".anterior";
            if (Directory.Exists(guardada)) Directory.Delete(guardada, true);
            Directory.Move(pasta, guardada);
            return guardada;
        }
        catch
        {
            return null;
        }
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
