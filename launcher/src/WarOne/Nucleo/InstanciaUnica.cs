using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace WarOne.Nucleo;

/// <summary>
/// Garante um launcher por vez na máquina.
///
/// <para><b>Por que importa.</b> Dois launchers abertos brigam pelas
/// mesmas coisas: os dois gravam o <c>launcher.config.json</c>, os dois
/// escrevem no mesmo <c>erro.log</c>, e os dois oferecem o botão JOGAR
/// para um jogo que só abre uma vez. O segundo a clicar recebe o aviso de
/// "já está aberto" sem entender por quê.</para>
///
/// <para><b>Por que fechar o antigo em vez de recusar o novo.</b> Quem
/// clicou no ícone agora quer usar o launcher agora. Recusar a abertura
/// obrigaria a pessoa a caçar a janela antiga, que muitas vezes está
/// minimizada atrás do jogo ou num monitor que ela nem olha. Fechar a
/// antiga e abrir a nova faz o que foi pedido.</para>
/// </summary>
public static class InstanciaUnica
{
    /// <summary>
    /// O nome precisa ser específico o bastante para não colidir com
    /// nenhum outro programa da máquina, e igual entre execuções.
    /// </summary>
    private const string Nome = @"Local\WarOne.Launcher.InstanciaUnica";

    private static Mutex? _reserva;

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private const uint WM_CLOSE = 0x0010;

    /// <summary>
    /// Toma a vaga. Se outro launcher já a tinha, pede que ele saia e
    /// espera.
    /// </summary>
    /// <returns>
    /// Falso apenas quando o outro launcher se recusou a sair. Nesse caso
    /// é melhor não abrir: dois processos brigando pelo mesmo arquivo de
    /// configuração corrompem o arquivo, e o segundo a gravar vence sem
    /// que ninguém tenha decidido isso.
    /// </returns>
    public static bool Tomar()
    {
        _reserva = new Mutex(initiallyOwned: true, Nome, out var conseguiu);
        if (conseguiu) return true;

        FecharOsOutros();

        // Espera a vaga liberar. Dois segundos e meio é generoso para um
        // processo que só precisa fechar janelas; passar disso significa
        // que ele travou, e não que está demorando.
        for (var tentativa = 0; tentativa < 25; tentativa++)
        {
            if (_reserva.WaitOne(100)) return true;
        }

        return false;
    }

    /// <summary>
    /// Pede aos outros launchers que fechem.
    ///
    /// <para><b>Pede antes de matar.</b> O <c>WM_CLOSE</c> deixa o outro
    /// processo salvar o que estiver pendente e encerrar limpo. Matar
    /// direto abortaria uma gravação de configuração pela metade, e um
    /// JSON truncado é um launcher que não abre mais.</para>
    ///
    /// <para>Quem não responde em um segundo e meio é encerrado à força.
    /// Um launcher travado não vai salvar nada de qualquer jeito, e deixar
    /// a pessoa sem poder abrir o launcher por causa de um processo morto
    /// seria pior.</para>
    /// </summary>
    private static void FecharOsOutros()
    {
        var eu = Environment.ProcessId;
        var meuCaminho = Environment.ProcessPath;

        Process[] candidatos;
        try
        {
            candidatos = Process.GetProcessesByName(
                Path.GetFileNameWithoutExtension(meuCaminho ?? "WarOne"));
        }
        catch
        {
            return;
        }

        var outros = new List<Process>();

        foreach (var processo in candidatos)
        {
            if (processo.Id == eu) { processo.Dispose(); continue; }

            // Só encerra launcher do mesmo lugar. Duas instalações em
            // pastas diferentes são dois servidores diferentes, e não faz
            // sentido uma derrubar a outra.
            if (!MesmoExecutavel(processo, meuCaminho)) { processo.Dispose(); continue; }

            outros.Add(processo);

            try
            {
                if (processo.MainWindowHandle != IntPtr.Zero)
                    PostMessage(processo.MainWindowHandle, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                else
                    processo.CloseMainWindow();
            }
            catch
            {
                // Sem permissão ou já morreu. O laço abaixo resolve.
            }
        }

        foreach (var processo in outros)
        {
            try
            {
                if (!processo.WaitForExit(1500))
                    processo.Kill(entireProcessTree: false);
            }
            catch
            {
                // Já saiu entre a checagem e o Kill, ou não temos
                // permissão. Nos dois casos não há o que fazer aqui.
            }
            finally
            {
                processo.Dispose();
            }
        }
    }

    private static bool MesmoExecutavel(Process processo, string? meuCaminho)
    {
        if (meuCaminho is null) return true;
        try
        {
            var dele = processo.MainModule?.FileName;
            return dele is not null &&
                   string.Equals(dele, meuCaminho, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            // Processo de outro usuário ou elevado: não dá para ler o
            // caminho. Trata como estranho e deixa em paz.
            return false;
        }
    }

    /// <summary>Devolve a vaga. Chamado quando o launcher encerra.</summary>
    public static void Soltar()
    {
        try
        {
            _reserva?.ReleaseMutex();
            _reserva?.Dispose();
        }
        catch
        {
            // Já foi solto, ou nunca foi tomado.
        }
        finally
        {
            _reserva = null;
        }
    }
}
