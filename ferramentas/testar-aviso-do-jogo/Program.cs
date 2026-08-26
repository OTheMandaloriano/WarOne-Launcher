using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using WarOne.Nucleo;

// Mede se a caixa "Too many apps" do jogo chega a ficar visivel na tela.
//
// Por que existe: o tratamento dessa caixa e uma corrida contra o Windows,
// e "parece que sumiu" nao e medicao. Este teste abre o jogo de verdade,
// usa a classe real do launcher (nao uma copia) e observa a tela a cada
// 2 ms, sem responder nada: o vigia so olha.
//
// Ele tambem confirma o erro que seria pior que o problema: responder
// "Nao" por engano. Se isso acontecesse, o processo do jogo morreria em
// segundos em vez de entrar no servidor.
//
// Uso:
//   testar-aviso-do-jogo [--sem-tratamento] [--instalacao "D:\caminho"]
//
//   --sem-tratamento   mede a linha de base, sem o launcher interferir
//   --instalacao       pasta da instalacao; o padrao vem do
//                      launcher.config.json ou de <server-installation>
//
// Precisa dos servidores dedicados no ar: sao eles que provocam a caixa.

class Program
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string? classe, string? titulo);

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr janela);

    static async Task<int> Main(string[] args)
    {
        var usarClasse = !args.Contains("--sem-tratamento");
        var raiz = LerArgumento(args, "--instalacao") ?? DescobrirInstalacao();

        if (raiz is null || !Directory.Exists(raiz))
        {
            Console.WriteLine("  nao achei a instalacao. Use --instalacao \"D:\\caminho\"");
            return 1;
        }

        var bin = Path.Combine(raiz, "Warface", "Bin32Release");
        var jogo = Path.Combine(bin, "Game.exe");
        var config = Path.Combine(raiz, "IgEmulator", "XmppServerTcp", "config.js");

        if (!File.Exists(jogo)) { Console.WriteLine($"  sem Game.exe em {bin}"); return 1; }
        if (!File.Exists(config)) { Console.WriteLine($"  sem config.js em {config}"); return 1; }

        // A senha sai do config do servidor e nunca e impressa.
        var m = Regex.Match(File.ReadAllText(config),
                            "\"1\"\\s*:\\s*\\{[^}]*\"password\"\\s*:\\s*\"([^\"]+)\"");
        if (!m.Success) { Console.WriteLine("  a conta 1 nao esta no config.js"); return 1; }
        var senha = m.Groups[1].Value;

        var dedicados = Process.GetProcessesByName("DedicatedServer").Length;
        Console.WriteLine(usarClasse
            ? "  === COM a classe DialogoDoJogo ==="
            : "  === SEM tratamento nenhum (linha de base) ===");
        Console.WriteLine($"  instalacao: {raiz}");
        Console.WriteLine($"  dedicados no ar: {dedicados}" +
                          (dedicados == 0 ? "   (sem eles a caixa nao aparece: o teste nao prova nada)" : ""));

        var cts = new CancellationTokenSource();
        long? apareceu = null, sumiu = null;
        var relogio = Stopwatch.StartNew();

        var vigia = Task.Run(() =>
        {
            while (!cts.Token.IsCancellationRequested)
            {
                var h = FindWindow("#32770", "Too many apps");
                var visivel = h != IntPtr.Zero && IsWindowVisible(h);
                if (visivel && apareceu is null) apareceu = relogio.ElapsedMilliseconds;
                if (!visivel && apareceu is not null && sumiu is null) { sumiu = relogio.ElapsedMilliseconds; break; }
                Thread.Sleep(2);
            }
        });

        // O launcher desarma o game.cfg antes de abrir o jogo, porque o
        // jogo grava um arquivo que ele mesmo nao consegue reler. O teste
        // faz o mesmo, senao mede um caminho que ninguem percorre.
        var desarmou = ConfiguracaoDoJogo.Neutralizar();
        Console.WriteLine("  game.cfg desarmado: " + (desarmou ? "sim" : "nao"));

        var p = Process.Start(new ProcessStartInfo
        {
            FileName = jogo,
            WorkingDirectory = bin,
            UseShellExecute = false,
            Arguments = $"-devmode -uid 1 -token 1.11700.452.21500~{senha} " +
                        "+online_server 127.0.0.1 +online_server_port 5222 " +
                        "+online_check_certificate 0 +online_use_tls 1 +online_use_protect 0"
        });
        if (p is null) { Console.WriteLine("  o jogo nao abriu"); return 1; }
        Console.WriteLine($"  jogo aberto (PID {p.Id})");

        if (usarClasse)
            _ = DialogoDoJogo.ResponderQuandoAparecerAsync(p.Id, TimeSpan.FromSeconds(30));

        // Esperar o bastante para o jogo entrar no lobby: ele leva cerca de
        // 30 s. Se tivessemos respondido "Nao" por engano, o processo teria
        // morrido em segundos, e e isso que a checagem separa de um atraso.
        var limite = TimeSpan.FromSeconds(75);
        var inicio = DateTime.UtcNow;
        long? morreuEm = null, entrouEm = null;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };

        while (DateTime.UtcNow - inicio < limite)
        {
            await Task.Delay(1000);
            p.Refresh();
            if (p.HasExited) { morreuEm = relogio.ElapsedMilliseconds; break; }
            try
            {
                var corpo = await http.GetStringAsync("http://127.0.0.1:8095/online");
                if (Regex.IsMatch(corpo, "\"online\"\\s*:\\s*[1-9]")) { entrouEm = relogio.ElapsedMilliseconds; break; }
            }
            catch { /* a API pode estar fora; nao invalida a medida da caixa */ }
        }

        cts.Cancel();
        try { await vigia; } catch { }

        Console.WriteLine();
        if (apareceu is not null && sumiu is not null)
            Console.WriteLine($"  caixa: VISIVEL por {sumiu - apareceu} ms (surgiu em {apareceu} ms)");
        else if (apareceu is not null)
            Console.WriteLine($"  caixa: apareceu em {apareceu} ms e AINDA ESTAVA na tela no fim");
        else
            Console.WriteLine("  caixa: NAO foi vista em nenhuma amostra");

        if (morreuEm is not null && apareceu is not null)
            Console.WriteLine($"  jogo : MORREU aos {morreuEm} ms, e a caixa tinha aparecido: sinal de resposta 'Nao'");
        else if (morreuEm is not null)
            // Sem caixa, a morte do jogo nao tem relacao com este teste.
            // Culpar a resposta aqui seria um diagnostico falso, e um teste
            // que acusa a coisa errada e pior que teste nenhum.
            Console.WriteLine($"  jogo : MORREU aos {morreuEm} ms por outro motivo (nao houve caixa). Servidor no ar?");
        else if (entrouEm is not null)
            Console.WriteLine($"  jogo : ENTROU no servidor aos {entrouEm} ms");
        else
            Console.WriteLine("  jogo : continua vivo, mas nao entrou dentro do limite");

        Encerrar(p);
        return 0;
    }

    /// <summary>
    /// Fecha o jogo com jeito, e so mata se ele nao colaborar.
    ///
    /// Matar direto custou caro uma vez: o jogo grava
    /// Saved Games\My Games\Warface\game.cfg ao sair, e um Kill no meio
    /// dessa gravacao deixa o arquivo invalido. Na abertura seguinte ele
    /// le esse arquivo e morre com violacao de acesso, sempre no mesmo
    /// ponto. Como o proprio travamento tambem interrompe a gravacao, o
    /// defeito se realimenta: uma vez quebrado, so apagando o arquivo.
    /// </summary>
    static void Encerrar(Process p)
    {
        try
        {
            if (p.HasExited) return;

            p.CloseMainWindow();
            if (p.WaitForExit(8000)) return;

            Console.WriteLine("  (o jogo nao fechou sozinho em 8 s; encerrando a forca)");
            p.Kill();
            p.WaitForExit(3000);
        }
        catch { }
    }

    static string? LerArgumento(string[] args, string nome)
    {
        var i = Array.IndexOf(args, nome);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static string? DescobrirInstalacao()
    {
        // A configuracao do launcher sabe onde o jogo mora. Ela e o primeiro
        // lugar a olhar, para o teste seguir a maquina de quem o roda.
        var config = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WarOne", "launcher.config.json");
        if (File.Exists(config))
        {
            var m = Regex.Match(File.ReadAllText(config), "\"pastaDoJogo\"\\s*:\\s*\"([^\"]+)\"");
            if (m.Success && m.Groups[1].Value.Length > 0)
            {
                var pasta = m.Groups[1].Value.Replace("\\\\", "\\");
                var pai = Directory.GetParent(pasta)?.FullName;
                if (pai is not null && Directory.Exists(pai)) return pai;
            }
        }
        return Directory.Exists(@"<server-installation>") ? @"<server-installation>" : null;
    }
}
