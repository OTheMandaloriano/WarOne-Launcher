namespace WarOne.Nucleo;

/// <summary>
/// Textos da interface em português e inglês.
///
/// A abordagem é deliberadamente simples: um dicionário por idioma e uma
/// função de busca. O caminho "oficial" do WPF (arquivos .resx com
/// satélites por cultura) exige um assembly por idioma e complica o
/// arquivo único que distribuímos, e o ganho não aparece num launcher com
/// poucas dezenas de frases.
///
/// Chave ausente devolve a própria chave, para uma tradução esquecida
/// aparecer na tela em vez de virar espaço em branco.
/// </summary>
public static class Idioma
{
    public const string Portugues = "pt";
    public const string Ingles = "en";
    public const string Russo = "ru";

    public static string Atual { get; private set; } = Portugues;

    public static event Action? Mudou;

    public static void Definir(string codigo)
    {
        var novo = codigo?.ToLowerInvariant() switch
        {
            "en" or "en-us" => Ingles,
            "ru" or "ru-ru" => Russo,
            _ => Portugues
        };

        if (novo == Atual) return;
        Atual = novo;
        Mudou?.Invoke();
    }

    public static string T(string chave)
    {
        var tabela = Atual switch
        {
            Ingles => _en,
            Russo  => _ru,
            _      => _pt,
        };
        return tabela.TryGetValue(chave, out var texto) ? texto : chave;
    }

    /// <summary>Um idioma que o launcher oferece.</summary>
    public sealed record Disponivel(string Codigo, string Nome, string Sigla, string Bandeira);

    /// <summary>
    /// Os idiomas do seletor.
    ///
    /// <para>Vem de uma lista, e não de dois <c>if</c>, porque o seletor
    /// desenha o que estiver aqui. Acrescentar um idioma é acrescentar uma
    /// linha e um arquivo de bandeira, sem tocar em nenhuma tela.</para>
    ///
    /// <para>O nome de cada um está escrito <b>no próprio idioma</b>. Quem
    /// procura inglês numa interface em português procura "English", e não
    /// "Inglês": traduzir o nome do idioma esconde a opção justamente de
    /// quem precisa dela.</para>
    /// </summary>
    public static IReadOnlyList<Disponivel> Idiomas { get; } = new[]
    {
        new Disponivel(Portugues, "Português", "PT", "br.png"),
        new Disponivel(Ingles,    "English",   "EN", "us.png"),
        new Disponivel(Russo,     "Русский",   "RU", "ru.png"),
    };

    public static Disponivel Descrever(string codigo) =>
        Idiomas.FirstOrDefault(i => i.Codigo == codigo) ?? Idiomas[0];

    /// <summary>Nome do idioma para mostrar no seletor.</summary>
    public static string NomeDoIdioma(string codigo)
    {
        var i = Descrever(codigo);
        return $"{i.Sigla}  {i.Nome}";
    }

    /// <summary>
    /// O idioma que o sistema operacional usa, quando o launcher o
    /// oferece.
    ///
    /// <para>É o padrão de quem abre pela primeira vez. Uma pessoa que
    /// configurou o Windows em português não devia precisar procurar onde
    /// se troca o idioma para ler a primeira tela, e quem o configurou em
    /// outra língua não devia receber português porque o servidor é
    /// brasileiro.</para>
    ///
    /// <para>A escolha manual vence isto: assim que alguém escolhe, a
    /// escolha é gravada e passa a valer em toda abertura, mesmo que não
    /// bata com o sistema. Foi uma decisão, e decisão não se desfaz
    /// sozinha.</para>
    /// </summary>
    public static string DoSistema()
    {
        try
        {
            var duas = System.Globalization.CultureInfo
                .CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();

            return Idiomas.Any(i => i.Codigo == duas) ? duas : Ingles;
        }
        catch
        {
            return Portugues;
        }
    }

