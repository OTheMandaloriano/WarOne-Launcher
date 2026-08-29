# Descobertas

O que a investigação revelou, com o que foi verificado na prática e não deduzido. Serve para não redescobrir a mesma coisa daqui a seis meses.

---

## Sobre o servidor

**Os servidores dedicados são o próprio `Game.exe`.** O `DedicatedServer.exe` é só um injetor: ele carrega a `CryDedicatedPatch.dll` e abre um `Game.exe` com `-dedicated`. Isso tem duas consequências que já morderam: a VPS precisa do jogo inteiro (5,5 GB), e qualquer código que conte processos por nome vai confundir os dedicados com o cliente.

**O aviso "Too many apps" vem do proprio jogo, e a causa sao os dedicados.** O jogo so admite uma instancia de si mesmo e pergunta antes de abrir a segunda. Como os quatro servidores dedicados sao o proprio `Game.exe`, quem hospeda na propria maquina ve o aviso sempre. Verificado: com os dedicados no ar a caixa aparece em 0,5 s; com eles parados, nao aparece.

**A caixa nasce invisivel e so aparece 15 ms depois.** Medido nesta build com um hook de eventos: `EVENT_OBJECT_CREATE` aos 907 ms com `visivel=False`, `EVENT_OBJECT_SHOW` aos 922 ms. Essa fresta e o que permite responder antes de ela ser desenhada. Quem tratar so o `SHOW` chega tarde: sobra um piscar de algumas dezenas de milissegundos.

**O texto do aviso nao esta em nenhum binario.** Procurado em ASCII e UTF-16 no `Game.exe`, `CryOnline.dll`, `helper.dll`, `CryDedicatedPatch.dll` e nos DLLs de nome aleatorio: nada. Os botoes aparecem em portugues porque sao os do proprio `MessageBox`, traduzidos pelo Windows; o titulo e o texto vem do jogo, em ingles, e nao acompanham o idioma. Por isso procurar a janela pelo titulo funciona em qualquer Windows.

**A `helper.dll` resolveria na raiz, mas nao da para o launcher usa-la.** Ela e v1.3.4.4, declara `TargetVersion: 1.11700.452.21500 (BR)` e traz `FixTooManyApps`. E assim que os dedicados escapam do aviso: o `DedicatedServer.exe` os abre com `-inject`. O problema e que o `Game.exe` nao aceita `-inject`, e o jogo e de 32 bits enquanto o launcher e de 64: injetar entre arquiteturas exige vasculhar o PEB do WOW64, e e o padrao que antivirus tratam como malware. Num programa distribuido para amigos, o risco supera o ganho.

**O jogo trava ao abrir por incompatibilidade do driver grafico, e nao por configuracao.** O sintoma e a caixa do CrashRpt ("Warface Trunk has stopped working") pedindo para enviar um relatorio a um servidor que nao existe mais. Lido o minidump: `ACCESS_VIOLATION` (`0xC0000005`) numa **leitura do endereco 0x8528**, ou seja, ponteiro nulo com deslocamento, sempre em `Game.exe + 0xADC259`.

O topo da pilha e `igd9dxva32.dll`, o driver DirectX 9 da Intel, com `igc32.dll` e `igdgmm32.dll` logo abaixo. O jogo pede algo ao driver, recebe vazio e usa sem conferir. O log ja avisava, com `Current display mode is 1920x1080x32, (Unknown graphics card)`.

**E intermitente**, na casa de uma falha a cada tres a cinco aberturas, o que engana bastante: qualquer coisa que se faca antes de uma abertura bem-sucedida parece ter resolvido.

**O que NAO e a causa**, cada um descartado com teste:

| Suspeita | Como foi descartada |
|---|---|
| O tratamento do aviso "Too many apps" | Travou 6 de 6, com e sem ele |
| Falta de memoria | A correlacao e **inversa**: em 91 execucoes, 81% de sucesso abaixo de 1000 MB livres e 22% acima de 2000 MB |
| Corrupcao da instalacao | Os 453 arquivos do jogo batem por hash contra o pacote |
| O `game.cfg` | Vazio e somente-leitura, funcionou 3 vezes e depois travou igual |
| O `QueryCache` | Funcionou com ele presente e travou sem ele |
| O cache de shaders | Travou com o cache apagado |
| A pasta de configuracao do usuario | Travou tambem com a pasta zerada |
| Os servidores dedicados | Travou com eles parados |
| O servidor | Nao registra conexao nenhuma nesses horarios: o jogo morre antes da rede |

