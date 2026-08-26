# Estado do projeto

Documento vivo. Existe para que o trabalho seja retomado sem reler
conversa nenhuma: onde estamos, o que falta, e qual é o próximo passo.

**Atualizado em 26/08/2026.**

---

## Em uma frase

O launcher próprio funciona de ponta a ponta, os dois pacotes estão
prontos para entregar, o servidor publica uma API com online, contas e
avisos, e o repositório é a origem única de tudo. O que falta agora é o
launcher consumir o que a API já serve.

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
| API do launcher | Quatro rotas no ar; o contador foi de 0 para 1 com o jogo aberto e voltou a 0 ao fechar |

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

### 1. Notícias, online e perfil na tela do launcher

A API já serve os números. O que falta é o launcher consumi-los: hoje ele
mostra o perfil com dados locais e não pergunta nada ao servidor além de
"a porta responde?".

É o que faz o launcher parecer vivo em vez de uma tela com um botão.

### 2. Perfil e saldo, com a decisão de autenticação tomada

Os dados existem e são exatamente os que o launcher precisa: `nick`,
`experience`, `game_money`, `cry_money`, `crown_money`, `clan_name`. O
que falta não é o dado, é **decidir como autenticar a consulta sem
transportar senha em HTTP simples**.

Enquanto essa decisão não for tomada de propósito, a API não serve dado
de conta nenhuma. Foi deixado assim de propósito, e não por esquecimento.

### 3. Manifesto, verificar e reparar

O servidor publica uma lista de arquivos com tamanho e hash, e o launcher
baixa só o que estiver diferente. Resolve arquivo corrompido, que hoje
faz o jogo fechar sozinho sem explicação.

Conferir tudo por hash leva cerca de 20 segundos, e não minutos: SHA-256
roda a 279 MB/s aqui. O que decide o desenho é outra coisa: dezessete
arquivos carregam 78,7% do peso, e o maior tem 811 MB. Mudar uma textura
dentro dele faria cada jogador baixar 811 MB.

A infraestrutura HTTP já está de pé, então o manifesto é mais uma rota.
O plano completo, com os números medidos, está em
[PLANO-ATUALIZACAO-E-VPS](PLANO-ATUALIZACAO-E-VPS.md).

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

**Consumir a API no launcher.** Começar pelo contador de jogadores online
e pelo estado do servidor na tela principal, que são os mais simples e já
mudam a sensação de uso. Depois a área de avisos, lendo `/noticias`.

A referência das rotas está em [API](API.md).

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
| [PLANO-ATUALIZACAO-E-VPS](PLANO-ATUALIZACAO-E-VPS.md) | Como a atualização vai funcionar, o que contratar de VPS e o que vem depois |
| [ROADMAP](ROADMAP.md) | O detalhe de cada fase e o que o jogo suporta |
| [DECISOES](DECISOES.md) | Por que cada escolha foi feita, e o que foi descartado |
| [DESCOBERTAS](DESCOBERTAS.md) | As armadilhas já pagas. Ler antes de mexer no servidor |
| [PLANO-DISTRIBUICAO](PLANO-DISTRIBUICAO.md) | Como o pacote chega no amigo |
| [MAPA-DE-DOMINIOS](MAPA-DE-DOMINIOS.md) | Os 11 domínios da Level Up e o destino de cada um |
| [CHANGELOG](../CHANGELOG.md) | O que mudou em cada versão |