    private static readonly Dictionary<string, string> _pt = new()
    {
        // Abertura
        ["abertura.lendoConfig"]   = "lendo a configuração",
        ["abertura.jogoEncontrado"] = "arquivos do jogo encontrados",
        ["abertura.jogoNaoEncontrado"] = "jogo não encontrado nesta pasta",
        ["abertura.sincronizando"] = "sincronizando com o servidor",
        ["abertura.emManutencao"]  = "servidor em manutenção",
        ["abertura.rotuloErro"]    = "Erro {0}",
        ["abertura.recursos"]      = "preparando os recursos",
        ["abertura.recursosContando"] = "preparando os recursos {0}/{1}...",
        ["abertura.rotuloProgresso"]  = "LAUNCHER {0}%",
        ["abertura.verificando"]   = "verificando os arquivos",
        ["abertura.conectando"]    = "conectando ao servidor",
        ["abertura.pronto"]        = "servidor online",
        ["abertura.semResposta"]   = "servidor não respondeu",
        ["abertura.erroTitulo"]    = "Conexão indisponível",
        ["abertura.tentarDeNovo"]  = "TENTAR NOVAMENTE",
        ["abertura.continuar"]     = "CONTINUAR ASSIM MESMO",

        // Login
        ["login.chamada"]          = "ENTRAR NO {0}",
        ["login.subchamada"]       = "Informe seu login e senha para acessar o cliente.",
        ["login.usuario"]          = "LOGIN",
        ["login.senha"]            = "SENHA",
        ["login.lembrar"]          = "Lembrar de mim",
        ["login.processandoTitulo"] = "PROCESSANDO LOGIN",
        ["login.processandoDetalhe"] = "Validando suas credenciais com o servidor...",
        ["login.dicaUsuario"]      = "Digite seu login",
        ["login.dicaSenha"]        = "Digite sua senha",
        ["login.permanecer"]       = "Permanecer conectado",
        ["login.entrar"]           = "ENTRAR",

        // Tela principal, depois de entrar
        ["principal.jogar"]        = "JOGAR",
        ["principal.conectado"]    = "conectado",
        ["principal.clientePronto"]  = "Cliente pronto",
        ["principal.clienteAusente"] = "Cliente não encontrado",
        ["principal.abrindoTitulo"]  = "ABRINDO O JOGO",
        ["principal.abrindoDetalhe"] = "Leva cerca de um minuto na primeira vez.",
        ["login.verificando"]      = "VERIFICANDO...",
        ["login.abrindo"]          = "ABRINDO...",
        ["login.servidorFora"]     = "SERVIDOR OFFLINE",
        ["login.mostrarSenha"]     = "Mostrar a senha",
        ["login.ocultarSenha"]     = "Ocultar a senha",

        // Estado do servidor
        ["servidor.rotulo"]        = "STATUS",
        ["servidor.noAr"]          = "Servidor disponível",
        ["servidor.manutencao"]    = "Servidor em manutenção",
        ["principal.emManutencao"] = "EM MANUTENÇÃO",
        ["servidor.fora"]          = "Servidor indisponível",
        ["servidor.verificando"]   = "Verificando o servidor",
        ["servidor.ninguem"]       = "ninguém jogando",
        ["servidor.umJogando"]     = "1 jogando",
        ["servidor.jogando"]       = "{0} jogando",

        // Recados
        ["recado.digiteLogin"]     = "Digite o seu login.",
        ["recado.digiteSenha"]     = "Digite a sua senha.",
        ["recado.jaAberto"]        = "O jogo já está aberto nesta máquina.",
        ["recado.semPasta"]        = "Não encontrei a pasta do jogo. Abra as configurações e informe onde ela está.",
        ["recado.senhaErrada"]     = "Login ou senha incorretos.",
        ["recado.semResposta"]     = "O servidor não respondeu. Ele pode estar desligado.",
        ["recado.naoConferi"]      = "Não consegui conferir o login: {0}",
        ["recado.naoAbriu"]        = "Não consegui abrir o jogo.",

        // Confirmação
        ["confirmado.titulo"]      = "LOGIN CONFIRMADO",
        ["confirmado.detalhe"]     = "Conta validada. Abrindo o jogo...",

        // Configurações
        ["config.titulo"]          = "CONTA E CONFIGURAÇÕES",
        ["config.perfil"]          = "PERFIL",
        ["config.login"]           = "Login",
        ["config.perfilDepois"]    = "Nome e patente aparecem depois que você entra no jogo pela primeira vez",
        ["config.opcoes"]          = "LAUNCHER",
        ["config.idioma"]          = "Idioma do launcher",
        ["config.limparLogin"]     = "Limpar login salvo",
        ["config.limparLoginSub"]  = "Remove a conta lembrada deste computador",
        ["config.capturas"]        = "Capturas de tela",
        ["config.capturasSub"]     = "Abre a pasta de capturas do jogo",
        ["config.trocarConta"]     = "TROCAR CONTA",
        ["config.trocarContaSub"]  = "Sai da conta atual e volta para o login",
        ["config.arquivo"]         = "Arquivo de configuração",
        ["config.arquivoSub"]      = "Abre o launcher.config.json no bloco de notas",
        ["config.ajustes"]         = "Ajustes salvos do jogo",
        ["config.ajustesSub"]      = "Abre a pasta onde o jogo guarda ajustes e cache",
        ["config.ajustesLimpar"]   = "Limpar os ajustes salvos",
        ["config.ajustesVazioSub"] = "Não há nada salvo ainda",
        ["config.ajustesResumo"]   = "{0} arquivos, {1:N0} MB de ajustes, cache e preferências.",
        ["config.ajustesAntigos"]  = "{0} arquivos, {1:N0} MB, com coisas de {2} dias atrás. Limpar devolve o jogo ao estado de instalação.",
        ["config.ajustesConfirmar"] = "Isto move {0} arquivos ({1:N0} MB) para uma pasta ao lado, e o jogo recria o que precisar na próxima vez.\n\nVocê perde só preferências locais, como volume e resolução. Sua conta, seu perfil e seu progresso ficam no servidor e não são afetados.\n\nLimpar agora?",
        ["config.ajustesLimpos"]   = "Ajustes limpos. O jogo recria tudo na próxima abertura.",
        ["config.ajustesJaVazio"]  = "Não há ajustes salvos para limpar.",
        ["config.ajustesFalhou"]   = "Não consegui limpar. Feche o jogo e tente de novo.",
        ["config.ajustesNaoAchei"] = "Não encontrei a pasta de ajustes do jogo.",
        ["config.fechar"]          = "FECHAR",
        ["config.servidor"]        = "Servidor",
        ["config.versao"]          = "Versão do jogo",
        ["config.loginLimpo"]      = "Login salvo removido deste computador.",
        ["config.semCapturas"]     = "Não encontrei a pasta de capturas.",

        // Rodapé
        ["rodape.configuracoes"]   = "configurações",
        ["rodape.build"]           = "build {0}",
        // Perfil
        ["perfil.patenteNumero"]   = "Patente {0}",
        ["perfil.semPerfil"]       = "Personagem ainda não criado",
        ["perfil.conectado"]       = "conectado",
        ["noticias.todas"]         = "TODAS",
        ["noticias.nenhuma"]       = "Nenhum aviso publicado.",
        ["noticias.nadaEncontrado"] = "Nenhum aviso corresponde à busca.",
        ["noticias.buscar"]        = "Buscar nos avisos",
        ["ranking.jogadores"]      = "RANKING DE JOGADORES",
        ["ranking.clas"]           = "RANKING DE CLÃS",
        ["ranking.buscarJogador"]  = "Buscar jogador",
        ["ranking.buscarCla"]      = "Buscar clã",
        ["ranking.semJogadores"]   = "Ninguém no ranking ainda. Ele se forma conforme as pessoas jogam.",
        ["ranking.semClas"]        = "Nenhum clã formado ainda.",
        ["ranking.nadaEncontrado"] = "Nada corresponde à busca.",
        ["perfil.saldo"]           = "SALDO",
        ["perfil.conta"]           = "CONTA",
        ["perfil.login"]           = "Login",
        ["perfil.experiencia"]     = "Experiência",
        ["perfil.cla"]             = "Clã",
        ["perfil.servidor"]        = "Servidor",
        ["perfil.proximaPatente"]  = "PRÓXIMA PATENTE",
        ["perfil.gp"]              = "GP",
        ["perfil.cash"]            = "Warcash",
        ["perfil.coroa"]           = "Coroas",
        ["perfil.trocarConta"]     = "TROCAR CONTA",
        ["perfil.fechar"]          = "FECHAR",
        ["perfil.semPatente"]      = "sem patente ainda",
        ["perfil.semCla"]          = "sem clã",
        ["perfil.semApi"]          = "O servidor não está publicando os dados do perfil. O launcher funciona igual, só não consegue mostrá-los.",
        ["perfil.aindaNaoJogou"]   = "Sua conta existe, mas o personagem ainda não. Ele nasce na primeira vez que você entra no jogo.",
        ["perfil.faltam"]          = "Faltam {0:N0} de experiência.",
        ["perfil.faltamPara"]      = "Faltam {0:N0} de experiência para {1}.",
        ["config.sobre"]           = "SOBRE",
        ["config.buildJogo"]       = "Build do jogo",
        ["config.versaoLauncher"]  = "Versão do launcher",
        ["config.jogo"]            = "JOGO",
        ["config.conta"]           = "CONTA",
        ["config.idiomaSub"]       = "Começa no idioma do Windows até você escolher.",
        ["config.telaCheia"]       = "Tela cheia sem borda",
        ["config.telaCheiaSub"]    = "Usa a tela inteira sem moldura do Windows. Desligado, o jogo abre em janela.",
        ["config.telaCheiaLigada"] = "O jogo vai abrir em tela cheia sem borda a partir da próxima vez.",
        ["config.telaCheiaDesligada"] = "O jogo vai abrir em janela a partir da próxima vez.",
        ["config.dicaEsc"]         = "ESC fecha esta tela.",
        ["configuracoes.titulo"]   = "CONFIGURAÇÕES",
        ["perfil.administrador"]   = "Administrador do servidor",
        ["principal.linkFalhou"]   = "Não consegui abrir o endereço. Confira o link nas configurações do servidor.",

        // Banners padrão, para quando o servidor não publica notícia
        // nenhuma. Descrevem o estado real do launcher: não são notícia
        // inventada, são o que já está na tela dito de outro jeito.
        ["banner.servidorRotulo"]  = "servidor",
        ["banner.servidorTexto"]   = "Você está conectado. Entre para jogar com quem está no ar agora.",
        ["banner.clienteRotulo"]   = "cliente",
        ["banner.clienteTitulo"]   = "Arquivos conferidos",
        ["banner.clienteTexto"]    = "O launcher confere os arquivos do jogo a cada abertura.",
        ["banner.contaRotulo"]     = "conta",
        ["banner.contaTexto"]      = "Sua patente, saldo e progresso aparecem na barra de cima.",

        // Verificação dos arquivos
        ["cliente.procurandoManifesto"] = "Procurando atualizações",
        ["cliente.verificando"]    = "Verificando os arquivos",
        ["cliente.verificandoCompleta"] = "Verificação completa",
        ["cliente.contando"]       = "Verificando o cliente {0}/{1}",
        ["cliente.contandoCompleta"] = "Verificação completa {0}/{1}",
        ["cliente.baixandoContando"] = "Baixando arquivos {0}/{1}",
        ["cliente.atualizado"]     = "Cliente atualizado",
        ["cliente.conferidos"]     = "{0} arquivos conferidos. Nenhuma atualização encontrada.",
        ["cliente.faltam"]         = "{0} arquivos para atualizar",
        ["cliente.baixando"]       = "Baixando {0:N1} MB",
        ["cliente.baixados"]       = "{0} arquivos atualizados.",
        ["cliente.aindaFaltam"]    = "{0} arquivos ainda divergem",
        ["cliente.tenteReparar"]   = "Use REPARAR para uma verificação completa.",
        ["cliente.conferindoDeNovo"] = "Conferindo o que foi baixado",
        ["cliente.semManifesto"]   = "O servidor não publica a lista de arquivos. Nada a verificar.",
        ["cliente.semOndeBaixar"]  = "O manifesto não diz de onde baixar. Fale com quem administra o servidor.",
        ["cliente.semJogo"]        = "Jogo não encontrado",
        ["cliente.falhouVerificar"] = "Não consegui verificar",
        ["cliente.falhouBaixar"]   = "Não consegui baixar",
        ["cliente.aguarde"]        = "AGUARDE",
        ["perfil.progresso"]       = "{0}% do caminho para a patente {1}. Faltam {2:N0} de experiência.",
        ["config.github"]             = "Código-fonte no GitHub",
        ["config.feitoPor"]           = "Desenvolvido por",
        ["config.semVinculo"]         = "Projeto pessoal, sem vínculo com a Crytek ou a Level Up.",
        ["login.acessoCliente"]       = "ACESSO DO CLIENTE",
        ["noticias.destaque"]         = "DESTAQUE",
        ["aba.inicio"]                = "INÍCIO",
        ["aba.noticias"]              = "NOTÍCIAS",
        ["aba.ranking"]               = "RANKING",
        ["principal.reparar"]         = "REPARAR",
        ["recado.naoAbriPerfil"]      = "Não consegui abrir o perfil: {0}",
        ["recado.naoAbriConfig"]      = "Não consegui abrir as configurações: {0}",
    };

