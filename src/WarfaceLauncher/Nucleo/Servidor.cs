using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;

namespace WarfaceLauncher.Nucleo;

public enum EstadoDoServidor
{
    Verificando,
    NoAr,
    Fora
}

public sealed record SituacaoDoServidor(
    EstadoDoServidor Estado,
    int? JogadoresOnline,
    string? Detalhe);

/// <summary>
/// Consulta a situação do servidor.
///
/// São duas fontes com propósitos diferentes. O teste de porta funciona
/// sempre, contra qualquer servidor, sem depender de nada nosso: se a
/// porta 5222 aceita conexão, dá para jogar. A contagem de jogadores vem
/// da nossa API, que ainda não existe, então ela é opcional por desenho:
/// quando não houver resposta, o launcher só não mostra esse número.
///
/// A API do próprio emulador tem um /getonline, mas ela não tem
/// autenticação nenhuma e escuta só em 127.0.0.1. Ela nunca deve ser
/// exposta para o launcher do jogador alcançar.
/// </summary>
public sealed class Servidor(Configuracao config)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public async Task<SituacaoDoServidor> ConsultarAsync(CancellationToken ct = default)
    {
        var noAr = await PortaRespondeAsync(config.Endereco, config.Porta, 5000, ct);
        if (!noAr)
            return new SituacaoDoServidor(EstadoDoServidor.Fora, null, "sem resposta");

        var jogadores = await ContarJogadoresAsync(ct);
        return new SituacaoDoServidor(EstadoDoServidor.NoAr, jogadores, null);
    }

    /// <summary>
    /// Abre uma conexão TCP e fecha em seguida. É o mesmo que o cliente do
    /// jogo faz para logar, então se isto passa, o jogo consegue conectar.
    /// </summary>
    public static async Task<bool> PortaRespondeAsync(
        string endereco, int porta, int milissegundos, CancellationToken ct = default)
    {
        try
        {
            using var cliente = new TcpClient();
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(milissegundos);

            await cliente.ConnectAsync(endereco, porta, limite.Token);
            return cliente.Connected;
        }
        catch
        {
            // Servidor desligado, endereço errado, DNS que não resolve,
            // firewall no caminho. Para quem está olhando a tela, tudo
            // isso significa a mesma coisa: não dá para entrar agora.
            return false;
        }
    }

    private async Task<int?> ContarJogadoresAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config.Api)) return null;

        try
        {
            var resposta = await Http.GetStringAsync($"{config.Api.TrimEnd('/')}/online", ct);
            using var json = JsonDocument.Parse(resposta);
            if (json.RootElement.TryGetProperty("online", out var valor) &&
                valor.TryGetInt32(out var quantidade))
            {
                return quantidade;
            }
        }
        catch
        {
            // A API é opcional. Sem ela, o launcher mostra o status do
            // servidor e esconde a contagem.
        }

        return null;
    }
}
