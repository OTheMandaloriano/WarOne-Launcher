using System.Runtime.InteropServices;
using System.Text;

namespace WarOne.Nucleo;

/// <summary>
/// Faz a caixa "Too many apps" do jogo desaparecer sem o jogador ver.
///
/// <para><b>Por que ela aparece.</b> O jogo só admite uma instância de si
/// mesmo: ao abrir, detecta se já existe outra e pergunta "There is already
/// an application running. Do you want to start another one?". Para quem
/// hospeda o servidor na própria máquina isso acontece <i>sempre</i>, porque
/// os quatro servidores dedicados são o próprio <c>Game.exe</c>. Verificado
/// na prática: com os dedicados no ar a caixa aparece meio segundo depois de
/// abrir; com eles parados, não aparece.</para>
///
/// <para><b>Por que não resolvemos na raiz.</b> O jogo vem com uma
/// <c>helper.dll</c> que traz um "TooManyApps Patch" feito para esta build,
/// e é assim que os dedicados evitam a caixa: o <c>DedicatedServer.exe</c>
/// os abre com <c>-inject</c>. O <c>Game.exe</c> não aceita esse parâmetro,
/// então injetar exigiria que o launcher fizesse a injeção. O jogo é de 32
/// bits e este launcher é de 64: injeção entre arquiteturas depende de
/// vasculhar o PEB do WOW64, é frágil, e é o padrão que antivírus tratam
/// como malware. Num programa que vai para a máquina de amigos, isso troca
/// um incômodo pequeno por um problema grande.</para>
///
/// <para><b>O que fazemos.</b> A caixa é um MessageBox comum do Windows. Em
/// vez de procurá-la de tempos em tempos, pedimos ao Windows para avisar no
/// instante em que ela é <i>criada</i>, o que acontece antes de ela ser
/// exibida. Medido nesta build: nasce aos 907 ms, invisível, e só aparece
/// aos 922. Agindo nessa fresta, ela não chega a ser desenhada.</para>
///
/// <para>Uma varredura continua rodando por segurança. Se o aviso do Windows
/// falhar, ela ainda responde, e aí o jogador veria um piscar curto em vez
/// de uma caixa parada esperando clique.</para>
/// </summary>
public static class DialogoDoJogo
{
    private const uint WM_COMMAND = 0x0111;
    private const uint WM_QUIT = 0x0012;
    private const int IDYES = 6;

    private const uint EVENT_OBJECT_CREATE = 0x8000;
    private const uint EVENT_OBJECT_DESTROY = 0x8001;
    private const uint EVENT_OBJECT_SHOW = 0x8002;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
    private const int OBJID_WINDOW = 0;
    private const int SW_HIDE = 0;