    private static readonly Dictionary<string, string> _en = new()
    {
        ["abertura.lendoConfig"]   = "reading settings",
        ["abertura.jogoEncontrado"] = "game files found",
        ["abertura.jogoNaoEncontrado"] = "game not found in this folder",
        ["abertura.sincronizando"] = "syncing with the server",
        ["abertura.emManutencao"]  = "server under maintenance",
        ["abertura.rotuloErro"]    = "Error {0}",
        ["abertura.recursos"]      = "preparing resources",
        ["abertura.recursosContando"] = "preparing resources {0}/{1}...",
        ["abertura.rotuloProgresso"]  = "LAUNCHER {0}%",
        ["abertura.verificando"]   = "checking files",
        ["abertura.conectando"]    = "connecting to server",
        ["abertura.pronto"]        = "server is up",
        ["abertura.semResposta"]   = "server did not respond",
        ["abertura.erroTitulo"]    = "Connection unavailable",
        ["abertura.tentarDeNovo"]  = "TRY AGAIN",
        ["abertura.continuar"]     = "CONTINUE ANYWAY",

        ["login.chamada"]          = "SIGN IN TO {0}",
        ["login.subchamada"]       = "Enter your login and password to access the client.",
        ["login.usuario"]          = "LOGIN",
        ["login.senha"]            = "PASSWORD",
        ["login.lembrar"]          = "Remember me",
        ["login.processandoTitulo"] = "SIGNING IN",
        ["login.processandoDetalhe"] = "Validating your credentials with the server...",
        ["login.dicaUsuario"]      = "Enter your login",
        ["login.dicaSenha"]        = "Enter your password",
        ["login.permanecer"]       = "Stay signed in",
        ["login.entrar"]           = "SIGN IN",

        ["principal.jogar"]        = "PLAY",
        ["principal.conectado"]    = "signed in",
        ["principal.clientePronto"]  = "Client ready",
        ["principal.clienteAusente"] = "Client not found",
        ["principal.abrindoTitulo"]  = "STARTING THE GAME",
        ["principal.abrindoDetalhe"] = "It takes about a minute the first time.",
        ["login.verificando"]      = "CHECKING...",
        ["login.abrindo"]          = "STARTING...",
        ["login.servidorFora"]     = "SERVER OFFLINE",
        ["login.mostrarSenha"]     = "Show password",
        ["login.ocultarSenha"]     = "Hide password",

        ["servidor.rotulo"]        = "STATUS",
        ["servidor.noAr"]          = "Server available",
        ["servidor.manutencao"]    = "Server under maintenance",
        ["principal.emManutencao"] = "UNDER MAINTENANCE",
        ["servidor.fora"]          = "Server unavailable",
        ["servidor.verificando"]   = "Checking the server",
        ["servidor.ninguem"]       = "nobody playing",
        ["servidor.umJogando"]     = "1 playing",
        ["servidor.jogando"]       = "{0} playing",

        ["recado.digiteLogin"]     = "Enter your login.",
        ["recado.digiteSenha"]     = "Enter your password.",
        ["recado.jaAberto"]        = "The game is already running on this machine.",
        ["recado.semPasta"]        = "Game folder not found. Open settings and point to it.",
        ["recado.senhaErrada"]     = "Wrong login or password.",
        ["recado.semResposta"]     = "The server did not respond. It may be offline.",
        ["recado.naoConferi"]      = "Could not verify the login: {0}",
        ["recado.naoAbriu"]        = "Could not start the game.",

        ["confirmado.titulo"]      = "LOGIN CONFIRMED",
        ["confirmado.detalhe"]     = "Account verified. Starting the game...",

        ["config.titulo"]          = "ACCOUNT AND SETTINGS",
        ["config.perfil"]          = "PROFILE",
        ["config.login"]           = "Login",
        ["config.perfilDepois"]    = "Name and rank appear after you enter the game for the first time",
        ["config.opcoes"]          = "LAUNCHER",
        ["config.idioma"]          = "Launcher language",
        ["config.limparLogin"]     = "Clear saved login",
        ["config.limparLoginSub"]  = "Removes the remembered account from this computer",
        ["config.capturas"]        = "Screenshots",
        ["config.capturasSub"]     = "Opens the game screenshots folder",
        ["config.trocarConta"]     = "SWITCH ACCOUNT",
        ["config.trocarContaSub"]  = "Signs out and returns to the login screen",
        ["config.arquivo"]         = "Configuration file",
        ["config.arquivoSub"]      = "Opens launcher.config.json in Notepad",
        ["config.ajustes"]         = "Saved game settings",
        ["config.ajustesSub"]      = "Opens the folder where the game keeps settings and cache",
        ["config.ajustesLimpar"]   = "Clear saved settings",
        ["config.ajustesVazioSub"] = "Nothing saved yet",
        ["config.ajustesResumo"]   = "{0} files, {1:N0} MB of settings, cache and preferences.",
        ["config.ajustesAntigos"]  = "{0} files, {1:N0} MB, with items from {2} days ago. Clearing returns the game to a fresh state.",
        ["config.ajustesConfirmar"] = "This moves {0} files ({1:N0} MB) to a folder next to it, and the game recreates what it needs next time.\n\nYou only lose local preferences such as volume and resolution. Your account, profile and progress live on the server and are not affected.\n\nClear now?",
        ["config.ajustesLimpos"]   = "Settings cleared. The game recreates them next time it opens.",
        ["config.ajustesJaVazio"]  = "There are no saved settings to clear.",
        ["config.ajustesFalhou"]   = "Could not clear. Close the game and try again.",
        ["config.ajustesNaoAchei"] = "Could not find the game settings folder.",
        ["config.fechar"]          = "CLOSE",
        ["config.servidor"]        = "Server",
        ["config.versao"]          = "Game version",
        ["config.loginLimpo"]      = "Saved login removed from this computer.",
        ["config.semCapturas"]     = "Screenshots folder not found.",

        ["rodape.configuracoes"]   = "settings",
        ["rodape.build"]           = "build {0}",
        ["perfil.patenteNumero"]   = "Rank {0}",
        ["perfil.semPerfil"]       = "Character not created yet",
        ["perfil.conectado"]       = "signed in",
        ["noticias.todas"]         = "ALL",
        ["noticias.nenhuma"]       = "No notices published.",
        ["noticias.nadaEncontrado"] = "No notice matches your search.",
        ["noticias.buscar"]        = "Search notices",
        ["ranking.jogadores"]      = "PLAYER RANKING",
        ["ranking.clas"]           = "CLAN RANKING",
        ["ranking.buscarJogador"]  = "Search player",
        ["ranking.buscarCla"]      = "Search clan",
        ["ranking.semJogadores"]   = "Nobody ranked yet. The ranking builds up as people play.",
        ["ranking.semClas"]        = "No clans formed yet.",
        ["ranking.nadaEncontrado"] = "Nothing matches your search.",
        ["perfil.saldo"]           = "BALANCE",
        ["perfil.conta"]           = "ACCOUNT",
        ["perfil.login"]           = "Login",
        ["perfil.experiencia"]     = "Experience",
        ["perfil.cla"]             = "Clan",
        ["perfil.servidor"]        = "Server",
        ["perfil.proximaPatente"]  = "NEXT RANK",
        ["perfil.gp"]              = "GP",
        ["perfil.cash"]            = "Warcash",
        ["perfil.coroa"]           = "Crowns",
        ["perfil.trocarConta"]     = "SWITCH ACCOUNT",
        ["perfil.fechar"]          = "CLOSE",
        ["perfil.semPatente"]      = "no rank yet",
        ["perfil.semCla"]          = "no clan",
        ["perfil.semApi"]          = "The server is not publishing profile data. The launcher works the same, it just cannot show them.",
        ["perfil.aindaNaoJogou"]   = "Your account exists, but the character does not yet. It is created the first time you enter the game.",
        ["perfil.faltam"]          = "{0:N0} experience to go.",
        ["perfil.faltamPara"]      = "{0:N0} experience to go until {1}.",
        ["config.sobre"]           = "ABOUT",
        ["config.buildJogo"]       = "Game build",
        ["config.versaoLauncher"]  = "Launcher version",
        ["config.jogo"]            = "GAME",
        ["config.conta"]           = "ACCOUNT",
        ["config.idiomaSub"]       = "Starts in your Windows language until you pick one.",
        ["config.telaCheia"]       = "Borderless fullscreen",
        ["config.telaCheiaSub"]    = "Uses the whole screen with no Windows frame. Off, the game opens windowed.",
        ["config.telaCheiaLigada"] = "The game will open borderless fullscreen from next time.",
        ["config.telaCheiaDesligada"] = "The game will open windowed from next time.",
        ["config.dicaEsc"]         = "ESC closes this screen.",
        ["configuracoes.titulo"]   = "SETTINGS",
        ["perfil.administrador"]   = "Server administrator",
        ["principal.linkFalhou"]   = "Could not open the address. Check the link in the server settings.",

        // Default banners, for when the server publishes no news at all.
        ["banner.servidorRotulo"]  = "server",
        ["banner.servidorTexto"]   = "You are connected. Jump in and play with whoever is online now.",
        ["banner.clienteRotulo"]   = "client",
        ["banner.clienteTitulo"]   = "Files checked",
        ["banner.clienteTexto"]    = "The launcher checks the game files every time it opens.",
        ["banner.contaRotulo"]     = "account",
        ["banner.contaTexto"]      = "Your rank, balance and progress show in the top bar.",

        // File verification
        ["cliente.procurandoManifesto"] = "Looking for updates",
        ["cliente.verificando"]    = "Checking files",
        ["cliente.verificandoCompleta"] = "Full check",
        ["cliente.contando"]       = "Checking client {0}/{1}",
        ["cliente.contandoCompleta"] = "Full check {0}/{1}",
        ["cliente.baixandoContando"] = "Downloading files {0}/{1}",
        ["cliente.atualizado"]     = "Client up to date",
        ["cliente.conferidos"]     = "{0} files checked. No updates found.",
        ["cliente.faltam"]         = "{0} files to update",
        ["cliente.baixando"]       = "Downloading {0:N1} MB",
        ["cliente.baixados"]       = "{0} files updated.",
        ["cliente.aindaFaltam"]    = "{0} files still differ",
        ["cliente.tenteReparar"]   = "Use REPAIR for a full check.",
        ["cliente.conferindoDeNovo"] = "Checking what was downloaded",
        ["cliente.semManifesto"]   = "The server publishes no file list. Nothing to check.",
        ["cliente.semOndeBaixar"]  = "The manifest does not say where to download from. Ask the server admin.",
        ["cliente.semJogo"]        = "Game not found",
        ["cliente.falhouVerificar"] = "Could not verify",
        ["cliente.falhouBaixar"]   = "Could not download",
        ["cliente.aguarde"]        = "PLEASE WAIT",
        ["perfil.progresso"]       = "{0}% of the way to rank {1}. {2:N0} experience to go.",
        ["config.github"]             = "Source code on GitHub",
        ["config.feitoPor"]           = "Developed by",
        ["config.semVinculo"]         = "Personal project, not affiliated with Crytek or Level Up.",
        ["login.acessoCliente"]       = "CLIENT ACCESS",
        ["noticias.destaque"]         = "FEATURED",
        ["aba.inicio"]                = "HOME",
        ["aba.noticias"]              = "NEWS",
        ["aba.ranking"]               = "RANKING",
        ["principal.reparar"]         = "REPAIR",
        ["recado.naoAbriPerfil"]      = "Could not open the profile: {0}",
        ["recado.naoAbriConfig"]      = "Could not open settings: {0}",
    };

