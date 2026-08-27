using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WarOne.Nucleo;

/// <summary>
/// Aplica as cores e carrega as imagens escolhidas no arquivo de
/// configuração.
///
/// As cores são trocadas nos recursos da aplicação ANTES de qualquer
/// janela existir. Como as janelas usam StaticResource, elas resolvem a
/// cor no momento em que são criadas e já nascem com o tema certo, sem
/// precisar de binding em cada elemento.
/// </summary>
public static class Tema
{
    public static void Aplicar(Configuracao config)
    {
        var recursos = Application.Current?.Resources;
        if (recursos is null) return;

        if (Converter(config.Aparencia.CorDeDestaque) is { } destaque)
        {
            Trocar(recursos, "Acento", destaque);
            Trocar(recursos, "AcentoEscuro", Escurecer(destaque, 0.72));
            // Usada no hover do botão: precisa acompanhar o destaque, senão
            // quem troca a cor vê o botão piscar na cor antiga ao passar o
            // mouse.
            Trocar(recursos, "AcentoClaro", Clarear(destaque, 0.11));
        }

        if (Converter(config.Aparencia.CorDeFundo) is { } fundo)
        {
            Trocar(recursos, "Fundo", fundo);
            // As superfícies acompanham o fundo, para o conjunto continuar
            // coerente quando alguém troca só a cor de base.
            Trocar(recursos, "Superficie", Clarear(fundo, 0.035));
            Trocar(recursos, "SuperficieAlta", Clarear(fundo, 0.065));
            Trocar(recursos, "Linha", Clarear(fundo, 0.10));
        }
    }

    private static void Trocar(ResourceDictionary recursos, string chave, Color cor)
    {
        var pincel = new SolidColorBrush(cor);
        pincel.Freeze();
        recursos[chave] = pincel;
    }

    private static Color? Converter(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        try
        {
            var convertido = ColorConverter.ConvertFromString(texto.Trim());
            return convertido is Color cor ? cor : null;
        }
        catch
        {
            // Cor escrita errada no arquivo não pode derrubar o launcher:
            // ele segue com a cor padrão.
            return null;
        }
    }

    private static Color Escurecer(Color cor, double fator) => Color.FromArgb(
        cor.A,
        (byte)(cor.R * fator),
        (byte)(cor.G * fator),
        (byte)(cor.B * fator));

    private static Color Clarear(Color cor, double quanto)
    {
        var passo = (byte)Math.Clamp(quanto * 255, 0, 255);
        return Color.FromArgb(
            cor.A,
            (byte)Math.Min(255, cor.R + passo),
            (byte)Math.Min(255, cor.G + passo),
            (byte)Math.Min(255, cor.B + passo));
    }

    /// <summary>
    /// Carrega uma imagem do disco sem manter o arquivo preso, para a
    /// pessoa poder trocar a imagem com o launcher aberto.
    /// </summary>
    /// <summary>
    /// Guarda o que já foi lido do disco.
    ///
    /// <para>Sem ele, a abertura preparar as imagens não adiantaria nada:
    /// cada tela criaria a sua cópia e leria o arquivo de novo. Com ele, a
    /// leitura acontece uma vez e as telas seguintes pegam o que já está
    /// em memória.</para>
    ///
    /// <para>Cabe um <c>lock</c> porque a abertura carrega em segundo
    /// plano enquanto a tela desenha, e as duas coisas chegam aqui ao
    /// mesmo tempo.</para>
    /// </summary>
    private static readonly Dictionary<string, BitmapImage?> _lidas = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object _tranca = new();

    public static BitmapImage? CarregarImagem(string caminho)
    {
        lock (_tranca)
        {
            if (_lidas.TryGetValue(caminho, out var guardada)) return guardada;
        }

        var imagem = LerDoDisco(caminho);

        lock (_tranca)
        {
            // O null também entra: um arquivo que não existe continua não
            // existindo, e tentar de novo a cada tela custa um acesso a
            // disco para chegar à mesma resposta.
            _lidas[caminho] = imagem;
        }
        return imagem;
    }

    private static BitmapImage? LerDoDisco(string caminho)
    {
        try
        {
            if (!File.Exists(caminho)) return null;

            var imagem = new BitmapImage();
            imagem.BeginInit();
            imagem.CacheOption = BitmapCacheOption.OnLoad;
            imagem.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            imagem.UriSource = new Uri(caminho, UriKind.Absolute);
            imagem.EndInit();

            // Congelar é o que permite carregar fora da thread da tela.
            // Sem isso, uma imagem criada em segundo plano não pode ser
            // usada pela janela, e a preparação da abertura não teria como
            // acontecer sem travar o desenho.
            imagem.Freeze();
            return imagem;
        }
        catch
        {
            // Arquivo corrompido ou formato não suportado: o launcher
            // simplesmente não mostra a imagem.
            return null;
        }
    }
}
