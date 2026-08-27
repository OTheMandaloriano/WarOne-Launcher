using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WarOne.Nucleo;

namespace WarOne;

/// <summary>
/// Quem entrou, para a janela principal saber com quem está falando.
/// </summary>
public sealed record Sessao(string Login, string Senha);

public partial class LoginWindow : Window
{
    private readonly Configuracao _config;
    private readonly Servidor _servidor;
    private readonly Autenticador _autenticador;
    private readonly System.Windows.Threading.DispatcherTimer _relogio;

    private bool _ocupado;
    private bool _sincronizando;
    private bool _senhaVisivel;

    /// <summary>Preenchida quando a autenticação passa. Nula se a pessoa desistiu.</summary>
    public Sessao? Sessao { get; private set; }

    public LoginWindow(Configuracao config, SituacaoDoServidor? situacaoInicial)
    {
        InitializeComponent();

        _config = config;
        _servidor = new Servidor(config);
        _autenticador = new Autenticador(config);

        TituloServidor.Text = config.NomeDoServidor;
        EnderecoServidor.Text = $"{config.Endereco}:{config.Porta}";
        DicaDoEndereco.Content = EnderecoServidor.Text;

        AplicarTextos();
        AplicarImagemDeFundo();

        var salvas = Credenciais.Carregar();
        CampoLogin.Text = salvas.Login;
        CampoSenhaOculta.Password = salvas.Senha;
        MarcadorLembrar.IsChecked = salvas.Lembrar;

        Loaded += (_, _) =>
        {
            if (string.IsNullOrEmpty(CampoLogin.Text)) CampoLogin.Focus();
            else if (string.IsNullOrEmpty(SenhaAtual())) CampoSenhaOculta.Focus();
            else BotaoEntrar.Focus();
        };

        if (situacaoInicial is not null) MostrarStatus(situacaoInicial.Estado);
        else _ = AtualizarStatusAsync();

        _relogio = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _relogio.Tick += (_, _) => { if (!_ocupado) _ = AtualizarStatusAsync(); };
        _relogio.Start();
    }

    private void AplicarTextos()
    {
        Chamada.Text = string.Format(Idioma.T("login.chamada"), _config.NomeDoServidor.ToUpperInvariant());
        Subchamada.Text = Idioma.T("login.subchamada");
        RotuloLogin.Text = Idioma.T("login.usuario");
        RotuloSenha.Text = Idioma.T("login.senha");
        MarcadorLembrar.Content = Idioma.T("login.permanecer");
        // O painel de confirmação não entra aqui: quem escreve nele é o
        // momento do login. Sobrescrever na troca de idioma apagaria
        // "processando" e poria "confirmado" numa conta ainda em análise.
        DicaLogin.Text = Idioma.T("login.dicaUsuario");
        DicaSenha.Text = Idioma.T("login.dicaSenha");

        SiglaIdioma.Text = Idioma.Atual.ToUpperInvariant();
        Bandeira.Source = ImagensDoPerfil.Bandeira(Idioma.Atual);
        BotaoIdioma.ToolTip = Idioma.Descrever(Idioma.Atual).Nome;

        AtualizarDicaDoOlho();
        AtualizarDicasDosCampos();
        if (!_ocupado) BotaoEntrar.Content = Idioma.T("login.entrar");
    }

    // =====================================================================
    //  Idioma
    // =====================================================================
    /// <summary>
    /// Abre a lista de idiomas.
    ///
    /// <para>Antes o botão revezava entre dois a cada clique. Funcionava
    /// com dois e deixaria de funcionar no terceiro, e mais grave: não
    /// dava para saber quais existem sem clicar e observar o que
    /// acontece.</para>
    /// </summary>
    private void Idioma_Click(object sender, RoutedEventArgs e)
    {
        MontarListaDeIdiomas();
        ListaDeIdiomas.IsOpen = !ListaDeIdiomas.IsOpen;
    }

