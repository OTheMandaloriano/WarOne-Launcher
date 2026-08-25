using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WarfaceLauncher.Nucleo;

/// <summary>
/// Guarda o login e a senha de quem marcou "lembrar de mim".
///
/// A senha é cifrada com a DPAPI do Windows no escopo do usuário: só a
/// mesma conta do Windows, na mesma máquina, consegue ler de volta. Se
/// alguém copiar o arquivo para outro computador, ele não serve para nada.
///
/// Isso não transforma o arquivo em cofre: quem já estiver dentro da conta
/// do usuário consegue ler. Mas é muito melhor do que senha em texto puro,
/// e é o que o Windows oferece sem pedir uma senha mestra à pessoa.
/// </summary>
public sealed class Credenciais
{
    public string Login { get; set; } = "";
    public string Senha { get; set; } = "";
    public bool Lembrar { get; set; }

    private sealed class Armazenado
    {
        public string Login { get; set; } = "";
        public string SenhaProtegida { get; set; } = "";
    }

    private static readonly byte[] Entropia = Encoding.UTF8.GetBytes("WarfaceLauncher.v1");

    private static string CaminhoDoArquivo
    {
        get
        {
            var pasta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WarfaceLauncher");
            Directory.CreateDirectory(pasta);
            return Path.Combine(pasta, "credenciais.json");
        }
    }

    public static Credenciais Carregar()
    {
        try
        {
            if (!File.Exists(CaminhoDoArquivo)) return new Credenciais();

            var guardado = JsonSerializer.Deserialize<Armazenado>(File.ReadAllText(CaminhoDoArquivo));
            if (guardado is null || string.IsNullOrEmpty(guardado.Login)) return new Credenciais();

            var senha = "";
            if (!string.IsNullOrEmpty(guardado.SenhaProtegida))
            {
                var cifrado = Convert.FromBase64String(guardado.SenhaProtegida);
                var aberto = ProtectedData.Unprotect(cifrado, Entropia, DataProtectionScope.CurrentUser);
                senha = Encoding.UTF8.GetString(aberto);
            }

            return new Credenciais { Login = guardado.Login, Senha = senha, Lembrar = true };
        }
        catch
        {
            // Arquivo de outra máquina, de outro usuário, ou corrompido.
            // Só significa que a pessoa vai digitar de novo.
            return new Credenciais();
        }
    }

    public void Salvar()
    {
        try
        {
            if (!Lembrar)
            {
                Esquecer();
                return;
            }

            var protegida = "";
            if (!string.IsNullOrEmpty(Senha))
            {
                var cifrado = ProtectedData.Protect(
                    Encoding.UTF8.GetBytes(Senha), Entropia, DataProtectionScope.CurrentUser);
                protegida = Convert.ToBase64String(cifrado);
            }

            var guardado = new Armazenado { Login = Login, SenhaProtegida = protegida };
            File.WriteAllText(CaminhoDoArquivo, JsonSerializer.Serialize(guardado));
        }
        catch
        {
            // Não conseguir lembrar a senha é um incômodo, não um erro fatal.
        }
    }

    public static void Esquecer()
    {
        try
        {
            if (File.Exists(CaminhoDoArquivo)) File.Delete(CaminhoDoArquivo);
        }
        catch { }
    }
}
