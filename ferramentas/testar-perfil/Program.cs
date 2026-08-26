using System.Text.RegularExpressions;
using WarOne.Nucleo;

// Testa a busca do perfil usando a classe REAL do launcher, sem depender
// de automatizar a janela. Le a configuracao instalada, autentica com a
// conta 1 e mostra o que a tela vai receber.

class Program
{
    static async Task<int> Main()
    {
        var config = new Configuracao { Api = "http://127.0.0.1:8095" };

        var arquivo = @"<server-installation>\IgEmulator\XmppServerTcp\config.js";
        var m = Regex.Match(File.ReadAllText(arquivo),
                            "\"1\"\\s*:\\s*\\{[^}]*\"password\"\\s*:\\s*\"([^\"]+)\"");
        if (!m.Success) { Console.WriteLine("  sem a conta 1 no config"); return 1; }

        Console.WriteLine($"  API: {config.Api}  (a cifrada e a porta seguinte)");
        var perfil = await PerfilDoServidor.BuscarAsync(config, "1", m.Groups[1].Value);

        if (perfil is null)
        {
            Console.WriteLine("  a API nao respondeu, ou recusou o login");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine("  === o que a tela vai mostrar ===");
        Console.WriteLine($"    nome no topo   : {(string.IsNullOrWhiteSpace(perfil.Nick) ? perfil.Login : perfil.Nick)}");
        Console.WriteLine($"    linha de cargo : {(perfil.Admin ? "Administrador do servidor" : "(escondida)")}");

        if (perfil.Patente is { Numero: > 0 } p)
        {
            Console.WriteLine($"    patente        : {p.Numero} (insignia {p.Numero}.png)");
            Console.WriteLine($"    dica do perfil : {p.Progresso}% do caminho para a {p.Proxima}, faltam {p.Faltam:N0}");
        }
        else
        {
            Console.WriteLine("    patente        : (sem patente ainda)");
        }

        if (perfil.Moedas is { } mo)
        {
            Console.WriteLine();
            Console.WriteLine("    barra de saldo, como aparece e a dica de cada um:");
            Console.WriteLine($"      GP    {PerfilDoServidor.Encurtar(mo.Gp),8}   dica: {mo.Gp:N0}");
            Console.WriteLine($"      cash  {PerfilDoServidor.Encurtar(mo.Cash),8}   dica: {mo.Cash:N0}");
            Console.WriteLine($"      coroa {PerfilDoServidor.Encurtar(mo.Coroa),8}   dica: {mo.Coroa:N0}");
        }

        Console.WriteLine();
        Console.WriteLine("  === recusa em HTTP simples? ===");
        var semCifra = new Configuracao { Api = "http://127.0.0.1:8094" };  // 8094+1 = 8095, a porta em claro
        var deveFalhar = await PerfilDoServidor.BuscarAsync(semCifra, "1", m.Groups[1].Value);
        Console.WriteLine(deveFalhar is null
            ? "    sim: sem conexao cifrada, nao volta perfil nenhum"
            : "    NAO: voltou perfil por conexao em claro, o que nao devia acontecer");

        return 0;
    }
}
