<!-- idiomas -->
<p align="right">
<a href="CONTRIBUTING.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="docs/idiomas/en/CONTRIBUTING.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="docs/idiomas/ru/CONTRIBUTING.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
</p>
<!-- /idiomas -->

# Contribuindo

Obrigado pelo interesse. Este documento explica como compilar, o que o projeto espera de um commit, e o que não deve ser versionado.

---

## Preparando o ambiente

**Precisa ter:**
- Windows 10 ou 11
- .NET SDK 10 ou superior, com a carga de trabalho de Windows Desktop
- Um servidor de Warface no ar para testar ([IgEmulator](https://github.com/ivanygames/igemulator))
- O cliente do jogo, com `Bin32Release\Game.exe`

**Compilar:**

```bash
cd launcher/src/WarOne
dotnet build
```

**Publicar para distribuir:**

```bash
dotnet publish -c Release
```

Sai um executável único autocontido, que não exige instalar o runtime .NET na máquina de quem vai jogar.

Para montar o ZIP versionado, use um clone limpo sem recursos locais em `Recursos/`:

```powershell
powershell -File ferramentas\empacotar-release.ps1
```

O script lê a versão do `.csproj`, compila para Windows x64, exclui PDBs e grava ZIP e SHA-256 em `pacotes/`.

**Configurar para rodar:** o `launcher.config.json` é criado na primeira execução, ao lado do executável, com os valores padrão. O modelo comentado está em `launcher/exemplos/`.

---

## Como o projeto está organizado

```
launcher/src/WarOne/
├── App.xaml              paleta e estilos
├── SplashWindow.xaml     abertura, com a primeira consulta ao servidor
├── MainWindow.xaml       login e status
└── Nucleo/
    ├── Configuracao.cs   leitura do arquivo e descoberta da pasta do jogo
    ├── Credenciais.cs    "lembrar de mim", com DPAPI
    ├── Servidor.cs       status e contagem de jogadores
    ├── Autenticador.cs   conferência de senha por XMPP
    ├── Jogo.cs           abertura do jogo
    ├── DialogoDoJogo.cs  resposta ao aviso "Too many apps"
    └── Tema.cs           cores e imagens do arquivo de configuração

servidor/
├── scripts/    os .ps1 de operação
├── bats/       atalhos de duplo clique
└── docs/       instruções
```

**A regra que vale para tudo:** endereço de servidor, versão de build e tema vêm de arquivo, nunca do código. Se você precisar recompilar para trocar de servidor, algo está no lugar errado.

---

## Commits

O projeto usa português e títulos categorizados:

```
[feat] confere a senha no servidor antes de abrir o jogo
[fix] responde sozinho ao aviso Too many apps do jogo
[docs] registro de decisoes e descobertas
[infra] traz os scripts do servidor para o repositorio
[refactor] renomeia o projeto para WarOne
```

Categorias: `feat`, `fix`, `docs`, `infra`, `refactor`, `chore`.

**O corpo do commit explica o porquê, não o quê.** O diff já mostra o que mudou. O que se perde com o tempo é o motivo. Compare:

> ruim: "altera o método EstaAberto para usar PID"
>
> bom: "contar processos por nome fazia o launcher confundir os servidores dedicados com o cliente, porque os dedicados também são Game.exe"

**Um commit por mudança.** Não junte uma correção com uma funcionalidade nova.

---

## Estilo do código

**Comentários explicam decisões, não mecânica.** Um comentário que repete o que a linha abaixo faz é ruído. Um que explica por que a escolha foi essa e não outra vale ouro seis meses depois.

**Nomes em português** no domínio do projeto (`Configuracao`, `Autenticador`, `EstaAberto`), e em inglês onde é API do .NET.

**Falhar não pode derrubar o launcher.** Arquivo corrompido, servidor fora do ar, sem permissão de escrita: nada disso pode impedir a janela de abrir. Trate e siga com um padrão razoável.

---

## O que não versionar

- `bin/`, `obj/` e o que mais o build gerar
- `launcher.config.json` de uma máquina específica (o exemplo já está em `launcher/exemplos/`)
- `servidor-ip.txt`, `_logs/`, `_contas/` e o banco em `MongoDb/db/`
- Imagens ou recursos extraídos do launcher original da Level Up

O `.gitignore` cobre tudo isso. Se precisar adicionar algo, explique no commit.

---

## Antes de abrir um Pull Request

1. `dotnet build` sem avisos
2. Rodou o launcher e testou o caminho completo: entrar com senha certa abre o jogo, com senha errada mostra o erro e não abre
3. Nenhum dado pessoal no diff: caminho com nome de usuário, IP real, senha, e-mail
4. Commit com título categorizado e corpo explicando o porquê

---

## Testando contra o servidor

O launcher fala XMPP com o servidor para conferir a senha, então precisa de um servidor real para testar o login. Os scripts em `servidor/` sobem um localmente.

Um atalho útil: o `VERIFICAR-SAUDE` diz qual é o problema quando algo não funciona, em vez de mostrar só números.