    /// <summary>
    /// Russo.
    ///
    /// <para>O Warface nasceu na Rússia e a comunidade de servidores
    /// próprios do jogo é majoritariamente russa: quem procura por
    /// emulador acha documentação e ferramentas nessa língua antes de
    /// achar em qualquer outra. Um launcher que só fala português e inglês
    /// deixa de fora justamente quem mais entende do assunto.</para>
    /// </summary>
    private static readonly Dictionary<string, string> _ru = new()
    {
        ["abertura.lendoConfig"]         = "чтение настроек",
        ["abertura.jogoEncontrado"]      = "файлы игры найдены",
        ["abertura.jogoNaoEncontrado"]   = "игра не найдена в этой папке",
        ["abertura.sincronizando"]       = "синхронизация с сервером",
        ["abertura.emManutencao"]        = "сервер на техобслуживании",
        ["abertura.rotuloErro"]          = "Ошибка {0}",
        ["abertura.recursos"]            = "подготовка ресурсов",
        ["abertura.recursosContando"]    = "подготовка ресурсов {0}/{1}...",
        ["abertura.rotuloProgresso"]     = "ЛАУНЧЕР {0}%",
        ["abertura.verificando"]         = "проверка файлов",
        ["abertura.conectando"]          = "подключение к серверу",
        ["abertura.pronto"]              = "сервер доступен",
        ["abertura.semResposta"]         = "сервер не ответил",
        ["abertura.erroTitulo"]          = "Нет соединения",
        ["abertura.tentarDeNovo"]        = "ПОВТОРИТЬ",
        ["abertura.continuar"]           = "ПРОДОЛЖИТЬ ВСЁ РАВНО",
        ["login.chamada"]                = "ВХОД В {0}",
        ["login.subchamada"]             = "Введите логин и пароль для доступа к клиенту.",
        ["login.usuario"]                = "ЛОГИН",
        ["login.senha"]                  = "ПАРОЛЬ",
        ["login.lembrar"]                = "Запомнить меня",
        ["login.processandoTitulo"]      = "ВХОД В СИСТЕМУ",
        ["login.processandoDetalhe"]     = "Проверка данных на сервере...",
        ["login.dicaUsuario"]            = "Введите логин",
        ["login.dicaSenha"]              = "Введите пароль",
        ["login.permanecer"]             = "Оставаться в системе",
        ["login.entrar"]                 = "ВОЙТИ",
        ["principal.jogar"]              = "ИГРАТЬ",
        ["principal.conectado"]          = "вы вошли",
        ["principal.clientePronto"]      = "Клиент готов",
        ["principal.clienteAusente"]     = "Клиент не найден",
        ["principal.abrindoTitulo"]      = "ЗАПУСК ИГРЫ",
        ["principal.abrindoDetalhe"]     = "В первый раз это занимает около минуты.",
        ["login.verificando"]            = "ПРОВЕРКА...",
        ["login.abrindo"]                = "ЗАПУСК...",
        ["login.servidorFora"]           = "СЕРВЕР НЕДОСТУПЕН",
        ["login.mostrarSenha"]           = "Показать пароль",
        ["login.ocultarSenha"]           = "Скрыть пароль",
        ["servidor.rotulo"]              = "СТАТУС",
        ["servidor.noAr"]                = "Сервер доступен",
        ["servidor.manutencao"]          = "Сервер на техобслуживании",
        ["principal.emManutencao"]       = "ТЕХОБСЛУЖИВАНИЕ",
        ["servidor.fora"]                = "Сервер недоступен",
        ["servidor.verificando"]         = "Проверка сервера",
        ["servidor.ninguem"]             = "никто не играет",
        ["servidor.umJogando"]           = "1 в игре",
        ["servidor.jogando"]             = "{0} в игре",
        ["recado.digiteLogin"]           = "Введите логин.",
        ["recado.digiteSenha"]           = "Введите пароль.",
        ["recado.jaAberto"]              = "Игра уже запущена на этом компьютере.",
        ["recado.semPasta"]              = "Папка с игрой не найдена. Откройте настройки и укажите её.",
        ["recado.senhaErrada"]           = "Неверный логин или пароль.",
        ["recado.semResposta"]           = "Сервер не ответил. Возможно, он выключен.",
        ["recado.naoConferi"]            = "Не удалось проверить логин: {0}",
        ["recado.naoAbriu"]              = "Не удалось запустить игру.",
        ["confirmado.titulo"]            = "ВХОД ВЫПОЛНЕН",
        ["confirmado.detalhe"]           = "Аккаунт подтверждён. Запуск игры...",
        ["config.titulo"]                = "АККАУНТ И НАСТРОЙКИ",
        ["config.perfil"]                = "ПРОФИЛЬ",
        ["config.login"]                 = "Логин",
        ["config.perfilDepois"]          = "Имя и звание появятся после первого входа в игру",
        ["config.opcoes"]                = "ЛАУНЧЕР",
        ["config.idioma"]                = "Язык лаунчера",
        ["config.limparLogin"]           = "Очистить сохранённый логин",
        ["config.limparLoginSub"]        = "Удаляет запомненный аккаунт с этого компьютера",
        ["config.capturas"]              = "Скриншоты",
        ["config.capturasSub"]           = "Открывает папку со скриншотами игры",
        ["config.trocarConta"]           = "СМЕНИТЬ АККАУНТ",
        ["config.trocarContaSub"]        = "Выход из аккаунта и возврат к экрану входа",
        ["config.arquivo"]               = "Файл настроек",
        ["config.arquivoSub"]            = "Открывает launcher.config.json в Блокноте",
        ["config.ajustes"]               = "Сохранённые настройки игры",
        ["config.ajustesSub"]            = "Открывает папку, где игра хранит настройки и кэш",
        ["config.ajustesLimpar"]         = "Очистить сохранённые настройки",
        ["config.ajustesVazioSub"]       = "Пока ничего не сохранено",
        ["config.ajustesResumo"]         = "{0} файлов, {1:N0} МБ настроек, кэша и предпочтений.",
        ["config.ajustesAntigos"]        = "{0} файлов, {1:N0} МБ, включая данные {2}-дневной давности. Очистка вернёт игру к исходному состоянию.",
        ["config.ajustesConfirmar"]      = "Это переместит {0} файлов ({1:N0} МБ) в соседнюю папку, и игра создаст всё необходимое при следующем запуске.\n\nВы потеряете только локальные предпочтения: громкость, разрешение и подобное. Аккаунт, профиль и прогресс хранятся на сервере и не пострадают.\n\nОчистить сейчас?",
        ["config.ajustesLimpos"]         = "Настройки очищены. Игра создаст их заново при следующем запуске.",
        ["config.ajustesJaVazio"]        = "Нет сохранённых настроек для очистки.",
        ["config.ajustesFalhou"]         = "Не удалось очистить. Закройте игру и попробуйте снова.",
        ["config.ajustesNaoAchei"]       = "Не удалось найти папку с настройками игры.",
        ["config.fechar"]                = "ЗАКРЫТЬ",
        ["config.servidor"]              = "Сервер",
        ["config.versao"]                = "Версия игры",
        ["config.loginLimpo"]            = "Сохранённый логин удалён с этого компьютера.",
        ["config.semCapturas"]           = "Папка со скриншотами не найдена.",
        ["rodape.configuracoes"]         = "настройки",
        ["rodape.build"]                 = "сборка {0}",
        ["perfil.patenteNumero"]         = "Звание {0}",
        ["perfil.semPerfil"]             = "Персонаж ещё не создан",
        ["perfil.conectado"]             = "вы вошли",
        ["noticias.todas"]               = "ВСЕ",
        ["noticias.nenhuma"]             = "Объявлений пока нет.",
        ["noticias.nadaEncontrado"]      = "Ничего не найдено по запросу.",
        ["noticias.buscar"]              = "Поиск по объявлениям",
        ["ranking.jogadores"]            = "РЕЙТИНГ ИГРОКОВ",
        ["ranking.clas"]                 = "РЕЙТИНГ КЛАНОВ",
        ["ranking.buscarJogador"]        = "Поиск игрока",
        ["ranking.buscarCla"]            = "Поиск клана",
        ["ranking.semJogadores"]         = "В рейтинге пока никого нет. Он заполняется по мере игры.",
        ["ranking.semClas"]              = "Кланов пока нет.",
        ["ranking.nadaEncontrado"]       = "Ничего не найдено по запросу.",
        ["perfil.saldo"]                 = "БАЛАНС",
        ["perfil.conta"]                 = "АККАУНТ",
        ["perfil.login"]                 = "Логин",
        ["perfil.experiencia"]           = "Опыт",
        ["perfil.cla"]                   = "Клан",
        ["perfil.servidor"]              = "Сервер",
        ["perfil.proximaPatente"]        = "СЛЕДУЮЩЕЕ ЗВАНИЕ",
        ["perfil.gp"]                    = "GP",
        ["perfil.cash"]                  = "Warcash",
        ["perfil.coroa"]                 = "Короны",
        ["perfil.trocarConta"]           = "СМЕНИТЬ АККАУНТ",
        ["perfil.fechar"]                = "ЗАКРЫТЬ",
        ["perfil.semPatente"]            = "звания пока нет",
        ["perfil.semCla"]                = "без клана",
        ["perfil.semApi"]                = "Сервер не публикует данные профиля. Лаунчер работает как обычно, просто не может их показать.",
        ["perfil.aindaNaoJogou"]         = "Аккаунт существует, а персонаж ещё нет. Он создаётся при первом входе в игру.",
        ["perfil.faltam"]                = "Осталось {0:N0} опыта.",
        ["perfil.faltamPara"]            = "Осталось {0:N0} опыта до звания {1}.",
        ["config.sobre"]                 = "О ПРОГРАММЕ",
        ["config.buildJogo"]             = "Сборка игры",
        ["config.versaoLauncher"]        = "Версия лаунчера",
        ["config.jogo"]                  = "ИГРА",
        ["config.conta"]                 = "АККАУНТ",
        ["config.idiomaSub"]             = "Сначала используется язык Windows, пока вы не выберете свой.",
        ["config.telaCheia"]             = "Полный экран без рамки",
        ["config.telaCheiaSub"]          = "Использует весь экран без рамки Windows. Если выключено, игра запускается в окне.",
        ["config.telaCheiaLigada"]       = "Со следующего запуска игра откроется в полноэкранном режиме без рамки.",
        ["config.telaCheiaDesligada"]    = "Со следующего запуска игра откроется в окне.",
        ["config.dicaEsc"]               = "ESC закрывает этот экран.",
        ["configuracoes.titulo"]         = "НАСТРОЙКИ",
        ["perfil.administrador"]         = "Администратор сервера",
        ["principal.linkFalhou"]         = "Не удалось открыть адрес. Проверьте ссылку в настройках сервера.",
        ["banner.servidorRotulo"]        = "сервер",
        ["banner.servidorTexto"]         = "Вы подключены. Заходите и играйте с теми, кто сейчас в сети.",
        ["banner.clienteRotulo"]         = "клиент",
        ["banner.clienteTitulo"]         = "Файлы проверены",
        ["banner.clienteTexto"]          = "Лаунчер проверяет файлы игры при каждом запуске.",
        ["banner.contaRotulo"]           = "аккаунт",
        ["banner.contaTexto"]            = "Звание, баланс и прогресс показаны в верхней панели.",
        ["cliente.procurandoManifesto"]  = "Поиск обновлений",
        ["cliente.verificando"]          = "Проверка файлов",
        ["cliente.verificandoCompleta"]  = "Полная проверка",
        ["cliente.contando"]             = "Проверка клиента {0}/{1}",
        ["cliente.contandoCompleta"]     = "Полная проверка {0}/{1}",
        ["cliente.baixandoContando"]     = "Загрузка файлов {0}/{1}",
        ["cliente.atualizado"]           = "Клиент обновлён",
        ["cliente.conferidos"]           = "Проверено файлов: {0}. Обновлений не найдено.",
        ["cliente.faltam"]               = "Файлов к обновлению: {0}",
        ["cliente.baixando"]             = "Загрузка {0:N1} МБ",
        ["cliente.baixados"]             = "Обновлено файлов: {0}.",
        ["cliente.aindaFaltam"]          = "Файлов всё ещё не совпадает: {0}",
        ["cliente.tenteReparar"]         = "Нажмите ВОССТАНОВИТЬ для полной проверки.",
        ["cliente.conferindoDeNovo"]     = "Проверка загруженного",
        ["cliente.semManifesto"]         = "Сервер не публикует список файлов. Проверять нечего.",
        ["cliente.semOndeBaixar"]        = "В манифесте не указан адрес загрузки. Обратитесь к администратору сервера.",
        ["cliente.semJogo"]              = "Игра не найдена",
        ["cliente.falhouVerificar"]      = "Не удалось проверить",
        ["cliente.falhouBaixar"]         = "Не удалось загрузить",
        ["cliente.aguarde"]              = "ПОДОЖДИТЕ",
        ["perfil.progresso"]             = "{0}% пути до звания {1}. Осталось {2:N0} опыта.",
        ["config.github"]             = "Исходный код на GitHub",
        ["config.feitoPor"]           = "Разработано",
        ["config.semVinculo"]         = "Личный проект, не связан с Crytek или Level Up.",
        ["login.acessoCliente"]       = "ДОСТУП К КЛИЕНТУ",
        ["noticias.destaque"]         = "ВАЖНОЕ",
        ["aba.inicio"]                = "ГЛАВНАЯ",
        ["aba.noticias"]              = "НОВОСТИ",
        ["aba.ranking"]               = "РЕЙТИНГ",
        ["principal.reparar"]         = "ВОССТАНОВИТЬ",
        ["recado.naoAbriPerfil"]      = "Не удалось открыть профиль: {0}",
        ["recado.naoAbriConfig"]      = "Не удалось открыть настройки: {0}",
    };

}
