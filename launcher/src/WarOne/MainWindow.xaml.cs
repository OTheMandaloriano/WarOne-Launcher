using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WarOne.Nucleo;

namespace WarOne;

public partial class MainWindow : Window
{
    private readonly Configuracao _config;
    private readonly Servidor _servidor;
    private readonly Jogo _jogo;
    private readonly Sessao _sessao;
    private readonly Perfil _perfil;
    private readonly System.Windows.Threading.DispatcherTimer _relogio;
    private CancellationTokenSource? _consultaEmAndamento;
    private bool _ocupado;

    private string _abaAtual = "inicio";
    private bool _noticiasCarregadas;
    private bool _rankingCarregado;
    private bool _rankingDeClas;

    /// <summary>Verdadeiro quando a pessoa pediu para trocar de conta.</summary>
    public bool QuerTrocarConta { get; private set; }

    public MainWindow(Configuracao config, Sessao sessao, SituacaoDoServidor? situacaoInicial)
    {
        InitializeComponent();

        _config = config;
        _sessao = sessao;

        // Enquanto a API nao existe, o perfil tem so o login. A patente de
        // demonstracao serve para conferir o visual, e vem desligada.
        _perfil = new Perfil
        {
            Login = sessao.Login,
            Patente = config.PatenteDeDemonstracao > 0 ? config.PatenteDeDemonstracao : null
        };
        _servidor = new Servidor(config);
        _jogo = new Jogo(config);

        TituloServidor.Text = config.NomeDoServidor;
        EnderecoServidor.Text = $"{config.Endereco}:{config.Porta}";

        AplicarTextos();
        AplicarImagemDeFundo();
        MostrarPerfil();

        if (situacaoInicial is not null)
            MostrarStatus(situacaoInicial.Estado, situacaoInicial.JogadoresOnline);
        else
            _ = AtualizarStatusAsync();

        AvisarSeJogoNaoEncontrado();

        MostrarAba("inicio");

        // O que só o servidor sabe (nick, patente de verdade, saldo e
        // cargo) chega depois, sem segurar a tela. Sem API configurada
        // ou com ela fora do ar, nada disso aparece e o resto funciona.
        _ = CarregarPerfilDoServidorAsync();

        // As notícias chegam já na abertura, porque o cartão da tela
        // inicial mostra a mais recente: sem isso ele nasceria vazio.
        _ = CarregarNoticiasAsync();

        _relogio = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _relogio.Tick += (_, _) => { if (!_ocupado) _ = AtualizarStatusAsync(); };
        _relogio.Start();
    }

    private void AplicarTextos()
    {
        RotuloNovidades.Text = Idioma.T("principal.novidades");
        TituloNovidade.Text = Idioma.T("principal.novidadeTitulo");
        TextoNovidade.Text = Idioma.T("principal.novidadeTexto");
        EstadoDoCliente.Text = Idioma.T("principal.clientePronto");
        TituloAbrindo.Text = Idioma.T("principal.abrindoTitulo");
        DetalheAbrindo.Text = Idioma.T("principal.abrindoDetalhe");
        TextoVersao.Text = string.Format(Idioma.T("rodape.build"), AbreviarVersao(_config.VersaoDoJogo));
        if (!_ocupado) BotaoJogar.Content = Idioma.T("principal.jogar");
    }

    private static string AbreviarVersao(string versao)
    {
        var partes = versao.Split('.');
        return partes.Length >= 3 ? partes[2] : versao;
    }

    /// <summary>
    /// Mostra quem entrou. Nome e patente vivem no perfil do jogo, que só
    /// existe depois que a pessoa cria o personagem, e chegarão pela API.
    /// Até lá, o login é o que temos, e é honesto mostrar só isso.
    /// </summary>
    private void MostrarPerfil()
    {
        NomeDoJogador.Text = _perfil.TemPerfilDoJogo ? _perfil.Nome! : _perfil.Login;

        // O avatar e decorativo enquanto nao ha um de verdade: sorteado da
        // pasta, mas de forma estavel pelo login, para nao mudar a cada
        // abertura e parecer defeito.
        var avatar = ImagensDoPerfil.Avatar(_perfil.Login);
        if (avatar is not null) Avatar.Source = avatar;

        // Patente so aparece quando ela existe de verdade. Um numero
        // inventado aqui seria pior que espaco vazio.
        var insignia = ImagensDoPerfil.Insignia(_perfil.Patente);
        if (insignia is not null)
        {
            Insignia.Source = insignia;
            Insignia.Visibility = Visibility.Visible;
            PatenteDoJogador.Text = NomesDePatente.Descrever(_perfil.Patente);
        }
        else
        {
            Insignia.Visibility = Visibility.Collapsed;
            PatenteDoJogador.Text = Idioma.T("perfil.conectado");
        }
    }

