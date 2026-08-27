# API do launcher

O que o servidor publica para o launcher: quantos jogadores estão online,
quantas contas existem e quais são os avisos do momento.

Roda em `IgEmulator/_api.js`, sobe junto com o servidor e escuta na porta
**8095**.

---

## Por que ela existe

Todas essas informações já existem no emulador, atrás da porta **8081**.
Seria mais rápido apontar o launcher direto para lá, e seria um erro
grave.

**A 8081 não tem autenticação nenhuma.** Quem a alcança consegue, sem
senha: entrar como qualquer jogador (`/settoken`), ler login, **senha** e
token de quem está online (`/getaccount`), e derrubar jogadores
(`/kick`). O código lê uma configuração `allowedIps` que existiria para
restringir isso, e o valor nunca é usado.

Esta API fica na frente. Ela lê do emulador pelo loopback e serve para
fora apenas números e texto que qualquer jogador já veria dentro do jogo.

Três regras que ela não quebra:

- responde somente a `GET`
- nunca toca em senha, token ou login de ninguém
- nunca repassa o `/getaccount`

Por isso a 8095 é liberada no firewall e a 8081 continua bloqueada. É
justamente para não precisar abrir aquela que esta existe.

---

## Rotas

Todas devolvem JSON com `Content-Type: application/json; charset=utf-8`.

### `GET /status`

Tudo de uma vez. É o que o launcher chama ao abrir.

```json
{
  "servidor": "WarOne",
  "versao": "1.11700.452.21500",
  "locale": "br",
  "noAr": true,
  "servicos": { "login": true, "banco": true },
  "online": 0,
  "contas": 1,
  "perfis": 1
}
```

`noAr` é `true` quando a porta de login e o banco respondem. É o campo
que decide se o launcher mostra o servidor como disponível.

### `GET /online`

```json
{ "online": 3 }
```

Conta apenas clientes de jogo conectados. Os servidores dedicados e os
componentes internos não entram.

### `GET /contas`

```json
{ "contas": 12, "perfis": 9 }
```

`contas` são os cadastros; `perfis` são os que chegaram a criar
personagem. Os dois números diferem de propósito: o perfil nasce dentro
do jogo, não no cadastro.

### `GET /noticias`

```json
{ "noticias": [
  { "data": "2026-08-26", "titulo": "Servidor no ar", "texto": "...", "destaque": true }
] }
```

Lê o arquivo `IgEmulator/_noticias.json`. Se ele não existir, devolve
lista vazia, e o launcher simplesmente não mostra a área de avisos.

Para publicar um aviso, edite o arquivo. Não é preciso reiniciar nada: a
API relê a cada 15 segundos. O modelo está em
[`servidor/exemplos/noticias.json`](../servidor/exemplos/noticias.json).

### `GET /manifesto`

```json
{
  "versao": "1.11700.452.21500",
  "geradoEm": "2026-08-27 00:21:14",
  "baseDeDownload": "http://127.0.0.1:8095/arquivos",
  "arquivos": [
    { "caminho": "Bin32Release\\Game.exe", "tamanho": 12345678, "hash": "A1B2..." }
  ]
}
```

A lista do que o cliente deveria ter. Lê `IgEmulator/_manifesto.json`,
gerado pelo `GERAR-MANIFESTO.ps1`. Sem esse arquivo, responde `404` e o
launcher não verifica nada: não há com o que comparar.

**O caminho local nunca sai daqui.** O `_manifesto.json` guarda o campo
`raiz` com a pasta do jogo no servidor, porque a API precisa dele para
achar os arquivos. Esse campo é removido antes de responder.

**O `baseDeDownload` é montado com o host de quem pediu.** Fixar um
endereço no manifesto quebraria o dia em que o servidor mudasse de IP, e
obrigaria a regerar 400 hashes por causa disso.

### `GET /arquivos/<caminho>`

Serve um arquivo do jogo para download. Devolve o conteúdo bruto com o
`Content-Length` correto.

**Só serve o que está no manifesto.** A rota não monta caminho a partir
do que foi pedido: procura o pedido num índice construído do manifesto e
devolve `404` para qualquer coisa fora dele.

É por isso que não há aqui nenhuma checagem de `..`. Um índice fechado
torna a travessia de diretório impossível em vez de detectável, e o que é
impossível não depende de a checagem estar certa. Testado com
`../../IgEmulator/XmppServerTcp/config.js`, com a mesma coisa codificada
em `%2F`, e com `....//....//`: as três dão `404`.

| Situação | Resposta |
|---|---|
| Sem manifesto publicado | `404` `{"erro":"sem manifesto publicado"}` |
| Caminho fora do manifesto | `404` `{"erro":"arquivo nao publicado"}` |
| No manifesto mas ausente do disco | `404` `{"erro":"arquivo indisponivel"}` |

O último caso registra no log do servidor, porque é sinal de que o
manifesto precisa ser gerado de novo.

### Erros

| Situação | Resposta |
|---|---|
| Rota desconhecida | `404` `{"erro":"rota desconhecida"}` |
| Qualquer método que não seja GET | `405` `{"erro":"somente GET"}` |
| Falha interna | `500` `{"erro":"falha interna"}` |

Um erro nunca devolve caminho de arquivo nem detalhe de exceção para
quem consulta. O detalhe vai para `_logs/api.log`.

---

## Cache

Cada launcher consulta ao abrir e de tempos em tempos. Sem cache, dez
launchers viram dez consultas ao MongoDB por segundo para devolver o
mesmo número.

| Dado | Validade |
|---|---|
| `online` | 5 s |
| `noticias` | 15 s |
| `servicos` | 10 s |
| `contas`, `perfis` | 30 s |
| `manifesto` | 30 s |

Chamadas simultâneas ao mesmo dado esperam a mesma busca, em vez de
abrirem uma cada.

---

## Detalhe que vale saber

**As contas são contadas lendo o `config.js` como texto**, e não com
`require`. Dois motivos: um `require` traria as senhas para a memória
deste processo sem necessidade, e o Node guarda o módulo em cache, então
contas criadas depois não apareceriam até reiniciar a API.

A distinção é simples: as contas de serviço (`masterserver`,
`dedicated`) têm nome, e as de jogador são números.

---

## O que ela ainda não faz

**Perfil e saldo do jogador.** Os dados existem e são exatamente os que o
launcher precisa: `nick`, `experience`, `game_money`, `cry_money`,
`crown_money`, `clan_name`. O que falta não é o dado, é a decisão de como
autenticar a consulta sem transportar senha em HTTP simples. Enquanto
essa decisão não for tomada de propósito, a API não serve dado de conta
nenhuma.

**Salas abertas.** Elas vivem na memória do Masterserver, que não expõe
isso hoje. Exige um endpoint novo do lado dele.
