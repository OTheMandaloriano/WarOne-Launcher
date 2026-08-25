using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WarfaceLauncher.Nucleo;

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
    public static BitmapImage? CarregarImagem(string caminho)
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
