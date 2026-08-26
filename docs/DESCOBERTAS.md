# Descobertas

O que a investigação revelou, com o que foi verificado na prática e não deduzido. Serve para não redescobrir a mesma coisa daqui a seis meses.

---

## Sobre o servidor

**Os servidores dedicados são o próprio `Game.exe`.** O `DedicatedServer.exe` é só um injetor: ele carrega a `CryDedicatedPatch.dll` e abre um `Game.exe` com `-dedicated`. Isso tem duas consequências que já morderam: a VPS precisa do jogo inteiro (5,5 GB), e qualquer código que conte processos por nome vai confundir os dedicados com o cliente.

**O aviso "Too many apps" vem do proprio jogo, e a causa sao os dedicados.** O jogo so admite uma instancia de si mesmo e pergunta antes de abrir a segunda. Como os quatro servidores dedicados sao o proprio `Game.exe`, quem hospeda na propria maquina ve o aviso sempre. Verificado: com os dedicados no ar a caixa aparece em 0,5 s; com eles parados, nao aparece.

**A caixa nasce invisivel e so aparece 15 ms depois.** Medido nesta build com um hook de eventos: `EVENT_OBJECT_CREATE` aos 907 ms com `visivel=False`, `EVENT_OBJECT_SHOW` aos 922 ms. Essa fresta e o que permite responder antes de ela ser desenhada. Quem tratar so o `SHOW` chega tarde: sobra um piscar de algumas dezenas de milissegundos.

**O texto do aviso nao esta em nenhum binario.** Procurado em ASCII e UTF-16 no `Game.exe`, `CryOnline.dll`, `helper.dll`, `CryDedicatedPatch.dll` e nos DLLs de nome aleatorio: nada. Os botoes aparecem em portugues porque sao os do proprio `MessageBox`, traduzidos pelo Windows; o titulo e o texto vem do jogo, em ingles, e nao acompanham o idioma. Por isso procurar a janela pelo titulo funciona em qualquer Windows.

**A `helper.dll` resolveria na raiz, mas nao da para o launcher usa-la.** Ela e v1.3.4.4, declara `TargetVersion: 1.11700.452.21500 (BR)` e traz `FixTooManyApps`. E assim que os dedicados escapam do aviso: o `DedicatedServer.exe` os abre com `-inject`. O problema e que o `Game.exe` nao aceita `-inject`, e o jogo e de 32 bits enquanto o launcher e de 64: injetar entre arquiteturas exige vasculhar o PEB do WOW64, e e o padrao que antivirus tratam como malware. Num programa distribuido para amigos, o risco supera o ganho.

**O jogo grava um `game.cfg` que ele mesmo nao consegue reler, e para de abrir.** Ao sair, ele escreve `Saved Games\My Games\Warface\game.cfg`. Nesta build esse arquivo e gravado cifrado, e na abertura seguinte o jogo morre com violacao de acesso (`0xc0000005`) sempre no mesmo endereco, `0x00adc259`, antes de tocar na rede.

O defeito se realimenta e por isso engana: o travamento tambem interrompe a gravacao, o arquivo e reescrito, e a proxima abertura falha de novo. Quem passa por isso ve o jogo parar de abrir "do nada", com a caixa do CrashRpt pedindo para enviar um relatorio que nao vai a lugar nenhum, porque o servidor da Level Up nao existe mais.

Medido: com o arquivo presente, tres aberturas seguidas travaram. Apagando-o antes de cada abertura, tres funcionaram. Deixando-o vazio e somente-leitura, tres funcionaram e ele continuou vazio. O launcher passou a desarma-lo antes de abrir o jogo.

O que se perde: o que iria para esse arquivo nao persiste entre sessoes. As contas, os perfis e o progresso nao passam por ali, vivem no servidor.

**Os arquivos de configuracao do usuario sao cifrados nesta build.** Tanto o `game.cfg` quanto o `Profiles\defaultttributes.xml` sao binarios do primeiro byte ao ultimo. No Warchaos, que roda o mesmo motor, os equivalentes sao texto puro. Isso importa na hora de diagnosticar: "cheio de bytes nao-imprimiveis" nao prova corrupcao aqui, e olhar o conteudo nao ajuda.

**O `GameStart_UID1.vbs` parou de funcionar quando a conta 1 virou conta fixa.** Ele usa o mecanismo de token temporario: chama `/settoken?id=1&token=12345` e abre o jogo com essa senha. Mas o `clients.js` procura em `localAccounts` **antes** dos tokens temporarios, entao a conta fixa vence e a senha `12345` e recusada com `Incorrect account or password`. O atalho continua no pacote e nao funciona mais para contas cadastradas.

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
