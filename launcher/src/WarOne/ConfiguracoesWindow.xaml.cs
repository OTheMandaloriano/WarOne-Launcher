using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WarOne.Nucleo;

namespace WarOne;

public partial class ConfiguracoesWindow : Window
{
    private readonly Configuracao _config;

    /// <summary>A janela principal precisa reaplicar os textos se isto for verdade.</summary>
    public bool IdiomaMudou { get; private set; }

    /// <summary>A janela principal precisa limpar os campos se isto for verdade.</summary>
    public bool LimpouLogin { get; private set; }

    public ConfiguracoesWindow(Configuracao config, string loginAtual)
    {
        InitializeComponent();
        _config = config;

        ValorLogin.Text = string.IsNullOrWhiteSpace(loginAtual) ? "—" : loginAtual;
        ValorServidor.Text = $"{config.Endereco}:{config.Porta}";
        ValorVersao.Text = config.VersaoDoJogo;

        AplicarTextos();
        MarcarIdioma();
    }

    private void AplicarTextos()
    {
        Titulo.Text = Idioma.T("config.titulo");
        RotuloPerfil.Text = Idioma.T("config.perfil");
        RotuloLogin.Text = Idioma.T("config.login");
        RotuloServidor.Text = Idioma.T("config.servidor");
        RotuloVersao.Text = Idioma.T("config.versao");
        AvisoPerfil.Text = Idioma.T("config.perfilDepois");
        RotuloOpcoes.Text = Idioma.T("config.opcoes");
        RotuloIdioma.Text = Idioma.T("config.idioma");
        TituloLimparLogin.Text = Idioma.T("config.limparLogin");
        SubLimparLogin.Text = Idioma.T("config.limparLoginSub");
        TituloCapturas.Text = Idioma.T("config.capturas");
        SubCapturas.Text = Idioma.T("config.capturasSub");
        TituloArquivo.Text = Idioma.T("config.arquivo");
        SubArquivo.Text = Idioma.T("config.arquivoSub");
        TituloAjustesDoJogo.Text = Idioma.T("config.ajustes");
        SubAjustesDoJogo.Text = Idioma.T("config.ajustesSub");
        TituloLimparAjustes.Text = Idioma.T("config.ajustesLimpar");
        AtualizarResumoDosAjustes();
        TituloTrocarConta.Text = Idioma.T("config.trocarConta");
        SubTrocarConta.Text = Idioma.T("config.trocarContaSub");
        BotaoFechar.Content = Idioma.T("config.fechar");
    }

    private void MarcarIdioma()
    {
        var ativo = (Style)FindResource("BotaoOpcaoAtivo");
        var normal = (Style)FindResource("BotaoOpcao");
        BotaoPt.Style = Idioma.Atual == Idioma.Portugues ? ativo : normal;
        BotaoEn.Style = Idioma.Atual == Idioma.Ingles ? ativo : normal;
    }

    // =====================================================================
    //  Idioma
    // =====================================================================
    private void Idioma_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b || b.Tag is not string codigo) return;
        if (codigo == Idioma.Atual) return;

        Idioma.Definir(codigo);
        _config.Idioma = Idioma.Atual;
        _config.Salvar();

        IdiomaMudou = true;
        AplicarTextos();
        MarcarIdioma();
    }

    // =====================================================================
    //  Ações
    // =====================================================================
    private void LimparLogin_Click(object sender, RoutedEventArgs e)
    {
        Credenciais.Esquecer();
        LimpouLogin = true;
        ValorLogin.Text = "—";
        Recado(Idioma.T("config.loginLimpo"));
    }

    private void Capturas_Click(object sender, RoutedEventArgs e)
    {
        // O CryEngine salva as capturas dentro da pasta do jogo. O nome da
        // pasta varia entre versões, então procuramos as duas usuais.
        var jogo = _config.DescobrirPastaDoJogo();
        string? pasta = null;

        if (jogo is not null)
        {
            foreach (var nome in new[] { "ScreenShots", "Screenshots" })
            {
                var tentativa = Path.Combine(jogo, nome);
                if (Directory.Exists(tentativa)) { pasta = tentativa; break; }
            }
            // Sem capturas ainda, abrir a pasta do jogo já ajuda a pessoa a
            // se localizar.
            pasta ??= jogo;
        }

        if (pasta is null)
        {
            Recado(Idioma.T("config.semCapturas"), erro: true);
            return;
        }

        Abrir(pasta);
    }

    private void Arquivo_Click(object sender, RoutedEventArgs e) =>
        Abrir(Configuracao.CaminhoDoArquivo);

    private void AjustesDoJogo_Click(object sender, RoutedEventArgs e)
    {
        if (!AjustesDoJogo.Abrir())
            Recado(Idioma.T("config.ajustesNaoAchei"), erro: true);
    }

    private void LimparAjustes_Click(object sender, RoutedEventArgs e)
    {
        var (arquivos, bytes) = AjustesDoJogo.Medir();
        if (arquivos == 0)
        {
            Recado(Idioma.T("config.ajustesJaVazio"));
            return;
        }

        // Quem clica sem ler precisa saber o que sai e o que fica. Uma
        // pergunta "tem certeza?" sozinha não ajuda ninguém a decidir.
        var mb = bytes / 1024.0 / 1024.0;
        var resposta = MessageBox.Show(
            string.Format(Idioma.T("config.ajustesConfirmar"), arquivos, mb),
            Idioma.T("config.ajustesLimpar"),
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (resposta != MessageBoxResult.Yes) return;

        if (AjustesDoJogo.Limpar() is null)
        {
            Recado(Idioma.T("config.ajustesFalhou"), erro: true);
            return;
        }

        Recado(Idioma.T("config.ajustesLimpos"));
        AtualizarResumoDosAjustes();
    }

    /// <summary>
    /// Mostra quanto a pasta ocupa e, quando ela está velha, há quantos
    /// dias. A idade é o que denuncia acúmulo: uma pasta saudável tem a
    /// idade da instalação, não de meses atrás.
    /// </summary>
    private void AtualizarResumoDosAjustes()
    {
        var (arquivos, bytes) = AjustesDoJogo.Medir();
        if (arquivos == 0)
        {
            SubLimparAjustes.Text = Idioma.T("config.ajustesVazioSub");
            return;
        }

        var mb = bytes / 1024.0 / 1024.0;
        var antigo = AjustesDoJogo.MaisAntigo();
        var dias = antigo is null ? 0 : (int)(DateTime.Now - antigo.Value).TotalDays;

        SubLimparAjustes.Text = dias >= 30
            ? string.Format(Idioma.T("config.ajustesAntigos"), arquivos, mb, dias)
            : string.Format(Idioma.T("config.ajustesResumo"), arquivos, mb);
    }

    private void TrocarConta_Click(object sender, RoutedEventArgs e)
    {
        Credenciais.Esquecer();
        LimpouLogin = true;
        Close();
    }

    private void Abrir(string caminho)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = caminho, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Recado(ex.Message, erro: true);
        }
    }

    // =====================================================================
    //  Janela
    // =====================================================================
    private void Recado(string texto, bool erro = false)
    {
        TextoRecado.Text = texto;
        CaixaRecado.BorderBrush = erro
            ? (System.Windows.Media.Brush)FindResource("Perigo")
            : (System.Windows.Media.Brush)FindResource("Acento");
        CaixaRecado.Visibility = Visibility.Visible;
    }

    private void BarraDeTitulo_Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Fechar_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Esc fecha, como na tela do concorrente.
        if (e.Key == Key.Escape) Close();
        base.OnKeyDown(e);
    }
}