    /// <summary>
    /// Busca no servidor o que só ele sabe: nick, patente de verdade,
    /// saldo e cargo.
    ///
    /// Roda depois da tela já estar montada, e em silêncio. Sem API
    /// configurada, ou com ela fora do ar, nada muda: a tela continua
    /// mostrando o login e a patente local, que é o que temos.
    /// </summary>
    private async Task CarregarPerfilDoServidorAsync()
    {
        var doServidor = await PerfilDoServidor.BuscarAsync(
            _config, _sessao.Login, _sessao.Senha);

        if (doServidor is null || !doServidor.TemPerfil) return;

        if (!string.IsNullOrWhiteSpace(doServidor.Nick))
            NomeDoJogador.Text = doServidor.Nick;

        // O cargo vem do servidor, e não de regra nossa: são as contas que
        // o emulador aceita em comando de administrador.
        CargoDoJogador.Text = Idioma.T("perfil.administrador");
        CargoDoJogador.Visibility = doServidor.Admin ? Visibility.Visible : Visibility.Collapsed;

        var patente = doServidor.Patente?.Numero ?? 0;
        if (patente > 0)
        {
            var insignia = ImagensDoPerfil.Insignia(patente);
            if (insignia is not null)
            {
                Insignia.Source = insignia;
                Insignia.Visibility = Visibility.Visible;
            }
            PatenteDoJogador.Text = NomesDePatente.Descrever(patente);

            // Quanto falta para a próxima só interessa a quem for olhar,
            // então vai na dica e não ocupa espaço na barra.
            var p = doServidor.Patente!;
            BotaoPerfil.ToolTip = p.Proxima > 0
                ? string.Format(Idioma.T("perfil.progresso"), p.Progresso, p.Proxima, p.Faltam)
                : null;
        }

        MostrarMoedas(doServidor.Moedas);
    }

    // =====================================================================
    //  Abas
    // =====================================================================

    /// <summary>
    /// Troca de aba. Os cartões da tela inicial usam o mesmo caminho, com
    /// a mesma marca no Tag, para não haver duas formas de navegar.
    /// </summary>
    private void Aba_Click(object sender, RoutedEventArgs e)
    {
        var alvo = (sender as FrameworkElement)?.Tag as string ?? "inicio";
        MostrarAba(alvo);
    }

    private void MostrarAba(string aba)
    {
        _abaAtual = aba;

        PainelInicio.Visibility   = aba == "inicio"   ? Visibility.Visible : Visibility.Collapsed;
        PainelNoticias.Visibility = aba == "noticias" ? Visibility.Visible : Visibility.Collapsed;
        PainelRanking.Visibility  = aba == "ranking"  ? Visibility.Visible : Visibility.Collapsed;

        // O traço embaixo da aba aberta vem do Tag, lido pelo estilo.
        AbaInicio.Tag   = aba == "inicio"   ? "ativa" : "inicio";
        AbaNoticias.Tag = aba == "noticias" ? "ativa" : "noticias";
        AbaRanking.Tag  = aba == "ranking"  ? "ativa" : "ranking";

        // Carrega só quando a aba é aberta pela primeira vez: abrir o
        // launcher não precisa buscar o que ninguém vai olhar.
        if (aba == "noticias" && !_noticiasCarregadas) _ = CarregarNoticiasAsync();
        if (aba == "ranking"  && !_rankingCarregado)   _ = CarregarRankingAsync(_rankingDeClas);
    }

    private void Ranking_Click(object sender, RoutedEventArgs e)
    {
        var alvo = (sender as FrameworkElement)?.Tag as string ?? "jogadores";
        _rankingDeClas = alvo == "clas";

        AbaRankJogadores.Style = (Style)FindResource(_rankingDeClas ? "BotaoOpcao" : "BotaoOpcaoAtivo");
        AbaRankClas.Style      = (Style)FindResource(_rankingDeClas ? "BotaoOpcaoAtivo" : "BotaoOpcao");

        _ = CarregarRankingAsync(_rankingDeClas);
    }

