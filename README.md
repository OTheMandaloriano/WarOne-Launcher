<div align="center">

# WarOne Launcher

**Launcher e ferramentas para servidor privado de Warface**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![WPF](https://img.shields.io/badge/WPF-XAML-0C54C2?logo=windows&logoColor=white)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Node.js](https://img.shields.io/badge/Node.js-API-339933?logo=nodedotjs&logoColor=white)](https://nodejs.org)
[![MongoDB](https://img.shields.io/badge/MongoDB-4.4-47A248?logo=mongodb&logoColor=white)](https://www.mongodb.com)
[![PowerShell](https://img.shields.io/badge/PowerShell-scripts-5391FE?logo=powershell&logoColor=white)](https://learn.microsoft.com/powershell/)

[![Build do jogo](https://img.shields.io/badge/build-1.11700.452.21500-00D96A?style=flat-square)](#versao)
[![Plataforma](https://img.shields.io/badge/plataforma-Windows%2010%20%7C%2011-0078D6?style=flat-square&logo=windows11&logoColor=white)](#requisitos)
[![Idiomas](https://img.shields.io/badge/idiomas-PT%20%7C%20EN%20%7C%20RU-lightgrey?style=flat-square)](#idiomas)
[![Pré-lançamento](https://img.shields.io/badge/release-0.2.0--rc.2-orange?style=flat-square)](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.2)
[![Licença](https://img.shields.io/badge/licen%C3%A7a-MIT-blue?style=flat-square)](LICENSE)

<p align="center">
<a href="README.md"><img src="launcher/src/WarOne/Recursos/bandeiras/br.png" width="24" alt="Português" title="Português" /></a>
<a href="README.en.md"><img src="launcher/src/WarOne/Recursos/bandeiras/us.png" width="24" alt="English" title="English" /></a>
<a href="README.ru.md"><img src="launcher/src/WarOne/Recursos/bandeiras/ru.png" width="24" alt="Русский" title="Русский" /></a>
</p>

</div>

---

O WarOne substitui o launcher original do Warface por um que fala com um servidor
próprio. Ele confere a conta antes de abrir o jogo, verifica os arquivos do cliente,
mostra o perfil de quem entrou e cuida das configurações locais.

O servidor em si é o [IgEmulator](https://github.com/ivanygames/igemulator). Este
repositório traz o launcher, a API que o alimenta e os scripts que mantêm a instalação
de pé.

> [!IMPORTANT]
> Pré-lançamento `0.2.0-rc.2`, para a build `1.11700.452.21500`. O launcher ainda não
> valida a identidade do certificado TLS; use somente numa rede privada confiável e não
> informe credenciais reais em redes públicas. Veja [Segurança](SECURITY.md).

**[Baixar 0.2.0-rc.2](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.2) · [Histórico](CHANGELOG.md) · [Contribuir](CONTRIBUTING.md) · [Segurança](SECURITY.md)**

**[Versão do jogo](#versao) · [Capturas](#capturas) · [O que faz](#o-que-faz) · [Requisitos](#requisitos) · [Como usar](#como-usar) · [Idiomas](#idiomas) · [Organização](#organizacao) · [Por dentro](#por-dentro) · [Roadmap](#roadmap) · [Créditos](#creditos)**

---

## <img src="docs/assets/icons/monitor.svg" width="22" height="22" align="top" alt="" /> &nbsp;Capturas de tela

<a name="capturas"></a>

<div align="center">
<a href="docs/screenshots/pt/home.png"><img src="docs/screenshots/pt/home.png" width="720" alt="Página inicial do launcher em português" /></a>
<br>
<sub>Tela inicial em português. Login, avatar e dados de perfil foram mascarados.</sub>
</div>

<details>
<summary><b>Ver as outras 9 capturas em português</b></summary>

<br>

As capturas de login preservam a posição original do seletor. No RC2, bandeira e nome ficam centralizados acima dos campos.

<table>
<tr><td align="center"><b>Inicialização</b><br><a href="docs/screenshots/pt/splash.png"><img src="docs/screenshots/pt/splash.png" width="360" alt="Inicialização em português" /></a></td><td align="center"><b>Login</b><br><a href="docs/screenshots/pt/login.png"><img src="docs/screenshots/pt/login.png" width="360" alt="Login em português, campos mascarados" /></a></td></tr>
<tr><td align="center"><b>Verificação do servidor</b><br><a href="docs/screenshots/pt/server-checking.png"><img src="docs/screenshots/pt/server-checking.png" width="360" alt="Verificação do servidor" /></a></td><td align="center"><b>Servidor disponível</b><br><a href="docs/screenshots/pt/server-online.png"><img src="docs/screenshots/pt/server-online.png" width="360" alt="Servidor disponível" /></a></td></tr>
<tr><td align="center"><b>Notícias</b><br><a href="docs/screenshots/pt/news.png"><img src="docs/screenshots/pt/news.png" width="360" alt="Notícias em português" /></a></td><td align="center"><b>Ranking</b><br><a href="docs/screenshots/pt/ranking.png"><img src="docs/screenshots/pt/ranking.png" width="360" alt="Ranking em português, nomes e estatísticas mascarados" /></a></td></tr>
<tr><td align="center"><b>Perfil</b><br><a href="docs/screenshots/pt/profile.png"><img src="docs/screenshots/pt/profile.png" width="360" alt="Perfil em português, dados pessoais mascarados" /></a></td><td align="center"><b>Configurações</b><br><a href="docs/screenshots/pt/settings.png"><img src="docs/screenshots/pt/settings.png" width="360" alt="Configurações em português" /></a></td></tr>
<tr><td align="center"><b>Sobre</b><br><a href="docs/screenshots/pt/about.png"><img src="docs/screenshots/pt/about.png" width="360" alt="Sobre o launcher em português, identificadores mascarados" /></a></td><td align="center"><b><a href="docs/screenshots/pt/README.md">Galeria com contexto</a></b></td></tr>
</table>

</details>

---

## <img src="docs/assets/icons/gamepad.svg" width="22" height="22" align="top" alt="" /> &nbsp;Compatibilidade

<a name="versao"></a>

| | |
|---|---|
| **Build** | `1.11700.452.21500` |
| **Região** | `br` (Brasil) |
| **Cliente** | Warface, versão distribuída pela Level Up |

> [!IMPORTANT]
> Outras builds usam protocolo e formato de dados diferentes. O launcher provavelmente
> conecta, mas o emulador vai recusar o cliente e o manifesto de arquivos não vai bater.

---

## <img src="docs/assets/icons/shield-check.svg" width="22" height="22" align="top" alt="" /> &nbsp;Recursos

<a name="o-que-faz"></a>

<table>
<tr>
<td width="33%" valign="top">

### <img src="docs/assets/icons/security.svg" width="20" height="20" align="top" alt="" /> &nbsp;Antes de abrir

Confere usuário e senha falando XMPP direto com o servidor, então um erro de senha
aparece aqui e não um minuto depois, dentro do jogo.

Verifica os arquivos do cliente contra um manifesto publicado pelo servidor, e baixa
sozinho o que estiver faltando.

Guarda o login com a senha protegida pela DPAPI do Windows.

</td>
<td width="33%" valign="top">

### <img src="docs/assets/icons/server.svg" width="20" height="20" align="top" alt="" /> &nbsp;Enquanto está aberto

Mostra o perfil vindo do servidor: apelido, patente com insígnia, as três moedas, clã
e progresso para a próxima patente.

Traz notícias, ranking de jogadores e ranking de clãs, com busca e paginação.

Diz se o servidor está disponível, em manutenção ou fora do ar.

</td>
<td width="33%" valign="top">

### <img src="docs/assets/icons/download.svg" width="20" height="20" align="top" alt="" /> &nbsp;Cuidando da instalação

Faz faxina dos registros de execução, que o jogo cria e nunca apaga.

Responde sozinho à caixa "Too many apps" que o jogo mostra quando há servidores
dedicados na mesma máquina.

Abre em um só, e fecha quando o jogo sobe.

</td>
</tr>
</table>

---

## <img src="docs/assets/icons/server.svg" width="22" height="22" align="top" alt="" /> &nbsp;Requisitos

<a name="requisitos"></a>

### Para jogar

| Ícone | Requisito | Versão | Observação |
|---|---|---|---|
| <img src="docs/assets/icons/monitor.svg" width="18" height="18" alt="" /> | **Windows** | 10 ou 11 | |
| <img src="docs/assets/icons/gamepad.svg" width="18" height="18" alt="" /> | **Cliente do Warface** | build acima | o launcher não distribui o jogo |
| <img src="docs/assets/icons/server.svg" width="18" height="18" alt="" /> | **Servidor WarOne** | no ar | e o endereço dele |

> [!NOTE]
> Não precisa instalar o .NET: o executável leva o runtime dentro.

### Para hospedar

| Ícone | Requisito | Observação |
|---|---|---|
| <img src="docs/assets/icons/code.svg" width="18" height="18" alt="" /> | **Node.js** | vem no pacote do servidor |
| <img src="docs/assets/icons/database.svg" width="18" height="18" alt="" /> | **MongoDB** | vem no pacote do servidor |
| <img src="docs/assets/icons/network.svg" width="18" height="18" alt="" /> | **Portas livres** | 5222, 5224, 5347, 8081, 8095, 27017 |

### Para compilar

| Ícone | Requisito | Versão mínima |
|---|---|---|
| <img src="docs/assets/icons/code.svg" width="18" height="18" alt="" /> | **.NET SDK** | [10.0](https://dotnet.microsoft.com/download) |

---

## <img src="docs/assets/icons/download.svg" width="22" height="22" align="top" alt="" /> &nbsp;Instalação e uso

<a name="como-usar"></a>

<details open>
<summary><b><img src="docs/assets/icons/gamepad.svg" width="18" height="18" align="top" alt="" /> &nbsp;Jogando</b></summary>

<br>

1. Descompacte o pacote do cliente.
2. Abra o `WarOne.exe`.
3. Na primeira vez, aponte o endereço do servidor nas configurações.
4. Entre com o login e a senha que o dono do servidor deu.

O launcher começa no idioma do Windows. Para mudar, use o seletor no canto da tela de
entrada, e a escolha passa a valer nas próximas aberturas.

</details>

<details>
<summary><b><img src="docs/assets/icons/server.svg" width="18" height="18" align="top" alt="" /> &nbsp;Hospedando</b></summary>

<br>

Os scripts em [`servidor/scripts`](servidor/scripts) cobrem o ciclo de vida da
instalação:

| Script | O que faz |
|---|---|
| `INSTALAR-TUDO.ps1` | prepara a instalação do zero |
| `INICIAR-SERVIDOR.ps1` | sobe banco, emulador e servidores dedicados |
| `PARAR-SERVIDOR.ps1` | encerra só os processos desta instalação |
| `CRIAR-CONTA.ps1` | cria uma conta de jogador |
| `GERAR-MANIFESTO.ps1` | publica a lista de arquivos para a verificação |
| `EMPACOTAR.ps1` | monta o pacote de distribuição sem levar dados locais |
| `VERIFICAR-SAUDE.ps1` | diz o que está de pé e o que não está |
| `LIMPAR.ps1` | tira os registros de execução acumulados |

> [!TIP]
> Todos rodam em modo de conferência por padrão e só agem com um parâmetro explícito.
> Rode sem parâmetro primeiro para ver o que aconteceria.

</details>

<details>
<summary><b><img src="docs/assets/icons/code.svg" width="18" height="18" align="top" alt="" /> &nbsp;Compilando</b></summary>

<br>

```bash
git clone https://github.com/OTheMandaloriano/WarOne-Launcher.git
cd WarOne-Launcher/launcher/src/WarOne
dotnet publish -c Release
```

Sai um executável único, sem dependências externas.

Para gerar o ZIP de release, volte à raiz do clone e rode `powershell -File ferramentas\empacotar-release.ps1`.
O pacote contém as três bandeiras de idioma e suas licenças, o exemplo
de configuração e não inclui o cliente do jogo nem arte extraída dele.

Um clone limpo compila e roda sem imagens do jogo. As três bandeiras de idioma são assets
locais sob MIT; patentes, avatares e moedas do jogo ficam fora do repositório. O script
[`ferramentas/baixar-assets.ps1`](ferramentas/baixar-assets.ps1) monta esses recursos
opcionais, e o launcher trata a ausência de cada um.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Idiomas

<a name="idiomas"></a>

<div align="center">

| Bandeira | Idioma | Estado |
|---|---|---|
| <img src="launcher/src/WarOne/Recursos/bandeiras/br.png" width="24" alt="" /> | Português | completo |
| <img src="launcher/src/WarOne/Recursos/bandeiras/us.png" width="24" alt="" /> | English | completo |
| <img src="launcher/src/WarOne/Recursos/bandeiras/ru.png" width="24" alt="" /> | Русский | completo |

</div>

O launcher começa no idioma do Windows quando ele é um dos três, e em inglês quando
não é. A escolha manual vence e fica gravada. Na tela de entrada, o seletor mostra a
bandeira e o nome do idioma, centralizados acima dos campos de login.

<details>
<summary>Acrescentar um idioma</summary>

<br>

Uma linha em [`Nucleo/Idioma.cs`](launcher/src/WarOne/Nucleo/Idioma.cs), um dicionário
com as mesmas chaves e um arquivo de bandeira. Nenhuma tela precisa ser tocada.

Um teste confere que as tabelas têm as mesmas chaves e que os marcadores de formatação
(`{0}`, `{1:N0}`) batem entre elas: um marcador que existe num idioma e some em outro
vira exceção em tempo de execução, e só na máquina de quem usa aquele idioma.

**Os nomes das patentes são exceção.** Eles vivem nos arquivos de localização do jogo,
um por língua, e não são traduzíveis: "Sargento de 2ª Classe" é o nome que a Crytek deu
àquela patente em português, e o equivalente em russo é outro nome. Sem a tabela do
idioma em uso, o launcher mostra "Patente 21", que é honesto.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Documentação

<a name="organizacao"></a>

```
WarOne/
├──   launcher/          o launcher em C# e WPF
│   ├── src/WarOne/
│   └── exemplos/          modelos de configuração
├──   servidor/          scripts, API e documentação do servidor
│   ├── scripts/
│   ├── bats/
│   └── exemplos/
├──   cliente/           scripts do lado de quem joga
├──   ferramentas/       utilitários de desenvolvimento
└──   docs/              estado, decisões e descobertas
```

<details>
<summary><b>Documentação técnica</b></summary>

<br>

| Documento | O que traz |
|---|---|
| [Galeria de capturas](docs/screenshots/README.md) | telas em português, inglês e russo, com dados pessoais ocultados |
| [`ESTADO.md`](docs/ESTADO.md) | onde o projeto está e qual é o próximo passo |
| [`ROADMAP.md`](docs/ROADMAP.md) | o que vem depois, com esforço e ganho de cada item |
| [`API.md`](docs/API.md) | as rotas da API e o que cada uma devolve |
| [`DECISOES.md`](docs/DECISOES.md) | por que cada escolha foi feita |
| [`DESCOBERTAS.md`](docs/DESCOBERTAS.md) | o que se aprendeu quebrando a cara |

</details>

---

## <img src="docs/assets/icons/code.svg" width="22" height="22" align="top" alt="" /> &nbsp;Arquitetura e detalhes

<a name="por-dentro"></a>

<details>
<summary><b><img src="docs/assets/icons/shield-check.svg" width="18" height="18" align="top" alt="" /> &nbsp;Login</b></summary>

<br>

O launcher fala o mesmo protocolo que o jogo, o suficiente para saber se a senha vale:

```
1. TCP na porta de login  →  envia o cabeçalho XMPP
2. STARTTLS               →  sobe para conexão cifrada
3. SASL PLAIN             →  \0login\0versão~senha
```

A versão e a senha vão juntas, separadas por til, e é por isso que a senha não pode
conter esse caractere.

O certificado do servidor é próprio, e o launcher aceita qualquer certificado. TLS
cifra o tráfego, mas não confirma a identidade do servidor: uma interceptação ativa pode
capturar credenciais. Até haver validação ou pinagem do certificado, use apenas uma rede
privada confiável e não informe credenciais reais em redes públicas.

</details>

<details>
<summary><b><img src="docs/assets/icons/license.svg" width="18" height="18" align="top" alt="" /> &nbsp;Verificação dos arquivos</b></summary>

<br>

São dois níveis, e a diferença entre eles é o motivo de existirem dois:

| Nível | Quando | O que olha | Custo |
|---|---|---|---|
| **Rápida** | toda abertura | existe e tem o tamanho certo | segundos, em 5 GB |
| **Completa** | botão reparar | SHA-256 de cada arquivo | lê todos os bytes |

O que diverge é gravado num arquivo temporário e só então posto no lugar: uma queda de
rede deixa pela metade o temporário, e não o arquivo que o jogo precisa.

> [!WARNING]
> A comparação é por arquivo inteiro. Dezessete arquivos carregam 78,7% do peso do jogo,
> e o maior tem 811 MB: mudar uma textura dentro dele faz baixar os 811 MB. A comparação
> por pedaço está no [roadmap](docs/ROADMAP.md).

</details>

<details>
<summary><b><img src="docs/assets/icons/book-open.svg" width="18" height="18" align="top" alt="" /> &nbsp;Sobre o launcher original</b></summary>

<br>

O launcher da Level Up existe nos arquivos do jogo, mas não abre. Ele espera um serviço
de atualização que saiu do ar quando o jogo foi encerrado no Brasil, e trava esperando
uma resposta que não vem.

O executável é .NET sem ofuscação, então dá para ler o que ele fazia. Foi de onde saiu
o entendimento do protocolo de login que este launcher implementa.

</details>

---

## <img src="docs/assets/icons/roadmap.svg" width="22" height="22" align="top" alt="" /> &nbsp;Roadmap

<a name="roadmap"></a>

| Ícone | Item | Por quê |
|---|---|---|
| <img src="docs/assets/icons/refresh-cw.svg" width="18" height="18" alt="" /> | **Comparação por pedaço** | hoje uma correção de kilobytes pode custar 811 MB de download |
| <img src="docs/assets/icons/download.svg" width="18" height="18" alt="" /> | **Instalador** | atalho, pasta padrão e desinstalação, que o ZIP não dá |
| <img src="docs/assets/icons/refresh-cw.svg" width="18" height="18" alt="" /> | **Autoatualização do launcher** | uma versão nova ainda é enviada à mão |
| <img src="docs/assets/icons/database.svg" width="18" height="18" alt="" /> | **Backup automático do banco** | uma corrupção perde tudo, e já aconteceu uma vez |
| <img src="docs/assets/icons/credits.svg" width="18" height="18" alt="" /> | **Contas no banco** | criar conta hoje exige reiniciar e derrubar quem está jogando |

O [`ROADMAP.md`](docs/ROADMAP.md) traz cada item com esforço, ganho e o que ele exige.

---

## <img src="docs/assets/icons/credits.svg" width="22" height="22" align="top" alt="" /> &nbsp;Créditos

<a name="creditos"></a>

<div align="center">

Desenvolvido por

[![GitHub](https://img.shields.io/badge/@OTheMandaloriano-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/OTheMandaloriano)

</div>

**Sobre ombros de:**

| Projeto | O que trouxe |
|---|---|
| [IgEmulator](https://github.com/ivanygames/igemulator) | o servidor, de Ivan Ygames |
| [WFPakCrypt](https://github.com/n1kodim/WFPakCrypt) | o caminho para ler os `.pak`, de n1kodim |

---

## <img src="docs/assets/icons/license.svg" width="22" height="22" align="top" alt="" /> &nbsp;Licença e avisos

<a name="licenca"></a>

> [!NOTE]
> Projeto independente, sem vínculo com a **Crytek** ou a **Level Up Games**.

Warface é marca e propriedade da Crytek. Este repositório **não distribui o cliente do
jogo nem imagens extraídas dele**. O código do projeto está sob MIT; essa licença não cobre
marcas, nomes, textos localizados ou arte de Warface. Consulte [NOTICE](NOTICE.md).

<div align="center">
<br>
<img src="docs/assets/icons/star.svg" width="16" height="16" align="top" alt="" /> &nbsp;<sub>Se este projeto foi útil, deixe uma estrela no GitHub.</sub>
</div>
