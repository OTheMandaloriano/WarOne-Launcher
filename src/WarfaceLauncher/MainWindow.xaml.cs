using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WarfaceLauncher.Nucleo;

namespace WarfaceLauncher;

public partial class MainWindow : Window
{
    private readonly Configuracao _config;
    private readonly Servidor _servidor;
    private readonly Jogo _jogo;
    private readonly Autenticador _autenticador;
    private readonly System.Windows.Threading.DispatcherTimer _relogio;
    private CancellationTokenSource? _consultaEmAndamento;
    private bool _ocupado;

    public MainWindow() : this(Configuracao.Carregar(), null) { }

    public MainWindow(Configuracao config, SituacaoDoServidor? situacaoInicial)
    {
        InitializeComponent();

        _config = config;
        _servidor = new Servidor(_config);
        _jogo = new Jogo(_config);
        _autenticador = new Autenticador(_config);

        TituloServidor.Text = _config.NomeDoServidor;
        EnderecoServidor.Text = $"{_config.Endereco}:{_config.Porta}";
        TextoVersao.Text = $"build {AbreviarVersao(_config.VersaoDoJogo)}";

        var salvas = Credenciais.Carregar();
        CampoLogin.Text = salvas.Login;
        CampoSenhaTexto.Password = salvas.Senha;
        MarcadorLembrar.IsChecked = salvas.Lembrar;

        Loaded += (_, _) =>
        {
            if (string.IsNullOrEmpty(CampoLogin.Text)) CampoLogin.Focus();
            else if (string.IsNullOrEmpty(CampoSenhaTexto.Password)) CampoSenhaTexto.Focus();
            else BotaoEntrar.Focus();
        };

        AplicarImagemDeFundo();
        AvisarSeJogoNaoEncontrado();

        // A splash já consultou o servidor: aproveitamos o resultado em vez
        // de mostrar "verificando" e refazer a mesma consulta.
        if (situacaoInicial is not null)
            MostrarStatus(situacaoInicial.Estado, situacaoInicial.JogadoresOnline);
        else
            _ = AtualizarStatusAsync();

        _relogio = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _relogio.Tick += (_, _) => { if (!_ocupado) _ = AtualizarStatusAsync(); };
        _relogio.Start();
    }

    private static string AbreviarVersao(string versao)
    {
        var partes = versao.Split('.');
        return partes.Length >= 3 ? partes[2] : versao;
    }