**A pasta de configuracao do usuario nao e a que o `system.cfg` manda.** Ele define `sys_user_folder ="My Games\GameK01-452BR"`, mas o jogo grava em `My Games\Warface`, que acumulou 1096 arquivos desde junho, de outras instalacoes. Reparar que a linha usa `nome ="valor"` enquanto todas as outras usam `nome = valor`: o parser provavelmente a rejeita. Forcar a pasta certa por linha de comando **nao resolveu** o travamento (3 de 3), entao e desarrumacao, nao causa.

**Os arquivos de configuracao do usuario sao cifrados nesta build.** Tanto o `game.cfg` quanto o `Profiles\defaultttributes.xml` sao binarios do primeiro ao ultimo byte, enquanto no Warchaos, que roda o mesmo motor, sao texto puro. Isso importa ao diagnosticar: "cheio de bytes nao-imprimiveis" nao prova corrupcao aqui.

**O que derrubava o jogo era um hook de overlay, o `ddraw.dll`.** Um arquivo com esse nome na pasta `Bin32Release` nao e DirectDraw de verdade: e a tecnica classica de sequestro de DLL, em que o programa carrega o impostor achando que carrega o do sistema. Este trazia `Direct3DCreate9`, `opengl32` e, o que o entrega, `imgui.ini` e `imgui_log.txt`: e um hook de interface Dear ImGui, do tipo `ImGui-DirectX-9-Kiero-Hook`, que se enfia no meio das chamadas de video do jogo.

Medido: **com o hook, 5 de 7 aberturas em modo janela travaram; sem ele, 14 de 14 funcionaram**, nos dois modos. Bate com o minidump, que apontava ponteiro nulo com `igd9dxva32.dll` no topo da pilha: o hook conversa com o driver grafico de um jeito que ele nao espera, e a coisa desanda quando o device e recriado, que e o que trocar de modo faz.

**Duas conclusoes anteriores caem junto, porque as medidas estavam contaminadas.** Enquanto o hook estava instalado, o modo janela parecia ser a causa, e a pasta de ajustes do usuario tambem. Removido o hook, os dois funcionam: 14 de 14 aberturas nos dois modos, e 6 de 6 com a pasta de 1096 arquivos que antes parecia culpada.

**A licao vale mais que o caso.** Um componente de terceiros no meio do caminho invalida qualquer medida feita com ele presente. Vale conferir o que existe na pasta do jogo **antes** de medir qualquer coisa, e nao depois de tres hipoteses descartadas. O arquivo estava la, com data do proprio dia, e passou despercebido em duas listagens.

**O `GameStart_UID1.vbs` parou de funcionar quando a conta 1 virou conta fixa.** Ele usa o mecanismo de token temporario: chama `/settoken?id=1&token=12345` e abre o jogo com essa senha. Mas o `clients.js` procura em `localAccounts` **antes** dos tokens temporarios, entao a conta fixa vence e a senha `12345` e recusada com `Incorrect account or password`. O atalho continua no pacote e nao funciona mais para contas cadastradas.

**Os nomes das patentes nao saem do jogo.** Eles estao no `Game/Localized/BrazilianPortuguese.pak`, e esse arquivo e **cifrado**, nao so comprimido: ele tem um fim de diretorio ZIP valido, anunciando 4710 entradas, mas tanto os dados quanto o proprio diretorio central estao ilegiveis. E por isso que o jogo precisa do "PakBypass" para le-lo.

Procurado tambem em UTF-8 e UTF-16 nos 60 MB iniciais, e no gamedata do servidor: nada. Sem a chave, a unica saida e digitar os nomes, e para isso existe o `Recursos/patentes.json`, cujo modelo esta em `launcher/exemplos/patentes.json` com as 76 entradas que o jogo realmente tem.

**A tabela de patentes vai ate 76, e nao ate 100.** O `ExpCurve.xml` do gamedata desta build define de `level1` a `level76`, e o canal `pvp_pro` cobre 26 a 76. Foram baixadas 100 insignias: as 24 ultimas nao aparecem nesta versao.

