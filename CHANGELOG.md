# Registro de mudanças

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/), versionamento [SemVer](https://semver.org/lang/pt-BR/).

---

## [Não publicado]

### Adicionado
- Scripts do servidor passam a viver no repositório, em `servidor/`. Antes existiam apenas em disco, o que já causou a perda de um deles
- `CONTRIBUTING`, `SECURITY`, `CODE_OF_CONDUCT`, templates de issue e de pull request

### Alterado
- Projeto C# movido para `launcher/`, com o servidor ao lado em `servidor/`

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

**O ícone do executável é arte da Crytek e da Level Up**, temporário enquanto o repositório é privado. Precisa ser substituído por arte própria antes de qualquer publicação.
