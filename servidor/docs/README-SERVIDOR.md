# Warface em VPS: guia completo

Guia para hospedar o servidor de Warface (build `1.11700.452.21500`, locale BR) numa VPS Windows e liberar acesso para amigos.

Tudo neste guia foi verificado numa instalação real, não deduzido da documentação. Onde algo contraria o README original do emulador, isso está marcado.

---

## 1. Como esse servidor funciona

Entender isso economiza horas de diagnóstico depois. São seis serviços, e a ordem em que sobem importa.

```
                          ┌──────────────────────────┐
   Jogador  ──── TCP ────▶│  XmppServerTcp   :5222   │  login, lobby, chat
   (internet)    5222     │  (TLS)                   │
                          └────────────┬─────────────┘
                                       │ interno :5224 / :5347
                          ┌────────────┴─────────────┐
                          │  Masterservers (4)       │  regras, loja, progressão
                          │  pve / newbie / skilled  │
                          │  / pro                   │
                          └────────────┬─────────────┘
                                       │
                    ┌──────────────────┼──────────────────┐
                    │                  │                  │
           ┌────────┴───────┐  ┌───────┴──────┐  ┌────────┴────────┐
           │  MongoDB       │  │ Componentes  │  │ 4 Dedicados     │
           │  :27017        │  │ WFC e Confe- │  │ UDP 64001-64004 │
           │  perfis, itens │  │ rence :5347  │  │ as partidas     │
           └────────────────┘  └──────────────┘  └─────────────────┘
                                                          ▲
   Jogador  ──────────────── UDP 64001-64004 ─────────────┘
```

**A única porta que o jogador precisa alcançar para entrar é a 5222 (TCP).** As portas UDP `64001-64004` são necessárias só quando ele entra numa partida.

Duas consequências práticas:

- O jogador consegue logar e ficar no lobby, mas nunca entrar em partida, se você abrir só a 5222. É o sintoma mais confuso de configurar errado.
- As portas `27017`, `5224`, `5347` e `8081` são conversas internas entre os serviços. Nenhuma delas pode sair da máquina. A seção 7 explica o que acontece se saírem.

### Ordem de inicialização

Esta ordem é obrigatória, e o README original do emulador traz uma ordem diferente que não funciona:

```
1. MongoDB          (todos dependem dele)
2. XmppServerTcp    (os componentes se conectam nele)
3. ComponentConference
4. ComponentWFC
5. Caches do jogo   ← pré-requisito, veja abaixo
6. Masterservers
7. Servidores dedicados
```

**Sobre o passo 5:** os Masterservers precisam de três caches gravados no MongoDB (`shop`, `clan_list`, `missions_pve`). Sem eles, o Masterserver sobe, conecta no banco e entra num laço infinito repetindo `Cache 'shop' get hash failed`. Ele nunca fica online e nenhum canal aparece para o jogador. O `INICIAR-SERVIDOR.bat` confere e gera o que faltar sozinho. O `missions_pve` leva vários minutos na primeira vez.

---

## 2. Escolhendo a VPS

### O que realmente importa

**Localização, acima de tudo.** É um FPS: a latência define se o jogo é divertido ou injogável. Se os seus amigos estão no Brasil, contrate em São Paulo. Uma VPS barata nos Estados Unidos adiciona 120 ms ou mais e arruína a experiência, por mais rápida que a máquina seja. Esse é o único item em que não vale economizar.

### Requisitos medidos

Estes números vêm de medição na instalação real, não de estimativa:

| Recurso | Mínimo | Confortável | Observação |
|---|---|---|---|
| RAM | 4 GB | 8 GB | Os serviços em repouso somam 567 MB. Cada dedicado sobe bastante durante uma partida. Some o consumo do próprio Windows Server (1,5 a 2 GB). |
| CPU | 2 vCPU | 4 vCPU | O teste rodou num i3 de 2 núcleos com folga. Os dedicados são de 2015 e usam pouco. |
| Disco | 40 GB | 60 GB | O jogo ocupa 5,5 GB e o emulador 430 MB, mas o Windows Server sozinho come 20 a 30 GB. |
| Sistema | Windows Server 2019 | Windows Server 2022 | Precisa ser Windows. O emulador roda em Linux com Wine, mas os dedicados são executáveis do CryEngine e dão muito trabalho. |
| Banda | 1 TB/mês | qualquer | Um FPS consome pouco: algo entre 50 e 150 kbps por jogador. Dez amigos jogando o dia inteiro não chegam perto de 1 TB. |