**A conversao de experiencia para patente e uma busca linear na tabela.** O `scripts/tools.js` expoe `getLevelByExp`, que percorre a `ExpCurve` e devolve o ultimo nivel cuja exigencia e menor ou igual a experiencia do jogador. Quem for calcular patente fora do servidor precisa repetir essa regra, e nao inventar outra.

**Os caches são pré-requisito, não opcionais.** Sem `shop`, `clan_list` e `missions_pve` gravados no MongoDB, o Masterserver sobe, conecta no banco e fica repetindo `Cache 'shop' get hash failed` para sempre. Nenhum canal aparece para o jogador.

**Quem gera os caches é a ferramenta, e quem consome é o Masterserver.** O `Tools/Cache/index.js` grava no MongoDB; o Masterserver relê o banco **a cada 10 segundos** (`setTimeout(updateCache, 10000)` em `scripts/cache.js`), compara o hash e recarrega quando muda. Ele nunca gera nada. Isso significa que regravar o cache no banco basta: não é preciso reiniciar o Masterserver para ele enxergar.

**São quatro caches, e não três.** O Masterserver espera `shop`, `clan_list`, `missions_pve` e `performance`. A ferramenta só sabe gerar três: não existe `performance.js`. Ele aparece assim mesmo porque `Tools/Cache/missions_pve.js:297` o cria vazio como efeito colateral. Depois, `set_rewards_info.js` o alimenta conforme as partidas PvE acontecem. Gerar o `missions_pve` cobre os dois, mas isso é consequência, não desenho: quem mexer nessa parte precisa saber.

**Os `TimerCache` não são alternativa aos `Cache`, são o modo contínuo.** O guia original apresenta os dois com um "ou", como se fossem equivalentes. Não são: o `TimerCache` é o mesmo comando dentro de um laço infinito. O do `clan_list` repete a cada **240 segundos**, e o do `missions_pve` a cada **7200**. Gerar uma vez só, como os nossos scripts fazem, deixa o ranking de clãs congelado no estado da geração inicial. Não quebra nada, e por isso passa despercebido.

**O `TimerCache` das missões PvE aponta para o locale errado.** Ele roda com `locale="ru"`, enquanto o `Cache` equivalente usa `locale="br"`. Quem seguir o guia e escolher a variante com timer gera cache para o locale russo, que o Masterserver brasileiro não lê.

**A ordem de inicialização do README original não funciona.** O correto é: MongoDB, XmppServerTcp, componentes, caches, Masterservers, dedicados.

**As portas 66001 e 67001 do `DedicatedServersStart.bat` são inválidas.** O máximo é 65535, então elas sofrem truncamento de 16 bits. Verificado na prática: `66001` abriu a porta **465**. Os scripts usam 64001 a 64004.

**O `dedicated_hosts` é o ponto que engana.** O Masterserver informa ao jogador o endereço do servidor dedicado, e ele sai desse mapeamento. Sem o nome da máquina mapeado, o log diz `Host 'X' is unknown` e o jogador recebe um endereço que não resolve. **O lobby continua funcionando**, então parece problema de firewall.

**O XmppServerTcp não fala com o MongoDB.** As contas vêm de um `require('./config')` na primeira linha do `index.js` e ficam em memória. Por isso criar conta exige reiniciar o serviço, o que derruba todos os jogadores online. Resolver isso é pré-requisito para um painel de administração decente.

**Existe uma coleção `accounts`** no banco, usada hoje só para banimento (`admin_cmd.js` grava `ban: { expires, cause }`). É o lugar natural para as contas migrarem.

---

## Sobre segurança

**A tela de "enviar relatorio de erro" pode ser desligada, e nao serve para nada aqui.** Quem a mostra e o `CrashSender1402.exe`, que tenta enviar o relatorio para `http://<internal-endpoint>/crashfix/...`, endereco da rede interna da Level Up. Testado: nao responde. A tela pede permissao para mandar algo a lugar nenhum.