    // =====================================================================
    //  Status do servidor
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
            EstadoDoServidor.NoAr => (Recurso("Acento"), "no ar"),
            EstadoDoServidor.Fora => (Recurso("Perigo"), "fora do ar"),
            _                     => (Recurso("TextoFraco"), "verificando")
        };

        LuzStatus.Fill = cor;
        TextoStatus.Text = texto;
        TextoStatus.Foreground = estado == EstadoDoServidor.Verificando ? Recurso("TextoFraco") : cor;

        ContagemJogadores.Text = jogadores switch
        {
            null => "",
            0    => "ninguém jogando",
            1    => "1 jogando",
            _    => $"{jogadores} jogando"
        };

        if (_ocupado) return;

        BotaoEntrar.IsEnabled = estado != EstadoDoServidor.Fora;
        BotaoEntrar.Content = estado == EstadoDoServidor.Fora ? "SERVIDOR OFFLINE" : "JOGAR";
    }

    private SolidColorBrush Recurso(string chave) => (SolidColorBrush)FindResource(chave);

    // =====================================================================
    //  Jogar
    //
    //  A ordem aqui é o ponto: confere a senha no servidor PRIMEIRO e só
    //  abre o jogo depois. Abrir e avisar "se a senha estiver errada você
    //  descobre lá dentro" empurra para a pessoa um trabalho que é nosso.
    // =====================================================================
    private async void Jogar_Click(object sender, RoutedEventArgs e)
    {
        if (_ocupado) return;
        EsconderRecado();

        var login = CampoLogin.Text.Trim();
        var senha = CampoSenhaTexto.Password;

        if (string.IsNullOrEmpty(login)) { Recado("Digite o seu login."); CampoLogin.Focus(); return; }
        if (string.IsNullOrEmpty(senha)) { Recado("Digite a sua senha."); CampoSenhaTexto.Focus(); return; }

        if (_jogo.EstaAberto())
        {
            Recado("O jogo já está aberto nesta máquina.", aviso: true);
            return;
        }

        var pasta = _config.DescobrirPastaDoJogo();
        if (pasta is null)
        {
            Recado("Não encontrei a pasta do jogo. Abra as configurações e informe onde ela está.");
            return;
        }

        Ocupar("VERIFICANDO...");

        var resposta = await _autenticador.ConferirAsync(login, senha);

        switch (resposta.Resultado)
        {
            case ResultadoDoLogin.SenhaErrada:
                Liberar();
                Recado(resposta.Detalhe ?? "Login ou senha incorretos.");
                CampoSenhaTexto.Focus();
                CampoSenhaTexto.SelectAll();
                return;

            case ResultadoDoLogin.ServidorFora:
                Liberar();
                Recado(resposta.Detalhe ?? "O servidor não respondeu. Ele pode estar desligado.");
                _ = AtualizarStatusAsync();
                return;

            case ResultadoDoLogin.Erro:
                Liberar();
                Recado($"Não consegui conferir o login: {resposta.Detalhe}");
                return;
        }

        // Credenciais conferidas: só agora salvamos e abrimos.
        new Credenciais
        {
            Login = login,
            Senha = senha,
            Lembrar = MarcadorLembrar.IsChecked == true
        }.Salvar();

        Ocupar("ABRINDO...");

        var resultado = _jogo.Abrir(login, senha);
        if (!resultado.Deu)
        {
            Liberar();
            Recado(resultado.Erro ?? "Não consegui abrir o jogo.");
            return;
        }

        // O jogo pergunta se deve abrir mesmo havendo outra instância. Quem
        // hospeda o servidor tem quatro delas (os dedicados), então a
        // pergunta aparece sempre. Respondemos por baixo.
        if (_jogo.UltimoPid != 0)
            _ = DialogoDoJogo.ResponderQuandoAparecerAsync(_jogo.UltimoPid, TimeSpan.FromSeconds(45));

        Recado("Login confirmado. O jogo está abrindo e leva cerca de um minuto.", aviso: true);

        await Task.Delay(TimeSpan.FromSeconds(10));
        WindowState = WindowState.Minimized;
        Liberar();
    }

    private void Ocupar(string textoDoBotao)
    {
        _ocupado = true;
        BotaoEntrar.IsEnabled = false;
        BotaoEntrar.Content = textoDoBotao;
        CampoLogin.IsEnabled = false;
        CampoSenhaTexto.IsEnabled = false;
    }

    private void Liberar()
    {
        _ocupado = false;
        BotaoEntrar.IsEnabled = true;
        BotaoEntrar.Content = "JOGAR";
        CampoLogin.IsEnabled = true;
        CampoSenhaTexto.IsEnabled = true;
    }

    private void Campo_Enter(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Jogar_Click(sender, new RoutedEventArgs());
    }

    /// <summary>
    /// Um recado de erro fica obsoleto assim que a pessoa começa a corrigir
    /// o que ele apontou. Deixá-lo na tela faz parecer que o erro continua.
    /// </summary>
    private void Campo_Mudou(object sender, RoutedEventArgs e)
    {
        if (!_ocupado && CaixaRecado.Visibility == Visibility.Visible) EsconderRecado();
    }

    // =====================================================================
    //  Recados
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
            Recado("Não encontrei a pasta do jogo. Abra as configurações e informe onde ela está.");
    }

    /// <summary>
    /// Imagem de fundo opcional. Sem arquivo configurado, a janela fica com
    /// o fundo liso e nada muda.
    /// </summary>
    private void AplicarImagemDeFundo()
    {
        var caminho = Configuracao.ResolverArquivo(_config.Aparencia.ImagemDeFundo);
        if (caminho is null) return;

        var imagem = Tema.CarregarImagem(caminho);
        if (imagem is null) return;

        ImagemDeFundo.Source = imagem;
        ImagemDeFundo.Visibility = Visibility.Visible;

        var quanto = Math.Clamp(_config.Aparencia.EscurecerFundo, 0, 1);
        if (quanto > 0)
        {
            Veu.Opacity = quanto;
            Veu.Visibility = Visibility.Visible;
        }
    }

    // =====================================================================
    //  Janela
    // =====================================================================
    private void BarraDeTitulo_Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Minimizar_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Fechar_Click(object sender, RoutedEventArgs e) => Close();

    private void Configuracoes_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = Configuracao.CaminhoDoArquivo,
                UseShellExecute = true
            });
        }
        catch
        {
            Recado($"O arquivo de configuração fica em: {Configuracao.CaminhoDoArquivo}", aviso: true);
        }
    }
}