### Cuidados na contratação

- **Windows custa mais caro** que Linux por causa da licença, normalmente de 10 a 20 dólares a mais por mês. Alguns provedores cobram a licença à parte, então confira o preço final.
- **IP fixo (dedicado).** Sem IP fixo, o endereço muda e você precisa reconfigurar e reenviar o atalho para todos os amigos toda vez.
- **Confira se o provedor libera portas altas UDP.** A maioria libera, mas alguns provedores mais baratos filtram UDP para conter abuso. Pergunte antes de pagar: você precisa de UDP nas portas 64001 a 64004.
- **Cuidado com "vCPU compartilhada" muito barata.** Para servidor de jogo, oscilação de CPU vira travamento em partida.

### Uma alternativa antes de gastar

Se os amigos são poucos e você não se importa em deixar o PC ligado, dá para servir da sua própria máquina abrindo as portas no roteador. Sai de graça e a latência costuma ser melhor. Os pontos ruins são o IP residencial que muda, o PC precisar ficar ligado, e expor a sua rede doméstica. Todo o resto deste guia funciona igual, trocando "VPS" por "seu PC".

---

## 3. Instalação na VPS, passo a passo

### 3.1 Copiar os arquivos

Conecte na VPS por RDP (Conexão de Área de Trabalho Remota) e crie a pasta:

```
C:\WarfaceServer\
```

Envie os dois pacotes para lá e extraia:

| Pacote | Extrair para | Resultado |
|---|---|---|
| `Warface-Cliente.zip` | `C:\WarfaceServer\` | `C:\WarfaceServer\Warface\` |
| `Warface-Servidor.zip` | `C:\WarfaceServer\` | `IgEmulator\`, `_scripts\` e os `.bat` |

Ao terminar, a pasta deve estar assim:

```
C:\WarfaceServer\
├── CONFIGURAR.bat
├── FIREWALL.bat
├── INICIAR-SERVIDOR.bat
├── PARAR-SERVIDOR.bat
├── VERIFICAR-SAUDE.bat
├── IgEmulator\
├── Warface\
└── _scripts\
```

**Sim, a VPS precisa do jogo inteiro (5,5 GB).** Os servidores dedicados são o próprio `Game.exe` rodando em modo servidor: eles carregam os mapas e as regras dos mesmos arquivos que o cliente usa. Não dá para enxugar sem quebrar as partidas.

**Como transferir 5,5 GB:** o jeito mais simples é subir o ZIP para o Google Drive ou o MEGA e baixar de dentro da VPS pelo navegador. Arrastar pela janela do RDP funciona, mas é lento e cai no meio do caminho com frequência.

### 3.2 Configurar

Clique duas vezes em `CONFIGURAR.bat`.

Ele detecta o IP público, grava esse endereço onde é necessário e confere o resto. Se a detecção automática falhar, rode informando o IP:

```powershell
.\_scripts\CONFIGURAR.ps1 -Ip 203.0.113.9
```

**O que esse script resolve, e por que é o passo mais importante.** Quando um jogador entra em partida, o Masterserver responde a ele com o endereço do servidor dedicado. Esse endereço sai de um mapeamento chamado `dedicated_hosts`, que traduz o nome da máquina para um IP. Se o nome da sua VPS não estiver nesse mapa, acontece o seguinte:

```
[dedicated@warface/3][Setserver]:Host 'NOME-DA-VPS' is unknown
```

E aí o Masterserver manda o nome cru da máquina para o jogador, que não consegue resolver. O lobby continua funcionando perfeitamente, o que faz parecer problema de firewall ou do cliente. É o `dedicated_hosts`.

Pior: se ficar mapeado para `127.0.0.1` (que é o correto quando você joga sozinho na própria máquina), cada jogador vai tentar conectar em si mesmo.

### 3.3 Firewall

Clique com o botão direito em `FIREWALL.bat` e escolha "Executar como administrador".

Ele abre a TCP 5222 e as UDP 64001-64004, e **bloqueia explicitamente** as portas internas. Esse bloqueio explícito não é redundante: o MongoDB e o Node costumam criar regras de liberação sozinhos na primeira execução, naquele aviso do firewall que aparece na tela e que as pessoas aceitam sem ler.

Se a sua VPS tiver um firewall no painel do provedor (a maioria tem), replique as mesmas regras lá. Os dois precisam permitir.

### 3.4 Criar as contas dos amigos

Uma conta por pessoa. Abra o PowerShell na pasta `_scripts` e rode:

```powershell
.\CRIAR-CONTA.ps1 -Numero 2 -Apelido "Joao"
.\CRIAR-CONTA.ps1 -Numero 3 -Apelido "Ana"
.\CRIAR-CONTA.ps1 -Numero 4 -Apelido "Pedro" -Senha "senhaescolhida"
```

Sem o `-Senha`, o script sorteia uma senha forte.

O número precisa ser único por pessoa: é a identidade do jogador no servidor, o que separa o personagem, os itens e o progresso de cada um. Reserve o `1` para você.

Cada execução cria a pasta `_contas\<Apelido>\` com dois arquivos: o `CONECTAR.vbs` já preenchido com o login, a senha e o IP do servidor, e um `DADOS-DE-ACESSO.txt` com as mesmas informações em texto.

As contas passam a valer depois de reiniciar o servidor.

### 3.5 Ligar

Clique duas vezes em `INICIAR-SERVIDOR.bat`.

Ele sobe os serviços na ordem certa e confere um por um antes de passar para o próximo. Na primeira execução vai gerar os caches, e o `missions_pve` leva vários minutos.

Quando terminar, rode `VERIFICAR-SAUDE.bat`. Ele diz o que está no ar, quantos jogadores estão online e o que ainda precisa de atenção.

---

## 4. O que enviar para cada amigo

Três coisas:

| O que | Tamanho | De onde vem |
|---|---|---|
| `Warface-Cliente.zip` | ~5 GB | O mesmo pacote que você subiu na VPS |
| `Warface-Amigo.zip` | alguns KB | Instruções e o ajuste do arquivo hosts |
| `CONECTAR.vbs` | 3 linhas | Individual, gerado pelo `CRIAR-CONTA.ps1` |

O `CONECTAR.vbs` é **pessoal**: contém o login e a senha daquele amigo. Mande no privado, não no grupo.

Os dois ZIPs são iguais para todos, então suba uma vez no Google Drive ou MEGA e mande o mesmo link para todo mundo.

### O ajuste do arquivo hosts

O `Warface-Amigo.zip` traz um `AJUSTAR-HOSTS.bat`. Vale explicar por que ele existe, porque não está em nenhum README e é fácil achar que é desnecessário.

O cliente do Warface tenta falar com os servidores oficiais da Level Up ao iniciar. Esses servidores foram desligados anos atrás, então as chamadas ficam penduradas esperando resposta, e o jogo demora muito na tela inicial ou trava. Apontar esses domínios para `127.0.0.1` faz a chamada falhar na hora e o cliente seguir em frente.

Repare que o destino é `127.0.0.1` mesmo, e **não** o IP do seu servidor. Não estamos redirecionando nada para lá: estamos cortando a chamada.

Sua própria máquina já tem essas entradas, provavelmente colocadas pelo instalador original.

---

## 5. Operação do dia a dia

| Ação | Como |
|---|---|
| Ligar | `INICIAR-SERVIDOR.bat` |
| Desligar | `PARAR-SERVIDOR.bat` |
| Ver como está | `VERIFICAR-SAUDE.bat` |
| Adicionar amigo | `_scripts\CRIAR-CONTA.ps1 -Numero N -Apelido "Nome"` e reiniciar |
| Ver os logs | pasta `_logs\` |

**Sobre o `PARAR-SERVIDOR.bat`:** ele identifica os processos pelo caminho do executável e só encerra os desta instalação. Isso é diferente de um `taskkill /f /im node.exe`, que derruba qualquer programa da máquina que use Node. Se você rodar outras coisas na mesma VPS, essa diferença importa.

### Para o servidor subir sozinho ao ligar a VPS

Abra o Agendador de Tarefas e crie uma tarefa com:

- Disparador: "Ao iniciar o computador", com 2 minutos de atraso
- Ação: iniciar `C:\WarfaceServer\INICIAR-SERVIDOR.bat`
- Marque "Executar estando o usuário conectado ou não"

O atraso é necessário: o serviço de rede do Windows demora a ficar pronto, e sem ele o MongoDB falha ao abrir a porta.

### Backup

O que importa preservar são os perfis dos jogadores, que ficam no MongoDB:

```
C:\WarfaceServer\IgEmulator\MongoDb\db\
```

Com o servidor **desligado**, copie essa pasta inteira. Com o servidor ligado a cópia sai inconsistente. Vale fazer de vez em quando, principalmente antes de mexer em qualquer configuração.

---

## 6. Quando algo não funciona

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| Canais não aparecem, log repetindo `Cache ... get hash failed` | Caches não gerados | Deixe o `INICIAR-SERVIDOR.bat` terminar; o `missions_pve` demora |
| Amigo não conecta de jeito nenhum | Porta 5222 fechada | Confira o firewall do Windows **e** o do painel do provedor |
| Entra no lobby, partida nunca abre | `dedicated_hosts` errado, ou UDP fechada | Rode `VERIFICAR-SAUDE.bat`; ele aponta exatamente isso |
| Servidor não sobe, reclama de porta ocupada | Outra instância rodando | `PARAR-SERVIDOR.bat` e tente de novo |
| Jogo do amigo fecha sozinho ao abrir | Falta Visual C++ 2010 x86 ou DirectX 9 | Instale os dois na máquina dele (versão x86, mesmo em Windows 64 bits) |
| Tudo certo mas ninguém entra | Serviço caiu depois de subir | `VERIFICAR-SAUDE.bat` e veja os `.err` em `_logs\` |

O `VERIFICAR-SAUDE.bat` cobre a maioria desses casos e diz qual é o problema em vez de só mostrar números.

---

## 7. Segurança

Esta seção não é formalidade. O emulador foi feito para rodar em rede local e tem escolhas que ficam perigosas quando a máquina está na internet.

### A porta 8081 nunca pode ser exposta

O `XmppServerTcp` abre uma API HTTP na porta 8081, **sem autenticação nenhuma**. Quem alcança essa porta consegue, sem senha:

| Endereço | O que faz |
|---|---|
| `/settoken` | Cria um acesso válido para qualquer número de jogador, ou seja, entra como qualquer um |
| `/getaccount` | Devolve o login, a **senha** e o token de qualquer jogador online |
| `/kick` | Derruba qualquer jogador |
| `/getonline` | Lista quantos estão online |

Ela precisa continuar escutando apenas em `127.0.0.1`, que é como vem de fábrica. O `FIREWALL.bat` bloqueia essa porta e o `VERIFICAR-SAUDE.bat` avisa se ela ficar exposta.

Curiosidade que reforça o cuidado: o código lê uma configuração chamada `allowedIps`, que existiria para restringir o acesso a essa API, mas o valor lido nunca é usado em lugar nenhum. A proteção parece existir e não existe.

### Por que contas fixas, e não o sistema de token

O fluxo original do emulador é: o cliente chama `/settoken` na 8081 para registrar um acesso temporário e depois faz login. Isso funciona na sua máquina, onde tudo é `127.0.0.1`, mas numa VPS exigiria expor a 8081 para os amigos, com todos os problemas acima.

Por isso este guia usa contas fixas gravadas no servidor. O amigo faz login direto na 5222 com login e senha, e a 8081 nunca sai da máquina. Testado e confirmado funcionando.

As contas dos jogadores ficam restritas ao "listener 1", que é a porta pública. As contas internas `masterserver` e `dedicated` ficam restritas ao "listener 0", que só escuta em `127.0.0.1`. É isso que impede um jogador de tentar se autenticar como servidor e ganhar privilégios.

### Senhas que já são públicas

As senhas dos serviços internos (`masterserver`, `dedicated` e as dos componentes) vêm no código do emulador, que é público no GitHub. Não são secretas e não adianta trocá-las. O que protege é o fato de essas contas só aceitarem conexão de `127.0.0.1`. Mais um motivo para não expor as portas internas.

### O resto

- **RDP (porta 3389)** é o alvo mais atacado de uma máquina Windows exposta. Se o painel do seu provedor permitir, restrinja o acesso ao seu próprio IP. Use senha longa de administrador.
- **Node v13.14.0**, que vem embutido no emulador, saiu em 2020 e não recebe correções de segurança há anos. Trocar por uma versão nova provavelmente quebra o emulador, que usa bibliotecas antigas. O jeito de conviver com isso é não expor nada além da 5222.
- **MongoDB sem autenticação.** Vem assim de fábrica. Escuta só em `127.0.0.1`, o que é suficiente, desde que a porta continue fechada.
- **Mantenha privado.** Divulgar o IP publicamente atrai varredura automática. É um servidor entre amigos: trate como tal.

---

## 8. Correções aplicadas

Coisas que estavam erradas na instalação original e foram corrigidas nos scripts. Registro aqui caso você compare com o material original e estranhe a diferença.

**Portas 66001 e 67001 são inválidas.** O `DedicatedServersStart.bat` original pede essas portas para dois dos quatro dedicados. O máximo de uma porta é 65535, então elas sofrem truncamento de 16 bits: verificado na prática, `66001` abriu a porta **465**, que é uma porta privilegiada de sistema (SMTPS). Os scripts deste pacote usam `64001` a `64004`.

**A ordem do README original não funciona.** Ele manda subir os componentes antes do MongoDB e do XMPP, mas eles dependem dos dois.

**Os caches são obrigatórios, não opcionais.** O README original os apresenta como um passo qualquer. Sem eles os Masterservers nunca ficam online.

**O caminho do `Cache(...)(Shop).bat` está errado no README original.** Ele fica em `IgEmulator\Tools\`, e não na raiz do `IgEmulator\`.

**O `dedicated_hosts` vinha com máquinas de outra pessoa.** O arquivo trazia `DESKTOP-5M4DJET` e `WIN-84FCDFMO73M` apontando para IPs de rede local que não existem aqui. O `CONFIGURAR.bat` acrescenta a sua máquina.

---

## 9. Referência rápida

### Portas

| Porta | Protocolo | Quem usa | Exposta? |
|---|---|---|---|
| 5222 | TCP | Login, lobby, chat | **Sim**, obrigatória |
| 64001-64004 | UDP | Partidas | **Sim**, obrigatória |
| 27017 | TCP | MongoDB | Não, nunca |
| 5224 | TCP | XMPP interno | Não, nunca |
| 5347 | TCP | Componentes | Não, nunca |
| 8081 | TCP | API sem autenticação | Não, nunca |

### Arquivos de configuração

| Arquivo | Para que serve |
|---|---|
| `IgEmulator\XmppServerTcp\config.js` | Portas de escuta e contas dos jogadores |
| `IgEmulator\Masterserver\config.json` | `dedicated_hosts` e regras do jogo |
| `IgEmulator\ComponentWFC\config.json` | Conexão do componente |
| `IgEmulator\ComponentConference\config.json` | Conexão do componente |
| `_scripts\_comum.ps1` | Versão, locale, canais e portas usados pelos scripts |
| `_scripts\servidor-ip.txt` | IP gravado pelo `CONFIGURAR.bat` |

Todo script que edita configuração faz backup (`.bak`) antes e confere se o arquivo continua válido depois. Se a edição quebrar algo, o backup é restaurado sozinho.

### Trocar de build do jogo

Se um dia trocar a versão, edite `_scripts\_comum.ps1`:

```powershell
$Global:WFVersao = '1.11700.452.21500'
$Global:WFLocale = 'br'
```

Todos os scripts leem daí. Depois apague os caches antigos do MongoDB para forçar a regeração.
