using System.Diagnostics;
using System.IO;
using System.Linq;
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


        MarcaTelaCheia.IsChecked = config.AbrirEmTelaCheia;
        AplicarTextos();
        MarcarIdioma();
    }

    private void AplicarTextos()
    {
        Titulo.Text = Idioma.T("configuracoes.titulo");
        RotuloLauncher.Text = Idioma.T("config.opcoes");
        RotuloJogo.Text = Idioma.T("config.jogo");
        RotuloConta.Text = Idioma.T("config.conta");
        TituloIdioma.Text = Idioma.T("config.idioma");
        SubIdioma.Text = Idioma.T("config.idiomaSub");
        TituloTelaCheia.Text = Idioma.T("config.telaCheia");
        SubTelaCheia.Text = Idioma.T("config.telaCheiaSub");
        DicaEsc.Text = Idioma.T("config.dicaEsc");

        RotuloSobre.Text = Idioma.T("config.sobre");
        RotuloBuildJogo.Text = Idioma.T("config.buildJogo");
        RotuloVersaoLauncher.Text = Idioma.T("config.versaoLauncher");
        RotuloServidorNome.Text = Idioma.T("perfil.servidor");

        ValorBuildJogo.Text = _config.VersaoDoJogo;
        ValorVersaoLauncher.Text = VersaoDoLauncher();
        ValorServidorNome.Text = _config.NomeDoServidor;

        TituloGitHub.Text = Idioma.T("config.github");
        RotuloFeitoPor.Text = Idioma.T("config.feitoPor");
        LicencaTexto.Text = Idioma.T("config.semVinculo");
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

    /// <summary>
    /// Mostra qual idioma está em uso, com bandeira e nome.
    ///
    /// <para>Eram dois botões PT e EN, um deles aceso. Funcionava com dois
    /// e não escala: com quatro idiomas a linha vira uma fileira de siglas
    /// que ninguém decifra sem clicar. E sigla não é nome: quem procura
    /// inglês procura "English".</para>
    /// </summary>
    /// <summary>
    /// A versão deste executável.
    ///
    /// <para>Vem do próprio assembly, e não de uma constante escrita à
    /// mão. Constante à mão fica para trás na primeira vez que alguém
    /// esquece de atualizá-la, e uma versão errada é pior que nenhuma:
    /// manda quem investiga procurar defeito na build errada.</para>
    /// </summary>
    private static string VersaoDoLauncher()
    {
        try
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            var informativa = assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .FirstOrDefault()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informativa))
                return informativa.Split('+', 2)[0];

            return assembly.GetName().Version?.ToString(3) ?? "—";
        }
        catch
        {
            return "—";
        }
    }

    private void MarcarIdioma()
    {
        var atual = Idioma.Descrever(Idioma.Atual);
        NomeDoIdiomaAtual.Text = atual.Nome;
        BandeiraAtual.Source = ImagensDoPerfil.Bandeira(atual.Codigo);
    }

    // =====================================================================
    //  Idioma
    // =====================================================================
    private void AbrirIdiomas_Click(object sender, RoutedEventArgs e)
    {
        ItensDeIdioma.ItemsSource = Idioma.Idiomas
            .Select(i => new
            {
                i.Codigo,
                i.Nome,
                Arte = ImagensDoPerfil.Bandeira(i.Codigo),
                VisibilidadeDoVisto = i.Codigo == Idioma.Atual
                    ? Visibility.Visible
                    : Visibility.Collapsed,
            })
            .ToList();

        ListaDeIdiomas.IsOpen = !ListaDeIdiomas.IsOpen;
    }

    private void EscolherIdioma_Click(object sender, RoutedEventArgs e)
    {
        ListaDeIdiomas.IsOpen = false;

        if ((sender as FrameworkElement)?.Tag is not string codigo) return;
        if (codigo == Idioma.Atual) return;

        Idioma.Definir(codigo);
        _config.Idioma = Idioma.Atual;
        _config.Salvar();

        IdiomaMudou = true;
        AplicarTextos();
        MarcarIdioma();
    }

    /// <summary>
    /// Liga e desliga a tela cheia sem borda.
    ///
    /// <para>Grava na hora, e não ao fechar a janela. Uma configuração que
    /// só vale depois de um botão "salvar" faz a pessoa mexer no
    /// interruptor, fechar no X e descobrir depois que nada mudou.</para>
    ///
    /// <para>Vale a partir da próxima vez que o jogo abrir: o modo de vídeo
    /// é decidido quando ele inicia, e não há como trocá-lo com o jogo já
    /// rodando de fora dele.</para>
    /// </summary>
    private void TelaCheia_Click(object sender, RoutedEventArgs e)
    {
        _config.AbrirEmTelaCheia = MarcaTelaCheia.IsChecked == true;
        _config.Salvar();
        Recado(Idioma.T(_config.AbrirEmTelaCheia
            ? "config.telaCheiaLigada"
            : "config.telaCheiaDesligada"));
    }

    // =====================================================================
    //  Ações
    // =====================================================================
    private void LimparLogin_Click(object sender, RoutedEventArgs e)
    {
        Credenciais.Esquecer();
        LimpouLogin = true;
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

    /// <summary>
    /// Abre o repositório no navegador padrão.
    ///
    /// <para>O endereço é constante aqui, e não vem da configuração: é o
    /// endereço deste projeto, e não algo que cada servidor ajusta. Um
    /// campo configurável para isso só serviria para alguém apontar os
    /// créditos deste launcher para outro lugar.</para>
    /// </summary>
    private void GitHub_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                "https://github.com/OTheMandaloriano/WarOne-Launcher") { UseShellExecute = true });
        }
        catch
        {
            Recado(Idioma.T("principal.linkFalhou"), erro: true);
        }
    }

    private void Fechar_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Esc fecha, como na tela do concorrente.
        if (e.Key == Key.Escape) Close();
        base.OnKeyDown(e);
    }
}
