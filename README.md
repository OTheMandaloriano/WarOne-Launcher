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
[![Pré-lançamento](https://img.shields.io/badge/release-0.2.0--rc.1-orange?style=flat-square)](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.1)
[![Licença](https://img.shields.io/badge/licen%C3%A7a-MIT-blue?style=flat-square)](LICENSE)

<p align="right">
<a href="README.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="README.en.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="README.ru.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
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
> Pré-lançamento `0.2.0-rc.1`, para a build `1.11700.452.21500`. O launcher ainda não
> valida a identidade do certificado TLS; use somente numa rede privada confiável e não
> informe credenciais reais em redes públicas. Veja [Segurança](SECURITY.md).

**[Baixar 0.2.0-rc.1](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.1) · [Histórico](CHANGELOG.md) · [Contribuir](CONTRIBUTING.md) · [Segurança](SECURITY.md)**

**[Versão do jogo](#versao) · [O que faz](#o-que-faz) · [Requisitos](#requisitos) · [Como usar](#como-usar) · [Idiomas](#idiomas) · [Organização](#organizacao) · [Por dentro](#por-dentro) · [Roadmap](#roadmap) · [Créditos](#creditos)**

---

## <img src="docs/assets/icons/gamepad.svg" width="22" height="22" align="top" alt="" /> &nbsp;Compatibilidade

<a name="versao"></a>

| | |
|---|---|
| 🎮 **Build** | `1.11700.452.21500` |
| 🌎 **Região** | `br` (Brasil) |
| 📦 **Cliente** | Warface, versão distribuída pela Level Up |

> [!IMPORTANT]
> Outras builds usam protocolo e formato de dados diferentes. O launcher provavelmente
> conecta, mas o emulador vai recusar o cliente e o manifesto de arquivos não vai bater.

---

## <img src="docs/assets/icons/shield-check.svg" width="22" height="22" align="top" alt="" /> &nbsp;Recursos

<a name="o-que-faz"></a>

<table>
<tr>
<td width="33%" valign="top">

### 🔐 Antes de abrir

Confere usuário e senha falando XMPP direto com o servidor, então um erro de senha
aparece aqui e não um minuto depois, dentro do jogo.

Verifica os arquivos do cliente contra um manifesto publicado pelo servidor, e baixa
sozinho o que estiver faltando.

Guarda o login com a senha protegida pela DPAPI do Windows.

</td>
<td width="33%" valign="top">

### 📊 Enquanto está aberto

Mostra o perfil vindo do servidor: apelido, patente com insígnia, as três moedas, clã
e progresso para a próxima patente.

Traz notícias, ranking de jogadores e ranking de clãs, com busca e paginação.

Diz se o servidor está disponível, em manutenção ou fora do ar.

</td>
<td width="33%" valign="top">

### 🧹 Cuidando da instalação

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

| Requisito | Versão | Observação |
|---|---|---|
| 🪟 **Windows** | 10 ou 11 | |
| 🎮 **Cliente do Warface** | build acima | o launcher não distribui o jogo |
| 🖧 **Servidor WarOne** | no ar | e o endereço dele |

> [!NOTE]
> Não precisa instalar o .NET: o executável leva o runtime dentro.

### Para hospedar

| Requisito | Observação |
|---|---|
| 🟢 **Node.js** | vem no pacote do servidor |
| 🍃 **MongoDB** | vem no pacote do servidor |
| 🔌 **Portas livres** | 5222, 5224, 5347, 8081, 8095, 27017 |

### Para compilar

| Requisito | Versão mínima |
|---|---|
| 🟣 **.NET SDK** | [10.0](https://dotnet.microsoft.com/download) |

---

## <img src="docs/assets/icons/download.svg" width="22" height="22" align="top" alt="" /> &nbsp;Instalação e uso

<a name="como-usar"></a>

<details open>
<summary><b>🎮 Jogando</b></summary>

<br>

1. Descompacte o pacote do cliente.
2. Abra o `WarOne.exe`.
3. Na primeira vez, aponte o endereço do servidor nas configurações.
4. Entre com o login e a senha que o dono do servidor deu.

O launcher começa no idioma do Windows. Para mudar, use o seletor no canto da tela de
entrada, e a escolha passa a valer nas próximas aberturas.

</details>

<details>
<summary><b>🖧 Hospedando</b></summary>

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
<summary><b>🔨 Compilando</b></summary>

<br>

```bash
git clone https://github.com/OTheMandaloriano/WarOne-Launcher.git
cd WarOne/launcher/src/WarOne
dotnet publish -c Release
```

Sai um executável único, sem dependências externas.

Para gerar o ZIP de release, rode `powershell -File ferramentas\empacotar-release.ps1`
num clone limpo, sem imagens ou ícones locais em `Recursos/`. O pacote contém o exemplo
de configuração e não inclui o cliente do jogo.

Um clone limpo compila e roda sem as imagens: elas são arte de terceiros e ficam fora
do repositório. O script [`ferramentas/baixar-assets.ps1`](ferramentas/baixar-assets.ps1)
monta a pasta `Recursos`, e o launcher trata a ausência de cada uma.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Idiomas

<a name="idiomas"></a>

<div align="center">

| | Idioma | Estado |
|---|---|---|
| 🇧🇷 | Português | completo |
| 🇺🇸 | English | completo |
| 🇷🇺 | Русский | completo |

</div>

O launcher começa no idioma do Windows quando ele é um dos três, e em inglês quando
não é. A escolha manual vence e fica gravada.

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
├── 🖥️  launcher/          o launcher em C# e WPF
│   ├── src/WarOne/
│   └── exemplos/          modelos de configuração
├── 🖧  servidor/          scripts, API e documentação do servidor
│   ├── scripts/
│   ├── bats/
│   └── exemplos/
├── 🎮  cliente/           scripts do lado de quem joga
├── 🔧  ferramentas/       utilitários de desenvolvimento
└── 📚  docs/              estado, decisões e descobertas
```

<details>
<summary><b>Documentação técnica</b></summary>

<br>

| Documento | O que traz |
|---|---|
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
<summary><b>🔐 Login</b></summary>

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
<summary><b>📦 Verificação dos arquivos</b></summary>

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
<summary><b>🎭 Sobre o launcher original</b></summary>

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

| | Item | Por quê |
|---|---|---|
| 🧩 | **Comparação por pedaço** | hoje uma correção de kilobytes pode custar 811 MB de download |
| 📥 | **Instalador** | atalho, pasta padrão e desinstalação, que o ZIP não dá |
| 🔄 | **Autoatualização do launcher** | uma versão nova ainda é enviada à mão |
| 💾 | **Backup automático do banco** | uma corrupção perde tudo, e já aconteceu uma vez |
| 👥 | **Contas no banco** | criar conta hoje exige reiniciar e derrubar quem está jogando |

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
<sub>Se este projeto foi útil, deixe uma ⭐</sub>
</div>
