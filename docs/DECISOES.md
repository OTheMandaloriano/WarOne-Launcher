# Decisões

O que foi escolhido, o que foi descartado, e por quê. Para quando a pergunta "por que isso está assim?" aparecer.

---

## Contas fixas em vez do sistema de token

**Escolhido:** cada jogador tem login e senha gravados no servidor.

**Descartado:** o fluxo original do emulador, em que o cliente chama `/settoken` na porta 8081 e depois faz login.

**Por quê:** o fluxo original funciona na própria máquina, onde tudo é `127.0.0.1`, mas numa VPS exigiria expor a porta 8081 para os jogadores. Essa porta não tem autenticação nenhuma: quem a alcança entra como qualquer um, derruba jogadores e lê senhas.

As contas de jogador ficam restritas ao listener 1 (a porta pública 5222) e as internas (`masterserver`, `dedicated`) ao listener 0, que só escuta em `127.0.0.1`. É isso que impede um jogador de tentar se autenticar como servidor.

---

## O launcher confere a senha antes de abrir o jogo

**Escolhido:** o launcher fala XMPP direto com o servidor e valida as credenciais.

**Descartado:** montar a linha de comando e deixar o jogo descobrir o erro.

**Por quê:** a primeira versão abria o jogo e avisava "se a senha estiver errada, o aviso aparece dentro dele". Isso empurra para o jogador a descoberta de um erro que o launcher tinha como conferir em segundos, e ainda o faz esperar um minuto de carregamento para descobrir.

**Efeito colateral bom:** isso eliminou a necessidade da API para o login. Ela continua necessária para notícias e perfil, mas não para entrar.

---

## Layout repensado em vez de copiado

**Escolhido:** interface enxuta, com status, login e botão de jogar.

**Descartado:** reproduzir o layout da Level Up, com barra de navegação, dois banners promocionais e botão de comprar cash.

**Por quê:** o layout deles é de 2015 e existe para vender cash e mostrar campanha. Para um servidor entre amigos, metade da janela seria espaço morto. As áreas do original que valem trazer são as que carregam informação de verdade: notícias e status.

Há também um ponto prático: copiar a identidade visual traz a marca da Level Up junto, o que amarra o projeto se ele sair do círculo de amigos.

---

## Não reaproveitar o launcher antigo

**Escolhido:** escrever um launcher novo.

**Descartado:** fazer o `LUGPatch.exe` funcionar apontando para servidores nossos.

**Por quê:** ele procura o arquivo de versão em um domínio e, como plano B, em um **IP fixo**. O arquivo `hosts` do Windows só mapeia nomes, então redirecionar o domínio não basta: seria preciso rota estática, proxy local ou editar o binário.

E mesmo vencendo isso, sobraria produzir um `Version2.json` no formato exato, mais torrent e diferenças binárias. Somando, dá mais trabalho do que escrever um launcher novo, que tem nove tipos no equivalente original.

---

## Não apagar o sistema antigo, tirar do caminho

**Escolhido:** mover para `_referencia-original\`, fora dos pacotes.

**Descartado:** apagar.

**Por quê:** são 51 MB e documentam como o original funcionava, incluindo a interface em HTML que ainda pode servir de referência. O jogador não recebe, e nada se perde.

---

## Publicação em arquivo único e autocontido

**Escolhido:** um `.exe` de 62 MB que não exige instalar nada.

**Descartado:** publicação normal, que exige o runtime .NET instalado na máquina.

**Por quê:** quem já baixou 5 GB de jogo não reclama de mais 62 MB, e isso evita a pergunta "preciso instalar o quê?" que ninguém quer responder por WhatsApp.

---

## Configuração em arquivo, nunca no código

**Escolhido:** endereço, porta, versão e tema todos em `launcher.config.json`.

**Por quê:** trocar de servidor precisa ser editar um arquivo de texto. Se estiver no código, cada mudança vira recompilar e redistribuir o programa para todo mundo.

Pelo mesmo motivo, o arquivo fica fora do repositório: ele aponta para um servidor e uma pasta específicos de cada máquina. O launcher o cria com os valores padrão na primeira execução.

---

## Tema aplicado antes de qualquer janela existir

**Escolhido:** `Tema.Aplicar` troca as cores nos recursos da aplicação no `OnStartup`, e os templates usam `DynamicResource`.

**Por quê:** a primeira tentativa usava `StaticResource` nos templates. Eles são resolvidos quando o `App.xaml` carrega, antes do tema ser aplicado, então a barra e o status mudavam de cor mas o botão e os campos continuavam na cor antiga.

---

## Atualização por consulta, não por notificação

**Escolhido:** o launcher pergunta ao servidor se há novidade quando abre.

**Descartado:** o servidor avisar o cliente.

**Por quê:** empurrar notificação exigiria o launcher manter conexão aberta o tempo todo com o servidor. É trabalho grande, frágil, e para quem joga o efeito é idêntico: abriu, atualizou, jogou.

---

## Ordem das fases: launcher antes do painel

**Escolhido:** launcher primeiro.

**Recomendado na época:** painel primeiro, porque criar conta hoje exige reiniciar o servidor e derrubar todo mundo.

**Decisão do dono:** launcher primeiro. Registrado aqui porque a recomendação continua de pé: quando o painel entrar, mover as contas do arquivo para o banco é o primeiro passo, senão ele nasce sem conseguir criar conta sem derrubar ninguém.

---

## Loja com moeda do jogo, não dinheiro real

**Recomendado:** construir a loja com a moeda do jogo.

**Por quê:** com dinheiro real, o projeto deixa de ser servidor privado entre amigos e passa a ser serviço comercial sobre propriedade intelectual de terceiros, com as obrigações que isso traz. Não é impedimento, é uma decisão que merece ser tomada de propósito.

A loja construída com moeda do jogo já fica pronta para receber a mudança, se um dia ela vier.
