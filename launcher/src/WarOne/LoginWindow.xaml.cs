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
        TituloConfirmado.Text = Idioma.T("confirmado.titulo");
        DetalheConfirmado.Text = Idioma.T("confirmado.detalhe");
        SiglaIdioma.Text = Idioma.Atual.ToUpperInvariant();
        var bandeira = ImagensDoPerfil.Bandeira(Idioma.Atual);
        if (bandeira is not null)
        {
            Bandeira.Source = bandeira;
            Bandeira.Visibility = Visibility.Visible;
        }
        AtualizarDicaDoOlho();
        if (!_ocupado) BotaoEntrar.Content = Idioma.T("login.entrar");
    }

    // =====================================================================
    //  Idioma
    // =====================================================================
    private void Idioma_Click(object sender, RoutedEventArgs e)
    {
        Idioma.Definir(Idioma.Atual == Idioma.Portugues ? Idioma.Ingles : Idioma.Portugues);
        _config.Idioma = Idioma.Atual;
        _config.Salvar();
        AplicarTextos();
        _ = AtualizarStatusAsync();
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
        var (cor, texto) = estado switch
        {
            EstadoDoServidor.NoAr => (Recurso("Acento"), Idioma.T("servidor.noAr")),
            EstadoDoServidor.Fora => (Recurso("Perigo"), Idioma.T("servidor.fora")),
            _                     => (Recurso("TextoFraco"), Idioma.T("servidor.verificando"))
        };

        // A pílula veste a cor do estado. Os tons vivem no App.xaml e não
        // aqui, para que trocar o acento do tema troque a pílula junto.
        var (fundo, borda) = estado switch
        {
            EstadoDoServidor.NoAr => (Recurso("PilulaOnlineFundo"),  Recurso("PilulaOnlineBorda")),
            EstadoDoServidor.Fora => (Recurso("PilulaOfflineFundo"), Recurso("PilulaOfflineBorda")),
            _                     => (Recurso("PilulaNeutraFundo"),  Recurso("PilulaNeutraBorda"))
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

        var resposta = await _autenticador.ConferirAsync(login, senha);

        switch (resposta.Resultado)
        {
            case ResultadoDoLogin.SenhaErrada:
                Liberar();
                Recado(resposta.Detalhe ?? Idioma.T("recado.senhaErrada"));
                CampoSenhaOculta.Focus();
                CampoSenhaOculta.SelectAll();
                return;

            case ResultadoDoLogin.ServidorFora:
                Liberar();
                Recado(resposta.Detalhe ?? Idioma.T("recado.semResposta"));
                _ = AtualizarStatusAsync();
                return;

            case ResultadoDoLogin.Erro:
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

        PainelConfirmado.Visibility = Visibility.Visible;
        await Task.Delay(TimeSpan.FromSeconds(1.3));

        Sessao = new Sessao(login, senha);
        DialogResult = true;
    }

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
