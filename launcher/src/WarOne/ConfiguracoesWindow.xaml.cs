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
