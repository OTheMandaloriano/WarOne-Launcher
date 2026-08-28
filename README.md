<div align="center">

# WarOne

**Launcher e ferramentas para servidor privado de Warface**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Plataforma](https://img.shields.io/badge/plataforma-Windows-0078D6?style=flat-square)](#requisitos)
[![Build do jogo](https://img.shields.io/badge/build-1.11700.452.21500-00D96A?style=flat-square)](#a-qual-vers%C3%A3o-do-jogo-isto-serve)
[![Idiomas](https://img.shields.io/badge/idiomas-PT%20%C2%B7%20EN%20%C2%B7%20RU-lightgrey?style=flat-square)](#idiomas)

**Português** · [English](README.en.md) · [Русский](README.ru.md)

</div>

---

O WarOne substitui o launcher original do Warface por um que fala com um servidor
próprio. Ele confere a conta antes de abrir o jogo, verifica os arquivos do cliente,
mostra o perfil de quem entrou e cuida das configurações locais.

O servidor em si é o [IgEmulator](https://github.com/ivanygames/igemulator). Este
repositório traz o launcher, a API que o alimenta e os scripts que mantêm a instalação
de pé.

---

## A qual versão do jogo isto serve

| | |
|---|---|
| **Build** | `1.11700.452.21500` |
| **Região** | `br` (Brasil) |
| **Cliente** | Warface, versão distribuída pela Level Up |

Outras builds usam protocolo e formato de dados diferentes. O launcher provavelmente
conecta, mas o emulador vai recusar o cliente, e o manifesto de arquivos não vai bater.

---

## O que ele faz

**Antes de abrir o jogo**

- Confere usuário e senha falando XMPP direto com o servidor, então um erro de senha
  aparece aqui e não um minuto depois, dentro do jogo.
- Verifica os arquivos do cliente contra um manifesto publicado pelo servidor, e baixa
  sozinho o que estiver faltando ou diferente.
- Guarda o login com a senha protegida pela DPAPI do Windows: só a mesma conta do
  Windows, na mesma máquina, consegue lê-la de volta.

**Enquanto está aberto**

- Mostra o perfil vindo do servidor: apelido, patente com insígnia, saldo das três
  moedas, clã e progresso para a próxima patente.
- Traz notícias, ranking de jogadores e ranking de clãs, com busca e paginação.
- Diz se o servidor está disponível, em manutenção ou fora do ar, e bloqueia o botão
  de jogar quando não dá para jogar.

**Cuidando da instalação**

- Faz faxina dos registros de execução, que o jogo cria e nunca apaga.
- Responde sozinho à caixa "Too many apps" que o jogo mostra quando há servidores
  dedicados na mesma máquina.
- Abre em um só. Se já houver um launcher aberto, pede que ele feche antes.

---

## O que ele ainda não faz

- **Atualizar a si mesmo.** Uma versão nova ainda é enviada à mão.
- **Instalador.** Hoje se descompacta uma pasta.
- **Loja.** O saldo aparece, mas não há como gastá-lo pelo launcher.
- **Comparar arquivos por pedaço.** A verificação compara o arquivo inteiro, então
  mudar uma textura dentro de um `.pak` de 800 MB faz baixar os 800 MB.

---

## Requisitos

**Para jogar**

- Windows 10 ou 11
- O cliente do Warface na build acima
- Um servidor WarOne no ar, e o endereço dele

Não precisa instalar o .NET: o executável leva o runtime dentro.

**Para hospedar**

- Node.js e MongoDB (vêm no pacote do servidor)
- As portas do emulador livres na máquina

**Para compilar**

- [.NET SDK 10.0](https://dotnet.microsoft.com/download) ou mais novo

---

## Como usar

### Jogando

1. Descompacte o pacote do cliente.
2. Abra o `WarOne.exe`.
3. Na primeira vez, aponte o endereço do servidor nas configurações.
4. Entre com o login e a senha que o dono do servidor deu.

O launcher começa no idioma do Windows. Para mudar, use o seletor no canto da tela de
entrada, e a escolha passa a valer nas próximas aberturas.

### Hospedando

Os scripts em [`servidor/scripts`](servidor/scripts) cuidam do ciclo de vida da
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

Todos rodam em modo de conferência por padrão e só agem com um parâmetro explícito.

### Compilando

```bash
git clone https://github.com/OTheMandaloriano/WarOne.git
cd WarOne/launcher/src/WarOne
dotnet publish -c Release
```

Sai um executável único, sem dependências externas.

Um clone limpo compila e roda sem as imagens: elas são arte de terceiros e ficam fora
do repositório. O script [`ferramentas/baixar-assets.ps1`](ferramentas/baixar-assets.ps1)
monta a pasta `Recursos`, e o launcher trata a ausência de cada uma.

---

## Idiomas

Português, inglês e russo. O launcher começa no idioma do Windows quando ele é um dos
três, e em inglês quando não é.

Acrescentar um idioma é acrescentar uma linha em
[`Nucleo/Idioma.cs`](launcher/src/WarOne/Nucleo/Idioma.cs), um dicionário com as mesmas
chaves e um arquivo de bandeira. Nenhuma tela precisa ser tocada.

---

## Organização

```
WarOne/
├── launcher/          o launcher em C# e WPF
│   ├── src/WarOne/
│   └── exemplos/      modelos de configuração
├── servidor/          scripts, API e documentação do servidor
│   ├── scripts/
│   ├── bats/
│   └── exemplos/
├── cliente/           scripts do lado de quem joga
├── ferramentas/       utilitários de desenvolvimento
└── docs/              estado, decisões e descobertas do projeto
```

A documentação técnica vive em [`docs/`](docs). Vale começar por
[`docs/ESTADO.md`](docs/ESTADO.md), que diz onde o projeto está e o que vem a seguir.

---

## Como funciona por dentro

### Login

O launcher fala o mesmo protocolo que o jogo, o suficiente para saber se a senha vale:

1. Abre TCP na porta de login e envia o cabeçalho XMPP.
2. Sobe para TLS.
3. Autentica com SASL PLAIN.

O SASL PLAIN carrega `\0login\0versão~senha`. A versão e a senha vão juntas, separadas
por til, e é por isso que a senha não pode conter esse caractere.

O certificado do servidor é próprio, então a validação normal falharia e ela é
dispensada. Isso não abre brecha: a senha que trafega é a mesma que o jogo manda em
seguida pelo mesmo canal, e o servidor é escolhido por quem usa, no arquivo de
configuração.

### Verificação dos arquivos

São dois níveis, e a diferença entre eles é o motivo de existirem dois:

- **Rápida**, na abertura: olha existência e tamanho. Termina em segundos num jogo de
  vários gigabytes porque não lê o conteúdo de nada.
- **Completa**, no botão reparar: calcula o SHA-256 de cada arquivo. Pega corrupção que
  o tamanho não pega, e por isso lê todos os bytes do disco.

O que diverge é gravado num arquivo temporário e só então posto no lugar: uma queda de
rede deixa pela metade o temporário, e não o arquivo que o jogo precisa.

---

## Sobre o launcher original

O launcher da Level Up existe nos arquivos do jogo, mas não abre. Ele espera um serviço
de atualização que saiu do ar quando o jogo foi encerrado no Brasil, e trava esperando
uma resposta que não vem.

O executável é .NET sem ofuscação, então dá para ler o que ele fazia. Foi de onde saiu
o entendimento do protocolo de login que este launcher implementa.

---

## Créditos

Desenvolvido por [**@OTheMandaloriano**](https://github.com/OTheMandaloriano).

O servidor é o [IgEmulator](https://github.com/ivanygames/igemulator), de Ivan Ygames.
A leitura dos arquivos `.pak` do jogo segue o caminho do
[WFPakCrypt](https://github.com/n1kodim/WFPakCrypt), de n1kodim.

---

## Licença e aviso legal

Projeto pessoal, sem qualquer vínculo com a **Crytek** ou a **Level Up Games**.

Warface é marca e propriedade da Crytek. Este repositório não distribui o jogo, nem
arquivos dele: contém apenas código próprio e scripts. As imagens usadas pelo launcher
são arte de terceiros e ficam fora do repositório de propósito.

O objetivo é preservação e estudo de um jogo que não é mais operado no Brasil.
