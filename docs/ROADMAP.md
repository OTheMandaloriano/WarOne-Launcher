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

## Instalador do jogo

Hoje o cliente é um ZIP de 5,2 GB que a pessoa descompacta onde quiser. Funciona, e
tem três problemas que só aparecem em escala:

**Não há atalho.** Quem descompacta na pasta de Downloads perde o launcher na próxima
faxina do Windows. Um atalho no menu Iniciar resolve, e ninguém cria à mão.

**Não há caminho conhecido.** Sem um lugar padrão, cada instalação está num canto, e
qualquer instrução de suporte vira "procure onde você descompactou".

**Não há desinstalação.** Quem quiser sair leva 5,2 GB no disco até lembrar de apagar
a pasta.

**O que fazer.** [Inno Setup](https://jrsoftware.org/isinfo.php) é gratuito, gera um
`.exe` único e cuida de atalho, pasta padrão, registro e desinstalação. O script é um
arquivo de texto que entra no repositório.

**O que ele não resolve, e é bom saber antes.** Um instalador de 5,2 GB continua sendo
um download de 5,2 GB. O ganho é de organização, não de tamanho. Reduzir o download
depende da comparação por pedaço, descrita abaixo.

**Ordem sugerida:** depois da comparação por pedaço. Um instalador que baixa tudo de
novo a cada versão nova é um instalador que ninguém vai querer rodar duas vezes.

---

## Comparação por pedaço

A verificação de arquivos funciona, e compara **o arquivo inteiro**. Dezessete arquivos
carregam 78,7% do peso do jogo, e o maior tem 811 MB: mudar uma textura dentro dele faz
cada jogador baixar 811 MB.

**O que fazer.** Dividir os arquivos grandes em blocos de alguns megabytes, guardar o
hash de cada bloco no manifesto, e baixar só os blocos que mudaram.

**O que isso custa.** Um manifesto maior (alguns milhares de linhas em vez de
quatrocentas) e suporte a requisição parcial na API, que é o cabeçalho `Range` do HTTP
e o Node já sabe responder.

**Por que vem antes do instalador.** É o que transforma "publicar uma correção" de um
download de gigabytes em um de megabytes. Sem isso, atualizar o servidor é um evento
que ninguém quer promover.

---

## Atualizar o próprio launcher

Uma versão nova do launcher hoje é enviada à mão, e quem não trocar o arquivo continua
com a versão velha sem saber.

**Por que não é só baixar por cima.** O Windows não deixa um programa substituir o
próprio executável enquanto ele roda. O caminho usual é o launcher baixar a versão nova
com outro nome, iniciar um processo pequeno que espera ele fechar, e esse processo fazer
a troca e reabrir.

**O manifesto já tem a metade disso.** A rota de download e a conferência por hash já
existem; falta a dança de troca do arquivo.

---

## Proteger o launcher de edição

**O pedido:** que o cliente não possa editar o launcher, e que exista uma versão de
desenvolvimento e outra de distribuição.

**O que é possível, e o que não é.** Nenhum programa que roda na máquina de outra
pessoa pode impedir que aquela pessoa o modifique: para executar, o código precisa estar
legível para o processador, e quem tem o arquivo tem o código. Empacotar num `.pak`
cifrado, como o jogo faz com os dados, não muda isso: o `.pak` protege *dados*, e o
executável não pode estar cifrado no momento em que executa.

O que se consegue de verdade é **detectar** a modificação, e é o suficiente:

| Recurso | O que dá | O que não dá |
|---|---|---|
| **Assinatura digital** | o Windows recusa o executável alterado e mostra o autor | não impede rodar uma cópia sem assinatura |
| **Verificação pelo servidor** | o servidor recusa login de um launcher cujo hash não bate | não impede a pessoa usar o jogo direto |
| **Ofuscação** | dificulta ler a lógica | atrasa, não impede |

**O que recomendo, nesta ordem:**

1. **Verificação pelo servidor.** O launcher manda o hash do próprio executável ao
   autenticar, e o servidor recusa o que não conhece. É o único que protege o *servidor*,
   que é o que interessa; os outros só protegem o arquivo.
2. **Assinatura digital.** Um certificado de assinatura de código custa algo em torno de
   uma centena de dólares por ano. O ganho maior não é a proteção: é o Windows deixar de
   mostrar o aviso de "editor desconhecido" a cada instalação.

**Sobre duas versões.** Separar o launcher de desenvolvimento do de distribuição já
acontece, e é o que o `EMPACOTAR.ps1` faz: o pacote sai sem credenciais, sem logs e sem
configuração local. O que não existe é um launcher com *funções* diferentes, e vale
perguntar se é preciso: hoje não há nada no launcher que só a equipe deva ver.

---

## Loja e cash

O saldo aparece no perfil, e não há como gastá-lo pelo launcher. A loja do jogo já
funciona por dentro; o que falta é a compra de cash, que exigiria pagamento de verdade e
tudo o que vem junto.

**Ficou de fora de propósito** enquanto o servidor é de amigos. Cobrar muda a natureza
do projeto, e traz obrigações que hoje não existem.

---

## Ideias menores, por ordem de valor

| Ideia | Por quê | Esforço |
|---|---|---|
| **Backup automático do Mongo** | hoje uma corrupção perde tudo, e já aconteceu uma vez neste projeto | baixo |
| **Contas no banco, e não no `config.js`** | criar conta exige reiniciar o serviço, o que derruba todos os jogadores online | médio |
| **Aviso de servidor fora do ar** | quem hospeda descobre pelo grupo, e não pelo servidor | baixo |
| **Códigos de convite** | criar conta hoje é pedir a alguém e esperar | médio |
| **Parar de registrar senha em log** | o log do emulador guarda senha em texto claro | baixo |
| **Certificado próprio para a API** | o atual é do jogo, vencido desde 2016 e de outro domínio: cifra, mas não autentica | baixo |

**As duas primeiras vêm antes de qualquer painel administrativo.** Um painel que cria
contas escrevendo no `config.js` herda o mesmo problema de derrubar quem está jogando.

---

## Sobre as telas do launcher original

O original tinha barra de navegação com "Crie sua conta", "Conheça o jogo", "Compre WarCash", fórum e redes sociais, e dois banners promocionais ocupando metade da janela.

Metade disso não faz sentido para um servidor entre amigos: não há campanha de marketing, não há loja, e o cadastro é você quem faz. O espaço rende mais mostrando o que interessa a quem vai jogar agora: quem está online, o que mudou no servidor, e o botão de jogar.

Por isso o layout foi repensado em vez de copiado. As áreas do original que valem trazer são as que carregam informação de verdade: notícias e status.
