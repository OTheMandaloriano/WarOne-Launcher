# Plano: atualização de arquivos, VPS e o que vem depois

Escrito em 26/08/2026, depois de medir a instalação em vez de estimar.
Os números abaixo mandam nas decisões do resto do documento.

---

## Os números que decidem tudo

| Medida | Valor | Como foi obtido |
|---|---|---|
| Arquivos do jogo | **667** | varredura de `Warface\` |
| Tamanho | **5,5 GB** | idem |
| Arquivos acima de 100 MB | **17**, e são **78,7% do peso** | distribuição por faixa |
| Maior arquivo | `Objects_Other.pak`, **811 MB** | idem |
| Velocidade de SHA-256 | **279 MB/s** | 296 MB em 1,1 s, SSD |
| Conferir o jogo inteiro por hash | **~20 segundos** | derivado da medida acima |
| Só olhar tamanho e data dos 667 | **0,1 segundo** | varredura cronometrada |
| RAM do servidor completo, em repouso | **872 MB** | 19 processos somados |
| CPU do servidor, em repouso | **5,2% de um núcleo** | 10 s de amostragem |
| Disco: jogo + emulador | **5,91 GB** | soma das pastas |

### Duas conclusões que mudam o desenho

**Conferir os arquivos é barato, e o roadmap dizia o contrário.** Estava
escrito lá que "conferir hash de 5,5 GB leva minutos", e que por isso era
preciso filtrar por tamanho antes. **São 20 segundos.** Num HD comum, em
vez de SSD, seriam uns 60. O filtro por tamanho continua valendo como
otimização, mas deixou de ser a coisa que decide o desenho.

**O problema real não é conferir, é o tamanho do que muda.** Dezessete
arquivos carregam quase 80% do peso, e o maior tem 811 MB. Se uma única
textura mudar dentro do `Objects_Other.pak`, um cliente ingênuo baixa 811
MB para receber talvez 2 MB de mudança. **É esse o problema a resolver,
não a verificação.**

---

## Como a atualização vai funcionar

### A peça central: o manifesto

O servidor publica uma lista do que o jogo deve conter:

```json
{
  "versao": "1.11700.452.21500",
  "gerado": "2026-08-26T14:00:00Z",
  "arquivos": [
    { "caminho": "Game/Objects_Other.pak", "tamanho": 850812928, "sha256": "a1b2..." },
    { "caminho": "Bin32Release/Game.exe",  "tamanho": 19448200,  "sha256": "c3d4..." }
  ]
}
```

O launcher baixa esse arquivo (uns 100 KB), compara com o que existe no
disco e sabe exatamente o que está faltando, sobrando ou diferente.

**O manifesto é gerado por script, nunca à mão.** Um `GERAR-MANIFESTO.ps1`
percorre a pasta do jogo e escreve o JSON. Rodar isso vira parte de
publicar uma atualização.

### A verificação, em duas passadas

1. **Passada barata (0,1 s):** compara tamanho. Um arquivo com tamanho
   diferente do manifesto já está errado, sem precisar ler o conteúdo.
2. **Passada cara (20 s):** confere o hash do que passou pela primeira.

Na prática, quando nada mudou, a primeira passada resolve quase tudo e a
segunda confirma. É rápido o suficiente para rodar toda vez que o
launcher abre, sem irritar ninguém.

### O download: onde está a decisão difícil

Aqui há duas estratégias, e a diferença entre elas é grande.

#### Opção A: baixar o arquivo inteiro

Simples de construir e de entender. O launcher baixa o arquivo diferente
por completo, com retomada de onde parou.

**O custo:** mexer em uma arma dentro do `Objects_Weapons.pak` obriga cada
jogador a baixar 365 MB.

#### Opção B: baixar só a diferença (delta binário)

É o que o launcher original fazia. Ele trazia o `xdelta3` embutido: o
servidor calcula a diferença entre a versão antiga e a nova de cada
arquivo, e o cliente baixa só esse pedaço, aplicando-o em cima do que já
tem.

**O ganho:** aquela mesma mudança de arma vira um download de poucos MB.

**O custo:** o servidor precisa guardar um delta para cada par de versões,
o processo de publicar fica mais complexo, e o cliente precisa do
`xdelta3` junto.

#### A recomendação

**Comece pela A, com o desenho preparado para a B.**

O motivo é honesto: enquanto o jogo não mudar, nenhuma das duas é
exercitada. E o jogo só muda quando **você** mudar alguma coisa, porque
não há mais uma Level Up publicando atualizações. Na prática as mudanças
serão em arquivos de configuração e nos `.pak` pequenos, não nos gigantes.

O que "preparado para a B" significa concretamente: o manifesto já
prevê um campo opcional de deltas por arquivo, e o launcher, ao encontrar
um, usa; ao não encontrar, baixa inteiro. Assim a opção B entra depois sem
refazer nada.

### Retomar de onde parou

Isso não é enfeite: com arquivos de 811 MB, uma queda de conexão sem
retomada significa recomeçar do zero. O download precisa usar o cabeçalho
`Range` do HTTP e gravar em arquivo temporário, renomeando só no fim.

### O que você vai precisar

| Item | Por quê |
|---|---|
| Um lugar para hospedar os arquivos | O jogo tem 5,5 GB; ver a seção de banda |
| `GERAR-MANIFESTO.ps1` | Produz o JSON a cada publicação |
| Uma rota `/manifesto` na API | Já temos a API de pé; é mais uma rota |
| Espaço para as versões antigas | Só se for pela opção B |

---

## Dá para testar tudo localmente antes da VPS?

**Sim, e é assim que deve ser feito.** Nada disso precisa de VPS para ser
validado.

O plano de teste local:

1. **Servidor de arquivos na sua máquina.** A API já serve HTTP. Ela pode
   servir a pasta de arquivos e a rota `/manifesto` em desenvolvimento.
2. **Uma segunda cópia do jogo**, em outra pasta, fazendo o papel de "o
   cliente do amigo".
3. **Quebrar de propósito** e ver o launcher consertar:
   - apagar um arquivo pequeno
   - trocar bytes de um arquivo grande (simula corrupção)
   - deixar um arquivo com tamanho certo mas conteúdo errado (só o hash
     pega esse)
4. **Simular internet ruim.** Derrubar a rede no meio do download e
   confirmar que ele retoma em vez de recomeçar.

Só depois que isso tudo passar é que a VPS entra, e aí o que muda é
apenas o endereço.

---

## A VPS: o que contratar

### Medido, não estimado

O servidor completo, **em repouso**, consome **872 MB de RAM** e **5,2% de
um núcleo**. Isso é pouco, e é a parte fácil.

A parte que exige folga é a partida: cada servidor dedicado ocioso usa 81
MB, mas um dedicado **com partida acontecendo** carrega o mapa e sobe
bastante. Não deu para medir isso aqui sem gente jogando, então trato como
estimativa e digo que é estimativa.

### Recomendação

| Recurso | Mínimo | Recomendado | Por quê |
|---|---|---|---|
| RAM | 4 GB | **8 GB** | 872 MB em repouso, mais os mapas carregados nas partidas |
| CPU | 2 núcleos | **4 núcleos** | Ocioso é 5%, mas cada partida usa um núcleo de verdade |
| Disco | 20 GB | **40 GB SSD** | 5,91 GB de jogo e emulador, mais Windows, logs e folga |
| Sistema | Windows Server 2019 ou 2022 | | O emulador e o jogo são Windows; não roda em Linux sem camadas que não valem a pena |
| Banda | ver abaixo | | É o item que costuma surpreender na conta |

**Comece com 8 GB.** Se sobrar muito, dá para reduzir depois; se faltar no
meio de uma partida, o servidor cai com gente dentro.

### Banda: o ponto que surpreende

Jogar consome pouco: um jogo de tiro como esse fica na casa de dezenas de
kbps por jogador. Dez amigos jogando não fazem cócegas numa VPS.

**O que pesa é hospedar o download do jogo.** Se a VPS servir os 5,5 GB,
cada amigo que instalar do zero consome 5,5 GB de tráfego. Dez amigos são
55 GB, e muita VPS barata tem franquia mensal de 1 a 2 TB, com cobrança
por excedente.

**Sugestão:** sirva o download **de fora da VPS**. O jogo completo pode
ficar num armazenamento barato de objetos (o Cloudflare R2 não cobra
saída, por exemplo) ou até num Google Drive para a instalação inicial. A
VPS serve só o manifesto e as atualizações pequenas, que é tráfego
irrisório.

Isso também deixa a VPS mais estável: um amigo baixando 5,5 GB não
concorre com quem está jogando.

### Antes de contratar

Confira se o provedor permite portas de jogo abertas e se a máquina é
mesmo dedicada, não compartilhada com dezenas de outros. Uma VPS barata
com CPU compartilhada engasga em partida, e o sintoma é lag que ninguém
consegue explicar.

---

## O caminho completo, em ordem

Cada etapa é útil sozinha. Nenhuma depende de a seguinte existir.

### 1. Notícias e jogadores online no launcher

**Estado:** a API já serve os dados; falta a tela consumir.

**Por que primeiro:** é a menor tarefa que muda a sensação de uso, e não
depende de decisão nenhuma.

### 2. Contas no banco, em vez do `config.js`

**Por que importa mais do que parece:** hoje as contas ficam num arquivo
que o XmppServerTcp lê ao iniciar. Criar uma conta exige **reiniciar o
serviço, e isso derruba todos os jogadores online**.

Enquanto for assim, qualquer painel de administração vai ter esse defeito
embutido, e cadastrar um amigo às oito da noite significa interromper a
partida dos outros. A coleção `accounts` já existe no MongoDB, hoje usada
só para banimento.

**Deve vir antes do painel**, e não depois.

### 3. Manifesto, verificar e reparar

O que está descrito em detalhe acima. Resolve arquivo corrompido, que hoje
faz o jogo fechar sozinho sem explicação nenhuma.

### 4. Atualizar o próprio launcher

Um JSON com a versão mais recente e o endereço do executável novo. Sem
isso, cada correção vira reenvio manual por WhatsApp para todo mundo.

**Cuidado conhecido:** um programa não consegue se sobrescrever enquanto
roda. O caminho é baixar ao lado, fechar, e deixar um processo pequeno
trocar os arquivos.

### 5. Instalador

Para o amigo não precisar extrair ZIP nem ler instrução. O instalador
original da Level Up usava Inno Setup, que é gratuito e faz exatamente
isso.

### 6. Painel de administração

Criar contas, ver quem está online, banir, dar itens. Depende do item 2
para não derrubar ninguém a cada cadastro.

### 7. Loja e cash

Com moeda do jogo, é mais uma tela sobre a API. Com dinheiro real, muda a
natureza do projeto: deixa de ser servidor entre amigos e passa a ser
serviço comercial sobre propriedade intelectual de terceiros, com as
obrigações que isso traz.

**Sugestão:** construa com moeda do jogo. Se um dia quiser cobrar, essa é
uma conversa separada, e a loja já estará pronta.

---

## Ideias que ainda não estavam no plano

### Backup automático do banco

**Prioridade alta, esforço baixo.** As contas e os perfis são a única
coisa insubstituível do projeto. O jogo dá para baixar de novo; o
progresso de quem jogou seis meses, não.

Um `mongodump` diário para uma pasta com data resolve. Vale mais que
metade das funcionalidades desta lista, e leva uma tarde.

### Aviso quando o servidor cai

Se a VPS reiniciar de madrugada, você descobre quando um amigo reclamar.
Um script que consulta a API a cada poucos minutos e avisa (Telegram, ou
um e-mail) fecha esse buraco.

A API `/status` já existe e devolve exatamente o que esse vigia precisa.

### Receber os travamentos dos jogadores

**Prioridade baixa, mas barato quando a API ja existe.** Quando um amigo
tiver o jogo travando, hoje a unica saida e ele descrever o que
aconteceu. O minidump que explica o travamento fica na maquina dele, em
`%LOCALAPPDATA%\CrashRpt`, e ninguem olha.

O caminho natural: o launcher percebe que o jogo morreu cedo demais,
acha o minidump mais recente e oferece enviar para uma rota da API. Com
ele em maos, da para ler a excecao, o endereco e a pilha, que foi
exatamente como o travamento do `ddraw.dll` foi diagnosticado aqui.

**O que nao funciona:** apontar o `sys_crashserver_url` do `system.cfg`
para um servidor nosso. Essa linha nao e lida por ninguem, e o teste
esta em [DESCOBERTAS](DESCOBERTAS.md).

### Convite em vez de cadastro manual

Em vez de você criar cada conta na mão, gerar um código de convite que o
amigo usa uma vez para escolher o próprio login e senha. Menos trabalho
para você e menos senha trafegando por WhatsApp.

### Não mandar log com senha dentro

Descoberto na investigação da API: **o servidor grava as senhas em texto
claro no log** (`AuthInfo login:X password:Y`). Log é justamente o arquivo
que se manda para alguém quando se pede ajuda.

Duas saídas, e a segunda é melhor: mascarar na hora de gravar, ou fazer o
`VERIFICAR-SAUDE` mascarar ao exportar. A primeira mexe no emulador; a
segunda é nossa e resolve o caso real.

### Uma segunda conta de teste, sempre

Hoje testar login usa a conta 1, que é a sua. Uma conta separada evita
que um teste mal-acabado mexa no seu perfil.

---

## O que eu não recomendo

**Distribuir entre os jogadores por torrent.** O launcher original fazia
isso, com o `MonoTorrent` embutido. Só compensa com muitos jogadores e
atualizações frequentes. Para um grupo de amigos, é complexidade sem
retorno.

**Injetar a `helper.dll` no cliente para o aviso "Too many apps".** Já
resolvido de outro jeito, e o motivo está em
[DESCOBERTAS](DESCOBERTAS.md): o jogo é de 32 bits, o launcher é de 64, e
injeção entre arquiteturas é o padrão que antivírus tratam como malware.

**Reescrever o emulador.** Ele tem defeitos reais (a porta 8081 sem
autenticação, as senhas no log, as contas em arquivo). Todos têm
contorno. Reescrever custaria meses e traria defeitos novos.
