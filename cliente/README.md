# Cliente

O que vai na máquina de quem joga.

Estes arquivos são a origem: o pacote `WarOne-Cliente.zip` é montado a
partir daqui, e não o contrário. Se algo for corrigido, corrija aqui e
gere o pacote de novo.

## Conteúdo

| Pasta | O que é |
|---|---|
| `scripts/` | Os `.ps1`, onde a lógica mora |
| `bats/` | Os atalhos `.bat` que o jogador clica duas vezes |
| `docs/` | As instruções que acompanham o pacote |
| `LEIA-ME.txt` | O primeiro arquivo que a pessoa vê ao extrair |

Cada `.bat` só chama o `.ps1` de mesmo nome. Existem porque ninguém que
não é programador clica com o botão direito e escolhe "executar com o
PowerShell", e porque o Windows bloqueia script baixado da internet até
alguém liberar. O `.bat` resolve os dois de uma vez.

## Os dois scripts

**`INSTALAR.ps1`** copia o jogo para a pasta final e prepara o launcher.

**`AJUSTAR-HOSTS.ps1`** aponta os domínios da Level Up para o servidor.
O jogo tem endereços da Level Up gravados nos arquivos, e alguns deles
morreram junto com o serviço. Sem esse ajuste, o cliente tenta falar com
servidores que não existem mais. Precisa de administrador, porque mexe
no arquivo `hosts` do Windows.

## Por que `AJUSTAR-HOSTS` está aqui e não em `servidor/`

Ele roda na máquina de quem joga, não na de quem hospeda. Ficou em
`servidor/` por engano na primeira organização, junto dos scripts do
host, e foi movido para cá.
