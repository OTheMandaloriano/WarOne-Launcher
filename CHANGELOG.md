# Registro de mudanças

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/), versionamento [SemVer](https://semver.org/lang/pt-BR/).

---

## [Não publicado]

## [0.2.0-rc.2] - 2026-12-13

### Interface e documentação

- Seletor de idioma centralizado na tela de entrada, com bandeira e nome do idioma.
- Galeria com 31 capturas PT/EN/RU, contexto localizado e dados de conta/perfil mascarados.
- READMEs com bandeiras locais, ícones Lucide em vez de emojis e tabelas corrigidas.
- Bandeiras de idioma e respectivas licenças incluídas no clone e no pacote.
- Tela Sobre passa a exibir a versão informativa completa do pré-lançamento.

## [0.2.0-rc.1] - 2026-12-13

### Preparação para publicação

- Identidade do repositório, links de clonagem e metadados do executável alinhados ao WarOne-Launcher.
- Avisos de licença corrigidos para MIT, com NOTICE para ícones e materiais de terceiros.
- Políticas de segurança, contribuição e conduta disponibilizadas em português, inglês e russo.
- Removidos dos arquivos atuais o ícone de terceiros e os documentos de instalação copiados; caminhos de máquina e identificadores de conta substituídos por exemplos genéricos.
- Primeiro pacote público marcado como pré-lançamento `0.2.0-rc.1`; compatibilidade limitada à build documentada.

### Notas e limitações

- Validação do certificado TLS ainda não está implementada no login ou na API de perfil. Use somente em rede privada confiável; uma interceptação ativa pode capturar credenciais.
- A build suportada é Warface BR `1.11700.452.21500`, Windows x64. Outras builds não foram verificadas.
- A validação integral do cliente usa SHA-256 por arquivo; não há download incremental por blocos.
- O release não inclui o cliente do jogo, imagens extraídas nem o ícone local de terceiros.
- A API HTTP do servidor e o MongoDB devem continuar restritos a loopback; detalhes em [SECURITY.md](SECURITY.md).

### Corrigido (segurança)

**O pacote do cliente levava a senha de um serviço.** O `autoexec.cfg` do jogo carrega `online_dedicated_id` e `online_dedicated_pwd`: são as credenciais que o `DedicatedServer.exe` usa para se registrar no emulador. O `Game.exe` de quem joga não precisa delas, porque o launcher passa o que o jogador precisa por linha de comando. Elas iam no pacote desde sempre, o que é entregar a senha de um serviço a todo mundo que baixa o cliente.

O estrago era limitado porque a conta `dedicated` só autentica no listener 0 (porta 5224, interna), e não na porta pública. Mas a senha estaria publicada no dia em que essa porta fosse exposta, e nenhuma dessas duas linhas fazia falta ao pacote.

**`EMPACOTAR.ps1`**, para o pacote deixar de ser montado de memória. Até agora se copiava a pasta do jogo e se tirava o que se lembrava de tirar, e lembrar não é um método: basta uma distração para um log, uma senha ou o nome da máquina sair junto. O script tem uma lista fechada do que não sai daqui e a aplica sempre.

Fica de fora: as duas linhas de credencial, os registros de execução (`Game.log`, `dedicated_*.log`, `LogBackups`), as ferramentas de terceiros (`ddraw.dll`, `imgui.ini`), o `launcher.config.json` desta máquina (o pacote leva o modelo) e as pastas de perfil e captura.

As credenciais são removidas da **cópia**, nunca do original: a instalação daqui continua funcionando.

Roda em conferência por padrão e mostra o que sairia, com os valores das credenciais ocultos, porque este script também gera log.


### Adicionado

**Tradução completa.** Ficaram faltando dez pontos: as três abas, o botão de reparar, o rótulo de acesso do login, o selo de destaque, os dois avisos de lista vazia e duas mensagens de erro montadas em português fixo no código. Trocar o idioma deixava a navegação inteira em português, o que é pior que não ter tradução: parece defeito.

**Os nomes das patentes agora são por idioma.** Eles vivem nos arquivos de localização do jogo, um por língua, e não são traduzíveis: "Sargento de 2ª Classe" é o nome que a Crytek deu àquela patente em português, e o equivalente russo é outro nome, não uma tradução dele. A tabela passou a ser `patentes.<idioma>.json`, e sem a do idioma em uso o launcher mostra "Звание 21". É pior que o nome e melhor que o nome errado: uma interface em russo mostrando "Sargento" diz à pessoa que aquela parte não foi traduzida.

**READMEs refeitos** nos três idiomas, com badges de tecnologia, blocos de callout, seções recolhíveis e âncoras declaradas. As âncoras são explícitas porque com emoji no título a que o GitHub gera sozinho é imprevisível: ele remove o emoji mas deixa o espaço, que vira hífen.

**Roadmap com o que estava só na conversa:** instalador do jogo, comparação por pedaço, autoatualização do launcher e a questão de proteger o launcher de edição, com o que é possível e o que não é.

**Russo.** O Warface nasceu na Rússia e a comunidade de servidores próprios do jogo é majoritariamente russa: quem procura por emulador acha documentação e ferramentas nessa língua antes de achar em qualquer outra. Um launcher que só fala português e inglês deixa de fora justamente quem mais entende do assunto. As 169 chaves traduzidas, com os marcadores de formatação conferidos um a um.

Sete textos estavam presos no XAML e nunca mudavam de idioma: as três abas, o botão de reparar, o rótulo de acesso do login, o selo de destaque das notícias e os avisos de lista vazia. Trocar o idioma deixava a navegação inteira em português. O selo de destaque vive dentro de um `DataTemplate`, onde não há nome para o code-behind alcançar, então ele passou a vir da própria notícia.

**Créditos.** A seção SOBRE ganhou o link do repositório com o ícone do GitHub e o nome do autor. Todo programa que circula deveria dizer quem o fez e onde ele mora: é o que permite conferir a origem, achar a versão nova e relatar um problema no lugar certo.

O executável passou a carregar autoria, produto, direitos e endereço do repositório nos metadados. São os campos que o Windows mostra em Propriedades, e o único lugar onde essa informação sobrevive a um arquivo renomeado ou a um zip repassado de mão em mão. Binário sem autor circula como binário anônimo, e binário anônimo baixado da internet é o que se aprende a não executar.

**Três READMEs**, em português, inglês e russo, com navegação entre eles. O README dizia o que o launcher faz, mas não a qual build do jogo ele serve, que é a primeira coisa que alguém precisa saber antes de baixar qualquer coisa.

**Um launcher por vez.** Abrir o segundo pede que o primeiro feche e espera. Dois launchers abertos gravam o mesmo `launcher.config.json`, escrevem no mesmo `erro.log` e oferecem o botão JOGAR para um jogo que só abre uma vez. Pede antes de matar: o `WM_CLOSE` deixa o outro encerrar limpo, e um JSON truncado por gravação abortada é um launcher que não abre mais. Só encerra launcher do mesmo executável, porque duas instalações em pastas diferentes são dois servidores diferentes.

**O launcher sai quando o jogo abre**, em vez de minimizar. O trabalho dele acabou, e uma janela minimizada é só mais uma coisa para fechar depois de jogar. Espera seis segundos antes: a caixa "Too many apps" aparece por volta de 900 ms e quem a responde vive neste processo.

**Faxina automática na abertura.** O jogo escreve um log a cada execução e nunca apaga nenhum: aqui a pasta tinha 57 arquivos em `LogBackups`. Agora ficam os cinco mais recentes, e na raiz fica o último de cada tipo. A lista do que sai é fechada e por nome; um filtro por "o que não parece importante" apagaria a primeira coisa que alguém guardasse ali. O `imgui.ini` ficou de fora de propósito: é configuração de uma ferramenta de terceiros, e apagar o que é do outro sem pedir não é faxina.

**O status virou frase.** "Servidor disponível" diz sozinho o que um rótulo `STATUS` mais um ponto verde pedia para o leitor deduzir. E o endereço saiu de vez, inclusive da dica: é a primeira coisa que vaza numa captura publicada num grupo, e quem vai jogar não precisa dele.

**As configurações ganharam a seção SOBRE**, com a build do jogo, a versão do launcher e o nome do servidor. Quando alguém relata um problema a primeira pergunta é "qual versão?", e sem um lugar para ler isso a resposta vira adivinhação. A versão vem do próprio assembly: uma constante escrita à mão fica para trás na primeira vez que alguém esquece de atualizá-la, e versão errada é pior que nenhuma.

**O JOGAR passou a respeitar quem manda nele.** Três coisas independentes decidem se dá para jogar: o estado do servidor, que chega a cada vinte segundos; a verificação dos arquivos, que termina uma vez; e o jogo estar abrindo agora. Enquanto cada uma escrevia direto no botão, a última a rodar vencia — o relógio do servidor reabilitava o JOGAR no meio de uma verificação, e voltar do jogo o reabilitava mesmo com arquivo faltando. Agora as três alimentam uma decisão só.

O texto acompanha o estado. Um botão apagado dizendo "JOGAR" é pior que um botão apagado sem explicação: ele afirma que dá para jogar.

Verificado por automação, lendo `IsEnabled` em vez de olhar a captura: durante o reparo, JOGAR fica em **AGUARDE desligado** e REPARAR desligado junto — reparar de novo no meio faria duas leituras dos mesmos arquivos ao mesmo tempo.

**A tela de login recebeu o mesmo indicador de status** da janela principal: rótulo, ponto e halo. Ela tinha ficado com a pílula antiga. Duas telas mostrando a mesma informação de dois jeitos obriga a aprender duas vezes.

**O status foi para o rodapé, abaixo da linha de build**, e ficou só com o rótulo e o ponto. É onde ele pertence: o rodapé já reúne o que se sabe sobre esta instalação (quantos arquivos, qual versão, se está em dia), e o estado do servidor é a última peça da mesma frase. Na barra de cima ele disputava atenção com a navegação.

A palavra "Online" saiu porque repetia o que o ponto verde já dizia. Verde, âmbar e vermelho são lidos sem legenda em qualquer lugar; o nome do estado continua na dica do mouse, junto do endereço. O ponto ganhou um halo apagado na mesma cor, que é o que dá leitura de luz acesa em vez de círculo pintado.

**O cursor da busca deixou de piscar no meio da dica.** A causa não era o valor do recuo, era haver dois: o campo abria 34 px de espaço para a lupa desenhada por cima, e a dica levava uma margem equivalente para tentar coincidir. Nunca coincidiam, porque os dois recuos são calculados por caminhos diferentes. Quem abre espaço para a lupa passou a ser uma coluna do Grid, do lado de fora: o texto e a dica ficam na mesma coluna e começam no mesmo pixel por construção, e não por dois números ajustados à mão.

**O estado do servidor perdeu a caixa.** Era uma pílula com moldura e duas informações dentro. Estado de conexão é a coisa mais simples que a barra mostra, e emoldurar o mais simples faz o resto parecer menos importante do que é. Ficou o rótulo `STATUS`, um ponto na cor do estado e a palavra.

**A contagem de jogadores só aparece quando há alguém.** "ninguém jogando" gastava espaço permanente para dizer que não há nada a dizer, e anunciava o servidor vazio a cada abertura. Zero é o normal num servidor pequeno e não é notícia; doze é.

**O avatar ficou redondo.** Retrato de pessoa em moldura quadrada lê como ícone de aplicativo. O recorte é uma elipse, e não só um canto arredondado: sem ele a imagem continuaria quadrada por dentro.

**A dica dos campos some ao clicar**, e não só ao digitar a primeira letra. Com ela na tela, o cursor piscava por cima do texto e parecia um traço solto no meio da palavra. Vale para o login, a senha e as três buscas.

**As configurações foram refeitas.** Os dois botões PT e EN viraram o mesmo seletor do login, com bandeira e nome escrito no próprio idioma: dois botões funcionam com dois idiomas e não escalam, e sigla não é nome. Cada linha ganhou ícone, porque numa lista de sete linhas de texto igual achar "capturas de tela" exige ler as sete.

**Tela cheia sem borda virou opção**, com interruptor. Grava na hora e não ao fechar: uma configuração que só vale depois de um botão "salvar" faz a pessoa mexer no controle, fechar no X e descobrir depois que nada mudou.

**O perfil mostra de onde para onde.** A barra de progresso agora tem a patente atual, a seguinte e as duas insígnias. O percentual sozinho não diz nada: 80% do caminho entre duas patentes que a pessoa não vê nomeadas é um número sem referência.

**A abertura ganhou etapas nomeadas.** Eram três; agora são seis, e cada uma diz o que está acontecendo naquele instante em vez de um rótulo genérico que fica na tela o tempo todo. Quem espera quer saber se o launcher travou, e a única resposta convincente é o texto mudar.

Manutenção não trava a abertura: o servidor respondeu e disse que está fechado, então a pessoa passa e a tela de login mostra o estado. Travar ali esconderia o recado de quem publicou a manutenção.

**A tela de login diz que está trabalhando.** A sobreposição entra antes da resposta do servidor, e não depois: conferir a senha vai à rede, e sem ela a tela fica idêntica ao que era um instante antes, então quem clicou não sabe se o clique pegou e clica de novo. É a mesma sobreposição do "confirmado", com outro texto e o anel no lugar do visto; duas telas separadas divergiriam na primeira mudança de layout.

**A verificação de arquivos conta em voz alta**: "Verificando o cliente 340/409" no título e o nome do arquivo embaixo. Só o nome não diz quanto falta, e só a contagem não diz que o launcher está mexendo em arquivo nenhum.

**Nomes acessíveis** nos botões que só têm ícone (perfil, engrenagem, idioma). O WPF só deriva nome de conteúdo textual simples, então um botão com imagem dentro chega mudo a um leitor de tela.

**A abertura virou uma tela de verdade.** Formato retrato de 440 por 620, no lugar da caixinha deitada de 420 por 300. A janela é uma moldura para uma arte só, do jeito que um pôster é; deitada, a mesma arte precisaria ser recortada no meio ou aparecer pequena entre duas faixas vazias.

A barra agora conta trabalho real. As imagens que a interface usa em toda sessão (moedas, bandeiras, avatares, e a arte configurada) passaram a ser lidas do disco durante a abertura, contadas uma a uma: "preparando os recursos 15/58". Cada arquivo lido ali fica no cache do `Tema`, então as telas seguintes aparecem sem esperar por disco. Se fosse só para a barra ter o que mostrar, seria mais honesto não ter barra.

As três etapas não valem um terço cada. Preparar recursos é disco, verificar o jogo é quase instantâneo, e conectar é rede, que é a que pode demorar de verdade. Dividir em partes iguais faria a barra correr até 66% em meio segundo e depois parecer travada, que é justamente a impressão que uma barra existe para evitar.

A tela de erro ganhou o mesmo formato: mensagem, código, TENTAR NOVAMENTE e a saída para continuar sem servidor. O anel some quando o erro aparece, porque ele diz "espere" e não há mais o que esperar: a próxima coisa depende de alguém clicar.

**Cache de imagens.** O `Tema.CarregarImagem` relia o arquivo a cada chamada, então cada tela criava a sua cópia. Sem esse cache, preparar as imagens na abertura não adiantaria nada.

**Manifesto, verificação e atualização automática dos arquivos.** O botão REPARAR deixou de ser um aviso do que falta e passou a fazer o trabalho.

O `GERAR-MANIFESTO.ps1` varre a pasta do jogo e escreve caminho, tamanho e SHA-256 de cada arquivo. Na instalação daqui deu 409 arquivos e 5,41 GB, com os hashes calculados em 24 segundos. A API publica essa lista em `/manifesto` e serve os arquivos em `/arquivos/<caminho>`.

São dois níveis de verificação, e a diferença entre eles é o motivo de existirem dois. A rápida, que roda sozinha na abertura, olha existência e tamanho: termina em segundos num jogo de vários gigabytes porque não lê o conteúdo de nada. A completa, do botão REPARAR, calcula o hash de cada arquivo, pega corrupção que o tamanho não pega, e é lenta o bastante para nunca rodar sozinha.

O que diverge é baixado, gravado num arquivo temporário e só então posto no lugar. Uma queda de rede no meio deixa pela metade o temporário, e não o arquivo que o jogo precisa.

**Duas decisões de segurança na rota de download.** O caminho local da pasta do jogo fica no `_manifesto.json` porque a API precisa dele, e é removido antes de responder. E a rota só serve o que está no manifesto: ela procura o pedido num índice fechado em vez de montar caminho a partir do que foi pedido. Não há checagem de `..` porque não é preciso haver uma. Testado com três formas de travessia, incluindo a codificada em `%2F`: as três dão 404.

**Banners que giram na tela inicial.** O destaque troca a cada oito segundos, e os cartões embaixo dele marcam qual está no ar. Os cartões fazem dois trabalhos: dizem o que existe e servem de indicador, o que um pontinho cinza de carrossel não faz. Clicar num deles para a rotação de vez, porque quem escolheu o que ler não deve ter a leitura trocada embaixo do dedo.

Os avisos e os banners são a mesma lista. Manter duas significaria publicar a novidade duas vezes, e é questão de tempo até uma ficar para trás e o launcher anunciar um evento ao lado do aviso de que ele acabou.

**Links do servidor** (site, Discord, suporte) na configuração, cada um virando um ícone na tela inicial. O que estiver vazio não vira ícone: um botão que abre página em branco é pior que botão nenhum.

### Alterado

**O estado do servidor virou uma pílula.** Era uma bolinha e uma palavra soltas no canto, do tamanho da letra miúda ao lado. Estado de conexão não é nota de rodapé: é a primeira coisa que alguém procura quando o launcher não faz o que devia. Agora tem fundo e borda na cor do próprio estado, com alfa baixo, o que dá presença sem gritar e faz verde e vermelho se distinguirem de relance mesmo para quem não lê a palavra.

"no ar" virou "Online", e "fora do ar" virou "Offline". As duas palavras já são o que qualquer jogador lê em qualquer launcher; traduzir não esclarece nada e ainda soa como rádio. Capitalizadas porque numa pílula a palavra é rótulo de estado, e não meio de frase.

**O endereço do servidor saiu da tela.** Ele não ajuda quem vai jogar, e aparecia em toda captura que alguém publica pedindo ajuda, inclusive na tela de erro, que é justamente a mais fotografada. Continua na dica do mouse, onde quem está diagnosticando alcança e a foto não.

**A tela de erro tem um botão só.** TENTAR NOVAMENTE, e mais nada. A saída para entrar sem servidor aparece só a partir da segunda falha seguida: na primeira, o caso comum é o servidor ter demorado a responder e tentar de novo resolver; da segunda em diante a insistência claramente não está resolvendo, e sem essa saída ficaria só o X e ninguém chegaria às configurações para corrigir o endereço.

**A tela de login mudou de formato.** Era uma caixa de 400 px com a arte espremida atrás do formulário e escurecida quase até sumir. Agora tem 780 por 480, a imagem ocupa a janela inteira e o formulário fica numa coluna à direita, sobre um degradê que escurece só o lado dele. O contraste passou a vir do degradê, e não de apagar a imagem, então a arte aparece de verdade.

O véu configurado entra com metade da força pedida, porque aquele valor foi escolhido para a tela antiga.

**O anel de carregamento gira.** Era uma elipse parada, nas três telas. Um círculo que não gira não comunica "espere", comunica "travou", que é a leitura errada justamente quando o launcher está trabalhando. A animação começa e para junto com a visibilidade, para não consumir quadro de vídeo atrás de um painel escondido.

**A barra da abertura anda animada** em vez de saltar de 25 para 55. Um salto não deixa ver que houve movimento, e uma barra que muda sem transição parece uma barra travada que foi redesenhada.

**Fundo com textura quando não há arte configurada.** Uma trama diagonal em 4% de branco, no limite do perceptível, mais uma vinheta nas bordas. Quem instala começa sem imagem nenhuma, e o que aparecia era um retângulo escuro chapado; liso em tela grande lê como "não carregou".

### Corrigido

**O manifesto gravado com BOM não era lido pela API.** O `Out-File -Encoding utf8` do PowerShell 5.1 escreve três bytes de marca no começo do arquivo, e o `JSON.parse` do Node os trata como lixo antes do JSON. O sintoma era cruel: o script dizia "gravado", o arquivo estava lá e legível a olho nu, e a API respondia 404 como se não existisse. O script passou a gravar sem BOM, e a API a tolerá-lo em qualquer JSON que leia, porque quem editar o arquivo no Bloco de Notas vai reintroduzi-lo.

**O `ddraw.dll` e o `imgui.ini` entravam no manifesto.** São sobra de ferramenta de terceiros instalada nesta máquina, e não arquivos do jogo. Entrando no manifesto, o launcher passaria a instalá-los em toda máquina que rodasse a verificação, e um deles é o hook de overlay que já foi medido como causa de travamento.

### Adicionado (anterior)


**API do launcher**, em `IgEmulator/_api.js`, na porta 8095. Quatro rotas: `/status`, `/online`, `/contas` e `/noticias`. Sobe junto com o servidor e aparece no diagnóstico.

Ela existe por segurança, não por conforto. As informações já estavam no emulador, atrás da porta 8081, que não tem autenticação nenhuma: quem a alcança entra como qualquer jogador, derruba quem está online e lê senhas. A API lê pelo loopback e serve para fora apenas números e texto que qualquer jogador já veria no jogo. Por isso a 8095 é liberada no firewall e a 8081 continua bloqueada.

Ela não serve perfil nem saldo. Os dados existem, mas falta decidir como autenticar a consulta sem transportar senha em HTTP simples, e essa decisão merece ser tomada de propósito. A referência das rotas está em `docs/API.md`.

**Avisos por arquivo.** O `_noticias.json`, ao lado da API, define o que o launcher mostra. Editar o arquivo basta: a API o relê a cada 15 segundos, sem reiniciar nada.

**Renovação contínua dos caches.** Os caches eram gerados uma vez, na primeira subida, e nunca mais. O material original oferecia os `TimerCache*.bat` para isso, apresentados no guia como alternativa aos `Cache*.bat` quando na verdade são o modo contínuo: o mesmo comando em laço, a cada 240 segundos para o `clan_list` e 7200 para o `missions_pve`. Sem eles o ranking de clãs congela no estado da primeira geração.

O `INICIAR-SERVIDOR` agora sobe um `_renovar-cache.js`, que faz o trabalho dos dois em um processo só. O `shop` fica de fora de propósito: ele só muda quando alguém edita a loja, e regerar 200 KB a toa a cada poucos minutos custa mais do que resolve.

**Material de referência documentado.** Os arquivos originais serviram para orientar a implantação, mas suas cópias não fazem parte da distribuição pública. As fontes estão creditadas em [NOTICE](NOTICE.md).

**`docs/ESTADO.md`**, com onde o projeto está, o que falta e o próximo passo. É a porta de entrada para retomar o trabalho.

**Perfil com avatar, insígnia de patente e bandeira do idioma.** As imagens vêm do script `ferramentas/baixar-assets.ps1` e não do repositório, porque são arte de terceiros. Um clone limpo compila e roda sem elas.

**Tratamento global de erro.** Qualquer falha não prevista vira uma mensagem na tela e uma linha em `erro.log`, ao lado do executável. Antes, uma exceção no caminho fechava o launcher em silêncio.

**Botão de mostrar e ocultar a senha.** O `PasswordBox` do WPF não expõe o texto, então há um campo de texto no mesmo lugar e a troca é de qual dos dois aparece.

**Tela de abertura com etapas e erro.** Ela mostra em que ponto está e, se a conexão falhar, apresenta a mensagem com um código (`WO-1001`, `WO-1002`) e os botões de tentar de novo ou seguir assim mesmo. Antes ela falhava em silêncio e abria a janela principal como se nada tivesse acontecido.

**Idioma em português e inglês**, trocável sem reabrir o launcher.

**Tela de conta e configurações**, com limpar login salvo, abrir a pasta de capturas, abrir o arquivo de configuração e trocar de conta. Acessível pelo perfil na barra ou pela tecla F2.

**Scripts do servidor no repositório**, em `servidor/`. Antes existiam apenas em disco, o que já causou a perda de um deles.

**`CONTRIBUTING`, `SECURITY`, `CODE_OF_CONDUCT`** e templates de issue e de pull request.

### Alterado

**A tela de login foi separada da tela principal.** O launcher espremia duas etapas numa tela só: o botão dizia "JOGAR" mas fazia login, e as configurações de conta ficavam acessíveis antes de qualquer autenticação, exibindo um login que ainda não tinha sido validado.

Agora a tela de login sabe apenas usuário e senha, e seu botão diz "ENTRAR". A principal só existe para quem já entrou, e é onde ficam o perfil, o botão de jogar e as configurações da conta. Trocar de conta volta ao login sem fechar o launcher.

**Projeto C# movido para `launcher/`**, com o servidor ao lado em `servidor/`.

### Corrigido

**O launcher passou a mostrar o perfil de verdade**, vindo do servidor: nick, patente calculada da experiencia, saldo das tres moedas e o cargo. Antes ele so sabia o login.

O cargo aparece como linha propria abaixo do nick, e so para quem tem um. Quem decide nao somos nos: sao as contas que o emulador aceita em comando de administrador, hoje a 1 e a 2.

Os saldos aparecem encurtados, e **truncados em vez de arredondados**: 9.978.000 vira "9,9 M" e nao "10 M", porque em numero de dinheiro errar para baixo e o unico lado aceitavel. O valor exato fica na dica.

Nada disso segura a tela nem impede de jogar: chega depois que a janela ja esta montada, e sem API configurada o launcher continua como era.

**A tela principal foi reorganizada em abas: Início, Notícias e Ranking.** Uma coluna só nao comporta o que o launcher precisa mostrar, e era isso que deixava tudo apertado. A janela passou de 560 para 880 de largura.

**Ranking de jogadores e de clas**, nas rotas `/ranking` e `/clas` da API. Sao publicos de proposito: nick e patente qualquer um ja ve no lobby do jogo. Saldo continua exigindo senha.

**Os nomes reais das 76 patentes**, extraidos do proprio jogo. A patente 20 deixou de ser "Patente 20" e passou a ser "Sargento de 2a Classe".

**Botao Reparar**, visivel e desligado, dizendo o que falta. Esconder a funcao faria o launcher parecer menos capaz do que vai ser; deixa-la clicavel sem fazer nada seria pior. Ela depende do manifesto de arquivos, que ainda nao existe.

### Corrigido

**O saldo passava por cima do endereco do servidor.** Os dois estavam soltos no mesmo Grid, e o painel da direita cobria o da esquerda quando os valores ficavam longos: o ultimo numero saia cortado na borda. Agora sao colunas de verdade.

**"Ninguem jogando" dividia canto com o saldo**, pelo mesmo motivo, e os dois se atropelavam. Foi para junto do estado do servidor, que e a informacao da mesma natureza.

**Os icones de moeda estavam pequenos demais** para serem reconhecidos: 13 pixels. Passaram para 18.

**Nomes de patente longos empurravam a barra inteira.** "Soldado Raso de 1a Classe" espremia o resto do topo. O bloco do perfil ganhou largura maxima, e o que passa disso corta com reticencias em vez de mover o layout.

**Encontrada a causa do travamento do jogo: um `ddraw.dll` de terceiros** na pasta `Bin32Release`, que e um hook de overlay Dear ImGui enfiado no meio das chamadas de video. Com ele, 5 de 7 aberturas em modo janela travavam; sem ele, 14 de 14 funcionaram nos dois modos.

Duas correcoes que eu tinha feito caem junto, porque as medidas estavam contaminadas por esse hook: forcar tela cheia deixou de ser padrao (fica como contorno opcional em `abrirEmTelaCheia`), e os textos sobre limpar os ajustes salvos deixaram de prometer que aquilo resolve travamento.

**Botoes para abrir e limpar os ajustes salvos do jogo** continuam, agora como o que sao: manutencao. A pasta acumula ajustes, cache e preferencias, e o botao mostra quantos arquivos ha, quanto ocupam e de quantos dias atras. A limpeza move para o lado em vez de apagar, e a confirmacao diz o que se perde (preferencias locais) e o que nao se perde (conta, perfil e progresso, que ficam no servidor).

**Investigado o travamento do jogo ao abrir.** O motivo esta no driver grafico, nao no launcher nem na instalacao: violacao de acesso lendo ponteiro nulo, com `igd9dxva32.dll` (o DirectX 9 da Intel) no topo da pilha. E intermitente, cerca de uma falha a cada tres a cinco aberturas.

Uma correcao anterior, que deixava o `game.cfg` vazio e somente-leitura, foi **revertida**: os testes mostraram que ele nao era a causa, e ela custava as configuracoes do jogador sem resolver nada. O levantamento completo, com tudo que foi descartado e como, esta em `docs/DESCOBERTAS.md`.

**O aviso "Too many apps" nao aparece mais.** Ele ja era respondido pelo launcher, mas a caixa chegava a piscar por cerca de 58 ms antes de sumir, tempo suficiente para assustar quem esta abrindo o jogo.

A investigacao mostrou que a caixa nasce invisivel aos 907 ms e so e exibida aos 922. O launcher passou a agir nessa fresta: pede ao Windows para avisar quando ela e criada, esconde e responde antes de ela ser desenhada. Medido com amostragem a cada 2 ms, ela deixou de ser vista em qualquer momento, e o jogo entra normalmente.

A causa e o servidor: os quatro dedicados sao o proprio `Game.exe`, e o jogo so admite uma instancia. Com os dedicados parados o aviso nao aparece. Quem so joga, sem hospedar, nunca o via.

**O diagnóstico acusaria falha com tudo funcionando.** O `VERIFICAR-SAUDE` conta como "componente" qualquer `node.exe` que não seja o XMPP nem um Masterserver, e espera exatamente dois. O renovador de caches e a API são um terceiro e um quarto, e teriam virado `Componentes (4 de 2)`. Os dois passaram a ser conferidos em separado.

**Os avatares iam para o disco em 1024x1024**, com mais de 1 MB cada, para aparecer num quadrado de 34 pixels. O script passou a reduzi-los ao copiar, e o conjunto caiu de 8,4 MB para 2,8 MB.

**O launcher encerrava sozinho ao trocar de janela.** Por padrão o WPF fecha o aplicativo quando a última janela some, e o fluxo tem instantes sem nenhuma janela aberta. Passou a usar encerramento explícito.

---

## [0.1.0]

Primeira versão funcional, com o launcher substituindo o da Level Up.

### Adicionado

**Login conferido antes de abrir o jogo.** O launcher fala XMPP direto com o servidor: abre o stream, pede STARTTLS, refaz dentro do canal cifrado e envia SASL PLAIN. Um erro de senha aparece no launcher, e não um minuto depois dentro do jogo.

**Status do servidor** por conexão real na porta de login, verificado ao abrir e a cada 20 segundos.

**"Lembrar de mim"** com a senha protegida pela DPAPI do Windows, no escopo do usuário.

**Tela de abertura** que faz a primeira consulta ao servidor, para a janela principal já nascer sabendo se ele está no ar.

**Tema por arquivo:** cores, imagem de fundo, logo e textos vêm do `launcher.config.json`, sem recompilar.

**Resposta automática ao aviso "Too many apps"** do jogo, que aparece sempre para quem hospeda o servidor na própria máquina.

**Publicação em arquivo único e autocontido**, de cerca de 62 MB, que não exige instalar runtime.

### Corrigido

**O launcher recusava abrir o jogo em quem hospeda o servidor.** A verificação de "já está aberto" contava processos chamados `Game`, e os quatro servidores dedicados também são `Game.exe`. Passou a usar o PID que o próprio launcher abriu, mais a presença de janela.

**Mensagens de erro cortavam o botão.** Com altura fixa, um recado empurrava o botão de jogar para fora da janela. A altura passou a acompanhar o conteúdo.

**O tema não trocava a cor do botão nem dos campos.** Os templates usavam `StaticResource`, resolvido antes do tema ser aplicado. Passaram a usar `DynamicResource`.

### Segurança

**O login por conta fixa dispensa a porta 8081** do emulador, que não tem autenticação nenhuma. Sem isso, servir amigos exigiria expor essa porta, e quem a alcança entra como qualquer jogador, derruba quem está online e lê senhas.

### Pendências conhecidas

Naquela versão, o ícone de terceiros ainda era usado na instalação local. O pré-lançamento público posterior o exclui.
