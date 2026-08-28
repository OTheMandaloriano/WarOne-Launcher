using System.Windows;
using System.Windows.Controls;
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

    /// <summary>Quantas linhas cabem numa página do ranking.</summary>
    private const int PorPagina = 8;

    private List<Noticia> _noticias = new();
    private List<FiltroDeNoticia> _filtros = new();
    private string _filtroAtual = "";

    private List<LinhaDeRanking> _jogadores = new();
    private List<LinhaDeRanking> _clas = new();
    private int _paginaJogadores;
    private int _paginaClas;

    private List<Noticia> _banners = new();
    private int _banner;
    private System.Windows.Threading.DispatcherTimer? _giroDeBanner;

    /// <summary>Quanto cada banner fica no ar, em milissegundos.</summary>
    private const int DuracaoDoBanner = 8000;
    private int _decorrido;
    private bool _mouseNoCarrossel;

    private Manifesto? _manifesto;
    private IReadOnlyList<Divergencia> _divergencias = Array.Empty<Divergencia>();
    private CancellationTokenSource? _verificando;

    /// <summary>
    /// Se a verificação dos arquivos já terminou.
    ///
    /// <para>Existe porque duas coisas mexem no botão JOGAR: o estado do
    /// servidor, que chega a cada vinte segundos, e a verificação, que
    /// termina uma vez. Sem lembrar do resultado da segunda, a primeira
    /// reabilitaria o botão no meio de uma atualização de arquivo.</para>
    /// </summary>
    private bool _clienteVerificado;

    /// <summary>Verdadeiro enquanto a verificação ou o download rodam.</summary>
    private bool _verificandoAgora;

    /// <summary>O último estado que o servidor informou.</summary>
    private EstadoDoServidor _estadoDoServidor = EstadoDoServidor.Verificando;

    /// <summary>
    /// O perfil como o servidor o devolveu, guardado para a janela de
    /// perfil não ter que buscar de novo. Buscar lá faria a janela abrir
    /// vazia e preencher meio segundo depois.
    /// </summary>
    private PerfilDoJogador? _doServidor;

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

        MostrarLinks();

        // A faxina roda em segundo plano, na abertura. O jogo escreve um
        // log a cada execução e nunca apaga nenhum; sem isso a pasta
        // acumula centenas de arquivos que ninguém vai ler. Guarda os mais
        // recentes, que são os que alguém abre quando algo dá errado.
        _ = Task.Run(() => Faxina.Limpar(_config.DescobrirPastaDoJogo()));

        // A verificação dos arquivos começa junto com a janela e o JOGAR
        // fica desligado até ela terminar. É rápida quando não há nada a
        // fazer, e quando há, é exatamente o que precisava ser feito antes
        // de alguém entrar no jogo com o cliente desatualizado.
        _ = VerificarClienteAsync();

                _relogio = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        _relogio.Tick += (_, _) => { if (!_ocupado) _ = AtualizarStatusAsync(); };
        _relogio.Start();
    }

    private void AplicarTextos()
    {
        // O destaque não entra aqui: quem escreve nele é o banner que
        // estiver no ar, e sobrescrever na troca de idioma apagaria a
        // notícia por cima do texto de exemplo.
        EstadoDoCliente.Text = Idioma.T("principal.clientePronto");

        TituloRankJogadores.Text = Idioma.T("ranking.jogadores");
        TituloRankClas.Text = Idioma.T("ranking.clas");
        DicaBuscaNoticias.Text = Idioma.T("noticias.buscar");
        DicaBuscaJogadores.Text = Idioma.T("ranking.buscarJogador");
        DicaBuscaClas.Text = Idioma.T("ranking.buscarCla");

        // Os dois avisos de lista vazia nascem escritos no XAML e só são
        // reescritos quando o ranking carrega. Sem isto, quem abre a aba
        // antes da resposta do servidor lê a frase em português mesmo com
        // o launcher em outro idioma.
        AvisoSemJogadores.Text = Idioma.T("ranking.semJogadores");
        AvisoSemClas.Text = Idioma.T("ranking.semClas");
        AvisoSemNoticias.Text = Idioma.T("noticias.nenhuma");

        // As abas e o REPARAR nasciam escritos no XAML e nunca mudavam:
        // trocar o idioma deixava a navegação inteira em português.
        AbaInicio.Content = Idioma.T("aba.inicio");
        AbaNoticias.Content = Idioma.T("aba.noticias");
        AbaRanking.Content = Idioma.T("aba.ranking");
        BotaoReparar.Content = Idioma.T("principal.reparar");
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
        _doServidor = await PerfilDoServidor.BuscarAsync(
            _config, _sessao.Login, _sessao.Senha);

        if (_doServidor is null || !_doServidor.TemPerfil) return;

        if (!string.IsNullOrWhiteSpace(_doServidor.Nick))
            NomeDoJogador.Text = _doServidor.Nick;

        // O cargo vem do servidor, e não de regra nossa: são as contas que
        // o emulador aceita em comando de administrador.
        CargoDoJogador.Text = Idioma.T("perfil.administrador");
        CargoDoJogador.Visibility = _doServidor.Admin ? Visibility.Visible : Visibility.Collapsed;

        var patente = _doServidor.Patente?.Numero ?? 0;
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
            var p = _doServidor.Patente!;
            BotaoPerfil.ToolTip = p.Proxima > 0
                ? string.Format(Idioma.T("perfil.progresso"), p.Progresso, p.Proxima, p.Faltam)
                : null;
        }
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
        if (aba == "ranking"  && !_rankingCarregado)   _ = CarregarRankingAsync();
    }


    // =================================================================
    //  Banners
    // =================================================================

    /// <summary>
    /// Monta os banners a partir das notícias e liga a rotação.
    ///
    /// <para><b>Quando o servidor não publica nada</b>, entram três banners
    /// que descrevem o estado real do launcher: o servidor, o cliente e a
    /// conta. Não são notícias inventadas, são o que já está na tela dito
    /// de outro jeito. A alternativa seria um destaque vazio na abertura,
    /// que é a primeira coisa que a pessoa vê.</para>
    /// </summary>
    private void MontarBanners(List<Noticia> noticias)
    {
        _banners = noticias.Count > 0 ? noticias.Take(4).ToList() : BannersPadrao();

        foreach (var banner in _banners)
            banner.Arte = CarregarArte(banner.Imagem);

        ListaDeBanners.ItemsSource = _banners;
        _banner = 0;
        MostrarBanner(0);

        // Um banner só não é carrossel: girar sozinho sem ter para onde ir
        // só faria a tela piscar de tempos em tempos.
        if (_banners.Count > 1 && _giroDeBanner is null)
        {
            // Um passo a cada 60 ms, e não um salto a cada oito segundos.
            // O passo curto é o que faz a barrinha do cartão andar de
            // verdade; com o salto, ela só existiria como cheia ou vazia.
            _giroDeBanner = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(60)
            };
            _giroDeBanner.Tick += PassoDoCarrossel;
            _giroDeBanner.Start();
        }
    }

    /// <summary>
    /// Um passo do carrossel.
    ///
    /// <para>Com o mouse em cima de um cartão, o tempo para de correr. Não
    /// é gentileza: o mouse ali significa que alguém está lendo aquilo, e
    /// trocar o conteúdo debaixo de quem está lendo é a diferença entre um
    /// carrossel e uma tela que se mexe sozinha.</para>
    /// </summary>
    private void PassoDoCarrossel(object? sender, EventArgs e)
    {
        if (_mouseNoCarrossel || _banners.Count == 0) return;

        _decorrido += 60;
        _banners[_banner].Andamento = Math.Min(100, _decorrido * 100.0 / DuracaoDoBanner);

        if (_decorrido >= DuracaoDoBanner)
            MostrarBanner((_banner + 1) % _banners.Count);
    }

    private List<Noticia> BannersPadrao() => new()
    {
        new Noticia
        {
            Categoria = Idioma.T("banner.servidorRotulo"),
            Titulo = _config.NomeDoServidor,
            Texto = Idioma.T("banner.servidorTexto"),
        },
        new Noticia
        {
            Categoria = Idioma.T("banner.clienteRotulo"),
            Titulo = Idioma.T("banner.clienteTitulo"),
            Texto = Idioma.T("banner.clienteTexto"),
        },
        new Noticia
        {
            Categoria = Idioma.T("banner.contaRotulo"),
            Titulo = _sessao.Login,
            Texto = Idioma.T("banner.contaTexto"),
        },
    };

    /// <summary>
    /// Carrega a arte de um banner: arquivo em <c>Recursos/banners/</c> ou
    /// endereço http.
    ///
    /// <para>Uma imagem que não carrega devolve null e o banner aparece só
    /// com texto. Nada aqui pode derrubar a tela inicial por causa de um
    /// arquivo torto publicado no servidor.</para>
    /// </summary>
    private static System.Windows.Media.ImageSource? CarregarArte(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return null;

        try
        {
            if (nome.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                nome.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                var remota = new System.Windows.Media.Imaging.BitmapImage();
                remota.BeginInit();
                remota.UriSource = new Uri(nome);
                remota.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                remota.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreImageCache;
                remota.EndInit();
                return remota;
            }

            var caminho = Configuracao.ResolverArquivo(System.IO.Path.Combine("banners", nome))
                       ?? Configuracao.ResolverArquivo(nome);
            return caminho is null ? null : Tema.CarregarImagem(caminho);
        }
        catch
        {
            return null;
        }
    }

    private void MostrarBanner(int indice)
    {
        if (_banners.Count == 0) return;
        _banner = Math.Clamp(indice, 0, _banners.Count - 1);

        _decorrido = 0;
        for (var i = 0; i < _banners.Count; i++)
        {
            _banners[i].Ativo = i == _banner;

            // A barrinha do banner que sai volta a zero. Deixá-la cheia
            // faria três cartões parecerem todos no fim do tempo deles.
            _banners[i].Andamento = 0;
        }

        var atual = _banners[_banner];
        RotuloNovidades.Text = atual.Etiqueta;
        TituloNovidade.Text = atual.Titulo;
        TextoNovidade.Text = atual.Texto;

        DataNovidade.Text = atual.Data;
        DataNovidade.Visibility = string.IsNullOrWhiteSpace(atual.Data)
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (atual.Arte is not null)
        {
            ArteDoBanner.Source = atual.Arte;
            ArteDoBanner.Visibility = Visibility.Visible;
        }
        else
        {
            ArteDoBanner.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// Clique num cartão: mostra aquele banner e reinicia o relógio.
    ///
    /// <para>Não para o carrossel de vez. Com o mouse em cima o tempo já
    /// fica parado, então quem clicou continua com o tempo dele enquanto
    /// estiver ali; ao tirar o mouse, o giro volta do começo daquele
    /// banner.</para>
    /// </summary>
    private void Banner_Entrou(object sender, MouseEventArgs e) => _mouseNoCarrossel = true;

    private void Banner_Saiu(object sender, MouseEventArgs e) => _mouseNoCarrossel = false;

    private void Banner_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement elemento && elemento.DataContext is Noticia escolhida)
        {
            var indice = _banners.IndexOf(escolhida);
            if (indice >= 0) MostrarBanner(indice);
        }
    }

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        var qual = (sender as FrameworkElement)?.Tag as string;
        var endereco = qual switch
        {
            "site"    => _config.Links.Site,
            "discord" => _config.Links.Discord,
            "suporte" => _config.Links.Suporte,
            _ => "",
        };

        if (string.IsNullOrWhiteSpace(endereco)) return;

        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(endereco) { UseShellExecute = true });
        }
        catch
        {
            Recado(Idioma.T("principal.linkFalhou"), aviso: true);
        }
    }

    /// <summary>
    /// Mostra só os links que existem. Um ícone que abre página em branco
    /// é pior que ícone nenhum.
    /// </summary>
    private void MostrarLinks()
    {
        LinkSite.Visibility = Ligado(_config.Links.Site);
        LinkDiscord.Visibility = Ligado(_config.Links.Discord);
        LinkSuporte.Visibility = Ligado(_config.Links.Suporte);

        static Visibility Ligado(string endereco) =>
            string.IsNullOrWhiteSpace(endereco) ? Visibility.Collapsed : Visibility.Visible;
    }

    // =================================================================
    //  Notícias
    // =================================================================

    /// <summary>Um filtro de categoria, com o estado que a tela observa.</summary>
    private sealed class FiltroDeNoticia : System.ComponentModel.INotifyPropertyChanged
    {
        public string Chave { get; init; } = "";
        public string Rotulo { get; init; } = "";

        private bool _ativo;
        public bool Ativo
        {
            get => _ativo;
            set
            {
                if (_ativo == value) return;
                _ativo = value;
                PropertyChanged?.Invoke(this,
                    new System.ComponentModel.PropertyChangedEventArgs(nameof(Ativo)));
            }
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    }

    private async Task CarregarNoticiasAsync()
    {
        _noticias = await PerfilDoServidor.NoticiasAsync(_config);
        _noticiasCarregadas = true;

        MontarFiltros();
        AplicarFiltroDeNoticias();

        // Os avisos e os banners do topo são a mesma lista. Ver o
        // comentário na classe Noticia sobre por que não são duas.
        MontarBanners(_noticias);
    }

    /// <summary>
    /// Monta os botões de filtro a partir das categorias que existem.
    ///
    /// <para>Uma lista fixa mostraria "EVENTOS" num servidor que nunca
    /// publicou um evento, e o botão que não filtra nada é pior que a
    /// ausência dele: a pessoa clica, a lista não muda, e ela conclui que
    /// o filtro está quebrado.</para>
    ///
    /// <para>Com uma categoria só, nem os filtros aparecem: escolher entre
    /// "tudo" e a única categoria que existe é escolher entre a mesma
    /// coisa duas vezes.</para>
    /// </summary>
    private void MontarFiltros()
    {
        var categorias = _noticias
            .Select(n => n.Etiqueta)
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Distinct()
            .OrderBy(e => e)
            .ToList();

        if (categorias.Count <= 1)
        {
            FiltrosDeNoticia.ItemsSource = null;
            _filtros.Clear();
            _filtroAtual = "";
            return;
        }

        _filtros = new List<FiltroDeNoticia>
        {
            new() { Chave = "", Rotulo = Idioma.T("noticias.todas"), Ativo = true }
        };
        _filtros.AddRange(categorias.Select(cat => new FiltroDeNoticia
        {
            Chave = cat,
            Rotulo = cat,
        }));

        _filtroAtual = "";
        FiltrosDeNoticia.ItemsSource = _filtros;
    }

    private void FiltroDeNoticia_Click(object sender, RoutedEventArgs e)
    {
        _filtroAtual = (sender as FrameworkElement)?.Tag as string ?? "";
        foreach (var f in _filtros) f.Ativo = f.Chave == _filtroAtual;
        AplicarFiltroDeNoticias();
    }

    /// <summary>
    /// A dica some ao clicar no campo, e não só ao digitar a primeira
    /// letra.
    ///
    /// <para>Com ela na tela, o cursor piscava por cima do texto da dica e
    /// parecia um traço solto no meio da palavra. Some ao focar, volta ao
    /// sair se ninguém escreveu nada: é o que todo campo de busca faz, e é
    /// assim porque quem clicou já sabe o que o campo pede.</para>
    /// </summary>
    private void Busca_Focou(object sender, RoutedEventArgs e) =>
        DicaDaBusca(sender)?.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);

    private void Busca_Desfocou(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox campo) return;
        DicaDaBusca(sender)?.SetValue(UIElement.VisibilityProperty,
            campo.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed);
    }

    private TextBlock? DicaDaBusca(object sender) => sender switch
    {
        _ when ReferenceEquals(sender, BuscaNoticias)  => DicaBuscaNoticias,
        _ when ReferenceEquals(sender, BuscaJogadores) => DicaBuscaJogadores,
        _ when ReferenceEquals(sender, BuscaClas)      => DicaBuscaClas,
        _ => null,
    };

    private void BuscaNoticias_Mudou(object sender, TextChangedEventArgs e)
    {
        if (!BuscaNoticias.IsKeyboardFocused)
            DicaBuscaNoticias.Visibility = BuscaNoticias.Text.Length == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
        AplicarFiltroDeNoticias();
    }

    /// <summary>
    /// Aplica busca e filtro juntos.
    ///
    /// <para>A busca olha título e texto. Só o título seria pouco: quem
    /// procura "hangar" lembra do assunto do aviso, e não das palavras
    /// exatas da manchete.</para>
    /// </summary>
    private void AplicarFiltroDeNoticias()
    {
        var termo = BuscaNoticias.Text.Trim();
        var visiveis = _noticias.AsEnumerable();

        if (_filtroAtual.Length > 0)
            visiveis = visiveis.Where(n => n.Etiqueta == _filtroAtual);

        if (termo.Length > 0)
            visiveis = visiveis.Where(n =>
                n.Titulo.Contains(termo, StringComparison.OrdinalIgnoreCase) ||
                n.Texto.Contains(termo, StringComparison.OrdinalIgnoreCase));

        var lista = visiveis.ToList();
        ListaNoticias.ItemsSource = lista;

        AvisoSemNoticias.Visibility = lista.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        // A mensagem do vazio diz qual dos dois vazios é. "Nenhum aviso
        // publicado" num servidor cheio de avisos, só porque a busca não
        // achou nada, manda a pessoa procurar defeito no servidor.
        AvisoSemNoticias.Text = _noticias.Count == 0
            ? Idioma.T("noticias.nenhuma")
            : Idioma.T("noticias.nadaEncontrado");
    }

    // =================================================================
    //  Ranking
    // =================================================================

    private async Task CarregarRankingAsync()
    {
        _rankingCarregado = true;

        // As duas listas juntas, porque as duas caixas aparecem juntas.
        // Carregar sob demanda faria uma delas nascer vazia toda vez que a
        // aba fosse aberta.
        var jogadores = PerfilDoServidor.RankingDeJogadoresAsync(_config);
        var clas = PerfilDoServidor.RankingDeClasAsync(_config);
        await Task.WhenAll(jogadores, clas);

        _jogadores = jogadores.Result;
        _clas = clas.Result;

        TextoContadorJogadores.Text = _jogadores.Count.ToString();
        TextoContadorClas.Text = _clas.Count.ToString();

        _paginaJogadores = 0;
        _paginaClas = 0;
        MostrarJogadores();
        MostrarClas();
    }

    private void BuscaRanking_Mudou(object sender, TextChangedEventArgs e)
    {
        // Uma busca reinicia a paginação. Sem isso, procurar algo estando
        // na página três mostraria uma lista vazia com "3 / 1" embaixo.
        if (ReferenceEquals(sender, BuscaJogadores))
        {
            if (!BuscaJogadores.IsKeyboardFocused)
                DicaBuscaJogadores.Visibility = BuscaJogadores.Text.Length == 0
                    ? Visibility.Visible : Visibility.Collapsed;
            _paginaJogadores = 0;
            MostrarJogadores();
        }
        else
        {
            if (!BuscaClas.IsKeyboardFocused)
                DicaBuscaClas.Visibility = BuscaClas.Text.Length == 0
                    ? Visibility.Visible : Visibility.Collapsed;
            _paginaClas = 0;
            MostrarClas();
        }
    }

    private void PaginaJogadores_Click(object sender, RoutedEventArgs e)
    {
        var passo = int.Parse((string)((FrameworkElement)sender).Tag);
        _paginaJogadores += passo;
        MostrarJogadores();
    }

    private void PaginaClas_Click(object sender, RoutedEventArgs e)
    {
        var passo = int.Parse((string)((FrameworkElement)sender).Tag);
        _paginaClas += passo;
        MostrarClas();
    }

    private void MostrarJogadores() => MostrarPagina(
        _jogadores, BuscaJogadores.Text, ref _paginaJogadores,
        ListaJogadores, AvisoSemJogadores, PaginacaoJogadores,
        PaginaJogadores, JogadoresAnterior, JogadoresProxima,
        Idioma.T("ranking.semJogadores"));

    private void MostrarClas() => MostrarPagina(
        _clas, BuscaClas.Text, ref _paginaClas,
        ListaClas, AvisoSemClas, PaginacaoClas,
        PaginaClas, ClasAnterior, ClasProxima,
        Idioma.T("ranking.semClas"));

    /// <summary>
    /// Filtra, pagina e desenha uma das duas caixas.
    ///
    /// <para>É uma função só para as duas porque o comportamento é
    /// idêntico: mesma busca, mesma paginação, mesmo tratamento de vazio.
    /// Duas cópias divergiriam na primeira correção feita só de um lado.</para>
    /// </summary>
    private void MostrarPagina(
        List<LinhaDeRanking> tudo,
        string termo,
        ref int pagina,
        System.Windows.Controls.ItemsControl lista,
        System.Windows.Controls.TextBlock aviso,
        System.Windows.Controls.Panel paginacao,
        System.Windows.Controls.TextBlock rotuloDaPagina,
        System.Windows.Controls.Button anterior,
        System.Windows.Controls.Button proxima,
        string textoVazio)
    {
        termo = termo.Trim();

        var filtrada = termo.Length == 0
            ? tudo
            : tudo.Where(l =>
                  l.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase) ||
                  l.Detalhe.Contains(termo, StringComparison.OrdinalIgnoreCase))
              .ToList();

        var paginas = Math.Max(1, (int)Math.Ceiling(filtrada.Count / (double)PorPagina));
        pagina = Math.Clamp(pagina, 0, paginas - 1);

        lista.ItemsSource = filtrada
            .Skip(pagina * PorPagina)
            .Take(PorPagina)
            .ToList();

        aviso.Visibility = filtrada.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        aviso.Text = tudo.Count == 0 ? textoVazio : Idioma.T("ranking.nadaEncontrado");

        // A paginação só aparece quando há mais de uma página. Um "1 / 1"
        // com duas setas apagadas ocupa espaço para não dizer nada.
        paginacao.Visibility = paginas > 1 ? Visibility.Visible : Visibility.Collapsed;
        rotuloDaPagina.Text = $"{pagina + 1} / {paginas}";
        anterior.IsEnabled = pagina > 0;
        proxima.IsEnabled = pagina < paginas - 1;
    }

    /// <summary>
    /// A verificação rápida da abertura.
    ///
    /// <para>Olha existência e tamanho de cada arquivo do manifesto, o que
    /// roda em segundos mesmo num jogo de vários gigabytes porque não lê o
    /// conteúdo de nada. É a mesma checagem que o launcher do concorrente
    /// faz antes de liberar o botão de jogar.</para>
    ///
    /// <para><b>Sem manifesto publicado, ela não acontece</b>, e a tela diz
    /// isso em vez de fingir que verificou. Nesse caso o JOGAR é liberado
    /// na hora: não haver com o que comparar não é motivo para impedir
    /// alguém de jogar.</para>
    /// </summary>
    private async Task VerificarClienteAsync(bool completa = false)
    {
        var pasta = _config.DescobrirPastaDoJogo();
        if (pasta is null)
        {
            EstadoDoCliente.Text = Idioma.T("cliente.semJogo");
            BarraDoCliente.Visibility = Visibility.Collapsed;
            LiberarJogar(false);
            return;
        }

        _verificando?.Cancel();
        _verificando = new CancellationTokenSource();
        var ct = _verificando.Token;

        _verificandoAgora = true;
        LiberarJogar(false);
        BarraDoCliente.Visibility = Visibility.Visible;
        BarraDoCliente.IsIndeterminate = true;
        PercentualDoCliente.Text = "";
        EstadoDoCliente.Text = Idioma.T("cliente.procurandoManifesto");
        TextoVersao.Text = string.Format(Idioma.T("rodape.build"), AbreviarVersao(_config.VersaoDoJogo));

        var manifesto = await VerificadorDeArquivos.BaixarManifestoAsync(_config, ct);
        if (manifesto is null)
        {
            BarraDoCliente.IsIndeterminate = false;
            BarraDoCliente.Visibility = Visibility.Collapsed;
            EstadoDoCliente.Text = Idioma.T("principal.clientePronto");
            TextoVersao.Text = Idioma.T("cliente.semManifesto");
            _verificandoAgora = false;
            LiberarJogar(true);
            return;
        }

        _manifesto = manifesto;

        BarraDoCliente.IsIndeterminate = false;
        EstadoDoCliente.Text = completa
            ? Idioma.T("cliente.verificandoCompleta")
            : Idioma.T("cliente.verificando");

        var andamento = new Progress<AndamentoDaVerificacao>(a =>
        {
            BarraDoCliente.Value = a.Fracao * 100;
            PercentualDoCliente.Text = $"{(int)Math.Round(a.Fracao * 100)}%";

            // A contagem vai no título e o nome do arquivo embaixo. Só o
            // nome não diz quanto falta, e só a contagem não diz que o
            // launcher está mexendo em arquivo nenhum: quem espera quer as
            // duas respostas.
            EstadoDoCliente.Text = string.Format(
                Idioma.T(completa ? "cliente.contandoCompleta" : "cliente.contando"),
                a.Feitos, a.Total);
            TextoVersao.Text = a.Arquivo;
        });

        RelatorioDaVerificacao relatorio;
        try
        {
            relatorio = await Task.Run(
                () => VerificadorDeArquivos.VerificarAsync(
                    manifesto, pasta, andamento, completa, ct), ct);
        }
        catch (OperationCanceledException)
        {
            // Cancelada porque outra verificação começou. Quem começou vai
            // cuidar dos botões; mexer neles aqui os deixaria no estado
            // desta, que já não vale.
            return;
        }
        catch (Exception erro)
        {
            _verificandoAgora = false;
            EstadoDoCliente.Text = Idioma.T("cliente.falhouVerificar");
            TextoVersao.Text = erro.Message;
            BarraDoCliente.Visibility = Visibility.Collapsed;
            _verificandoAgora = false;
            LiberarJogar(true);
            return;
        }

        _divergencias = relatorio.Divergencias;
        await ConcluirVerificacaoAsync(relatorio, pasta, ct);
    }

    private async Task ConcluirVerificacaoAsync(
        RelatorioDaVerificacao relatorio, string pasta, CancellationToken ct)
    {
        if (relatorio.EstaIntacto)
        {
            BarraDoCliente.Value = 100;
            PercentualDoCliente.Text = "100%";
            EstadoDoCliente.Text = Idioma.T("cliente.atualizado");
            TextoVersao.Text = string.Format(
                Idioma.T("cliente.conferidos"), relatorio.Conferidos);
            _verificandoAgora = false;
            LiberarJogar(true);
            return;
        }

        // Há divergência. Se o manifesto diz de onde baixar, baixa; se não
        // diz, aponta o problema e deixa a pessoa decidir.
        var quantos = relatorio.Divergencias.Count;
        EstadoDoCliente.Text = string.Format(Idioma.T("cliente.faltam"), quantos);

        if (string.IsNullOrWhiteSpace(_manifesto?.BaseDeDownload))
        {
            TextoVersao.Text = Idioma.T("cliente.semOndeBaixar");
            _verificandoAgora = false;
            LiberarJogar(true);
            return;
        }

        var mb = relatorio.TotalABaixar / (1024d * 1024d);
        TextoVersao.Text = string.Format(Idioma.T("cliente.baixando"), mb);

        var andamento = new Progress<AndamentoDaVerificacao>(a =>
        {
            BarraDoCliente.Value = a.Fracao * 100;
            PercentualDoCliente.Text = $"{(int)Math.Round(a.Fracao * 100)}%";
            EstadoDoCliente.Text = string.Format(
                Idioma.T("cliente.baixandoContando"), a.Feitos, a.Total);
            TextoVersao.Text = a.Arquivo;
        });

        try
        {
            await VerificadorDeArquivos.BaixarAsync(
                _manifesto!, relatorio.Divergencias, pasta, andamento, ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception erro)
        {
            _verificandoAgora = false;
            EstadoDoCliente.Text = Idioma.T("cliente.falhouBaixar");
            TextoVersao.Text = erro.Message;
            _verificandoAgora = false;
            LiberarJogar(true);
            return;
        }

        // Confere de novo o que foi baixado. Um download que terminou não é
        // a mesma coisa que um arquivo correto no lugar certo.
        EstadoDoCliente.Text = Idioma.T("cliente.conferindoDeNovo");
        var segunda = await Task.Run(
            () => VerificadorDeArquivos.VerificarAsync(_manifesto!, pasta, null, false, ct), ct);

        _divergencias = segunda.Divergencias;

        if (segunda.EstaIntacto)
        {
            BarraDoCliente.Value = 100;
            PercentualDoCliente.Text = "100%";
            EstadoDoCliente.Text = Idioma.T("cliente.atualizado");
            TextoVersao.Text = string.Format(Idioma.T("cliente.baixados"), quantos);
        }
        else
        {
            EstadoDoCliente.Text = string.Format(
                Idioma.T("cliente.aindaFaltam"), segunda.Divergencias.Count);
            TextoVersao.Text = Idioma.T("cliente.tenteReparar");
        }

        _verificandoAgora = false;
        LiberarJogar(true);
    }

    private void LiberarJogar(bool pode)
    {
        _clienteVerificado = pode;
        AtualizarBotoes();
    }

    /// <summary>
    /// Decide, num lugar só, se dá para jogar e se dá para reparar.
    ///
    /// <para><b>Três coisas independentes mandam nesses botões</b>: o
    /// estado do servidor, que chega a cada vinte segundos; a verificação
    /// dos arquivos, que termina uma vez; e o jogo estar abrindo agora.
    /// Enquanto cada uma escrevia direto no botão, a última a rodar
    /// vencia: o relógio do servidor reabilitava o JOGAR no meio de uma
    /// verificação, e o fim de uma tentativa de abrir o jogo o reabilitava
    /// mesmo com arquivo faltando.</para>
    ///
    /// <para>O texto acompanha o estado. Um botão apagado sem explicação
    /// faz a pessoa clicar várias vezes achando que travou, e um botão
    /// apagado dizendo "JOGAR" é pior ainda: ele afirma que dá para
    /// jogar.</para>
    /// </summary>
    private void AtualizarBotoes()
    {
        // Abrindo o jogo: o texto é outro e nada mais importa.
        if (_ocupado)
        {
            BotaoJogar.IsEnabled = false;
            BotaoJogar.Content = Idioma.T("login.abrindo");
            BotaoReparar.IsEnabled = false;
            return;
        }

        // Verificando ou baixando: reparar de novo no meio faria duas
        // leituras dos mesmos arquivos ao mesmo tempo.
        BotaoReparar.IsEnabled = !_verificandoAgora && _manifesto is not null;

        var servidorDeixa = _estadoDoServidor == EstadoDoServidor.NoAr;

        BotaoJogar.IsEnabled = servidorDeixa && _clienteVerificado;
        BotaoJogar.Content = _estadoDoServidor switch
        {
            EstadoDoServidor.Fora       => Idioma.T("login.servidorFora"),
            EstadoDoServidor.Manutencao => Idioma.T("principal.emManutencao"),
            _ when !_clienteVerificado  => Idioma.T("cliente.aguarde"),
            _                           => Idioma.T("principal.jogar"),
        };
    }

    /// <summary>
    /// Reparar: a verificação completa, que calcula o hash de cada arquivo.
    ///
    /// Pega corrupção que o tamanho não pega, e por isso lê todos os bytes
    /// do disco. É lento de propósito, e é por isso que nunca roda sozinho.
    /// </summary>
    private async void Reparar_Click(object sender, RoutedEventArgs e)
    {
        EsconderRecado();
        await VerificarClienteAsync(completa: true);
    }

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
        // Cor e palavra saem da mesma decisão: em lugares separados,
        // acrescentar um estado novo deixaria um dos dois para trás.
        var (cor, texto) = estado switch
        {
            EstadoDoServidor.NoAr       => (Recurso("Acento"),     Idioma.T("servidor.noAr")),
            EstadoDoServidor.Manutencao => (Recurso("Atencao"),    Idioma.T("servidor.manutencao")),
            EstadoDoServidor.Fora       => (Recurso("Perigo"),     Idioma.T("servidor.fora")),
            _                           => (Recurso("TextoFraco"), Idioma.T("servidor.verificando")),
        };

        LuzStatus.Fill = cor;
        HaloStatus.Fill = cor;
        TextoStatus.Text = texto;

        // O texto acompanha a cor quando há o que comunicar, e fica
        // discreto quando o estado é o normal. Um "Servidor disponível" em
        // verde vibrante puxa o olho para uma informação que não pede
        // ação nenhuma.
        TextoStatus.Foreground = estado == EstadoDoServidor.NoAr
            ? Recurso("TextoFraco")
            : cor;

        // A contagem só aparece quando há alguém jogando.
        //
        // Zero é o normal num servidor pequeno, e não é notícia: mostrar
        // "ninguém jogando" gastava espaço permanente para dizer que não
        // há nada a dizer, e ainda anunciava o servidor vazio a cada vez
        // que alguém abria o launcher. Doze jogadores é notícia, e é
        // quando o número aparece.
        //
        // Em manutenção some também: "Manutenção · 3 jogando" faz parecer
        // que o número é a causa do fechamento.
        var mostrarContagem = jogadores is > 0 && estado == EstadoDoServidor.NoAr;

        PainelJogadores.Visibility = mostrarContagem
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (mostrarContagem)
            ContagemJogadores.Text = jogadores == 1
                ? Idioma.T("servidor.umJogando")
                : string.Format(Idioma.T("servidor.jogando"), jogadores);

        // Manutenção impede de jogar tanto quanto o servidor fora do ar.
        // A porta responde, então o jogo abriria, e é por isso que a trava
        // precisa existir: sem ela alguém entraria no meio de uma migração
        // de banco e perderia progresso. Quem aplica a regra é o
        // AtualizarBotoes, que também sabe da verificação em andamento.
        _estadoDoServidor = estado;
        AtualizarBotoes();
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
        AtualizarBotoes();

        var resultado = _jogo.Abrir(_sessao.Login, _sessao.Senha);
        if (!resultado.Deu)
        {
            _ocupado = false;
            AtualizarBotoes();
            Recado(resultado.Erro ?? Idioma.T("recado.naoAbriu"));
            return;
        }

        // O jogo pergunta se deve abrir mesmo havendo outra instância. Quem
        // hospeda o servidor tem quatro delas (os dedicados), então a
        // pergunta aparece sempre. Respondemos por baixo.
        if (_jogo.UltimoPid != 0)
            _ = DialogoDoJogo.ResponderQuandoAparecerAsync(_jogo.UltimoPid, TimeSpan.FromSeconds(45));

        PainelAbrindo.Visibility = Visibility.Visible;

        // Seis segundos antes de sair de cena.
        //
        // Não é espera decorativa: a caixa "Too many apps" do jogo aparece
        // por volta de 900 ms, e quem a responde é um laço de eventos que
        // vive neste processo. Fechar o launcher antes disso deixaria a
        // caixa na tela esperando um clique que ninguém vai dar.
        await Task.Delay(TimeSpan.FromSeconds(6));

        // O launcher sai. O trabalho dele acabou quando o jogo abriu, e
        // uma janela minimizada na barra de tarefas é só uma coisa a mais
        // para fechar depois de jogar. Quem quiser voltar abre de novo.
        // Fechar aqui encerra o launcher: o App só volta ao login quando
        // a janela pede troca de conta, e ela não pediu.
        _ocupado = false;
        Close();
    }

    // =====================================================================
    //  Conta e configurações
    // =====================================================================
    private void Perfil_Click(object sender, RoutedEventArgs e) => AbrirPerfil();

    private void Engrenagem_Click(object sender, RoutedEventArgs e) => AbrirConfiguracoes();

    /// <summary>
    /// Abre o perfil de quem entrou.
    ///
    /// <para>Antes este clique levava às configurações, e era o único
    /// caminho para ver o próprio saldo: para conferir quanto tinha, a
    /// pessoa passava por opções de idioma e limpeza de cache. Agora são
    /// duas portas: o nome leva ao perfil, a engrenagem às opções.</para>
    /// </summary>
    private void AbrirPerfil()
    {
        try
        {
            var janela = new PerfilWindow(_config, _sessao, _doServidor) { Owner = this };
            janela.ShowDialog();

            if (janela.QuerTrocarConta)
            {
                QuerTrocarConta = true;
                Close();
            }
        }
        catch (Exception ex)
        {
            Recado(string.Format(Idioma.T("recado.naoAbriPerfil"), ex.Message));
        }
    }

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
            Recado(string.Format(Idioma.T("recado.naoAbriConfig"), ex.Message));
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
