using System.Windows;
using WarfaceLauncher.Nucleo;

namespace WarfaceLauncher;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var config = Configuracao.Carregar();

        // As cores do arquivo de configuração entram antes de qualquer
        // janela existir, para todas já nascerem com o tema escolhido.
        Tema.Aplicar(config);

        // A splash fica na tela enquanto a primeira consulta ao servidor
        // acontece. Assim a janela principal já abre sabendo se o servidor
        // está no ar, em vez de abrir dizendo "verificando" e se corrigir
        // alguns segundos depois.
        var splash = new SplashWindow(config);
        splash.Show();

        SituacaoDoServidor? situacao = null;
        try
        {
            situacao = await splash.PrepararAsync();
        }
        catch
        {
            // Falhar aqui não pode impedir o launcher de abrir: a janela
            // principal refaz a consulta por conta própria.
        }

        var janela = new MainWindow(config, situacao);
        MainWindow = janela;
        janela.Show();
        splash.Close();
    }
}