O `Game.exe` importa o `CrashRpt1402.dll`, que nao pode sair, mas **nao** cita o `CrashSender1402.exe`. Renomeando so o enviador, verificado com travamentos provocados de proposito: nenhuma tela apareceu, nenhum relatorio ficou pendente, e o jogo continuou normal.

O custo e perder os minidumps, que sao o que permite diagnosticar um travamento.

**Na instalacao de desenvolvimento ele foi removido**, e esta guardado em `<project-workspace>\_referencia-original
emovidos-da-instalacao\`. **No pacote do cliente ele continua**, porque na maquina de um amigo o minidump e a unica pista quando algo trava: ali a tela chata vale o preco, aqui nao.

**Nao da para apontar os relatorios para um servidor nosso.** Parecia possivel, porque o `system.cfg` tem `sys_crashserver_url` na linha 181. Testado: subi um receptor HTTP proprio, apontei a linha para ele e provoquei um travamento com o hook antigo. **Nada chegou**, embora o receptor respondesse a um teste manual.

O motivo aparece na busca: `sys_crashserver_url`, `crashfix` e `<internal-endpoint>` **nao existem em binario nenhum** do jogo, nem em ASCII nem em UTF-16. Aquela linha e resto de configuracao que ninguem le mais. A URL real esta compilada dentro do executavel, provavelmente cifrada pela protecao da StarForce, e mudar isso exigiria editar o binario.

Se um dia quisermos receber travamentos dos jogadores, o caminho e outro: o launcher enviar o minidump, que ele consegue achar em `%LOCALAPPDATA%\CrashRpt`, para uma rota da nossa API.

**Existem dois "admin" no servidor, e eles nao tem nada a ver um com o outro.**

O primeiro esta no `config.js` do XmppServerTcp, como `"admin": true`. Ele libera **uma coisa so**: desconectar jogador pelo `xmpp_kick` (`k01.js:393`). Quem o tem e a conta de servico `masterserver`, que e o proprio servidor falando consigo mesmo. **Nenhuma conta de jogador tem**, nem a 1: no config ela aparece com `"admin": false`.

O segundo esta no `admin_cmd.js` do Masterserver e e o que importa para gente: e ele que libera os comandos no jogo (`ban`, `kick`, `giveitem`, `observer`, `screen`).

**Entre a conta 1 e a 2 nao ha diferenca nenhuma.** E uma unica verificacao, no `admin_cmd.js:436`, que aceita as duas igualmente e expulsa qualquer outra. Nao existe hierarquia, nivel de acesso nem comando reservado a uma delas. Quem procurar um "dono" e um "moderador" nao vai achar: sao dois logins com o mesmo poder.

**As contas de login `1` e `2` sao administradores, e isso esta fixo no codigo.** O `admin_cmd.js:436` decide assim: se o login nao for "1" nem "2", quem tentou um comando e expulso do servidor. Nao ha campo de permissao no perfil nem no banco.

Duas consequencias praticas. A conta 2, que o CRIAR-CONTA gera como qualquer outra, **nasce com poder de administrador**: pode banir, expulsar, dar itens e ligar modo observador. Entregar o login 2 para um amigo e entregar o servidor. E mudar isso exige editar o emulador, porque o numero esta escrito no meio da funcao.

**O anticheat existe no codigo e nao faz nada.** O `send_anticheat_report.js` tem o corpo inteiro comentado: recebe o relatorio do dedicado, responde "ok" e descarta. O `anticheat_configuration.xml` que o servidor deveria enviar ao cliente nao existe no gamedata, e o `gameroom.js:717` o le dentro de um try/catch vazio, entao a configuracao vai em branco. A pasta `anticheat_report/` nunca foi criada.

**Nenhum dos binarios de nome estranho e anticheat.** O `ocevogyv.dll` (9,8 MB) e da Protection Technology, Ltd., a empresa da StarForce: e protecao anti-pirataria do executavel. O `crisprmf.dll` e da Crisp Thinking, que faz moderacao de conteudo, ou seja, filtro de chat. O `pcnsl.exe` se identifica como "User Interface Application" da Crytek.

**O que sobra de verdade contra trapaca:** o banimento por hardware (`hwban`), que funciona (o cliente manda um hw_id no join_channel e o servidor expulsa 30 segundos depois se ele estiver na lista), os comandos manuais `ban`, `kick` e `observer`, e a validacao de acerto no servidor dedicado, que o CryDedicatedPatch traz como "Hit Fix" e "MultiHit Fix".

**As senhas dos jogadores vao em texto claro para o log.** O `clients.js:31` grava `AuthInfo login:X password:Y` a cada tentativa de entrada. Verificado: 16 ocorrencias em `_logs/xmpp.log` numa instalacao de teste. Quem tiver acesso ao log tem as senhas de todo mundo, e um log e o tipo de arquivo que se manda por WhatsApp quando alguem pede ajuda para diagnosticar.

**A porta 8081 não tem autenticação nenhuma.** Quem a alcança consegue, sem senha: entrar como qualquer jogador (`/settoken`), ler login, **senha** e token de quem está online (`/getaccount`), e derrubar jogadores (`/kick`).

O código lê uma configuração chamada `allowedIps`, que existiria para restringir isso. **O valor é lido e nunca usado.** A proteção parece existir e não existe.

**As senhas dos serviços internos são públicas.** `masterserver`, `dedicated` e as dos componentes vêm no código do emulador, que está no GitHub. Não adianta trocá-las. O que protege é elas só aceitarem conexão de `127.0.0.1`.

**O Node embutido é a versão 13.14**, de 2020, sem correção de segurança há anos. Trocar provavelmente quebra o emulador. A forma de conviver com isso é não expor nada além da porta 5222.

---

## Sobre o launcher original

**Existem quatro programas diferentes**, e a confusão entre eles custou tempo:

| Onde | O que é |
|---|---|
| `LUGPatch.exe` | Só o atualizador. Interface com 180 bytes de recursos. |
| `Launcher\Launcher.exe` | Uma janela de convite para o beta. Nove tipos ao todo. |
| `Old\Launcher.exe` | O launcher **com tela de login**. Interface em HTML. |
| `New\Launcher.exe` | O launcher novo, o do screenshot. Interface em HTML. |

**A interface deles era HTML.** O `Old` usa `Microsoft.mshtml.dll` (8 MB, o motor do Internet Explorer) renderizando uma pasta `html\` com CSS e imagens. Dá para ler o design inteiro sem decompilar nada.

**Eles serviam a interface de um localhost.** O `Old\Launcher.exe` contém a string `http://localhost:55771/Warface/index.html`.

