using System.Windows;
using WarOne.Nucleo;

namespace WarOne;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Uma falha silenciosa e a pior forma de erro: a janela nao abre e
        // ninguem sabe por que. Qualquer excecao nao tratada vira uma
        // mensagem na tela e uma linha em erro.log, ao lado do executavel.
        DispatcherUnhandledException += (_, args) =>
        {
            RegistrarFalha(args.Exception);
            args.Handled = true;
            Shutdown();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            RegistrarFalha(args.ExceptionObject as Exception);

        Iniciar(e);
    }

    private static void RegistrarFalha(Exception? erro)
    {
        if (erro is null) return;
        try
        {
            var arquivo = System.IO.Path.Combine(AppContext.BaseDirectory, "erro.log");
            System.IO.File.AppendAllText(arquivo,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {erro}{Environment.NewLine}{Environment.NewLine}");
            MessageBox.Show(
                $"O launcher encontrou um erro e vai fechar.{Environment.NewLine}{Environment.NewLine}" +
                $"{erro.Message}{Environment.NewLine}{Environment.NewLine}" +
                $"Detalhes em: {arquivo}",
                "WarOne", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch { }
    }

    private async void Iniciar(StartupEventArgs e)
    {

        // Por padrão o WPF encerra o aplicativo quando a última janela
        // fecha. Como o fluxo troca de janela (abertura, login, principal),
        // haveria instantes sem nenhuma aberta, e o launcher morreria no
        // meio do caminho. Quem decide a hora de sair é este arquivo.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Um launcher por vez. Se já havia outro, ele é convidado a sair
        // antes desta janela aparecer: dois launchers gravam o mesmo
        // arquivo de configuração e oferecem o mesmo botão de jogar para
        // um jogo que só abre uma vez.
        if (!InstanciaUnica.Tomar())
        {
            MessageBox.Show(
                "Já existe um WarOne aberto e ele não respondeu ao pedido de fechar." +
                Environment.NewLine + Environment.NewLine +
                "Encerre-o pelo Gerenciador de Tarefas e abra de novo.",
                "WarOne", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        Exit += (_, _) => InstanciaUnica.Soltar();

        var config = Configuracao.Carregar();
        // Vazio quer dizer que ninguém escolheu ainda: vale o do
        // sistema. Uma escolha gravada vence, porque foi uma decisão.
        Idioma.Definir(string.IsNullOrWhiteSpace(config.Idioma)
            ? Idioma.DoSistema()
            : config.Idioma);

        // As cores do arquivo de configuração entram antes de qualquer
        // janela existir, para todas já nascerem com o tema escolhido.
        Tema.Aplicar(config);

        // Atalho de diagnóstico: abre direto a tela de configurações, sem
        // passar pela abertura nem pelo login. Serve para conferir aquela
        // tela isoladamente quando algo nela não está certo.
        if (e.Args.Any(a => a.Equals("--configuracoes", StringComparison.OrdinalIgnoreCase)))
        {
            var so = new ConfiguracoesWindow(config, "");
            MainWindow = so;
            so.Show();
            return;
        }

        // ------------------------------------------------------------------
        //  Abertura: consulta o servidor uma vez, com a janela na tela
        // ------------------------------------------------------------------
        var splash = new SplashWindow(config);
        splash.Show();

        ResultadoDaAbertura resultado;
        try
        {
            resultado = await splash.PrepararAsync();
        }
        catch
        {
            resultado = new ResultadoDaAbertura(null, false);
        }

        splash.Close();

        if (resultado.Desistiu) { Shutdown(); return; }

        // ------------------------------------------------------------------
        //  Login, depois a janela principal
        //
        //  São duas etapas separadas de propósito. A tela de login não sabe
        //  nada além de usuário e senha, e a principal só existe para quem
        //  já entrou. Misturar as duas produz telas mostrando dados de uma
        //  conta que ainda não foi validada.
        //
        //  O laço permite "trocar de conta" sem fechar o launcher.
        // ------------------------------------------------------------------
        while (true)
        {
            var login = new LoginWindow(config, resultado.Situacao);
            MainWindow = login;

            var entrou = login.ShowDialog();
            if (entrou != true || login.Sessao is null) { Shutdown(); return; }

            var principal = new MainWindow(config, login.Sessao, resultado.Situacao);
            MainWindow = principal;
            principal.ShowDialog();

            if (!principal.QuerTrocarConta) { Shutdown(); return; }

            // Trocou de conta: volta ao login, e a próxima consulta de
            // status é feita pela própria tela.
            resultado = new ResultadoDaAbertura(null, false);
        }
    }
}