    private async Task CarregarNoticiasAsync()
    {
        var lista = await PerfilDoServidor.NoticiasAsync(_config);
        _noticiasCarregadas = true;

        ListaNoticias.ItemsSource = lista;
        AvisoSemNoticias.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // O cartão da tela inicial mostra o aviso mais recente, para quem
        // não for até a aba saber que existe algo novo.
        var primeira = lista.FirstOrDefault();
        if (primeira is not null)
        {
            CartaoNoticiasTitulo.Text = primeira.Titulo;
            CartaoNoticiasSub.Text = lista.Count == 1
                ? Idioma.T("painel.umAviso")
                : string.Format(Idioma.T("painel.avisos"), lista.Count);
            TituloNovidade.Text = primeira.Titulo;
            TextoNovidade.Text = primeira.Texto;
        }
    }

    private async Task CarregarRankingAsync(bool clas)
    {
        var lista = clas
            ? await PerfilDoServidor.RankingDeClasAsync(_config)
            : await PerfilDoServidor.RankingDeJogadoresAsync(_config);
        _rankingCarregado = true;

        ListaRanking.ItemsSource = lista;
        AvisoSemRanking.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        if (!clas && lista.Count > 0)
            CartaoRankingSub.Text = string.Format(Idioma.T("painel.noRanking"), lista.Count);
    }

    /// <summary>
    /// Reparar arquivos. Ainda não existe, e o botão diz isso.
    ///
    /// Esconder a função enquanto ela não existe faz o launcher parecer
    /// menos capaz do que vai ser; deixá-la clicável sem fazer nada é pior
    /// ainda. Mostrar e explicar o que falta é o meio-termo honesto.
    /// </summary>
    private void Reparar_Click(object sender, RoutedEventArgs e) =>
        Recado(Idioma.T("principal.repararFalta"));

    /// <summary>
    /// Mostra o saldo na barra de status. Valores encurtados, porque três
    /// números de sete dígitos lado a lado não cabem nem se leem; o exato
    /// fica na dica.
    /// </summary>
    private void MostrarMoedas(MoedasDoJogador? moedas)
    {
        if (moedas is null) return;

        void Pendurar(System.Windows.Controls.Image icone,
                      System.Windows.Controls.TextBlock valor,
                      string arquivo, long quanto)
        {
            var imagem = ImagensDoPerfil.Moeda(arquivo);
            if (imagem is not null) icone.Source = imagem;
            else icone.Visibility = Visibility.Collapsed;

            valor.Text = PerfilDoServidor.Encurtar(quanto);
            valor.ToolTip = quanto.ToString("N0");
        }

        Pendurar(IconeGp, ValorGp, "gp", moedas.Gp);
        Pendurar(IconeCash, ValorCash, "cash", moedas.Cash);
        Pendurar(IconeCoroa, ValorCoroa, "coroa", moedas.Coroa);

        PainelMoedas.Visibility = Visibility.Visible;
    }

    // =====================================================================
    //  Status
    // =====================================================================
    private async Task AtualizarStatusAsync()
    {
        _consultaEmAndamento?.Cancel();
        _consultaEmAndamento = new CancellationTokenSource();
        var ct = _consultaEmAndamento.Token;

        MostrarStatus(EstadoDoServidor.Verificando, null);

        try
        {
            var situacao = await _servidor.ConsultarAsync(ct);
            if (ct.IsCancellationRequested) return;
            MostrarStatus(situacao.Estado, situacao.JogadoresOnline);
        }
        catch (OperationCanceledException) { }
    }

    private void MostrarStatus(EstadoDoServidor estado, int? jogadores)
    {
        var (cor, texto) = estado switch
        {
            EstadoDoServidor.NoAr => (Recurso("Acento"), Idioma.T("servidor.noAr")),
            EstadoDoServidor.Fora => (Recurso("Perigo"), Idioma.T("servidor.fora")),
            _                     => (Recurso("TextoFraco"), Idioma.T("servidor.verificando"))
        };

        LuzStatus.Fill = cor;
        TextoStatus.Text = texto;
        TextoStatus.Foreground = estado == EstadoDoServidor.Verificando ? Recurso("TextoFraco") : cor;

        ContagemJogadores.Text = jogadores switch
        {
            null => "",
            0    => Idioma.T("servidor.ninguem"),
            1    => Idioma.T("servidor.umJogando"),
            _    => string.Format(Idioma.T("servidor.jogando"), jogadores)
        };

        if (_ocupado) return;

        BotaoJogar.IsEnabled = estado != EstadoDoServidor.Fora;
        BotaoJogar.Content = estado == EstadoDoServidor.Fora
            ? Idioma.T("login.servidorFora")
            : Idioma.T("principal.jogar");
    }

    private SolidColorBrush Recurso(string chave) => (SolidColorBrush)FindResource(chave);

