using System.Runtime.InteropServices;
using System.Text;

namespace WarfaceLauncher.Nucleo;

/// <summary>
/// Responde sozinho ao aviso "Too many apps" do jogo.
///
/// Quando existe outro Game.exe rodando, o jogo abre uma caixa perguntando
/// "There is already an application running. Do you want to start another
/// one?". Isso acontece sempre para quem hospeda o servidor na própria
/// máquina, porque os quatro servidores dedicados também são Game.exe.
///
/// A pergunta não acrescenta nada: a pessoa clicou em JOGAR, a resposta é
/// sim. Pior, ela aparece atrás de outras janelas e dá a impressão de que
/// o jogo travou. Então respondemos por ela.
///
/// A caixa é um MessageBox comum do Windows, e todo MessageBox devolve a
/// resposta como um WM_COMMAND com o id do botão. Mandar IDYES é o mesmo
/// que clicar em "Sim".
/// </summary>
public static class DialogoDoJogo
{
    private const int WM_COMMAND = 0x0111;
    private const int IDYES = 6;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? classe, string? titulo);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr janela, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumJanela callback, IntPtr param);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr janela, StringBuilder texto, int tamanho);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr janela, out uint pid);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr janela);

    private delegate bool EnumJanela(IntPtr janela, IntPtr param);

    /// <summary>
    /// Fica de olho por um tempo e responde à caixa assim que ela aparecer.
    /// Roda em segundo plano: não trava a interface do launcher.
    /// </summary>
    public static Task ResponderQuandoAparecerAsync(
        int pidDoJogo, TimeSpan porQuantoTempo, CancellationToken ct = default)
    {
        return Task.Run(async () =>
        {
            var ate = DateTime.UtcNow + porQuantoTempo;
            while (DateTime.UtcNow < ate && !ct.IsCancellationRequested)
            {
                var janela = AcharCaixa(pidDoJogo);
                if (janela != IntPtr.Zero)
                {
                    PostMessage(janela, WM_COMMAND, new IntPtr(IDYES), IntPtr.Zero);
                    return;
                }
                await Task.Delay(400, ct);
            }
        }, ct);
    }

    private static IntPtr AcharCaixa(int pidDoJogo)
    {
        // O caminho rápido: pelo título exato.
        var direta = FindWindow("#32770", "Too many apps");
        if (direta != IntPtr.Zero) return direta;

        // Se o título mudar de idioma, procuramos qualquer caixa de diálogo
        // que pertença ao processo do jogo.
        var achada = IntPtr.Zero;
        try
        {
            EnumWindows((janela, _) =>
            {
                if (!IsWindowVisible(janela)) return true;

                GetWindowThreadProcessId(janela, out var pid);
                if (pid != (uint)pidDoJogo) return true;

                var texto = new StringBuilder(256);
                GetWindowText(janela, texto, texto.Capacity);
                var titulo = texto.ToString();

                // A janela principal do jogo tem outro título; as caixas de
                // aviso são curtas e não são a janela do jogo em si.
                if (titulo.Contains("Too many", StringComparison.OrdinalIgnoreCase) ||
                    titulo.Contains("apps", StringComparison.OrdinalIgnoreCase))
                {
                    achada = janela;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
        }
        catch
        {
            // Enumerar janelas pode falhar em situações de permissão.
        }

        return achada;
    }
}
