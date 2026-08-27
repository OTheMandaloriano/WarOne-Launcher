using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using WarOne.Nucleo;

namespace WarOne;

/// <summary>
/// Resultado da abertura: o que a janela de login precisa saber para não
/// refazer o mesmo trabalho.
/// </summary>
public sealed record ResultadoDaAbertura(SituacaoDoServidor? Situacao, bool Desistiu);

public partial class SplashWindow : Window
{
    private readonly Configuracao _config;
    private TaskCompletionSource<ResultadoDaAbertura>? _espera;

    /// <summary>
    /// Quanto do total cada etapa vale, em fração.
    ///
    /// <para>Os pesos não são iguais porque as etapas não custam igual.
    /// Preparar os recursos é ler alguns arquivos do disco e leva o tempo
    /// que levar; consultar o servidor é rede, e é a etapa que pode
    /// demorar de verdade. Dividir 100% em três partes iguais faria a
    /// barra correr até 66% em meio segundo e depois parecer travada, que
    /// é justamente a impressão que uma barra de progresso existe para
    /// evitar.</para>
    /// </summary>
    private const double PesoRecursos = 0.45;
    private const double PesoArquivos = 0.15;
    private const double PesoConexao  = 0.40;

    public SplashWindow(Configuracao config)
    {
        InitializeComponent();
        _config = config;

        NomeDoServidor.Text = config.NomeDoServidor.ToUpperInvariant();

        var frase = (config.Aparencia.FraseDaAbertura ?? "").Trim();
        if (frase.Length > 0)
        {
            FraseDaAbertura.Text = frase.ToUpperInvariant();
            FraseDaAbertura.Visibility = Visibility.Visible;
        }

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

            // Metade da força pedida, pelo mesmo motivo da tela de login: o
            // contraste do texto já vem do degradê do pé, e o valor da
            // configuração foi escolhido para uma tela onde a arte ficava
            // atrás de tudo.
            var quanto = Math.Clamp(_config.Aparencia.EscurecerFundo, 0, 1) * 0.5;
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

        // ---- 1. os recursos da interface ----
        await PrepararRecursosAsync();

        // ---- 2. os arquivos do jogo ----
        await Etapa(Idioma.T("abertura.verificando"), PesoRecursos);
        var achouOJogo = _config.DescobrirPastaDoJogo() is not null;
        await Etapa(Idioma.T("abertura.verificando"), PesoRecursos + PesoArquivos);

        // ---- 3. o servidor ----
        await Etapa(Idioma.T("abertura.conectando"), PesoRecursos + PesoArquivos + PesoConexao * 0.3);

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
        await Task.Delay(450);

        // Sem o jogo encontrado, o launcher segue mesmo assim: a tela de
        // login avisa e oferece as configurações. Travar aqui deixaria a
        // pessoa sem como corrigir o caminho.
        _ = achouOJogo;
        _espera?.TrySetResult(new ResultadoDaAbertura(situacao, false));
    }

    /// <summary>
    /// Lê do disco as imagens que a interface usa, contando uma a uma.
    ///
    /// <para><b>É trabalho real, e não enfeite de barra.</b> Cada arquivo
    /// lido aqui fica no cache do <see cref="Tema"/>, então a tela de login
    /// e a principal aparecem sem esperar por disco. Fosse só para a barra
    /// ter o que mostrar, seria mais honesto não ter barra.</para>
    ///
    /// <para>Roda fora da thread da tela, e é por isso que as imagens são
    /// congeladas ao carregar: sem congelar, uma imagem criada em segundo
    /// plano não pode ser usada pela janela.</para>
    /// </summary>
    private async Task PrepararRecursosAsync()
    {
        var lista = ListarRecursos();
        if (lista.Count == 0)
        {
            await Etapa(Idioma.T("abertura.recursos"), PesoRecursos);
            return;
        }

        var feitos = 0;
        foreach (var caminho in lista)
        {
            await Task.Run(() => Tema.CarregarImagem(caminho));
            feitos++;

            var fracao = PesoRecursos * feitos / lista.Count;
            TextoEtapa.Text = string.Format(
                Idioma.T("abertura.recursosContando"), feitos, lista.Count);
            Andar(fracao);

            // Um respiro a cada arquivo, para a contagem ser legível. Sem
            // isso, sessenta arquivos passam num piscar e a tela mostra
            // apenas o último número.
            await Task.Delay(18);
        }
    }

