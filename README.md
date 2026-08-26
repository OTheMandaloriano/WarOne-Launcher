# WarOne

Launcher para servidor privado de Warface (build `1.11700.452.21500`, locale BR), escrito em C# com .NET 10 e WPF.

Substitui o launcher original da Level Up, que depende de servidores desligados desde o encerramento do Warface brasileiro e por isso não passa da tela de atualização.

---

## O que ele faz hoje

- **Confere usuário e senha no servidor antes de abrir o jogo.** Fala XMPP direto com o servidor, então um erro de senha aparece no launcher e não um minuto depois, dentro do jogo.
- **Mostra se o servidor está no ar**, com um teste real de conexão na porta de login.
- **Guarda o login**, com a senha protegida pela DPAPI do Windows: só a mesma conta do Windows, na mesma máquina, consegue lê-la de volta.
- **Abre o jogo** com os parâmetros do servidor privado.
- **Responde sozinho ao aviso "Too many apps"**, que o jogo mostra quando existe outra instância aberta. Quem hospeda o servidor na própria máquina vê esse aviso sempre, porque os servidores dedicados também são o `Game.exe`.
- **É personalizável por arquivo**: cores, imagem de fundo, logo e textos, sem recompilar.

## O que ele ainda não faz

- Verificar e reparar arquivos do jogo
- Atualizar o jogo
- Atualizar a si mesmo
- Mostrar notícias, quantidade de jogadores online e salas abertas

O [roadmap](docs/ROADMAP.md) detalha cada um, com o que cada função exige.

**Para retomar o trabalho, comece por [docs/ESTADO.md](docs/ESTADO.md):**
onde o projeto está, o que falta e qual é o próximo passo.

---

## Organização do repositório

| Pasta | O que é |
|---|---|
| `launcher/` | O projeto C# |
| `servidor/` | Scripts de quem hospeda |
| `cliente/` | Scripts de quem joga |
| `ferramentas/` | Scripts de apoio ao desenvolvimento |
| `docs/` | Estado, roadmap, decisões e levantamentos |

Os scripts aqui são a origem, e os pacotes entregues são montados a
partir deles. O contrário já custou um script perdido.

---

## Como usar

### Requisitos

- Windows 10 ou 11
- Um servidor de Warface no ar ([IgEmulator](https://github.com/ivanygames/igemulator))
- O cliente do jogo, com `Bin32Release\Game.exe`

### Configuração

O arquivo `launcher.config.json` fica ao lado do executável:

```json
{
  "nomeDoServidor": "Meu Servidor Warface",
  "endereco": "127.0.0.1",
  "porta": 5222,
  "versaoDoJogo": "1.11700.452.21500",
  "pastaDoJogo": "",
  "api": "",
  "aparencia": {
    "imagemDaAbertura": "",
    "imagemDeFundo": "",
    "logo": "",
    "corDeDestaque": "#00D96A",
    "corDeFundo": "#0D1012",
    "fraseDaAbertura": "",
    "escurecerFundo": 0.55
  }
}
```

| Campo | Para que serve |
|---|---|
| `endereco` e `porta` | Onde o servidor atende. A porta padrão do XMPP é 5222. |
| `pastaDoJogo` | Vazio faz o launcher procurar sozinho. Ele sobe até quatro níveis a partir de onde está, e depois tenta os caminhos comuns. |
| `api` | Endereço da API do servidor, quando houver. Vazio esconde o que depende dela, sem quebrar nada. |
| `aparencia` | Tudo opcional. Sem imagens, usa o visual embutido. |

Os caminhos de imagem podem ser relativos à pasta do launcher, o que permite distribuir o tema junto com o programa:

```json
"imagemDeFundo": "tema/fundo.jpg",
"logo": "tema/logo.png"
```

**Nenhum endereço fica escrito dentro do código.** Trocar de servidor é editar um arquivo de texto, não recompilar e redistribuir o programa.

### Compilar

```bash
cd launcher/src/WarOne
dotnet build -c Release
```

### Publicar para distribuir

```bash
dotnet publish -c Release
```

Sai um executável único que não exige instalar nada na máquina de quem vai jogar. Fica maior por incluir o runtime, mas evita a pergunta "preciso instalar o quê?".

---

## Como funciona por dentro

### Login

O launcher fala o mesmo protocolo que o jogo, o suficiente para saber se a senha vale:

```
1. abre o stream       →  servidor responde com as opções
2. pede STARTTLS       →  servidor responde "proceed"
3. faz o TLS
4. reabre o stream     →  servidor oferece o mecanismo PLAIN
5. manda o SASL PLAIN  →  "success" ou "failure"
```

O SASL PLAIN carrega `\0login\0versão~senha`. A versão e a senha vão juntas, separadas por til, e é por isso que a senha não pode conter esse caractere.

O certificado do servidor é próprio, então a validação normal falharia e ela é dispensada. Isso não abre brecha: a senha que trafega é a mesma que o jogo manda em seguida pelo mesmo canal, e o servidor é escolhido por quem usa, no arquivo de configuração.

### Estrutura

```
src/WarOne/
├── App.xaml                 paleta e estilos
├── SplashWindow.xaml        abertura, com a primeira consulta ao servidor
├── MainWindow.xaml          login e status
└── Nucleo/
    ├── Configuracao.cs      leitura do arquivo e descoberta da pasta do jogo
    ├── Credenciais.cs       "lembrar de mim", com DPAPI
    ├── Servidor.cs          status e contagem de jogadores
    ├── Autenticador.cs      conferência de senha por XMPP
    ├── Jogo.cs              abertura do jogo
    ├── DialogoDoJogo.cs     resposta ao aviso "Too many apps"
    └── Tema.cs              cores e imagens do arquivo de configuração
```

---

## Sobre o launcher original

Este projeto não reaproveita código do launcher da Level Up. O que foi feito foi estudar o original para entender o que ele fazia e por que parou de funcionar, e esse levantamento está em [docs/](docs/):

- [MAPA-DE-DOMINIOS.md](docs/MAPA-DE-DOMINIOS.md): os 11 endereços que o jogo e o launcher original procuram, o que cada um fazia e o que fazer com ele
- [REFERENCIA-VISUAL.md](docs/REFERENCIA-VISUAL.md): como era a interface original e as decisões de design dela

Um resumo do que se descobriu: o launcher original era um navegador embutido renderizando HTML, e chegava a servir a própria interface de um `localhost`. O `LUGPatch.exe` é só o atualizador, e é ele que mostra "Não há resposta do servidor de atualização", porque procura endereços que não existem mais, um deles por IP fixo.

Imagens e recursos do launcher original não fazem parte deste repositório.

---

## Licença

MIT. Veja [LICENSE](LICENSE).

Warface é uma marca da Crytek. Este é um projeto independente, sem vínculo com a Crytek ou com a Level Up, feito para servidores privados de um jogo cuja operação brasileira foi encerrada.
