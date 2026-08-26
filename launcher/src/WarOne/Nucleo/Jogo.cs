using System.Diagnostics;
using System.IO;

namespace WarOne.Nucleo;

public sealed record ResultadoDeAbertura(bool Deu, string? Erro);

/// <summary>
/// Abre o jogo com os parâmetros do servidor privado.
///
/// A linha de comando é a mesma que o CONECTAR.vbs monta, e cada
/// argumento tem um motivo:
///
///   -devmode                     libera o modo que aceita servidor externo
///   -uid  &lt;login&gt;                identidade do jogador no servidor
///   -token &lt;versão&gt;~&lt;senha&gt;      versão e senha, separadas por til
///   +online_server &lt;endereço&gt;    para onde conectar
///   +online_server_port 5222     a porta de login
///   +online_use_tls 1            a conexão é cifrada
///   +online_check_certificate 0  o certificado do servidor é próprio,
///                                então não passa na verificação normal
///   +online_use_protect 0        desliga o anticheat, que dependia de
///                                serviços da Level Up que não existem mais
/// </summary>
public sealed class Jogo(Configuracao config)
{
    private int _pidDoJogo;

    /// <summary>PID do jogo que este launcher abriu, ou 0.</summary>
    public int UltimoPid => _pidDoJogo;

    public ResultadoDeAbertura Abrir(string login, string senha)
    {
        var pasta = config.DescobrirPastaDoJogo();
        if (pasta is null)
            return new ResultadoDeAbertura(false,
                "Não encontrei o jogo. Confira a pasta nas configurações.");

        var bin = Path.Combine(pasta, "Bin32Release");
        var exe = Path.Combine(bin, "Game.exe");
        if (!File.Exists(exe))
            return new ResultadoDeAbertura(false, $"Game.exe não está em {bin}");

        // A senha não pode conter til: o jogo usa esse caractere para
        // separar a versão da senha dentro do mesmo argumento.
        if (senha.Contains('~'))
            return new ResultadoDeAbertura(false, "A senha não pode conter o caractere ~");

        var partes = new List<string>
        {
            "-devmode",
            "-uid", login,
            "-token", $"{config.VersaoDoJogo}~{senha}",
            "+online_server", config.Endereco,
            "+online_server_port", config.Porta.ToString(),
            "+online_check_certificate", "0",
            "+online_use_tls", "1",
            "+online_use_protect", "0"
        };

        // O modo janela derruba o jogo ao abrir nesta build, e com
        // frequência: medido em 5 de 7 aberturas, contra 0 de 7 em tela
        // cheia. O motivo está em Configuracao.AbrirEmTelaCheia.
        if (config.AbrirEmTelaCheia)
        {
            partes.Add("+r_Fullscreen");
            partes.Add("1");
        }

        var argumentos = string.Join(' ', partes);

        try
        {
            var processo = Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = argumentos,
                WorkingDirectory = bin,
                UseShellExecute = false
            });
            _pidDoJogo = processo?.Id ?? 0;
            return new ResultadoDeAbertura(true, null);
        }
        catch (Exception e)
        {
            return new ResultadoDeAbertura(false, e.Message);
        }
    }

    /// <summary>
    /// Diz se o JOGO do jogador está aberto.
    ///
    /// Contar processos chamados "Game" não serve: os servidores dedicados
    /// também são o Game.exe, com -dedicated na linha de comando. Quem
    /// hospeda o servidor na própria máquina tem quatro deles no ar o
    /// tempo todo, e contá-los faria o launcher recusar abrir o jogo para
    /// sempre. Ler a linha de comando exigiria WMI, que é um pacote a mais
    /// e não vale por isto.
    ///
    /// Duas verificações resolvem sem dependência nenhuma: o processo que
    /// este launcher abriu, e a presença de janela. O cliente cria janela,
    /// o dedicado roda sem nenhuma.
    /// </summary>
    public bool EstaAberto()
    {
        if (_pidDoJogo != 0)
        {
            try
            {
                using var meu = Process.GetProcessById(_pidDoJogo);
                if (!meu.HasExited) return true;
            }
            catch
            {
                _pidDoJogo = 0;  // já encerrou
            }
        }

        try
        {
            foreach (var p in Process.GetProcessesByName("Game"))
            {
                using (p)
                {
                    if (p.MainWindowHandle != IntPtr.Zero) return true;
                }
            }
        }
        catch { }

        return false;
    }
}
