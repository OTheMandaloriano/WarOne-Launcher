using System.Windows;
using System.Windows.Media.Imaging;
using WarfaceLauncher.Nucleo;

namespace WarfaceLauncher;

public partial class SplashWindow : Window
{
    public SituacaoDoServidor? Situacao { get; private set; }

    private readonly Configuracao _config;

    public SplashWindow(Configuracao config)
    {
        InitializeComponent();
        _config = config;

        NomeDoServidor.Text = config.NomeDoServidor.ToUpperInvariant();

        if (!string.IsNullOrWhiteSpace(config.Aparencia.FraseDaAbertura))
            TextoEtapa.Text = config.Aparencia.FraseDaAbertura;

        AplicarImagens();
    }

    private void AplicarImagens()
    {
        var fundo = Configuracao.ResolverArquivo(_config.Aparencia.ImagemDaAbertura);
        if (fundo is not null && Tema.CarregarImagem(fundo) is { } bmpFundo)
        {
            ImagemDeFundo.Source = bmpFundo;
            ImagemDeFundo.Visibility = Visibility.Visible;

            // A imagem escurece o quanto a configuração pedir, para o texto
            // por cima continuar legível seja qual for a foto escolhida.
            var quanto = Math.Clamp(_config.Aparencia.EscurecerFundo, 0, 1);
            if (quanto > 0)
            {
                Veu.Opacity = quanto;
                Veu.Visibility = Visibility.Visible;
            }
        }

        var logo = Configuracao.ResolverArquivo(_config.Aparencia.Logo);
        if (logo is not null && Tema.CarregarImagem(logo) is { } bmpLogo)
        {
            Logo.Source = bmpLogo;
            Logo.Visibility = Visibility.Visible;
            NomeEmTexto.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// Faz a primeira consulta ao servidor com a abertura na tela e devolve
    /// o resultado, para a janela principal já abrir com o status resolvido.
    /// O tempo mínimo evita o efeito de piscar quando a resposta é imediata.
    /// </summary>
    public async Task<SituacaoDoServidor> PrepararAsync()
    {
        var comeco = DateTime.UtcNow;

        var servidor = new Servidor(_config);
        var situacao = await servidor.ConsultarAsync();

        TextoEtapa.Text = situacao.Estado == EstadoDoServidor.NoAr
            ? "servidor no ar"
            : "servidor não respondeu";

        var decorrido = DateTime.UtcNow - comeco;
        var minimo = TimeSpan.FromMilliseconds(900);
        if (decorrido < minimo) await Task.Delay(minimo - decorrido);

        Situacao = situacao;
        return situacao;
    }
}
