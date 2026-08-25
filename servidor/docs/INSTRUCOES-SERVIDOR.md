# Passo a passo: do zero ao servidor funcionando

Escrito para seguir do começo ao fim, sem precisar saber nada de servidor. Se você só quer a referência técnica, ela está em [README-SERVIDOR.md](README-SERVIDOR.md).

---

## Antes de tudo: o que você precisa ter

**Uma VPS Windows.** Se ainda não contratou, veja a seção "Escolhendo a VPS" mais abaixo antes de comprar.

**Os três pacotes**, que estão em `D:\WF-Deploy\pacotes\`:

| Arquivo | Tamanho | Para quê |
|---|---|---|
| `Warface-Cliente.zip` | 5,2 GB | O jogo. Vai para a VPS **e** para cada amigo. |
| `Warface-Servidor.zip` | 44 MB | O emulador e os programas. Só para a VPS. |
| `Warface-Amigo.zip` | 3 KB | O instalador do amigo. Só para os amigos. |

---

## Entenda uma coisa antes de começar

O jogo e o servidor **não são programas diferentes**. O servidor de partidas é o próprio `Game.exe` rodando em modo servidor.

Por isso a VPS precisa dos dois pacotes na mesma pasta: o `Warface-Servidor.zip` traz o cérebro (login, lobby, loja, progressão), e o `Warface-Cliente.zip` traz os mapas, as armas e as regras que o servidor de partida carrega.

É por isso que a VPS precisa dos 5,2 GB, e não só dos 44 MB.

---

## Como a pasta fica na VPS

Este é o resultado final. Guarde esta imagem na cabeça, porque tudo depende de estar exatamente assim:

```
C:\WarfaceServer\                    ← você cria esta pasta
│
├── INSTALAR-TUDO.bat                ← do Warface-Servidor.zip
├── INICIAR-SERVIDOR.bat             ← do Warface-Servidor.zip
├── PARAR-SERVIDOR.bat               ← do Warface-Servidor.zip
├── VERIFICAR-SAUDE.bat              ← do Warface-Servidor.zip
├── CONFIGURAR.bat                   ← do Warface-Servidor.zip
├── FIREWALL.bat                     ← do Warface-Servidor.zip
├── README-SERVIDOR.md               ← do Warface-Servidor.zip
│
├── IgEmulator\                      ← do Warface-Servidor.zip
│   ├── NodeJs\
│   ├── MongoDb\
│   ├── XmppServerTcp\
│   ├── Masterserver\
│   └── ...
│
├── Warface\                         ← do Warface-CLIENTE.zip
│   ├── Bin32Release\
│   │   ├── Game.exe
│   │   └── DedicatedServer.exe
│   ├── Game\
│   └── ...
│
├── _scripts\                        ← do Warface-Servidor.zip
├── _logs\                           ← criada sozinha ao ligar
└── _contas\                         ← criada sozinha ao criar as contas
```

**A regra é uma só:** `IgEmulator\` e `Warface\` precisam ser irmãs, dentro da mesma pasta. Se uma ficar dentro da outra, ou em pastas diferentes, nada funciona.

---

## Parte 1: Preparar a VPS

### 1.1 Entrar na VPS

No seu computador, abra o menu Iniciar, digite **Conexão de Área de Trabalho Remota** e abra.

Coloque o IP da VPS, o usuário (normalmente `Administrator`) e a senha que o provedor mandou por e-mail.

Vai abrir uma janela com a área de trabalho da VPS dentro. É como se fosse outro computador. Tudo que você fizer daqui em diante é **dentro dessa janela**.

### 1.2 Criar a pasta

Na VPS, abra o Explorador de Arquivos, vá no disco `C:` e crie uma pasta chamada `WarfaceServer`.

### 1.3 Levar os arquivos para a VPS

Você precisa levar dois ZIPs (5,2 GB e 44 MB) do seu computador para a VPS.

**O jeito que funciona bem:** suba os dois para o Google Drive ou MEGA a partir do seu computador. Depois, dentro da VPS, abra o navegador, entre na sua conta e baixe.

**O jeito que parece mais fácil mas dá dor de cabeça:** arrastar pela janela do Área de Trabalho Remota. Funciona para arquivos pequenos, mas com 5 GB costuma travar no meio e você perde o progresso.

### 1.4 Extrair

Dentro da VPS, clique com o botão direito em cada ZIP e escolha "Extrair Tudo". Extraia os **dois** para `C:\WarfaceServer\`.

Ao terminar, confira: dentro de `C:\WarfaceServer\` você precisa ver a pasta `IgEmulator`, a pasta `Warface`, e vários arquivos `.bat`. Se estiver assim, está certo.

> **Erro comum:** o Windows às vezes cria uma pasta a mais, ficando `C:\WarfaceServer\Warface-Cliente\Warface\`. Se acontecer, mova a pasta `Warface` um nível para cima e apague a pasta vazia que sobrou.

---

## Parte 2: Instalar

### 2.1 Rodar o instalador

Clique com o botão direito em **`INSTALAR-TUDO.bat`** e escolha **"Executar como administrador"**.

Vai aparecer uma janela preta com letras coloridas. Ela faz seis etapas e pergunta algumas coisas no caminho. Responda e siga.

**Etapa 1, Conferindo o computador.** Ele olha memória, disco, processador e se os arquivos estão nos lugares certos. Se disser que falta alguma coisa, é porque a extração não ficou como no desenho da pasta acima.

**Etapa 2, Endereço do servidor.** Ele descobre o IP público da VPS sozinho e pergunta se está certo. Responda `s`.

Este é o passo mais importante de todos. Se o endereço ficar errado, acontece uma coisa que confunde muito: seus amigos **conseguem entrar no lobby normalmente**, mas quando tentam entrar numa partida, ela nunca abre. Parece problema de firewall, mas é o endereço.

**Etapa 3, Firewall.** Automático, não pergunta nada. Ele abre só o que é preciso e fecha o resto.

**Etapa 4, Contas dos jogadores.** Aqui você cria uma conta para cada amigo. Ele pergunta o apelido da pessoa (só para você se organizar) e sorteia uma senha forte.

Você vai fazer isso uma vez por amigo. Se tiver quatro amigos, responda `s` em "Criar mais uma conta?" até criar as quatro.

Reserve o login `1` para você.

**Etapa 5, Ligando.** Ele liga o servidor sozinho. **Na primeira vez demora vários minutos** porque o jogo precisa preparar os dados de todas as missões. Não feche a janela, mesmo que pareça travado.

**Etapa 6, Conferindo.** No final ele mostra na tela os dados de cada amigo: endereço, login e senha. Anote ou tire um print.

### 2.2 Se a sua VPS tiver firewall no painel do provedor

A maioria tem, e ele é separado do firewall do Windows. Entre no painel da VPS e libere:

- **TCP 5222** (para os amigos entrarem)
- **UDP 64001, 64002, 64003, 64004** (para as partidas)

Se você liberar no Windows e esquecer do painel, ninguém consegue entrar.

---

## Parte 3: Enviar para os amigos

Cada amigo precisa receber **três coisas**:

**1. O jogo:** o mesmo `Warface-Cliente.zip` que você subiu na VPS. Suba uma vez no Google Drive ou MEGA e mande o mesmo link para todo mundo.

**2. O instalador:** o `Warface-Amigo.zip`. É minúsculo, dá para mandar pelo WhatsApp.

**3. Os dados de acesso dele:** endereço, login e senha, que o instalador mostrou na Etapa 4. Esses dados também ficam salvos em `C:\WarfaceServer\_contas\<apelido>\DADOS-DE-ACESSO.txt`.

> **Os dados são pessoais.** Cada amigo tem um login e uma senha diferentes, porque é isso que separa o personagem e o progresso de cada um. Mande no privado, não no grupo.

Junto, mande o arquivo [INSTRUCOES-AMIGO.md](INSTRUCOES-AMIGO.md) ou simplesmente diga: "extrai o jogo, roda o INSTALAR.bat como administrador e digita os dados que te mandei".

---

## Parte 4: O dia a dia

Tudo se resolve com quatro arquivos, todos em `C:\WarfaceServer\`:

| Quero... | Uso |
|---|---|
| Ligar o servidor | `INICIAR-SERVIDOR.bat` |
| Desligar | `PARAR-SERVIDOR.bat` |
| Ver se está tudo certo | `VERIFICAR-SAUDE.bat` |
| Adicionar mais um amigo | `INSTALAR-TUDO.bat` de novo (é seguro repetir) |

### Adicionar um amigo depois

Rode o `INSTALAR-TUDO.bat` novamente. Ele mostra as contas que já existem, deixa você criar as novas e reinicia o servidor sozinho.

Se preferir o jeito direto, abra o PowerShell na pasta `_scripts` e digite:

```powershell
.\CRIAR-CONTA.ps1 -Numero 5 -Apelido "Lucas"
```

Depois desligue e ligue o servidor para a conta passar a valer.

### Quando alguém reclamar que não consegue entrar

Rode o **`VERIFICAR-SAUDE.bat`** primeiro. Ele não mostra números soltos: ele diz qual é o problema.

| O que ele diz | O que significa |
|---|---|
| "Nenhum serviço rodando" | O servidor está desligado. Rode `INICIAR-SERVIDOR.bat`. |
| "TCP 5222 fechada" | Ninguém consegue entrar. Confira o firewall do Windows e o do painel do provedor. |
| "não está em dedicated_hosts" | O lobby funciona mas a partida não abre. Rode `INSTALAR-TUDO.bat`. |
| "aponta para 127.0.0.1" | Mesmo caso acima. O endereço está errado. |
| "cache faltando" | Deixe o `INICIAR-SERVIDOR.bat` terminar por completo. |

### Deixar o servidor ligar sozinho

Se a VPS reiniciar, o servidor não volta sozinho a menos que você configure.

Na VPS, abra o **Agendador de Tarefas** (menu Iniciar, digite o nome) e crie uma tarefa básica:

- Quando: **Ao iniciar o computador**
- O quê: iniciar o programa `C:\WarfaceServer\INICIAR-SERVIDOR.bat`
- Nas propriedades, marque **"Executar estando o usuário conectado ou não"**
- Na aba Disparadores, edite e marque **"Atrasar tarefa por: 2 minutos"**

O atraso importa: a rede do Windows demora a ficar pronta, e sem ela o banco de dados falha ao iniciar.

### Fazer backup dos personagens

O progresso de todo mundo (personagem, itens, dinheiro do jogo) fica em uma pasta só:

```
C:\WarfaceServer\IgEmulator\MongoDb\db\
```

**Com o servidor desligado**, copie essa pasta inteira para outro lugar. Com o servidor ligado a cópia sai pela metade e não serve.

Vale fazer de vez em quando, e principalmente antes de mexer em qualquer configuração.

---

## Escolhendo a VPS

Se ainda não contratou, leia isto antes.

### O que mais importa não é o hardware

**É a localização.** Warface é um jogo de tiro: o que decide se é divertido ou injogável é o tempo de resposta, não a potência da máquina.

Se seus amigos estão no Brasil, contrate em **São Paulo**. Uma VPS americana barata adiciona 120 milissegundos ou mais, e o jogo fica com aquela sensação de atirar e o tiro sair depois. Nenhum processador resolve isso.

### O que pedir

Medi o consumo real na instalação, então estes números não são chute:

| | Mínimo | Confortável |
|---|---|---|
| Memória | 4 GB | 8 GB |
| Processador | 2 núcleos | 4 núcleos |
| Disco | 40 GB | 60 GB |
| Sistema | Windows Server 2019 | Windows Server 2022 |

Sobre o disco: o jogo ocupa 5,5 GB e o emulador 430 MB, mas o Windows Server sozinho ocupa de 20 a 30 GB. Por isso 40 GB é o mínimo, não 10.

Sobre a memória: os serviços parados somam 567 MB, mas cada partida em andamento consome bem mais. Com 2 GB funciona para testar, mas engasga quando vocês estiverem jogando.

### Três coisas para confirmar antes de pagar

**Precisa ser Windows.** Existe gente que roda emulador em Linux com Wine, mas os servidores de partida são programas do CryEngine e dão muito trabalho fora do Windows. Windows custa de 10 a 20 dólares a mais por mês por causa da licença, e alguns provedores cobram isso à parte, então confira o preço final.

**IP fixo.** Sem IP fixo o endereço muda de tempos em tempos, e a cada mudança você precisa reconfigurar e avisar todos os amigos de novo.

**Portas UDP altas liberadas.** A maioria libera, mas alguns provedores baratos filtram UDP para evitar abuso. Pergunte antes: "vocês liberam tráfego UDP nas portas 64001 a 64004?".

### Uma alternativa antes de gastar

Se são poucos amigos e você não se importa em deixar o PC ligado, dá para servir da sua própria máquina, abrindo essas portas no roteador. Sai de graça e a latência costuma ser até melhor.

Os pontos ruins: o IP da sua internet muda sozinho de vez em quando, o PC precisa ficar ligado, e você expõe a sua rede de casa. Todo o resto deste guia funciona igual, trocando "VPS" por "seu PC".

---

## Segurança: uma coisa que você precisa saber

O emulador foi feito para rodar em rede local, e tem uma parte perigosa quando a máquina fica na internet.

Ele abre uma porta de administração, a **8081**, **sem senha nenhuma**. Quem alcançar essa porta consegue entrar como qualquer jogador, derrubar quem está online, e ler as senhas de quem está conectado.

O `INSTALAR-TUDO.bat` já bloqueia essa porta, e o `VERIFICAR-SAUDE.bat` avisa se ela ficar aberta. Você não precisa fazer nada, mas precisa saber que ela existe, para nunca abrir "todas as portas" no painel do provedor tentando resolver algum problema.

Além disso:

- **Não divulgue o IP publicamente.** Servidor privado entre amigos deve continuar privado. IP divulgado atrai varredura automática.
- **Use uma senha longa de administrador na VPS.** O acesso remoto do Windows é o alvo mais atacado de uma máquina exposta. Se o painel do provedor permitir, restrinja o acesso remoto ao seu próprio IP.

---

## Se algo der errado

**O instalador diz que falta arquivo.** A extração não ficou certa. Compare com o desenho da pasta lá em cima. Quase sempre é uma pasta a mais criada pelo Windows.

**O servidor liga mas ninguém entra.** Firewall. Confira os dois: o do Windows (rode `FIREWALL.bat` como administrador) e o do painel do provedor.

**Entra no lobby mas a partida não abre.** Endereço errado. Rode `VERIFICAR-SAUDE.bat`, ele aponta exatamente isso, e depois `INSTALAR-TUDO.bat` para corrigir.

**O jogo do amigo fecha sozinho ao abrir.** Falta o Visual C++ 2010 ou o DirectX 9 na máquina dele. O instalador do amigo avisa quando falta.

**Nada disso resolveu.** Os logs ficam em `C:\WarfaceServer\_logs\`. Os arquivos terminados em `.err` são os que têm erro.
