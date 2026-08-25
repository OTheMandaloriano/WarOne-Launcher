# Plano: instalador e launcher próprios

Revisão da ideia e plano de execução, tomando como referência o que o concorrente (WarChaos Begins) entrega.

---

## O que você quer, do jeito que eu entendi

Se algum ponto abaixo estiver errado, é aqui que precisa corrigir antes de escrever qualquer código.

1. **Um instalador próprio**, no padrão do concorrente: assistente com etapas, escolha de pasta com verificação de espaço, checagem de dependências, download com progresso, e conclusão com atalhos criados.
2. **O nosso launcher no lugar do launcher da Level Up**, dentro da pasta do jogo. O antigo sai, porque depende de servidores que não existem mais.
3. **Um launcher completo**: validação inicial, login, notícias, eventos, perfil do jogador, verificação e atualização de arquivos, botão de reparar e botão de jogar.
4. **Código aberto no GitHub**, para outros desenvolvedores (ou você em outra máquina, ou uma IA) conseguirem evoluir o projeto.
5. **Atualização que chega sozinha** ao computador de quem joga, quando você publicar algo novo.
6. **Dois pacotes prontos**, um seu (servidor) e um do jogador (cliente), bastando extrair.

E um ponto que você levantou e está exatamente certo: **o launcher só consegue mostrar nome e patente depois que a pessoa já tem conta e personagem criados no jogo**. Isso não é limitação nossa, é como o jogo funciona, e muda o desenho das telas. Volto nisso na seção 4.

---

## Revisão: onde concordo e onde ajusto

### Concordo

**Substituir o launcher antigo.** Não é questão de preferência: ele procura `config.warface.levelupgames.com.br` e um IP fixo que não respondem desde o encerramento do Warface brasileiro. Não há como fazê-lo funcionar sem reescrever o que ele faz, e reescrever é o que estamos fazendo.

**Instalador próprio.** Hoje o jogador precisa extrair um ZIP de 5 GB no lugar certo, rodar um `.bat` como administrador e digitar três dados. Um instalador transforma isso em "avançar, avançar, jogar". É o maior ganho de todos para quem não é técnico.

**Código aberto.** Faz sentido, e o repositório já nasceu preparado: sem dados pessoais, sem segredos, com licença MIT e documentação. Está privado só esperando a sua palavra.

### Ajusto três coisas

**1. O instalador que baixa da internet precisa de hospedagem, e isso tem custo.**

O instalador do concorrente baixa 34 GB. O nosso seria 5,5 GB, bem menos, mas ainda assim: cada amigo que instala consome 5,5 GB de banda. Dez amigos são 55 GB. Se você hospedar na própria VPS, isso entra na franquia dela e o download fica limitado pela banda de upload do servidor.

Minha sugestão é o instalador aceitar **duas origens**: baixar da internet, ou apontar para um arquivo local que a pessoa já tenha (pendrive, HD externo, o ZIP que você mandou pelo Drive). Assim você não fica refém de hospedagem no começo, e pode ligar o download quando fizer sentido.

**2. "Atualização que chega sozinha" não é o servidor avisando o cliente.**

Empurrar uma notificação para o computador de alguém exigiria o launcher manter conexão aberta o tempo todo com o seu servidor. Isso é trabalho grande e frágil.

O que todo launcher de jogo faz, inclusive o do concorrente, é o contrário: **quando a pessoa abre o launcher, ele pergunta ao servidor se há novidade**. É a tela de "ATUALIZAÇÃO EM ANDAMENTO" que aparece na sua captura. Do ponto de vista de quem joga, o efeito é o mesmo: abriu, atualizou, jogou. E é muito mais simples de manter.

**3. Não apagar o launcher antigo, e sim tirá-lo do caminho.**

Você disse para apagar. Eu tiraria do pacote do jogador, mas manteria na sua máquina. São 14 MB, e é a melhor referência que existe de como o original funcionava, incluindo a interface em HTML que ainda pode nos servir. O jogador não recebe, você não perde.

---

## O desenho geral

