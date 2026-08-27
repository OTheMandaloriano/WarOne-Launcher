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

    public static string Atual { get; private set; } = Portugues;

    public static event Action? Mudou;

    public static void Definir(string codigo)
    {
        var novo = codigo?.ToLowerInvariant() switch
        {
            "en" or "en-us" => Ingles,
            _ => Portugues
        };

        if (novo == Atual) return;
        Atual = novo;
        Mudou?.Invoke();
    }

    public static string T(string chave)
    {
        var tabela = Atual == Ingles ? _en : _pt;
        return tabela.TryGetValue(chave, out var texto) ? texto : chave;
    }

    /// <summary>Nome do idioma para mostrar no seletor.</summary>
    public static string NomeDoIdioma(string codigo) =>
        codigo == Ingles ? "EN  English" : "PT  Português";

    private static readonly Dictionary<string, string> _pt = new()
    {
        // Abertura
        ["abertura.verificando"]   = "verificando os arquivos",
        ["abertura.conectando"]    = "conectando ao servidor",
        ["abertura.pronto"]        = "servidor no ar",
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
        ["login.permanecer"]       = "Permanecer conectado",
        ["login.entrar"]           = "ENTRAR",

        // Tela principal, depois de entrar
        ["principal.jogar"]        = "JOGAR",
        ["principal.conectado"]    = "conectado",
        ["principal.novidades"]    = "NOVIDADES",
        ["principal.novidadeTitulo"] = "Servidor no ar",
        ["principal.novidadeTexto"]  = "Avisos e notas de atualização aparecem aqui quando o servidor passar a publicá-los.",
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
        ["servidor.noAr"]          = "no ar",
        ["servidor.fora"]          = "fora do ar",
        ["servidor.verificando"]   = "verificando",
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
        ["config.opcoes"]          = "CONFIGURAÇÕES",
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
        ["perfil.administrador"]   = "Administrador do servidor",
        ["painel.umAviso"]         = "1 aviso publicado",
        ["painel.avisos"]          = "{0} avisos publicados",
        ["painel.noRanking"]       = "{0} jogadores no ranking",
        ["principal.repararFalta"] = "Reparar arquivos ainda não está pronto. Falta o servidor publicar a lista de arquivos do jogo, e sem ela não há como saber o que conferir.",
        ["perfil.progresso"]       = "{0}% do caminho para a patente {1}. Faltam {2:N0} de experiência.",
    };

    private static readonly Dictionary<string, string> _en = new()
    {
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
        ["login.permanecer"]       = "Stay signed in",
        ["login.entrar"]           = "SIGN IN",

        ["principal.jogar"]        = "PLAY",
        ["principal.conectado"]    = "signed in",
        ["principal.novidades"]    = "NEWS",
        ["principal.novidadeTitulo"] = "Server is up",
        ["principal.novidadeTexto"]  = "Announcements and patch notes will show up here once the server starts publishing them.",
        ["principal.clientePronto"]  = "Client ready",
        ["principal.clienteAusente"] = "Client not found",
        ["principal.abrindoTitulo"]  = "STARTING THE GAME",
        ["principal.abrindoDetalhe"] = "It takes about a minute the first time.",
        ["login.verificando"]      = "CHECKING...",
        ["login.abrindo"]          = "STARTING...",
        ["login.servidorFora"]     = "SERVER OFFLINE",
        ["login.mostrarSenha"]     = "Show password",
        ["login.ocultarSenha"]     = "Hide password",

        ["servidor.noAr"]          = "online",
        ["servidor.fora"]          = "offline",
        ["servidor.verificando"]   = "checking",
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
        ["config.opcoes"]          = "SETTINGS",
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
        ["perfil.administrador"]   = "Server administrator",
        ["painel.umAviso"]         = "1 notice published",
        ["painel.avisos"]          = "{0} notices published",
        ["painel.noRanking"]       = "{0} players ranked",
        ["principal.repararFalta"] = "Repairing files is not ready yet. The server still has to publish the game file list, and without it there is nothing to check against.",
        ["perfil.progresso"]       = "{0}% of the way to rank {1}. {2:N0} experience to go.",
    };
}
