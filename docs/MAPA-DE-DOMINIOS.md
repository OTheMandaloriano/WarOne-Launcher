# Mapa dos domínios da Level Up

Levantamento de todos os endereços que o jogo e os launchers procuram, o que cada um fazia, e o que fazer com ele. Base para substituir os servidores mortos pelos nossos.

---

## O quadro geral

Encontrei **11 endereços** distintos. Eles se dividem em três grupos, e essa divisão é o que importa:

| Grupo | Quantos | O que fazer |
|---|---|---|
| Precisam de um substituto nosso | 4 | Implementar (ou desligar de forma limpa) |
| Só abrem o navegador | 5 | Trocar por links nossos, ou remover |
| Telemetria e terceiros | 2 | Cortar |

**Nenhum deles é necessário para jogar hoje.** O jogo funciona com o `CONECTAR.vbs` e com o nosso launcher sem que nenhum desses endereços responda. Eles importam para as funções que você quer construir depois: atualização, reparo de arquivos e conta.

---

## Grupo 1: precisam de substituto

Estes são os que o launcher original realmente consumia. São eles que causam a mensagem de erro que você viu.

### `config.warface.levelupgames.com.br/Warface/Update/Version2.json`

**Era:** o arquivo que dizia qual a versão atual do jogo e onde baixar as diferenças.

**É a causa** da mensagem "Não há resposta do servidor de atualização".

**Nosso substituto:** um JSON servido pelo nosso servidor, dizendo a versão e listando os arquivos. É a base da atualização e do reparo que você quer.

**Cuidado importante:** o launcher original tenta primeiro o domínio e depois um endereço IP fixo, omitido nesta documentação. O arquivo `hosts` do Windows só mapeia nomes, não IPs, então redirecionar o domínio não é suficiente para o launcher original. Para o WarOne isso não se aplica: o endereço do servidor vem da configuração local.

### Endereço IP legado (omitido)

**Era:** o mesmo arquivo acima, por IP, como plano B.

**O que fazer:** ignorar. É o motivo de não valer a pena tentar reaproveitar o launcher original.

### `download.warface.levelupgames.com.br`

**Era:** de onde os arquivos do jogo eram baixados. Usado pelo `Launcher.exe` em `GetRemotePercentage`.

**Nosso substituto:** quando você for distribuir atualizações, este é o papel a ocupar. Enquanto não houver atualização, não é preciso nada.

### `minhaconta.levelupgames.com.br:8087` e `:8099`

**Era:** o login (o serviço que eles chamavam de "Marinete", com uma chave de aplicação) e o status do serviço.

**Nosso substituto:** é exatamente o papel da API que planejamos. Note que o nosso launcher **já não precisa dele**: ele fala XMPP direto com o servidor para conferir a senha. A API entra quando você quiser cadastro próprio, recuperação de senha e perfil.

---

## Grupo 2: só abrem o navegador

Estes são links dos botões da barra superior do launcher. Clicar neles abria o navegador. Não afetam o funcionamento em nada.

| Endereço | Botão |
|---|---|
| `warface.uol.com.br` | logo, "Conheça o jogo", "Crie sua conta", "Compre WarCash", ranking |
| `sites.levelupgames.com.br/forum/warface` | Fórum |
| `levelupgames.uol.com.br/.../contrato.lhtml` | Contrato de licença |
| `www.levelupgames.com.br/redirecionador/.../minha-conta` | Minha conta |
| YouTube, Twitch, Facebook | ícones sociais |

**O que fazer:** no nosso launcher, ou apontam para o que for nosso (um Discord, por exemplo), ou simplesmente não existem. Como o layout foi repensado do zero, a maioria desses botões nem tem lugar.

---

## Grupo 3: cortar

| Endereço | O que era |
|---|---|
| `www.google-analytics.com` | Rastreamento de uso do launcher |
| `crashfix.warface.ru/crashfix/...` | Envio de relatórios de erro para servidor russo |

O segundo aparece na configuração do servidor (`cvar:sys_crashserver_url`) e continua ativo. Não é urgente, mas é um endereço externo recebendo dados de travamento do seu servidor sem servir para nada.

---

## Uma descoberta que valida sua ideia

O launcher **antigo** (em `Warface\Old`) tem esta string dentro dele:

```
http://localhost:55771/Warface/index.html
```

Ele subia um servidor HTTP local, na porta 55771, e carregava a própria interface de lá. **O modelo de localhost que você quer já era o deles.**

Isso também explica a arquitetura: o launcher deles era um navegador embutido (`Microsoft.mshtml.dll`, 8 MB) renderizando HTML. A interface inteira está em `Warface\New\html\`, com CSS e imagens legíveis:

```
html/
├── index.html
├── assets/css/main.css
├── assets/css/reset.css
├── assets/imgs/    background.jpg, logo.png, buttons.png, loader.gif, news.png
└── banners/        forum.jpg, ranking.jpg
```

E o launcher antigo (`Warface\Old\html`) tem as imagens da **tela de login**: `usuario.gif`, `senha.gif`, `jogar.gif`, `checkbox.gif`.

---

## Sobre apagar coisas para poupar espaço

Você perguntou se dá para remover o que não é útil. Medi:

| Pasta | Tamanho | Recomendação |
|---|---|---|
| `Warface\Old` | 11 MB | **Manter.** É a melhor referência do launcher, com a tela de login em HTML. |
| `Warface\New` | 3,1 MB | **Manter.** Interface do launcher novo, também em HTML. |
| `Warface\Launcher` | 1,2 MB | Manter. Pequeno. |
| `Warface\Stride` | 29 MB | Avaliar depois. |
| `Warface\Game\*.pak` | **4,8 GB** | É aqui que está o peso. |

Os 44 MB de launcher não valem o risco de apagar. O que ocupa espaço de verdade são os `.pak`, e mexer neles é arriscado: o servidor dedicado carrega mapas e regras desses mesmos arquivos. Só dá para enxugar com teste caso a caso, e a economia de alguns GB não compensa quebrar partidas.

**Minha recomendação:** não apague nada agora. Se o espaço apertar na VPS, o caminho é aumentar o disco, que custa pouco, em vez de arriscar o conteúdo do jogo.

---

## Ordem sugerida para substituir

Se a ideia é ir ocupando os papéis aos poucos:

1. **Login** já está resolvido, sem servidor nenhum: o launcher fala XMPP direto.
2. **Status e quem está online** exige a API. É o primeiro pedaço dela que vale escrever.
3. **Reparo de arquivos** vem antes da atualização, e é mais simples: uma lista de arquivos com tamanho e hash, e o launcher confere e rebaixa o que estiver diferente. Resolve o caso real de arquivo corrompido.
4. **Atualização do jogo** é o mais complexo, e só faz sentido quando você começar a distribuir modificações no cliente.
5. **Atualização do próprio launcher** é fácil e vale cedo: evita ter que reenviar o programa a todo mundo por WhatsApp a cada correção.

Sobre "deixar páginas em manutenção": para os endereços do grupo 2, o mais honesto é o botão não existir. Um botão que abre uma página dizendo "em manutenção" promete algo que não vem. Se um dia houver fórum ou loja, o botão nasce junto com eles.
