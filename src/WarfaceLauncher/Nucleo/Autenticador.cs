using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace WarfaceLauncher.Nucleo;

public enum ResultadoDoLogin
{
    Certo,
    SenhaErrada,
    ServidorFora,
    Erro
}

public sealed record RespostaDoLogin(ResultadoDoLogin Resultado, string? Detalhe);

/// <summary>
/// Confere usuário e senha no servidor ANTES de abrir o jogo.
///
/// Sem isto, o launcher só monta a linha de comando e manda o jogo abrir:
/// se a senha estiver errada, a pessoa descobre um minuto depois, dentro
/// do jogo, sem saber se o erro foi dela ou do servidor. Avisar depois de
/// agir não ajuda ninguém.
///
/// O caminho é falar o mesmo protocolo que o jogo fala. É XMPP, e o
/// suficiente para saber se a senha vale são cinco trocas:
///
///   1. abre o stream            -> servidor responde com as opções
///   2. pede STARTTLS            -> servidor responde "proceed"
///   3. faz o TLS
///   4. reabre o stream          -> servidor oferece o mecanismo PLAIN
///   5. manda o SASL PLAIN       -> "success" ou "failure"
///
/// O certificado do servidor é próprio (auto-assinado), então a validação
/// normal falharia. Isso não abre brecha aqui: a senha que trafega já é
/// a mesma que o jogo manda em seguida pelo mesmo canal, e o servidor é
/// escolhido pela pessoa no arquivo de configuração.
/// </summary>
public sealed class Autenticador(Configuracao config)
{
    public async Task<RespostaDoLogin> ConferirAsync(
        string login, string senha, CancellationToken ct = default)
    {
        try
        {
            using var tcp = new TcpClient();
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(TimeSpan.FromSeconds(12));

            try
            {
                await tcp.ConnectAsync(config.Endereco, config.Porta, limite.Token);
            }
            catch
            {
                return new RespostaDoLogin(ResultadoDoLogin.ServidorFora, null);
            }

            var rede = tcp.GetStream();

            // 1. Abre o stream
            await EnviarAsync(rede, CabecalhoDeStream(), limite.Token);
            var features = await LerAsync(rede, limite.Token);
            if (!features.Contains("starttls", StringComparison.OrdinalIgnoreCase))
                return new RespostaDoLogin(ResultadoDoLogin.Erro, "o servidor não ofereceu TLS");

            // 2. Pede o TLS
            await EnviarAsync(rede, "<starttls xmlns='urn:ietf:params:xml:ns:xmpp-tls'/>", limite.Token);
            var proceed = await LerAsync(rede, limite.Token);
            if (!proceed.Contains("proceed", StringComparison.OrdinalIgnoreCase))
                return new RespostaDoLogin(ResultadoDoLogin.Erro, "o servidor recusou iniciar o TLS");

            // 3. Faz o TLS. O certificado é próprio, então aceitamos qualquer um.
            using var tls = new SslStream(rede, leaveInnerStreamOpen: false,
                userCertificateValidationCallback: (_, _, _, _) => true);

            // O callback de validação já foi passado no construtor acima.
            // Repeti-lo aqui faz o .NET recusar a chamada.
            await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = config.Endereco,
                EnabledSslProtocols = System.Security.Authentication.SslProtocols.None
            }, limite.Token);

            // 4. Reabre o stream dentro do canal cifrado
            await EnviarAsync(tls, CabecalhoDeStream(), limite.Token);
            var features2 = await LerAsync(tls, limite.Token);
            if (!features2.Contains("PLAIN", StringComparison.Ordinal))
                return new RespostaDoLogin(ResultadoDoLogin.Erro, "o servidor não aceita este tipo de login");

            // 5. SASL PLAIN: \0 login \0 versão~senha
            var bruto = $"\0{login}\0{config.VersaoDoJogo}~{senha}";
            var codificado = Convert.ToBase64String(Encoding.UTF8.GetBytes(bruto));
            await EnviarAsync(tls,
                $"<auth xmlns='urn:ietf:params:xml:ns:xmpp-sasl' mechanism='PLAIN'>{codificado}</auth>",
                limite.Token);

            var resposta = await LerAsync(tls, limite.Token);

            if (resposta.Contains("<success", StringComparison.OrdinalIgnoreCase))
                return new RespostaDoLogin(ResultadoDoLogin.Certo, null);

            if (resposta.Contains("not-authorized", StringComparison.OrdinalIgnoreCase))
                return new RespostaDoLogin(ResultadoDoLogin.SenhaErrada, null);

            // O servidor manda uma mensagem própria quando a conta está banida
            if (resposta.Contains("warface-failure", StringComparison.OrdinalIgnoreCase))
                return new RespostaDoLogin(ResultadoDoLogin.SenhaErrada, ExtrairMensagemDeBloqueio(resposta));

            if (resposta.Contains("<failure", StringComparison.OrdinalIgnoreCase))
                return new RespostaDoLogin(ResultadoDoLogin.SenhaErrada, null);

            return new RespostaDoLogin(ResultadoDoLogin.Erro, "resposta inesperada do servidor");
        }
        catch (OperationCanceledException)
        {
            return new RespostaDoLogin(ResultadoDoLogin.ServidorFora, "o servidor demorou demais para responder");
        }
        catch (Exception e)
        {
            return new RespostaDoLogin(ResultadoDoLogin.Erro, e.Message);
        }
    }

    private string CabecalhoDeStream() =>
        "<?xml version='1.0'?><stream:stream to='warface' " +
        "xmlns='jabber:client' xmlns:stream='http://etherx.jabber.org/streams' " +
        "version='1.0' xml:lang='en'>";

    private static async Task EnviarAsync(Stream fluxo, string texto, CancellationToken ct)
    {
        var dados = Encoding.UTF8.GetBytes(texto);
        await fluxo.WriteAsync(dados, ct);
        await fluxo.FlushAsync(ct);
    }

    /// <summary>
    /// Lê o que vier. O XMPP é um stream contínuo, sem tamanho declarado,
    /// então lemos um bloco e trabalhamos com ele: para decidir entre
    /// success e failure é o bastante.
    /// </summary>
    private static async Task<string> LerAsync(Stream fluxo, CancellationToken ct)
    {
        var buffer = new byte[8192];
        var lidos = await fluxo.ReadAsync(buffer, ct);
        return lidos <= 0 ? "" : Encoding.UTF8.GetString(buffer, 0, lidos);
    }

    private static string? ExtrairMensagemDeBloqueio(string resposta)
    {
        try
        {
            var i = resposta.IndexOf("&lt;message&gt;", StringComparison.Ordinal);
            if (i < 0) return null;
            i += "&lt;message&gt;".Length;
            var f = resposta.IndexOf("&lt;/message&gt;", i, StringComparison.Ordinal);
            if (f < 0) return null;
            var msg = resposta[i..f].Trim();
            return string.IsNullOrEmpty(msg) ? null : msg;
        }
        catch
        {
            return null;
        }
    }
}
