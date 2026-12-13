# Ler os `.pak` do jogo

Os arquivos do Warface são ZIPs **cifrados**, não apenas comprimidos. Sem
a chave, nem os dados nem a lista de arquivos são legíveis, e é por isso
que o jogo carrega um patch chamado "PakBypass" para conseguir abri-los.

Estes scripts leem esses arquivos, seguindo o mesmo caminho da ferramenta
[WFPakCrypt](https://github.com/n1kodim/WFPakCrypt), de n1kodim, que é
onde a chave pública oficial de cada região está publicada.

**Por que em Python e não a ferramenta original.** Ela é C++ e depende de
um toolset do Visual Studio que não está instalado aqui. Reescrever o
caminho em Python custou menos que instalar o ambiente de compilação, e
tem a vantagem de não precisar de nada além do Python.

## Como funciona

O `.pak` é um ZIP com dois bits escondidos no campo de disco do fim do
diretório, sinalizando a cifra. Logo depois do diretório central vem um
cabeçalho próprio com uma chave e uma tabela de dezesseis chaves, todas
cifradas com RSA.

1. A chave simétrica foi cifrada com a chave RSA **privada** de quem
   empacotou. Desfazer isso é `c^e mod n` com a chave **pública**, e
   depois remover o preenchimento OAEP-SHA1: o mesmo mecanismo de uma
   assinatura, usado para transportar chave.
2. O diretório central é decifrado com **Twofish em modo CTR**, usando a
   primeira chave da tabela.
3. Cada arquivo usa **uma das dezesseis chaves**, e qual delas sai do
   próprio CRC: `(~(crc >> 2)) & 0xF`. O vetor de inicialização também
   não é guardado, é montado a partir dos tamanhos e do CRC.
4. Os cabeçalhos locais também estão cifrados, então são ignorados: tudo
   que é preciso está no diretório.
5. Método 11 e 14 viram `deflate`; 12 e 13 viram armazenado sem
   compressão.

## Uso

```
python extrair_pak.py <pak> <chave.txt> listar [filtro]
python extrair_um.py  <pak> <chave.txt> <nome/dentro/do.pak> <saida>
```

Exemplo, para os nomes das patentes:

```
python extrair_um.py "<pasta-local-do-servidor>\Warface\Game\Localized\BrazilianPortuguese.pak" ^
                     "<pasta-do-repositorio>\_ferramentas-externas\WFPakCrypt\Keys\rsa_BR.txt" ^
                     "Languages/text_ranks.xml" text_ranks.xml
```

A chave da região brasileira é a `rsa_BR.txt`. O repositório do WFPakCrypt
traz também as de outras regiões, e a chave errada simplesmente não
decifra: não há como estragar o arquivo tentando.

## O Twofish

Nenhuma biblioteca de Python instalada aqui traz Twofish, então ele está
implementado em `twofish.py`. **Ele se valida sozinho** ao ser executado,
contra os três vetores de teste oficiais da especificação:

```
python twofish.py
```

Isso não é zelo excessivo. Uma cifra errada não dá erro: ela produz lixo
silencioso, que parece um arquivo corrompido e manda quem estiver
investigando para o lado errado.

## Um aviso sobre velocidade

O Twofish aqui é Python puro, feito para ler alguns arquivos de texto.
Decifrar o diretório de um `.pak` grande leva alguns minutos, e os
arquivos de mídia levariam muito mais. Para extrair um `.pak` inteiro,
compile a ferramenta original.


## O que sai daqui não entra no repositório

Os textos e tabelas extraídos dos `.pak` são da Crytek e da Level Up, do
mesmo jeito que as imagens do jogo. O `.gitignore` os mantém de fora, e
quem precisar deles roda o extrator, que está versionado.

Foi por isso que o `launcher/exemplos/patentes.pt.json` é um modelo em
branco, com as 76 entradas e nenhum nome. Para preenchê-lo com os nomes
reais:

```
python extrair_um.py "<jogo>/Game/Localized/BrazilianPortuguese.pak" ^
                     "<chaves>/rsa_BR.txt" ^
                     "Languages/text_ranks.xml" text_ranks.xml
python ler_patentes.py text_ranks.xml patentes.pt.json
```

Depois é só copiar para `Recursos/`, ao lado do executável, com o idioma
no nome: `patentes.pt.json`.

**Uma tabela por idioma.** Os nomes vivem nos arquivos de localização do
jogo, um por língua, e não são traduzíveis: "Sargento de 2ª Classe" é o
nome que a Crytek deu àquela patente em português, e o equivalente em
russo é outro nome, não uma tradução dele. Para ter os nomes em outro
idioma, extraia do `.pak` daquele idioma e grave como `patentes.en.json`
ou `patentes.ru.json`.

Sem a tabela do idioma em uso, o launcher mostra "Patente 20" e funciona
igual. É pior que o nome e melhor que o nome errado: uma interface em
russo mostrando "Sargento" diz à pessoa que aquela parte não foi
traduzida.
