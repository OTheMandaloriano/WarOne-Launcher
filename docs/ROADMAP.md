# Roadmap

O detalhe de cada função que o launcher ainda vai ganhar, e o que cada uma
exige para existir.

**A ordem de execução não está aqui, e sim em [ESTADO](ESTADO.md).** Este
documento descreve as peças; aquele diz onde estamos e qual é a próxima.
Manter a ordem em dois lugares garante que um dos dois fique errado.

Uma correção de rumo vale registrar: a primeira versão deste roadmap punha
"reparar arquivos" como fase 1 e a API como fase 3. Estava invertido. A API
é mais barata, destrava mais coisas de uma vez (notícias, jogadores online,
perfil, saldo), e monta a mesma infraestrutura HTTP de que o manifesto de
reparo vai precisar depois. Ela passou a ser a primeira.

---

## O que o jogo suporta (levantado no servidor)

Antes de planejar telas, vale saber o que existe de verdade. Isto foi verificado nos módulos do Masterserver e nos arquivos do cliente, não suposto:

**Clãs: sim, completo.** Criar, convidar, responder convite, expulsar, sair, definir papel do membro, listar e editar informações. Existe ranking por pontos de clã (`clanPoints`), que já é gerado no cache `clan_list`.

**Guerra de clã: sim.** Tratada em `gameroom_open`, `gameroom_join`, `gameroom_kick` e `gameroom_leave`, com configuração própria.

**Modos de jogo:**

| Arquivo | Modo |
|---|---|
| `pve_mode` | Cooperativo |
| `rw_survival`, `diff_survival` | Sobrevivência |
| `tdm_mode` | Mata-mata em equipe |
| `ffa_mode` | Todos contra todos |
| `ctf_mode` | Capture a bandeira |
| `dmn_mode` | Dominação |
| `dst_mode` | Destruição |
| `ptb_mode` | Plante a bomba |
| `hnt_mode` | Caçada |
| `stm_mode`, `stm_new_mode` | Storm |

**Canais no servidor:** `pve`, `pvp_newbie` (patente 1 a 10), `pvp_skilled` (11 a 25) e `pvp_pro` (26 a 76).

**No banco:** `accounts` (contas, já usada para banimento), `profiles` (personagens), `clans`, `hwban` (banimento por hardware).

---

## O que cada função exige

Esta é a parte que decide a ordem. Algumas funções são independentes, outras não saem do lugar sem a API.

| Função | Depende de | Esforço |
|---|---|---|
| Reparar arquivos do jogo | um manifesto servido por HTTP | médio |
| Atualizar o launcher | um arquivo de versão servido por HTTP | baixo |
| Atualizar o jogo | manifesto + hospedagem dos arquivos | alto |
| Jogadores online | API | baixo |
| Contas cadastradas | API | baixo |
| Notícias e avisos | API (ou um JSON estático) | baixo |
| Salas abertas | API + leitura do estado do Masterserver | médio |
| Loja e cash | API + decisões de produto | alto |

---

## Reparar arquivos

**Por que vale:** resolve um problema real (arquivo corrompido faz o jogo travar ou fechar sozinho) e é mais simples que atualizar, apesar de usar a mesma base. Quem monta o reparo já tem metade da atualização pronta.

**Como funciona:** o servidor publica um manifesto listando cada arquivo com tamanho e hash.

```json
{
  "versao": "1.11700.452.21500",
  "arquivos": [
    { "caminho": "Bin32Release/Game.exe", "tamanho": 19448200, "sha256": "..." }
  ]
}
```

O launcher percorre a lista, compara o que existe na máquina, e baixa só o que estiver diferente ou faltando.

**Cuidados que valem projetar desde já:**