Três peças que se encaixam:

```
   ┌──────────────────────┐
   │  1. INSTALADOR       │   um .exe que a pessoa baixa
   │  WarChaosSetup.exe   │   e roda uma vez
   └──────────┬───────────┘
              │ instala
              ▼
   ┌──────────────────────────────────────────┐
   │  2. O JOGO, com o NOSSO LAUNCHER dentro  │
   │                                          │
   │  Warface\                                │
   │  ├── Launcher.exe        ← nosso         │
   │  ├── launcher.config.json                │
   │  ├── tema\                               │
   │  ├── Bin32Release\Game.exe               │
   │  └── Game\                               │
   └──────────┬───────────────────────────────┘
              │ consulta
              ▼
   ┌──────────────────────────────────────────┐
   │  3. SERVIDOR                             │
   │  emulador + API + arquivos de atualização│
   └──────────────────────────────────────────┘
```

---

## Como fica a pasta do jogo

**Hoje:**

```
Warface\
├── LUGPatch.exe          atualizador da Level Up, não funciona
├── Launcher\             convite beta
├── Old\                  launcher antigo (referência)
├── New\                  launcher novo (referência)
├── Bin32Release\
└── Game\
```

**Depois:**

```
Warface\
├── Launcher.exe          ← o nosso, é o que a pessoa abre
├── launcher.config.json  ← endereço do servidor e tema
├── tema\                 ← logo e imagens de fundo
├── Bin32Release\
│   └── Game.exe
└── Game\
```

O `LUGPatch.exe`, o `Launcher\`, o `Old\` e o `New\` saem do pacote do jogador. Na sua máquina vão para `_referencia-original\`, fora do pacote.

**Detalhe que evita confusão:** o nosso executável se chama `Launcher.exe` e fica na raiz, exatamente onde a pessoa procuraria. Quem já jogava vai abrir a mesma coisa de sempre.

---

## As telas do launcher, e o que cada uma exige

Comparando com o que o concorrente mostra nas suas capturas.

| Tela | O concorrente tem | Nós temos | O que falta |
|---|---|---|---|
| Validação de ambiente | sim | sim (abertura) | nada |
| Login | sim | sim, com senha conferida no servidor | "registrar" e "esqueci a senha" (dependem da API) |
| Perfil (nome, patente) | sim | não | ler o perfil após autenticar |
| Notícias e eventos | sim | não | API ou arquivo publicado |
| Barra de atualização | sim | não | manifesto de arquivos |
| Botão reparar | sim | não | mesmo manifesto |
| Botão jogar | sim | sim | nada |
| Ícones sociais | sim | não | só links, é rápido |

### Sobre o nome e a patente do jogador

Você entendeu certo e vale registrar, porque decide o desenho.

O nome que aparece no jogo (o seu é **player-example**) não fica junto da senha. A senha fica na lista de contas do servidor; o nome, a patente e todo o progresso ficam no banco, na coleção `profiles`, e **só passam a existir depois que a pessoa entra no jogo pela primeira vez e cria o personagem**.

Consequência prática: uma conta recém-criada não tem nome nenhum para o launcher mostrar. O launcher precisa lidar com os dois estados:

- **Conta nova:** mostra o login e um aviso de que o personagem será criado ao entrar
- **Conta com personagem:** mostra nome e patente, como na captura do concorrente

Há duas formas de o launcher obter isso, e vale escolher com calma:

**Pela API** (mais simples): a API consulta o banco e devolve nome e patente. Exige a API existir.

**Pelo próprio XMPP** (mais elegante): o launcher já autentica no servidor. Indo um pouco além no protocolo (fazer o bind e abrir a sessão), ele receberia os dados do perfil pelo mesmo caminho, sem API nenhuma. É mais trabalho de protocolo, mas elimina uma dependência.

Minha inclinação é começar pela API, porque ela vai ser necessária de qualquer forma para notícias e para o cadastro.

---

## Como a verificação e a atualização vão funcionar

Você perguntou isso especificamente. O mecanismo é um só e serve para as duas coisas.

### O manifesto

O servidor publica um arquivo listando tudo o que o cliente deve ter:

```json
{
  "versao": "1.11700.452.21500",
  "publicado": "2026-08-25",
  "arquivos": [
    { "caminho": "Bin32Release/Game.exe", "tamanho": 19448200, "sha256": "a1b2..." },
    { "caminho": "Game/GameData.pak",     "tamanho": 96468992, "sha256": "c3d4..." }
  ]
}
```

Esse arquivo é gerado por um script no servidor, nunca à mão.

### O que o launcher faz ao abrir

```
1. baixa o manifesto (poucos KB)
2. compara a versão com a que está instalada
   ├── igual        → "CLIENTE ATUALIZADO 100%", botão JOGAR liberado
   └── diferente    → "ATUALIZAÇÃO EM ANDAMENTO", botão JOGAR bloqueado
