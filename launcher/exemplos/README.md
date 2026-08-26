# Exemplos

Modelos para copiar e ajustar. Nenhum deles e obrigatorio: o launcher
funciona sem todos.

## `patentes.json`

Os nomes das patentes, do 1 ao 76. Copie para `Recursos/patentes.json`,
ao lado do executavel, e preencha.

Deixar em branco nao quebra nada: onde nao houver nome, o launcher
mostra "Patente 20" e segue.

**Por que voce precisa digitar.** Os nomes existem dentro do jogo, no
`Game/Localized/BrazilianPortuguese.pak`, e esse arquivo e cifrado, nao
so comprimido. Nem os dados nem a lista de arquivos dentro dele sao
legiveis sem a chave, e e por isso que o jogo carrega um patch chamado
"PakBypass" para conseguir abri-lo. Tentado tambem procurar os textos
direto no arquivo, em UTF-8 e UTF-16: nada legivel.

O jeito mais facil de preencher e olhar no proprio jogo, na tela de
progresso, e ir anotando. Nao precisa fazer de uma vez: as que estiverem
preenchidas ja aparecem.

## `launcher.config.json`

A configuracao do launcher, com todos os campos e o que cada um faz.

## `noticias.json`

Os avisos que aparecem na tela principal. Vai no servidor, em
`IgEmulator/_noticias.json`, e nao aqui.