**Nenhum dos dois está ofuscado.** São .NET puro, com nomes de classes preservados.

**O que o atualizador trazia embutido:** `aria2c` (download paralelo), `xdelta3` (diferenças binárias), `MonoTorrent` (distribuição entre jogadores), `Ionic.Zip`. A sequência era ler o estado local, ler o desejado, calcular a diferença, escolher pacotes, baixar, descompactar e aplicar.

**Por que ele não funciona:** procura `config.warface.levelupgames.com.br` e, como plano B, o **IP fixo** `<legacy-endpoint>`. Ambos desligados. O arquivo `hosts` do Windows só mapeia nomes, então nem redirecionando o domínio se resolve.

**Ele acumula processos zumbi.** Foram encontrados **27 processos `LUGPatch.exe`** rodando, um por tentativa frustrada de conectar, consumindo memória em silêncio.

**O instalador original era Inno Setup.** O assistente clássico, com os arquivos `.bin` de 2 GB cada. Isso é boa notícia: o Inno Setup é gratuito e faz exatamente o que precisamos.

---

## Sobre o jogo

**Clãs: completo.** Criar, convidar, responder, expulsar, sair, papéis de membro, listar, editar. Com ranking por pontos.

**Guerra de clã: existe**, tratada em `gameroom_open`, `join`, `kick` e `leave`.

**Dez modos:** cooperativo, sobrevivência (`rw_survival`), mata-mata em equipe, todos contra todos, capture a bandeira, dominação, destruição, plante a bomba, caçada e storm.

**Nome e patente ficam em `profiles`, não junto da senha.** Eles só passam a existir depois que a pessoa entra no jogo e cria o personagem. Uma conta nova não tem nome nenhum para o launcher mostrar.

**O aviso "Too many apps"** é um MessageBox comum do Windows (classe `#32770`). Um `WM_COMMAND` com `IDYES` responde por ele. Aparece sempre para quem hospeda o servidor na própria máquina.