3. para cada arquivo diferente ou faltando, baixa e substitui
4. libera o JOGAR
```

É exatamente o que a sua captura mostra: a barra com "Criando cache do cliente 57/1201" é esse laço rodando.

### Reparar é o mesmo mecanismo, sob demanda

O botão **REPARAR** roda a mesma comparação, só que forçando a conferência do conteúdo de todos os arquivos, e não apenas da versão. É o que resolve o caso do arquivo corrompido, quando o jogo fecha sozinho sem explicação.

### Dois cuidados que decidem se isso funciona bem

**Conferir o conteúdo de 5,5 GB leva minutos.** Por isso a verificação normal compara só tamanho e data, o que é instantâneo, e a conferência completa (por hash) fica no botão reparar, que a pessoa aciona quando desconfia de algo.

**O download precisa continuar de onde parou.** Ninguém aceita recomeçar 800 MB porque a internet oscilou. Isso se resolve pedindo o arquivo em pedaços, e é o mesmo mecanismo que permite a barra de progresso e o botão pausar que aparecem na captura do concorrente.

---

## O plano, em fases

Cada fase entrega algo utilizável. Você pode parar em qualquer uma.

### Fase A: o launcher entra no lugar do antigo
**Nada de novo a construir. É reorganizar.**

- Publicar o launcher como arquivo único
- Colocá-lo na raiz da pasta do jogo como `Launcher.exe`
- Mover o launcher da Level Up para `_referencia-original\`, fora do pacote
- Refazer os dois pacotes (seu e do jogador) já nesse formato
- Apagar os pacotes antigos

Ao fim disso, você e seus amigos já usam o nosso launcher, e o antigo não atrapalha mais.

### Fase B: API mínima
**É o que destrava metade das telas.**

Quatro endereços em Node: perfil do jogador (nome e patente), quantos estão online, notícias, e o manifesto de arquivos. Ela também mantém a porta 8081 do emulador, que não tem autenticação nenhuma, longe da internet.

### Fase C: as telas que dependem da API
- Perfil no topo, como na captura
- Notícias e eventos
- Contador de jogadores online
- Ícones sociais (só links)

### Fase D: verificação e atualização
- Script que gera o manifesto no servidor
- Verificação ao abrir, com a barra de progresso
- Botão reparar
- Download com retomada

Aqui é onde entra a decisão de hospedagem: os arquivos precisam ficar em algum lugar que aguente o tráfego.

### Fase E: o instalador
**Por último de propósito.** Ele instala o launcher e o jogo, então faz sentido quando os dois estiverem no formato final. Fazer antes significa refazer.

Cinco etapas, como o do concorrente: boas-vindas, destino com verificação de espaço, dependências (Visual C++ e DirectX), download ou cópia local, e conclusão com atalhos.

---

## O que eu preciso de você para seguir

1. **Confirmar se entendi certo** o que está descrito na seção 1.
2. **O nome do projeto.** O concorrente é "WarChaos Begins". O launcher, o instalador e os atalhos vão todos carregar o nome que você escolher, então vale decidir antes da Fase A, para não refazer.
3. **Se pode começar pela Fase A**, que é reorganização e já melhora a vida de todo mundo hoje.