    private const string ClasseDeCaixa = "#32770";
    private const string TituloDaCaixa = "Too many apps";

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? classe, string? titulo);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr janela, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr janela, int comando);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumJanela callback, IntPtr param);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr janela, StringBuilder texto, int tamanho);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr janela, out uint pid);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr janela);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(
        uint eventoMin, uint eventoMax, IntPtr dllDoHook,
        AvisoDeEvento callback, uint processo, uint thread, uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG msg, IntPtr janela, uint filtroMin, uint filtroMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG msg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG msg);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint thread, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr Janela;
        public uint Mensagem;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Quando;
        public int X;
        public int Y;
    }

    private delegate bool EnumJanela(IntPtr janela, IntPtr param);

    private delegate void AvisoDeEvento(
        IntPtr hook, uint evento, IntPtr janela,
        int objeto, int filho, uint thread, uint quando);

    /// <summary>
    /// Vigia o processo do jogo e faz a caixa sumir assim que ela nascer.
    /// Volta quando a caixa foi respondida ou quando o tempo acabou.
    /// </summary>
    /// <param name="pidDoJogo">Processo aberto pelo launcher.</param>
    /// <param name="porQuantoTempo">Por quanto tempo vale a pena vigiar.</param>
    public static Task ResponderQuandoAparecerAsync(
        int pidDoJogo, TimeSpan porQuantoTempo, CancellationToken ct = default)
    {
        if (pidDoJogo <= 0) return Task.CompletedTask;

        return Task.Run(async () =>
        {
            var pronto = new TaskCompletionSource();
            var vigia = new ThreadDeEventos(pidDoJogo, pronto);
            vigia.Comecar();

            try
            {
                // Enquanto o hook espera pelo aviso do Windows, esta volta
                // varre por conta própria. Quem chegar primeiro resolve.
                var ate = DateTime.UtcNow + porQuantoTempo;
                while (DateTime.UtcNow < ate && !ct.IsCancellationRequested)
                {
                    if (pronto.Task.IsCompleted) return;

                    var achada = Procurar(pidDoJogo);
                    if (achada != IntPtr.Zero)
                    {
                        Silenciar(achada);
                        return;
                    }
                    await Task.Delay(50, ct).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelamento é saída normal, não erro.
            }
            finally
            {
                vigia.Parar();
            }
        }, ct);
    }

    /// <summary>
    /// Instala o aviso do Windows numa thread própria.
    ///
    /// Um hook fora de contexto entrega o aviso pela fila de mensagens da
    /// thread que o instalou, e uma thread de <c>Task.Run</c> não tem fila
    /// nem laço para processá-la. Por isso a thread é criada aqui, com laço
    /// próprio, e encerrada com um WM_QUIT no fim.
    /// </summary>
    private sealed class ThreadDeEventos(int pidDoJogo, TaskCompletionSource pronto)
    {
        private Thread? _thread;
        private uint _idDaThread;

        // O Windows guarda só o ponteiro do callback. Sem manter a referência
        // viva, o coletor de lixo recolhe o delegate e o processo quebra no
        // primeiro evento.
        private AvisoDeEvento? _callbackVivo;

        public void Comecar()
        {
            _thread = new Thread(Rodar) { IsBackground = true, Name = "WarOne.VigiaDeCaixa" };
            _thread.Start();
        }

        private void Rodar()
        {
            _idDaThread = GetCurrentThreadId();

            // Escutamos a criação, e não só a exibição. Medido nesta build:
            // a caixa é criada aos 907 ms ainda invisível e só aparece aos
            // 922. Esses 15 ms são a diferença entre o jogador não ver nada
            // e ver um piscar. Ao nascer ela já tem classe e título, então
            // dá para reconhecê-la ali.
            //
            // O SHOW continua tratado como segunda chance: se a resposta
            // mandada na criação não for processada a tempo, ele pega.
            _callbackVivo = (_, evento, janela, objeto, _, _, _) =>
            {
                if (objeto != OBJID_WINDOW) return;
                if (evento != EVENT_OBJECT_CREATE && evento != EVENT_OBJECT_SHOW) return;
                if (!EhACaixa(janela, pidDoJogo)) return;
                Silenciar(janela);
                pronto.TrySetResult();
            };

            var hook = SetWinEventHook(
                EVENT_OBJECT_CREATE, EVENT_OBJECT_SHOW, IntPtr.Zero,
                _callbackVivo, (uint)pidDoJogo, 0,
                WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

            if (hook == IntPtr.Zero) return;   // sem hook, a varredura resolve

            try
            {
                while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
                {
                    TranslateMessage(ref msg);
                    DispatchMessage(ref msg);
                }
            }
            catch
            {
                // Falhar aqui só custa o caminho rápido.
            }
            finally
            {
                UnhookWinEvent(hook);
                _callbackVivo = null;
            }
        }

        public void Parar()
        {
            if (_idDaThread != 0) PostThreadMessage(_idDaThread, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }
    }

    /// <summary>
    /// Esconde a caixa e responde "sim" por ela.
    ///
    /// A ordem importa. Esconder tem efeito imediato; a resposta entra na
    /// fila do jogo e só vale quando ele a processar. Respondendo primeiro,
    /// a caixa continuaria desenhada nesse intervalo.
    /// </summary>
    private static void Silenciar(IntPtr janela)
    {
        ShowWindow(janela, SW_HIDE);
        PostMessage(janela, WM_COMMAND, new IntPtr(IDYES), IntPtr.Zero);
    }

    private static bool EhACaixa(IntPtr janela, int pidDoJogo)
    {
        if (janela == IntPtr.Zero) return false;

        var classe = new StringBuilder(64);
        GetClassName(janela, classe, classe.Capacity);
        if (classe.ToString() != ClasseDeCaixa) return false;

        GetWindowThreadProcessId(janela, out var pid);
        return pid == (uint)pidDoJogo;
    }

    private static IntPtr Procurar(int pidDoJogo)
    {
        // Caminho curto: título exato. O texto vem do jogo, em inglês, e não
        // acompanha o idioma do Windows. Só os botões são traduzidos, porque
        // são os do próprio MessageBox.
        var direta = FindWindow(ClasseDeCaixa, TituloDaCaixa);
        if (direta != IntPtr.Zero && EhACaixa(direta, pidDoJogo)) return direta;

        // Caminho longo: qualquer caixa de diálogo do processo do jogo. Ele
        // não abre outras, então não há o que confundir.
        var achada = IntPtr.Zero;
        try
        {
            EnumWindows((janela, _) =>
            {
                if (!IsWindowVisible(janela)) return true;
                if (!EhACaixa(janela, pidDoJogo)) return true;
                achada = janela;
                return false;
            }, IntPtr.Zero);
        }
        catch
        {
            // Enumerar janelas pode falhar por permissão. Sem drama: a
            // próxima volta tenta de novo.
        }

        return achada;
    }
}
