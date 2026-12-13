using System.IO;
using System.Text.RegularExpressions;
using WarOne.Nucleo;

// Testa a busca do perfil usando a classe real do launcher, sem automatizar
// a janela. Requer um caminho de configuracao e um login de teste explícitos.

class Program
{
    static async Task<int> Main(string[] args)
    {
        var arquivo = LerArgumento(args, "--config");
        var login = LerArgumento(args, "--login");
        if (string.IsNullOrWhiteSpace(arquivo) || string.IsNullOrWhiteSpace(login))
        {
            Console.WriteLine("Uso: testar-perfil --config <config.js> --login <login-de-teste>");
            return 2;
        }

        var config = new Configuracao { Api = "http://127.0.0.1:8095" };
        if (!File.Exists(arquivo)) { Console.WriteLine("  config.js não encontrado"); return 2; }
        var padrao = "\"" + Regex.Escape(login) + "\"\\s*:\\s*\\{[^}]*\"password\"\\s*:\\s*\"([^\"]+)\"";
        var m = Regex.Match(File.ReadAllText(arquivo), padrao);
        if (!m.Success) { Console.WriteLine("  login de teste não encontrado no config.js"); return 1; }

        Console.WriteLine($"  API: {config.Api}  (a cifrada e a porta seguinte)");
        var perfil = await PerfilDoServidor.BuscarAsync(config, login, m.Groups[1].Value);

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

    static string? LerArgumento(string[] args, string nome)
    {
        var indice = Array.IndexOf(args, nome);
        return indice >= 0 && indice + 1 < args.Length ? args[indice + 1] : null;
    }
}
