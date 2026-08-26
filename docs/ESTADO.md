# Estado do projeto

Documento vivo. Existe para que o trabalho seja retomado sem reler
conversa nenhuma: onde estamos, o que falta, e qual é o próximo passo.

**Atualizado em 26/08/2026.**

---

## Em uma frase

O launcher próprio funciona de ponta a ponta, os dois pacotes estão
prontos para entregar, e o repositório é a origem única de tudo. O que
ainda falta depende de uma API que ainda não existe.

---

## Pronto e verificado

| O quê | Como foi verificado |
|---|---|
| Servidor local rodando | Os quatro dedicados sobem, o lobby entra, as partidas abrem |
| Login conferido no launcher | XMPP com STARTTLS e SASL PLAIN, senha errada aparece no launcher e não dentro do jogo |
| Fluxo abertura, login, principal | Executado ponta a ponta com a conta `1`, jogo abriu com os parâmetros certos |
| Perfil com avatar, patente e bandeira | 158 imagens instaladas, exibidas na tela principal |
| Tema por arquivo | Cores, imagens e textos trocam pelo `launcher.config.json`, sem recompilar |
| Pacote do cliente | 5,25 GB, com o launcher atual, sem log de execução dentro |
| Pacote do servidor | 50 MB, scripts conferidos byte a byte contra este repositório |

## Pronto, mas ainda não verificado

**O atalho F2** abre a tela de configurações. O código está lá e o
caminho pelo clique no perfil funciona. O teste automatizado não
conseguiu entregar a tecla à janela, então o atalho em si continua sem
confirmação. Falta apertar F2 à mão uma vez.

---

## Renovação contínua dos caches

Os scripts geravam `shop`, `clan_list` e `missions_pve` uma vez, na
primeira subida, e nunca mais. O material original oferece variantes
`TimerCache` que repetem a geração em laço, e o guia as apresenta com um
"ou", como se fossem equivalentes aos `Cache`. Não são: são o modo
contínuo. Sem elas o ranking de clãs congela no estado da primeira
geração.

O `INICIAR-SERVIDOR` passou a subir um `_renovar-cache.js`, que faz o
trabalho das duas em um processo só: `clan_list` a cada 240 segundos e
`missions_pve` a cada 7200. O `shop` fica de fora de propósito, porque só
muda quando alguém edita a loja.

Funciona porque o Masterserver relê o banco a cada 10 segundos e
recarrega quando o hash muda. Regravar o cache basta, sem reiniciar
nada.

Fechar isso expôs um segundo problema, que teria dado alarme falso: o
`VERIFICAR-SAUDE` conta como "componente" qualquer `node.exe` que não
seja o XMPP nem um Masterserver, e espera exatamente dois. O renovador
seria um terceiro. Passou a ser conferido em separado.

---

## O que falta, em ordem

A ordem não é gosto: quase tudo que falta depende da mesma peça, e ela
ainda não existe.

### 1. A API mínima, em Node

**É o gargalo.** Notícias, jogadores online, contas cadastradas, perfil e
saldo dependem dela. Enquanto não existir, nenhuma dessas telas sai do
lugar.

Quatro endereços bastam para começar: `/online`, `/contas`, `/noticias`,
`/status`. Os dois primeiros são quase de graça, porque o emulador já tem
um `/getonline` e a contagem de contas é uma consulta ao Mongo.

Ela existe por um motivo de segurança, não de conforto: a porta 8081 do
emulador não tem autenticação nenhuma, e quem a alcança entra como
qualquer jogador, derruba quem está online e lê senhas. A API é o que
permite servir informação sem expor aquela porta.

### 2. Notícias, online e perfil no launcher

Direto sobre a API. É o que faz o launcher parecer vivo em vez de uma
tela com um botão.

### 3. Manifesto, verificar e reparar

O servidor publica uma lista de arquivos com tamanho e hash, e o launcher
baixa só o que estiver diferente. Resolve arquivo corrompido, que hoje
faz o jogo fechar sozinho sem explicação.

Detalhe que decide o desenho: conferir hash de 5,5 GB leva minutos.
Comparar o tamanho primeiro descarta a maioria sem ler o conteúdo.

### 4. Atualizar o próprio launcher

Um JSON com a versão mais recente. Sem isso, cada correção vira reenvio
manual do programa para todo mundo por WhatsApp.

### 5. Instalador em Inno Setup

Para o amigo não precisar extrair ZIP nem ler instrução. É a mesma
tecnologia do instalador original da Level Up.

### 6. Loja e cash

Deixado por último de propósito. Com moeda do jogo é só mais uma tela.
Com dinheiro real, muda a natureza do projeto, e isso merece decisão
própria. O detalhamento está no [ROADMAP](ROADMAP.md).

---

## Próximo passo concreto

**Construir a API mínima.** Começar por `/online` e `/status`, que são os
mais baratos e já dão o que mostrar na tela. Depois `/noticias`, que pode
nascer como um JSON editado à mão.

---

## Como retomar em outra máquina

```
git clone git@github.com:OTheMandaloriano/WarOne.git
cd WarOne
powershell -ExecutionPolicy Bypass -File ferramentas\baixar-assets.ps1
dotnet build launcher\src\WarOne
```

As imagens não estão no repositório porque são arte de terceiros. O
script as monta, e o launcher trata a ausência de cada uma: um clone
limpo compila e roda sem elas, só sem os enfeites.

---

## Onde cada coisa mora

| Pasta | O que é |
|---|---|
| `launcher/` | O projeto C# |
| `servidor/` | Scripts de quem hospeda |
| `cliente/` | Scripts de quem joga |
| `ferramentas/` | Scripts de apoio ao desenvolvimento |
| `docs/` | Este documento e os outros |

Fora do repositório, em disco:

| Caminho | O que é |
|---|---|
| `<server-installation>\` | A instalação de trabalho, onde se testa |
| `<project-workspace>\pacotes\` | Os dois ZIPs prontos para entregar |
| `<project-workspace>\_referencia-original\` | O launcher e o sistema da Level Up, para consulta |

---

## Antes de tornar o repositório público

**O ícone do executável é arte da Crytek e da Level Up.** Precisa ser
substituído por arte própria. Enquanto o repositório é privado, tudo
bem.

---

## Documentos irmãos

| Documento | Para quê |
|---|---|
| [ROADMAP](ROADMAP.md) | O detalhe de cada fase e o que o jogo suporta |
| [DECISOES](DECISOES.md) | Por que cada escolha foi feita, e o que foi descartado |
| [DESCOBERTAS](DESCOBERTAS.md) | As armadilhas já pagas. Ler antes de mexer no servidor |
| [PLANO-DISTRIBUICAO](PLANO-DISTRIBUICAO.md) | Como o pacote chega no amigo |
| [MAPA-DE-DOMINIOS](MAPA-DE-DOMINIOS.md) | Os 11 domínios da Level Up e o destino de cada um |
| [CHANGELOG](../CHANGELOG.md) | O que mudou em cada versão |