**O jogo precisa de cerca de 1 GB de memória livre.** Travado em 56 MB sem escrever log significa falta de RAM, não erro de configuração.

---

## Armadilhas de desenvolvimento

**WPF:** passar `RemoteCertificateValidationCallback` no construtor do `SslStream` **e** em `SslClientAuthenticationOptions` lança exceção. Escolha um.

**WPF:** cor definida em `ControlTemplate` com `StaticResource` é resolvida quando o `App.xaml` carrega, antes de qualquer tema ser aplicado. Para o tema funcionar, precisa ser `DynamicResource`.

**WPF:** janela com altura fixa corta o conteúdo quando aparece uma mensagem. `SizeToContent="Height"` com `MinHeight` resolve.

**MSBuild:** condições com `$(OutputPath)` são avaliadas cedo demais para decidir se um arquivo já existe na saída.

**.NET moderno:** `System.Management` (para ler linha de comando de processos via WMI) não vem por padrão, é um pacote à parte.

**Captura de tela mente:** `PrintWindow` devolve o último quadro desenhado quando a janela está em segundo plano, e não o estado atual. Três capturas seguidas mostraram o carrossel parado no mesmo banner enquanto um log em arquivo registrava cinco trocas nos mesmos segundos. A automação de captura é a última coisa em que confiar ao investigar comportamento de tela: instrumentar o código e ler o log custa menos e não mente.

**PowerShell 5.1 grava BOM:** `Out-File -Encoding utf8` escreve três bytes de marca no começo do arquivo, e o `JSON.parse` do Node os trata como lixo antes do JSON. O sintoma é enganoso: o script diz "gravado", o arquivo está lá e é legível a olho nu, e quem lê responde como se ele não existisse. Para gravar sem BOM: `[System.IO.File]::WriteAllText($caminho, $texto, (New-Object System.Text.UTF8Encoding($false)))`.

**Python do Windows não enxerga caminho do Git Bash:** `/d/Pasta/arquivo` funciona no `ls` e falha no `open()`, porque o Python é o do Windows e espera `D:/Pasta/arquivo`. Num mesmo comando, os dois convivem e a mensagem de erro não explica isso.

**Não dá para dar foco a outra janela por script:** o Windows recusa `SetForegroundWindow` vindo de um processo que não está em primeiro plano, e sem foco o `SendKeys` vai para outro lugar e o `mouse_event` só desenha o retângulo de foco no botão sem acioná-lo. `SetWindowPos` com `HWND_TOPMOST` também não resolve quando há outras janelas topmost na frente. O caminho que funciona é UI Automation: `AutomationElement.FromHandle`, achar o botão por `ControlType` e chamar `InvokePattern.Invoke()`, que aciona direto sem passar por foco nenhum.

## Sobre o emulador

**Criar clã derrubava o jogo, e o clã era criado assim mesmo.** O log do cliente parava no segundo exato em que o clã aparecia no banco: a criação dava certo e o crash vinha ao processar a resposta.

O `modules/clan_create.js` respondia com `<clan_create description="..." clan_name="..."/>`, dois atributos soltos, e mandava as informações do clã **depois**, numa requisição separada. O cliente espera a resposta já trazer o clã montado, com a lista de membros; recebia dois atributos onde esperava a lista, e morria ao lê-la.

O próprio autor do emulador tinha escrito a versão certa: ela estava **comentada** logo abaixo, e faz o contrário, uma resposta só e completa (`elementClanInfo.name = "clan_create"`). Foi só tirar do comentário, com uma guarda para o caso de `elementClanInfo` vir nulo.

A versão comentada também atualizava `profileObject.clan_name` em memória, o que a ativa não fazia: sem isso o servidor continuava achando que a pessoa não tinha clã até ela reconectar, e a sala em que ela estivesse mostrava o nome antigo.

**Os outros módulos de clã respondem com elemento vazio** (`clan_leave`, `set_clan_info`). O `clan_create` era o único que fugia do padrão, o que ajudou a apontar o dedo para ele.

**O `clan_leave` está correto e apaga o clã sozinho** quando o último membro sai. Não é preciso mexer no banco para desfazer um clã de teste: basta sair por dentro do jogo.