    // =====================================================================
    //  Jogar
    //
    //  A senha já foi conferida na tela de login, então aqui só abrimos o
    //  jogo. Não faz sentido conferir de novo: a pessoa acabou de entrar.
    // =====================================================================
    private async void Jogar_Click(object sender, RoutedEventArgs e)
    {
        if (_ocupado) return;
        EsconderRecado();

        if (_jogo.EstaAberto())
        {
            Recado(Idioma.T("recado.jaAberto"), aviso: true);
            return;
        }

        if (_config.DescobrirPastaDoJogo() is null)
        {
            Recado(Idioma.T("recado.semPasta"));
            return;
        }

        _ocupado = true;
        BotaoJogar.IsEnabled = false;
        BotaoJogar.Content = Idioma.T("login.abrindo");

        var resultado = _jogo.Abrir(_sessao.Login, _sessao.Senha);
        if (!resultado.Deu)
        {
            _ocupado = false;
            BotaoJogar.IsEnabled = true;
            BotaoJogar.Content = Idioma.T("principal.jogar");
            Recado(resultado.Erro ?? Idioma.T("recado.naoAbriu"));
            return;
        }

        // O jogo pergunta se deve abrir mesmo havendo outra instância. Quem
        // hospeda o servidor tem quatro delas (os dedicados), então a
        // pergunta aparece sempre. Respondemos por baixo.
        if (_jogo.UltimoPid != 0)
            _ = DialogoDoJogo.ResponderQuandoAparecerAsync(_jogo.UltimoPid, TimeSpan.FromSeconds(45));

        PainelAbrindo.Visibility = Visibility.Visible;
        await Task.Delay(TimeSpan.FromSeconds(6));

        WindowState = WindowState.Minimized;
        PainelAbrindo.Visibility = Visibility.Collapsed;
        _ocupado = false;
        BotaoJogar.IsEnabled = true;
        BotaoJogar.Content = Idioma.T("principal.jogar");
    }

    // =====================================================================
    //  Conta e configurações
    // =====================================================================
    private void Perfil_Click(object sender, RoutedEventArgs e) => AbrirConfiguracoes();

    /// <summary>
    /// F2 abre a conta e as configurações. Usa o evento de túnel para a
    /// tecla passar pela janela antes de qualquer controle consumi-la.
    /// </summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.F2 && !_ocupado)
        {
            AbrirConfiguracoes();
            e.Handled = true;
            return;
        }
        base.OnPreviewKeyDown(e);
    }

    private void AbrirConfiguracoes()
    {
        try
        {
            var janela = new ConfiguracoesWindow(_config, _sessao.Login) { Owner = this };
            janela.ShowDialog();

            if (janela.IdiomaMudou)
            {
                AplicarTextos();
                MostrarPerfil();
                _ = AtualizarStatusAsync();
            }

            // Trocar conta ou limpar o login salvo derruba a sessão: a
            // pessoa precisa voltar para a tela de login.
            if (janela.LimpouLogin)
            {
                QuerTrocarConta = true;
                Close();
            }
        }
        catch (Exception ex)
        {
            Recado($"Não consegui abrir as configurações: {ex.Message}");
        }
    }

    // =====================================================================
    //  Recados e janela
    // =====================================================================
    private void Recado(string texto, bool aviso = false)
    {
        TextoRecado.Text = texto;
        CaixaRecado.BorderBrush = aviso ? Recurso("Acento") : Recurso("Perigo");
        CaixaRecado.Visibility = Visibility.Visible;
    }

    private void EsconderRecado() => CaixaRecado.Visibility = Visibility.Collapsed;

    private void AvisarSeJogoNaoEncontrado()
    {
        if (_config.DescobrirPastaDoJogo() is null)
        {
            Recado(Idioma.T("recado.semPasta"));
            EstadoDoCliente.Text = Idioma.T("principal.clienteAusente");
        }
    }

    private void AplicarImagemDeFundo()
    {
        var caminho = Configuracao.ResolverArquivo(_config.Aparencia.ImagemDeFundo);
        if (caminho is null) return;
        var imagem = Tema.CarregarImagem(caminho);
        if (imagem is null) return;

        ImagemDeFundo.Source = imagem;
        ImagemDeFundo.Visibility = Visibility.Visible;

        var quanto = Math.Clamp(_config.Aparencia.EscurecerFundo, 0, 1);
        if (quanto > 0) { Veu.Opacity = quanto; Veu.Visibility = Visibility.Visible; }
    }

    private void BarraDeTitulo_Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Minimizar_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Fechar_Click(object sender, RoutedEventArgs e) => Close();
}