    /// <summary>
    /// O que vale a pena ler antes: as imagens que aparecem em toda
    /// sessão.
    ///
    /// <para><b>As patentes ficam de fora de propósito.</b> São cem
    /// arquivos e onze megabytes, e cada pessoa usa exatamente um deles.
    /// Ler os cem para usar um seria gastar o tempo da abertura para
    /// encher a memória.</para>
    /// </summary>
    private List<string> ListarRecursos()
    {
        var lista = new List<string>();

        foreach (var nome in new[] { _config.Aparencia.ImagemDaAbertura,
                                     _config.Aparencia.ImagemDeFundo,
                                     _config.Aparencia.Logo })
        {
            if (Configuracao.ResolverArquivo(nome) is { } caminho) lista.Add(caminho);
        }

        foreach (var pasta in new[] { "moedas", "bandeiras", "avatares" })
        {
            // ImagensDoPerfil.Pasta e quem sabe onde os recursos moram. Passar por
            // Configuracao.ResolverArquivo nao serve: ele confere
            // File.Exists, e uma pasta nunca passa nesse teste. Foi
            // exatamente esse o erro que fez a etapa terminar em zero
            // arquivos e a barra pular direto para a etapa seguinte.
            var raiz = ImagensDoPerfil.Pasta(pasta);
            if (!Directory.Exists(raiz)) continue;

            try
            {
                lista.AddRange(Directory.EnumerateFiles(raiz, "*.png"));
            }
            catch
            {
                // Pasta sem permissão de leitura: as imagens dali
                // simplesmente não são preparadas, e cada tela carrega a
                // sua quando precisar.
            }
        }

        return lista;
    }

    /// <summary>
    /// Avança para uma etapa nomeada.
    ///
    /// <para>A barra anda animada em vez de saltar. Não é enfeite: um salto
    /// não deixa ver que houve movimento, e uma barra que muda sem
    /// transição parece uma barra travada que foi redesenhada.</para>
    /// </summary>
    private async Task Etapa(string texto, double fracao)
    {
        TextoEtapa.Text = texto;
        Andar(fracao);
        await Task.Delay(180);
    }

    private void Andar(double fracao)
    {
        var porcento = Math.Clamp(fracao, 0, 1) * 100;
        TextoPercentual.Text = string.Format(
            Idioma.T("abertura.rotuloProgresso"), (int)Math.Round(porcento));

        Progresso.BeginAnimation(
            System.Windows.Controls.ProgressBar.ValueProperty,
            new DoubleAnimation
            {
                To = porcento,
                Duration = TimeSpan.FromMilliseconds(280),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
    }

    private void MostrarCarregando()
    {
        PainelCarregando.Visibility = Visibility.Visible;
        PainelErro.Visibility = Visibility.Collapsed;
        Anel.Visibility = Visibility.Visible;
    }

    private void MostrarErro(string mensagem, string codigo, string? detalhe)
    {
        PainelCarregando.Visibility = Visibility.Collapsed;
        PainelErro.Visibility = Visibility.Visible;

        // O anel some junto. Ele diz "espere", e não há mais o que
        // esperar: a partir daqui a próxima coisa a acontecer depende de
        // alguém clicar.
        Anel.Visibility = Visibility.Collapsed;

        TextoErro.Text = mensagem;
        var rotulado = string.Format(Idioma.T("abertura.rotuloErro"), codigo);
        CodigoDoErro.Text = string.IsNullOrWhiteSpace(detalhe)
            ? rotulado
            : $"{rotulado}  ·  {detalhe}";

        BotaoTentar.Focus();
    }

    private async void Tentar_Click(object sender, RoutedEventArgs e)
    {
        MostrarCarregando();

        // Volta a zero. Retomar de onde parou mostraria a barra já em 60%
        // numa tentativa que ainda não começou.
        Progresso.BeginAnimation(System.Windows.Controls.ProgressBar.ValueProperty, null);
        Progresso.Value = 0;

        await Task.Delay(200);
        await ExecutarAsync();
    }

    private void Seguir_Click(object sender, RoutedEventArgs e)
    {
        // A pessoa escolheu abrir o launcher mesmo sem servidor. Faz
        // sentido: ela pode querer conferir as configurações ou trocar o
        // endereço, e para isso precisa passar desta tela.
        _espera?.TrySetResult(new ResultadoDaAbertura(null, false));
    }

    private void Fechar_Click(object sender, RoutedEventArgs e)
    {
        _espera?.TrySetResult(new ResultadoDaAbertura(null, true));
    }

    private void Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
