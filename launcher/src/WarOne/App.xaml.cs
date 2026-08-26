using System.Windows;
using WarOne.Nucleo;

namespace WarOne;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Por padrão o WPF encerra o aplicativo quando a última janela
        // fecha. Como o fluxo troca de janela (abertura, login, principal),
        // haveria instantes sem nenhuma aberta, e o launcher morreria no
        // meio do caminho. Quem decide a hora de sair é este arquivo.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var config = Configuracao.Carregar();
        Idioma.Definir(config.Idioma);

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
