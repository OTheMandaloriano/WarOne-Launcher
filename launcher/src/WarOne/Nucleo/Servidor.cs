using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;

namespace WarOne.Nucleo;

public enum EstadoDoServidor
{
    Verificando,
    NoAr,

    /// <summary>
    /// Servidor de pé, mas fechado de propósito.
    ///
    /// <para>É um estado separado de <see cref="Fora"/> porque a causa é
    /// outra e o que a pessoa deve fazer é outro. Fora do ar significa que
    /// algo quebrou e vale tentar de novo; em manutenção significa que
    /// alguém desligou de propósito e tentar de novo não vai adiantar
    /// antes da hora anunciada.</para>
    /// </summary>
    Manutencao,

    Fora
}

public sealed record SituacaoDoServidor(
    EstadoDoServidor Estado,
    int? JogadoresOnline,
    string? Detalhe)
{
    /// <summary>Recado de quem ligou a manutenção. Vazio quando não há.</summary>
    public string Aviso { get; init; } = "";

    /// <summary>
    /// Se dá para entrar no jogo agora.
    ///
    /// <para>Manutenção conta como não. O servidor responde na porta, então
    /// tecnicamente o jogo abriria, e é justamente por isso que a decisão
    /// precisa estar aqui: sem ela, alguém entraria no meio de uma
    /// migração de banco e perderia progresso.</para>
    /// </summary>
    public bool PodeJogar => Estado == EstadoDoServidor.NoAr;
}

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

        var (jogadores, manutencao, aviso) = await ConsultarApiAsync(ct);

        return manutencao
            ? new SituacaoDoServidor(EstadoDoServidor.Manutencao, jogadores, null) { Aviso = aviso }
            : new SituacaoDoServidor(EstadoDoServidor.NoAr, jogadores, null);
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

    /// <summary>
    /// Pergunta à API quantos estão jogando e se há manutenção.
    ///
    /// <para>As duas coisas vêm da mesma rota de propósito. Numa chamada
    /// separada, o launcher levaria um ciclo inteiro a mais para descobrir
    /// que o servidor entrou em manutenção, e um ciclo é vinte segundos
    /// em que alguém ainda consegue entrar.</para>
    ///
    /// <para>A API é opcional: sem ela o launcher mostra o estado da porta
    /// e esconde o resto. <b>Sem API não há manutenção detectável</b>, e
    /// isso é o comportamento certo: inventar manutenção porque a API não
    /// respondeu impediria de jogar num servidor que está perfeito.</para>
    /// </summary>
    private async Task<(int? Jogadores, bool Manutencao, string Aviso)> ConsultarApiAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config.Api)) return (null, false, "");

        try
        {
            var resposta = await Http.GetStringAsync($"{config.Api.TrimEnd('/')}/online", ct);
            using var json = JsonDocument.Parse(resposta);
            var raiz = json.RootElement;

            int? jogadores = raiz.TryGetProperty("online", out var valor) &&
                             valor.TryGetInt32(out var quantidade)
                ? quantidade
                : null;

            var manutencao = raiz.TryGetProperty("manutencao", out var m) &&
                             m.ValueKind == JsonValueKind.True;

            var aviso = raiz.TryGetProperty("manutencaoMensagem", out var a) &&
                        a.ValueKind == JsonValueKind.String
                ? a.GetString() ?? ""
                : "";

            return (jogadores, manutencao, aviso);
        }
        catch
        {
            return (null, false, "");
        }
    }
}
