using System.Windows;
using System.Windows.Media.Animation;
using WarOne.Nucleo;

namespace WarOne;

/// <summary>
/// Resultado da abertura: o que a janela principal precisa saber para não
/// refazer o mesmo trabalho.
/// </summary>
public sealed record ResultadoDaAbertura(SituacaoDoServidor? Situacao, bool Desistiu);

public partial class SplashWindow : Window
{
    private readonly Configuracao _config;
    private TaskCompletionSource<ResultadoDaAbertura>? _espera;

    public SplashWindow(Configuracao config)
    {
        InitializeComponent();
        _config = config;

        NomeDoServidor.Text = config.NomeDoServidor.ToUpperInvariant();
        AplicarImagens();
        AplicarTextos();
    }

    private void AplicarTextos()
    {
        BotaoTentar.Content = Idioma.T("abertura.tentarDeNovo");
        BotaoSeguir.Content = Idioma.T("abertura.continuar");
    }

    private void AplicarImagens()
    {
        var fundo = Configuracao.ResolverArquivo(_config.Aparencia.ImagemDaAbertura);
        if (fundo is not null && Tema.CarregarImagem(fundo) is { } bmpFundo)
        {
            ImagemDeFundo.Source = bmpFundo;
            ImagemDeFundo.Visibility = Visibility.Visible;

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
    /// Faz a preparação com a janela na tela e só termina quando houver um
    /// desfecho: servidor respondeu, ou a pessoa decidiu o que fazer diante
    /// do erro.
    /// </summary>
    public Task<ResultadoDaAbertura> PrepararAsync()
    {
        _espera = new TaskCompletionSource<ResultadoDaAbertura>();
        _ = ExecutarAsync();
        return _espera.Task;
    }

    private async Task ExecutarAsync()
    {
        MostrarCarregando();

        // Etapa 1: os arquivos do jogo estão no lugar?
        await Etapa(Idioma.T("abertura.verificando"), 0.25);
        var achouOJogo = _config.DescobrirPastaDoJogo() is not null;
        await Task.Delay(250);

        // Etapa 2: o servidor responde?
        await Etapa(Idioma.T("abertura.conectando"), 0.55);

        SituacaoDoServidor situacao;
        try
        {
            situacao = await new Servidor(_config).ConsultarAsync();
        }
        catch (Exception e)
        {
            MostrarErro(Idioma.T("abertura.erroTitulo"), "WO-1002", e.Message);
            return;
        }

        if (situacao.Estado == EstadoDoServidor.Fora)
        {
            // Erro que a pessoa consegue agir: o servidor pode estar
            // desligado no momento, ou o endereço pode estar errado.
            MostrarErro(Idioma.T("abertura.erroTitulo"), "WO-1001",
                        $"{_config.Endereco}:{_config.Porta}");
            return;
        }

        await Etapa(Idioma.T("abertura.pronto"), 1.0);
        await Task.Delay(500);

        if (!achouOJogo)
        {
            // O servidor está no ar, mas o jogo não foi encontrado. Não é
            // motivo para travar aqui: a janela principal avisa e oferece
            // as configurações.
            _espera?.TrySetResult(new ResultadoDaAbertura(situacao, false));
            return;
        }

        _espera?.TrySetResult(new ResultadoDaAbertura(situacao, false));
    }

    /// <summary>
    /// Avança uma etapa.
    ///
    /// <para>A barra anda animada em vez de saltar. Não é enfeite: um salto
    /// de 25 para 55 não deixa ver que houve movimento, e uma barra que
    /// muda sem transição parece uma barra travada que foi redesenhada.</para>
    /// </summary>
    private async Task Etapa(string texto, double fracao)
    {
        TextoEtapa.Text = texto;
        TextoPercentual.Text = $"{(int)Math.Round(fracao * 100)}%";

        var animacao = new DoubleAnimation
        {
            To = fracao * 100,
            Duration = TimeSpan.FromMilliseconds(320),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Progresso.BeginAnimation(System.Windows.Controls.ProgressBar.ValueProperty, animacao);

        await Task.Delay(180);
    }

    private void MostrarCarregando()
    {
        PainelCarregando.Visibility = Visibility.Visible;
        PainelErro.Visibility = Visibility.Collapsed;
        Progresso.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// Um código curto acompanha a mensagem. Ele não ajuda quem está
    /// olhando, mas ajuda muito quando essa pessoa manda um print pedindo
    /// socorro: dá para saber exatamente em que ponto parou.
    /// </summary>
    private void MostrarErro(string mensagem, string codigo, string? detalhe)
    {
        PainelCarregando.Visibility = Visibility.Collapsed;
        PainelErro.Visibility = Visibility.Visible;
        Progresso.Visibility = Visibility.Collapsed;

        TextoErro.Text = mensagem;
        CodigoDoErro.Text = string.IsNullOrWhiteSpace(detalhe)
            ? codigo
            : $"{codigo}  ·  {detalhe}";

        BotaoTentar.Focus();
    }

    private async void Tentar_Click(object sender, RoutedEventArgs e)
    {
        MostrarCarregando();
        await Task.Delay(200);
        await ExecutarAsync();
    }

    private void Seguir_Click(object sender, RoutedEventArgs e)
    {
        // A pessoa escolheu abrir o launcher mesmo sem servidor. Faz
        // sentido: ela pode querer conferir as configurações ou trocar o
        // endereço, e para isso precisa da janela principal.
        _espera?.TrySetResult(new ResultadoDaAbertura(null, false));
    }

    private void Fechar_Click(object sender, RoutedEventArgs e)
    {
        _espera?.TrySetResult(new ResultadoDaAbertura(null, true));
    }
}
