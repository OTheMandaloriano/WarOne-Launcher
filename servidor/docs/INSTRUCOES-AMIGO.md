# Warface: como entrar no servidor

Instruções para quem vai jogar. Leva uns 10 minutos, fora o tempo de baixar o jogo.

---

## O que você recebeu

| Arquivo | Tamanho | O que é |
|---|---|---|
| `Warface-Cliente.zip` | ~5 GB | O jogo |
| `Warface-Amigo.zip` | alguns KB | O instalador |
| Seus dados de acesso | 3 linhas | Endereço, login e senha |

Os dados de acesso são **seus**, pessoais. É o que separa o seu personagem do personagem dos outros. Não passe para ninguém.

---

## Passo 1: Extrair o jogo

Clique com o botão direito no `Warface-Cliente.zip` e escolha **"Extrair Tudo"**.

Extraia para um lugar simples, como:

```
C:\Warface\
```

Depois de extrair, você precisa ter esta estrutura:

```
C:\Warface\
├── Bin32Release\
│   ├── Game.exe          ← este arquivo precisa existir
│   └── ...
├── Game\
├── Engine\
└── ...
```

**Confira se o `Game.exe` está lá dentro de `Bin32Release`.** Se estiver, deu certo.

> **Duas pastas para evitar:** não extraia dentro de "Arquivos de Programas" nem dentro do OneDrive. O jogo precisa escrever arquivos na própria pasta, e essas duas costumam bloquear isso. Se você já extraiu num desses lugares, mova para `C:\Warface` antes de continuar.

> **Se o Windows criar uma pasta a mais:** às vezes fica `C:\Warface\Warface\Bin32Release`. Nesse caso, mova a pasta de dentro para o lugar certo, ou simplesmente informe o caminho completo quando o instalador perguntar.

---

## Passo 2: Extrair o instalador

Extraia o `Warface-Amigo.zip` em qualquer lugar, por exemplo na área de trabalho. São só três arquivos:

```
Warface-Amigo\
├── INSTALAR.bat          ← é este que você vai usar
├── AJUSTAR-HOSTS.bat
└── _scripts\
```

---

## Passo 3: Rodar o instalador

Clique com o botão direito em **`INSTALAR.bat`** e escolha **"Executar como administrador"**.

> **Por que administrador:** ele precisa ajustar um arquivo do Windows que faz o jogo abrir rápido. Sem isso funciona, mas o jogo fica preso na tela inicial por um bom tempo. O motivo está explicado no fim desta página.

Vai abrir uma janela preta e fazer cinco etapas:

**1. Encontrando o jogo.** Ele procura sozinho nos lugares mais comuns. Se achar, confirma com você. Se não achar, pede o caminho: cole o endereço da pasta (o `C:\Warface`, não o `C:\Warface\Bin32Release`).

**2. Conferindo o que o jogo precisa.** Ele verifica dois programas da Microsoft que o jogo exige. Se faltar algum, ele avisa qual é e você instala:

- **Visual C++ 2010 Redistributable (x86)** — sem ele o jogo fecha sozinho ao abrir
- **DirectX 9** — sem ele o jogo fecha ao carregar o vídeo

Precisa ser a versão **x86** do Visual C++, mesmo que o seu Windows seja 64 bits. O jogo é de 2015 e é 32 bits.

**3. Seus dados de acesso.** Ele pergunta as três informações que te mandaram: o endereço do servidor, o seu login (um número) e a sua senha. Digite exatamente como recebeu.

Se te mandaram um arquivo `CONECTAR.vbs` pronto, coloque ele junto do `INSTALAR.bat` antes de rodar, que ele aproveita os dados sozinho e nem pergunta.

**4. Ajustando o Windows.** Automático, não pergunta nada.

**5. Testando a conexão.** Ele tenta falar com o servidor para confirmar que está tudo certo. Se disser que o servidor não respondeu, avise o dono: pode ser que ele esteja desligado no momento.

No final ele pergunta se você quer um atalho na área de trabalho. Diga que sim, é mais prático.

---

## Passo 4: Jogar

Clique no atalho **Warface** da área de trabalho.

Na primeira vez o jogo demora bem mais para abrir, e você vai criar seu personagem. Nas próximas é bem mais rápido.

---

## Onde cada coisa ficou

Se quiser conferir ou entender, o instalador colocou uma única coisa dentro do jogo:

```
C:\Warface\
└── Bin32Release\
    ├── Game.exe
    └── CONECTAR.vbs      ← criado pelo instalador, com os seus dados
```

O `CONECTAR.vbs` precisa estar **exatamente nessa pasta**, ao lado do `Game.exe`. É um arquivo de texto de três linhas que abre o jogo já apontando para o servidor certo, com o seu login. Você pode abrir com o Bloco de Notas e ver.

Nada mais foi colocado dentro do jogo. O restante do que o instalador fez foi no Windows, fora da pasta.

---

## Se der problema

**O jogo abre e some na hora.**
Falta o Visual C++ 2010 (x86) ou o DirectX 9. Instale os dois e tente de novo. O instalador avisa qual está faltando.

**Diz que não conseguiu conectar.**
Pode ser que o servidor esteja desligado. Pergunte ao dono. Se ele disser que está ligado, confirme com ele o endereço, o login e a senha, e rode o `INSTALAR.bat` de novo digitando os dados corretos.

**Entro no lobby, mas quando vou jogar a partida não abre.**
Esse não é problema seu, é configuração do lado do servidor. Avise o dono e diga exatamente essa frase: "entro no lobby mas a partida não abre". Ele vai saber o que é.

**O antivírus reclamou do CONECTAR.vbs.**
É um arquivo de texto de três linhas que só abre o jogo com os seus dados. Antivírus costuma desconfiar de qualquer arquivo `.vbs` por princípio. Abra com o Bloco de Notas e confira você mesmo.

**O jogo demora muito na tela inicial.**
Você provavelmente rodou o instalador sem ser como administrador, então o ajuste do passo 4 não foi aplicado. Rode o `INSTALAR.bat` de novo, dessa vez com o botão direito e "Executar como administrador".

**Nada resolveu.**
Mande para o dono do servidor o arquivo `Game.log`, que fica em `C:\Warface\` (um nível acima do `Bin32Release`).

---

## Por que aquele ajuste no Windows

Quando o Warface abre, ele tenta falar com os servidores oficiais da Level Up para verificar sua conta e procurar atualizações.

Esses servidores foram desligados há anos, quando o Warface brasileiro encerrou. O que acontece é que o jogo fica esperando uma resposta que nunca vem, até desistir por tempo esgotado. É isso que trava a tela inicial.

O ajuste faz esses endereços apontarem para o seu próprio computador. A tentativa falha instantaneamente em vez de ficar esperando, e o jogo segue em frente direto para o servidor privado.

Ele não redireciona nada para o servidor do seu amigo: ele apenas corta uma chamada que não leva a lugar nenhum. O instalador guarda uma cópia do arquivo original antes de mexer, e existe uma opção `-Desfazer` no `AJUSTAR-HOSTS.bat` caso você queira reverter.