    private void MontarListaDeIdiomas()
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
    }

    /// <summary>
    /// Escolhe um idioma, e <b>grava a escolha</b>.
    ///
    /// <para>Gravar é o que faz a escolha vencer o idioma do sistema nas
    /// próximas aberturas. Antes de alguém escolher, o launcher segue o
    /// sistema; depois, segue a pessoa.</para>
    /// </summary>
    private void EscolherIdioma_Click(object sender, RoutedEventArgs e)
    {
        ListaDeIdiomas.IsOpen = false;

        if ((sender as FrameworkElement)?.Tag is not string codigo) return;
        if (codigo == Idioma.Atual) return;

        Idioma.Definir(codigo);
        _config.Idioma = Idioma.Atual;
        _config.Salvar();
        AplicarTextos();
        _ = AtualizarStatusAsync();
    }

    /// <summary>
    /// Mostra a dica só no campo vazio.
    ///
    /// <para>O PasswordBox não expõe o conteúdo como propriedade
    /// observável, então não dá para o XAML decidir isso sozinho. Como o
    /// campo de senha visível tem o mesmo problema pelo outro lado (é ele
    /// que vale quando o olho está aberto), os dois passam por aqui.</para>
    /// </summary>
    /// <summary>
    /// A dica some ao clicar no campo, e não só ao digitar a primeira
    /// letra. Com ela na tela, o cursor pisca por cima do texto e parece
    /// um traço solto no meio da palavra.
    /// </summary>
    private void Campo_Focou(object sender, RoutedEventArgs e) => AtualizarDicasDosCampos();

    private void Campo_Desfocou(object sender, RoutedEventArgs e) => AtualizarDicasDosCampos();

    private void AtualizarDicasDosCampos()
    {
        DicaLogin.Visibility = CampoLogin.Text.Length == 0 && !CampoLogin.IsKeyboardFocused
            ? Visibility.Visible
            : Visibility.Collapsed;

        var visivel = CampoSenhaVisivel.Visibility == Visibility.Visible;
        var senha = visivel ? CampoSenhaVisivel.Text : CampoSenhaOculta.Password;
        var focado = visivel
            ? CampoSenhaVisivel.IsKeyboardFocused
            : CampoSenhaOculta.IsKeyboardFocused;

        DicaSenha.Visibility = senha.Length == 0 && !focado
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // =====================================================================
    //  Senha e o olho
    // =====================================================================
    private string SenhaAtual() =>
        _senhaVisivel ? CampoSenhaVisivel.Text : CampoSenhaOculta.Password;

    private void Olho_Click(object sender, RoutedEventArgs e)
    {
        _senhaVisivel = !_senhaVisivel;
        _sincronizando = true;

        if (_senhaVisivel)
        {
            CampoSenhaVisivel.Text = CampoSenhaOculta.Password;
            CampoSenhaVisivel.Visibility = Visibility.Visible;
            CampoSenhaOculta.Visibility = Visibility.Collapsed;
            CampoSenhaVisivel.Focus();
            CampoSenhaVisivel.CaretIndex = CampoSenhaVisivel.Text.Length;
        }
        else
        {
            CampoSenhaOculta.Password = CampoSenhaVisivel.Text;
            CampoSenhaOculta.Visibility = Visibility.Visible;
            CampoSenhaVisivel.Visibility = Visibility.Collapsed;
            CampoSenhaOculta.Focus();
        }

        _sincronizando = false;
        AtualizarDicaDoOlho();
        DesenhoOlho.Fill = _senhaVisivel ? Recurso("Acento") : Recurso("TextoFraco");
    }

    private void AtualizarDicaDoOlho() =>
        BotaoOlho.ToolTip = Idioma.T(_senhaVisivel ? "login.ocultarSenha" : "login.mostrarSenha");

    private void Senha_Mudou(object sender, RoutedEventArgs e)
    {
        // A dica atualiza mesmo durante a sincronização entre os dois
        // campos de senha: é o momento em que o olho troca qual deles
        // aparece, e a dica precisa acompanhar o que está visível.
        AtualizarDicasDosCampos();
        if (_sincronizando) return;
        Campo_Mudou(sender, e);
    }

    // =====================================================================
    //  Status, no rodapé
    // =====================================================================
    private async Task AtualizarStatusAsync()
    {
        MostrarStatus(EstadoDoServidor.Verificando);
        try
        {
            var s = await _servidor.ConsultarAsync();
            MostrarStatus(s.Estado);
        }
        catch { MostrarStatus(EstadoDoServidor.Fora); }
    }

    private void MostrarStatus(EstadoDoServidor estado)
    {
        // Cada estado tem cor, palavra e tom de pílula. Os quatro andam
        // juntos, e por isso saem da mesma decisão: em lugares separados,
        // acrescentar um estado novo deixaria um deles para trás.
        var (cor, texto, fundo, borda) = estado switch
        {
            EstadoDoServidor.NoAr =>
                (Recurso("Acento"), Idioma.T("servidor.noAr"),
                 Recurso("PilulaOnlineFundo"), Recurso("PilulaOnlineBorda")),

            EstadoDoServidor.Manutencao =>
                (Recurso("Atencao"), Idioma.T("servidor.manutencao"),
                 Recurso("PilulaAtencaoFundo"), Recurso("PilulaAtencaoBorda")),

            EstadoDoServidor.Fora =>
                (Recurso("Perigo"), Idioma.T("servidor.fora"),
                 Recurso("PilulaOfflineFundo"), Recurso("PilulaOfflineBorda")),

            _ =>
                (Recurso("TextoFraco"), Idioma.T("servidor.verificando"),
                 Recurso("PilulaNeutraFundo"), Recurso("PilulaNeutraBorda"))
        };

        PilulaStatus.Background = fundo;
        PilulaStatus.BorderBrush = borda;
        LuzStatus.Fill = cor;
        TextoStatus.Text = texto;
        TextoStatus.Foreground = estado == EstadoDoServidor.Verificando ? Recurso("TextoFraco") : cor;
    }

    private SolidColorBrush Recurso(string chave) => (SolidColorBrush)FindResource(chave);

    // =====================================================================
    //  Entrar
    // =====================================================================
    private async void Entrar_Click(object sender, RoutedEventArgs e)
    {
        if (_ocupado) return;
        EsconderRecado();

        var login = CampoLogin.Text.Trim();
        var senha = SenhaAtual();

        if (string.IsNullOrEmpty(login)) { Recado(Idioma.T("recado.digiteLogin")); CampoLogin.Focus(); return; }
        if (string.IsNullOrEmpty(senha)) { Recado(Idioma.T("recado.digiteSenha")); CampoSenhaOculta.Focus(); return; }

        Ocupar(Idioma.T("login.verificando"));

        // A sobreposição entra antes da resposta, e não depois. Conferir a
        // senha vai ao servidor, e sem ela a tela fica idêntica ao que era
        // um instante antes: quem clicou não tem como saber se o clique
        // pegou, e clica de novo.
        MostrarProcessando();

        var resposta = await _autenticador.ConferirAsync(login, senha);

        switch (resposta.Resultado)
        {
            case ResultadoDoLogin.SenhaErrada:
                EsconderProcessando();
                Liberar();
                Recado(resposta.Detalhe ?? Idioma.T("recado.senhaErrada"));
                CampoSenhaOculta.Focus();
                CampoSenhaOculta.SelectAll();
                return;

            case ResultadoDoLogin.ServidorFora:
                EsconderProcessando();
                Liberar();
                Recado(resposta.Detalhe ?? Idioma.T("recado.semResposta"));
                _ = AtualizarStatusAsync();
                return;

            case ResultadoDoLogin.Erro:
                EsconderProcessando();
                Liberar();
                Recado(string.Format(Idioma.T("recado.naoConferi"), resposta.Detalhe));
                return;
        }

        new Credenciais
        {
            Login = login,
            Senha = senha,
            Lembrar = MarcadorLembrar.IsChecked == true
        }.Salvar();

        MostrarConfirmado();
        await Task.Delay(TimeSpan.FromSeconds(1.1));

        Sessao = new Sessao(login, senha);
        DialogResult = true;
    }

    /// <summary>
    /// A sobreposição de "estou verificando".
    ///
    /// <para>É a mesma tela do "confirmado", com outro texto e o anel no
    /// lugar do visto. Duas sobreposições separadas teriam que ser
    /// mantidas em sincronia a cada mudança de layout, e a segunda
    /// apareceria por cima da primeira num piscar.</para>
    /// </summary>
    private void MostrarProcessando()
    {
        TituloConfirmado.Text = Idioma.T("login.processandoTitulo");
        DetalheConfirmado.Text = Idioma.T("login.processandoDetalhe");

        AnelDoLogin.Visibility = Visibility.Visible;
        VistoDoLogin.Visibility = Visibility.Collapsed;

        PainelConfirmado.Visibility = Visibility.Visible;
    }

    private void MostrarConfirmado()
    {
        TituloConfirmado.Text = Idioma.T("confirmado.titulo");
        DetalheConfirmado.Text = Idioma.T("confirmado.detalhe");

        // O anel sai e o visto entra. O anel diz "espere"; mantê-lo
        // girando depois de a conta ser aceita diria que ainda há dúvida.
        AnelDoLogin.Visibility = Visibility.Collapsed;
        VistoDoLogin.Visibility = Visibility.Visible;

        PainelConfirmado.Visibility = Visibility.Visible;
    }

    private void EsconderProcessando() =>
        PainelConfirmado.Visibility = Visibility.Collapsed;

    private void Ocupar(string texto)
    {
        _ocupado = true;
        BotaoEntrar.IsEnabled = false;
        BotaoEntrar.Content = texto;
        CampoLogin.IsEnabled = false;
        CampoSenhaOculta.IsEnabled = false;
        CampoSenhaVisivel.IsEnabled = false;
    }

    private void Liberar()
    {
        _ocupado = false;
        BotaoEntrar.IsEnabled = true;
        BotaoEntrar.Content = Idioma.T("login.entrar");
        CampoLogin.IsEnabled = true;
        CampoSenhaOculta.IsEnabled = true;
        CampoSenhaVisivel.IsEnabled = true;
    }

    private void Campo_Enter(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Entrar_Click(sender, new RoutedEventArgs());
    }

    private void Campo_Mudou(object sender, RoutedEventArgs e)
    {
        AtualizarDicasDosCampos();
        if (!_ocupado && CaixaRecado.Visibility == Visibility.Visible) EsconderRecado();
    }

    private void Recado(string texto)
    {
        TextoRecado.Text = texto;
        CaixaRecado.Visibility = Visibility.Visible;
    }

    private void EsconderRecado() => CaixaRecado.Visibility = Visibility.Collapsed;

    private void AplicarImagemDeFundo()
    {
        var caminho = Configuracao.ResolverArquivo(_config.Aparencia.ImagemDeFundo);
        if (caminho is not null && Tema.CarregarImagem(caminho) is { } imagem)
        {
            ImagemDeFundo.Source = imagem;
            ImagemDeFundo.Visibility = Visibility.Visible;

            // O véu agora entra com metade da força pedida. A configuração
            // foi escrita para a tela antiga, onde a arte ficava atrás do
            // formulário inteiro e precisava sumir para o texto aparecer.
            // Aqui o contraste vem do degradê da coluna direita, e o mesmo
            // valor de antes apagaria a imagem sem necessidade.
            var quanto = Math.Clamp(_config.Aparencia.EscurecerFundo, 0, 1) * 0.5;
            if (quanto > 0) { Veu.Opacity = quanto; Veu.Visibility = Visibility.Visible; }
        }

        // O logo fica sobre a arte, no alto à esquerda. Sem arquivo de
        // logo, o nome do servidor ocupa o lugar dele em texto.
        var logo = Configuracao.ResolverArquivo(_config.Aparencia.Logo);
        if (logo is not null && Tema.CarregarImagem(logo) is { } bmpLogo)
        {
            Logo.Source = bmpLogo;
            Logo.Visibility = Visibility.Visible;
            NomeEmTexto.Visibility = Visibility.Collapsed;
        }
        else
        {
            NomeGrande.Text = _config.NomeDoServidor.ToUpperInvariant();
        }
    }

    private void BarraDeTitulo_Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Minimizar_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Fechar_Click(object sender, RoutedEventArgs e)
    {
        Sessao = null;
        DialogResult = false;
    }
}
