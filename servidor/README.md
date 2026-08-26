# Servidor

Scripts para operar o servidor de Warface (IgEmulator) em Windows.

Estes arquivos são a **origem**: a instalação em disco é uma cópia de trabalho alimentada por aqui. Antes, eles existiam apenas na máquina, e isso já causou perda de um script.

---

## O que tem aqui

```
servidor/
├── scripts/    os .ps1, onde a lógica mora
├── bats/       atalhos de duplo clique que chamam os .ps1
└── docs/       instruções de operação
```

Os `.bat` existem para quem não quer abrir o PowerShell: eles ajustam o codepage, pedem elevação quando necessário e chamam o `.ps1` correspondente.

---

## Instalar numa máquina

Copie para a pasta da instalação, ao lado de `IgEmulator\` e `Warface\`:

```
C:\WarOne\                        (ou onde estiver a instalação)
├── IgEmulator\
├── Warface\
├── _scripts\        ← conteúdo de servidor/scripts/
└── *.bat            ← conteúdo de servidor/bats/
```

O `verificar-cache.js` é a exceção: ele precisa ficar em `IgEmulator\_verificar-cache.js`, porque usa o driver de MongoDB que está no `node_modules` de lá.

---

## Os scripts

| Script | O que faz |
|---|---|
| `INSTALAR-TUDO` | Instalador completo: confere a máquina, configura o endereço, aplica o firewall, cria contas e liga o servidor |
| `INICIAR-SERVIDOR` | Sobe os serviços na ordem correta, conferindo cada um |
| `PARAR-SERVIDOR` | Encerra apenas os processos desta instalação |
| `VERIFICAR-SAUDE` | Diagnóstico: diz qual é o problema, não só os números |
| `CRIAR-CONTA` | Cria a conta de um jogador |
| `CONFIGURAR` | Só o endereço público e o `dedicated_hosts` |
| `FIREWALL` | Só as regras de firewall |
| `AJUSTAR-HOSTS` | Para a máquina do jogador: corta as chamadas aos servidores mortos da Level Up |
| `_comum.ps1` | Definições compartilhadas. Não roda sozinho |

---

## Onde mexer quando algo mudar

Quase tudo está em `scripts/_comum.ps1`:

```powershell
$Global:WFVersao = '1.11700.452.21500'   # versão da build
$Global:WFLocale = 'br'                  # locale
$Global:WFCanais = @( ... )              # os quatro canais e suas portas
$Global:WFPortasInternas = @(27017, 5224, 5347, 8081)
$Global:WFPortaPublica   = 5222
```

Trocar de build é editar duas linhas. Os outros scripts leem daqui.

---

## Detalhes que custaram tempo

**A ordem de inicialização importa.** MongoDB, XmppServerTcp, componentes, **caches**, Masterservers, dedicados. Sem os caches (`shop`, `clan_list`, `missions_pve`) gravados no banco, o Masterserver entra em laço infinito e nenhum canal aparece.

**O `PARAR-SERVIDOR` identifica processos pelo caminho do executável.** Um `taskkill /im node.exe` derrubaria qualquer outro programa da máquina que use Node.

**As portas 66001 e 67001 do `.bat` original são inválidas** (o máximo é 65535, e elas sofrem truncamento de 16 bits). Os scripts usam 64001 a 64004.

**O `dedicated_hosts` engana quando está errado:** o lobby funciona normalmente, mas as partidas nunca abrem. O `VERIFICAR-SAUDE` detecta isso.

**A porta 8081 do emulador não tem autenticação nenhuma.** O `FIREWALL` a bloqueia e o `VERIFICAR-SAUDE` avisa se ela ficar exposta.

Os detalhes completos estão em [`../docs/DESCOBERTAS.md`](../docs/DESCOBERTAS.md).

---

## O que não entra aqui

`servidor-ip.txt`, `launcher.config.json`, `_logs\`, `_contas\` e o banco em `MongoDb\db\`. Todos são específicos de cada máquina e estão no `.gitignore`.

---

## A API do launcher

O `_api.js` sobe junto com o servidor e publica, na porta 8095, quantos
jogadores estao online, quantas contas existem e os avisos do momento.

Para publicar um aviso, edite `IgEmulator/_noticias.json`. A API o rele a
cada 15 segundos, sem precisar reiniciar nada. O modelo esta em
`exemplos/noticias.json`.

As rotas estao documentadas em [docs/API.md](../docs/API.md).

---

## Limpeza

O jogo e o servidor espalham log por onde passam, e nada limpa isso. Em
poucas semanas a pasta do jogo fica cheia de arquivo que ninguem vai
ler, e o que interessa se perde no meio.

O `LIMPAR.bat` resolve. Ele **roda em modo de conferencia por padrao**:
mostra o que sairia e nao apaga nada. Para apagar de verdade:

```
LIMPAR.bat -Apagar
LIMPAR.bat -Apagar -Dias 7     mantem a ultima semana de log
```

O que nunca sai: o banco (contas, perfis, progresso), as contas em
`_contas`, os recursos do launcher, os arquivos do jogo, os scripts e a
configuracao.

Com o servidor no ar, os logs em uso ficam de fora, e ele avisa. Para
limpar tudo, pare o servidor antes.