- Conferir hash de 5,5 GB **leva cerca de 20 segundos**, e não minutos como estava escrito aqui antes. Medido: SHA-256 a 279 MB/s em SSD; num HD comum seriam uns 60 segundos. Verificar o tamanho primeiro continua valendo como otimização, e leva 0,1 s para os 667 arquivos, mas deixou de ser o que decide o desenho.
- **O que decide o desenho é o tamanho do que muda.** Dezessete arquivos carregam 78,7% do peso, e o maior tem 811 MB: mudar uma textura dentro dele faria cada jogador baixar 811 MB. O detalhamento está em [PLANO-ATUALIZACAO-E-VPS](PLANO-ATUALIZACAO-E-VPS.md).
- Precisa poder continuar de onde parou. Ninguém aceita recomeçar um download de 800 MB porque a internet caiu.
- O manifesto deve ser gerado por um script do lado do servidor, nunca à mão.

**Como o original fazia:** o `LUGPatch.exe` tinha o mesmo desenho, mais elaborado. Ele trazia embutidos o `aria2c` (download com várias conexões), o `xdelta3` (aplicar diferenças binárias, para baixar só o pedaço que mudou de cada arquivo) e o `MonoTorrent` (distribuir entre os próprios jogadores). A sequência dele era: ler o estado local, ler o estado desejado, calcular a diferença, escolher os pacotes, baixar, descompactar e aplicar as diferenças.

Nada disso é necessário na primeira versão. Baixar o arquivo inteiro é mais simples e suficiente para um grupo de amigos. O `xdelta` só compensa quando há muitos jogadores e atualizações frequentes.

---

## Atualizar o próprio launcher

**Por que vale:** sem isso, cada correção vira reenvio manual do programa para todo mundo por WhatsApp. É a função que mais economiza trabalho seu.

**Como funciona:** um JSON com a versão mais recente e o endereço do executável. O launcher compara com a própria versão, avisa, baixa e se substitui na próxima abertura.

**Cuidado:** um programa não consegue sobrescrever a si mesmo enquanto roda. O caminho normal é baixar ao lado, fechar, e deixar um pequeno processo trocar os arquivos. Vale testar bem, porque falhar aqui deixa o launcher quebrado na máquina de quem estava usando.

---

## A API e as informações

Aqui entram as áreas que você quer, e todas dependem da mesma base.

**A API mínima**, em Node, com quatro endereços:

| Endereço | Devolve |
|---|---|
| `/online` | Quantos jogadores estão conectados |
| `/contas` | Quantas contas existem |
| `/noticias` | Lista de avisos |
| `/status` | Se os serviços estão de pé |

Os dois primeiros já são fáceis: o emulador tem um `/getonline`, e a contagem de contas é uma consulta ao Mongo. A API existe para não expor a porta 8081 do emulador, que não tem autenticação nenhuma.

**Área de anúncios.** O mais simples que funciona é um JSON que você edita à mão e o launcher exibe. Um painel para escrever notícias é conforto, e pode vir depois.

**Jogadores online e contas cadastradas.** Números pequenos, mas são o que faz o launcher parecer vivo. Valem cedo.

**Salas abertas.** Mais trabalhoso: as salas vivem na memória do Masterserver, e ele não expõe isso hoje. Exige um endpoint novo no lado do servidor. Vale quando o grupo crescer a ponto de "tem alguém jogando?" virar pergunta frequente.

---

## Loja e cash

Deixada para o fim de propósito.

Com moeda do jogo, distribuída por você, é só mais uma tela consumindo a API.

Com dinheiro real, muda a natureza do projeto: deixa de ser servidor privado entre amigos e passa a ser serviço comercial sobre propriedade intelectual de terceiros, com as obrigações que isso traz. Não é impedimento, é uma decisão que merece ser tomada de propósito e não por acidente.

**Sugestão:** construa a loja com moeda do jogo. Se um dia quiser cobrar de verdade, essa é uma conversa separada, e a loja já estará pronta para receber a mudança.

---

## Sobre as telas do launcher original

O original tinha barra de navegação com "Crie sua conta", "Conheça o jogo", "Compre WarCash", fórum e redes sociais, e dois banners promocionais ocupando metade da janela.

Metade disso não faz sentido para um servidor entre amigos: não há campanha de marketing, não há loja, e o cadastro é você quem faz. O espaço rende mais mostrando o que interessa a quem vai jogar agora: quem está online, o que mudou no servidor, e o botão de jogar.

Por isso o layout foi repensado em vez de copiado. As áreas do original que valem trazer são as que carregam informação de verdade: notícias e status.
