using System.Windows;
using System.Windows.Input;
using WarOne.Nucleo;

namespace WarOne;

/// <summary>
/// O perfil de quem entrou: quem é, quanto tem, e a saída para trocar de
/// conta.
///
/// <para>Era metade da tela de configurações. A separação não é
/// arrumação: perfil é o que o servidor sabe sobre a pessoa, e
/// configuração é o que a pessoa decidiu sobre a máquina dela. Juntos, a
/// tela obrigava a passar por opções de sistema para ver o próprio
/// saldo.</para>
///
/// <para><b>Não busca nada.</b> Recebe o perfil já carregado pela janela
/// principal, que o consulta de qualquer jeito para montar a barra de
/// cima. Buscar de novo aqui faria a janela abrir vazia e preencher meio
/// segundo depois, que é a pior das duas coisas.</para>
/// </summary>
public partial class PerfilWindow : Window
{
    private readonly Configuracao _config;
    private readonly Sessao _sessao;
    private readonly PerfilDoJogador? _perfil;

    /// <summary>Verdadeiro quando a pessoa pediu para trocar de conta.</summary>
    public bool QuerTrocarConta { get; private set; }

    public PerfilWindow(Configuracao config, Sessao sessao, PerfilDoJogador? perfil)
    {
        InitializeComponent();
        _config = config;
        _sessao = sessao;
        _perfil = perfil;

        AplicarTextos();
        Preencher();

        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private void AplicarTextos()
    {
        RotuloSaldo.Text = Idioma.T("perfil.saldo");
        RotuloConta.Text = Idioma.T("perfil.conta");
        RotuloLogin.Text = Idioma.T("perfil.login");
        RotuloXp.Text = Idioma.T("perfil.experiencia");
        RotuloCla.Text = Idioma.T("perfil.cla");
        RotuloServidor.Text = Idioma.T("perfil.servidor");
        RotuloProximaPatente.Text = Idioma.T("perfil.proximaPatente");
        RotuloGp.Text = Idioma.T("perfil.gp");
        RotuloCash.Text = Idioma.T("perfil.cash");
        RotuloCoroa.Text = Idioma.T("perfil.coroa");
        BotaoTrocarConta.Content = Idioma.T("perfil.trocarConta");
        BotaoFechar.Content = Idioma.T("perfil.fechar");
    }

    private void Preencher()
    {
        ValorLogin.Text = _sessao.Login;
        ValorServidor.Text = _config.NomeDoServidor;

        Avatar.Source = ImagensDoPerfil.Avatar(_sessao.Login);
        IconeGp.Source = ImagensDoPerfil.Moeda("gp");
        IconeCash.Source = ImagensDoPerfil.Moeda("cash");
        IconeCoroa.Source = ImagensDoPerfil.Moeda("coroa");

        if (_perfil is null || !_perfil.TemPerfil)
        {
            Apelido.Text = _sessao.Login;
            Patente.Text = Idioma.T("perfil.semPatente");
            CaixaSemPerfil.Visibility = Visibility.Visible;
            TextoSemPerfil.Text = _perfil is null
                ? Idioma.T("perfil.semApi")
                : Idioma.T("perfil.aindaNaoJogou");
            return;
        }

        Apelido.Text = string.IsNullOrWhiteSpace(_perfil.Nick) ? _sessao.Login : _perfil.Nick;

        if (_perfil.Admin)
        {
            Cargo.Text = Idioma.T("perfil.administrador");
            EtiquetaCargo.Visibility = Visibility.Visible;
        }

        if (_perfil.Patente is { } patente)
        {
            Patente.Text = NomesDePatente.Descrever(patente.Numero);
            Insignia.Source = ImagensDoPerfil.Insignia(patente.Numero);

            // A caixa de progresso só faz sentido quando há para onde
            // subir. Na patente máxima ela mostraria 100% para sempre, que
            // parece uma barra travada.
            if (patente.Numero < patente.Maxima)
            {
                CaixaProgresso.Visibility = Visibility.Visible;
                BarraPatente.Value = Math.Clamp(patente.Progresso, 0, 100);
                PercentualPatente.Text = $"{patente.Progresso}%";

                NomePatenteAtual.Text = NomesDePatente.Descrever(patente.Numero);
                InsigniaAtual.Source = ImagensDoPerfil.Insignia(patente.Numero);

                NomeProximaPatente.Text = NomesDePatente.Descrever(patente.Proxima);
                InsigniaProxima.Source = ImagensDoPerfil.Insignia(patente.Proxima);

                FaltamXp.Text = string.Format(Idioma.T("perfil.faltam"), patente.Faltam);
            }
        }

        ValorXp.Text = _perfil.Experiencia.ToString("N0");

        ValorCla.Text = _perfil.Cla is { } cla && !string.IsNullOrWhiteSpace(cla.Nome)
            ? cla.Nome
            : Idioma.T("perfil.semCla");

        if (_perfil.Moedas is { } moedas)
        {
            Mostrar(ValorGp, moedas.Gp);
            Mostrar(ValorCash, moedas.Cash);
            Mostrar(ValorCoroa, moedas.Coroa);
        }

        static void Mostrar(System.Windows.Controls.TextBlock onde, long valor)
        {
            // Aqui o valor vai por extenso, e não encurtado como na barra
            // de cima. São usos diferentes: lá é de relance e o espaço é
            // apertado; aqui a pessoa veio de propósito conferir o saldo, e
            // "9,7 M" não responde quanto ela tem.
            onde.Text = valor.ToString("N0");
        }
    }

    private void TrocarConta_Click(object sender, RoutedEventArgs e)
    {
        QuerTrocarConta = true;
        Close();
    }

    private void Fechar_Click(object sender, RoutedEventArgs e) => Close();

    private void Arrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
