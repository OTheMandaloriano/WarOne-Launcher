"""Extrai um arquivo de dentro de um .pak cifrado do Warface.

Cada arquivo usa uma das 16 chaves da tabela, e qual delas e escolhida
pelo proprio CRC do arquivo. O vetor de inicializacao tambem nao e
guardado: e montado a partir dos tamanhos e do CRC. Tudo isso vem do
ZipDir::Decrypt da ferramenta WFPakCrypt.

Uso: extrair_um.py <pak> <chave_rsa> <nome_dentro_do_pak> <saida>
"""
import struct
import sys
import zlib

sys.path.insert(0, __file__.rsplit("\\", 1)[0])
from twofish import ctr_decrypt                                  # noqa: E402
from extrair_pak import ler_cabecalhos, decifrar_diretorio, listar  # noqa: E402


def montar_iv(comp, descomp, crc):
    """O IV nao e guardado: sai de contas com os tamanhos e o CRC.

    O `!x` do C vale 1 quando x e zero, e 0 caso contrario. Sem isso, os
    dois ultimos campos saem errados.
    """
    def nao(x):
        return 1 if x == 0 else 0

    p0 = ((comp << 12) ^ descomp) & 0xFFFFFFFF
    p1 = nao(comp)
    p2 = ((comp << 12) ^ crc) & 0xFFFFFFFF
    p3 = (comp ^ nao(descomp)) & 0xFFFFFFFF
    return struct.pack("<IIII", p0, p1, p2, p3)


def extrair(caminho_pak, item, tabela):
    # O cabecalho local tambem esta cifrado, entao nao adianta le-lo: a
    # propria ferramenta o descarta e o remonta a partir do diretorio. Os
    # dados comecam depois dos 30 bytes fixos mais os tamanhos que o
    # diretorio informa.
    inicio = item["local"] + 30 + item["n_nome"] + item["n_extra"]
    with open(caminho_pak, "rb") as f:
        f.seek(inicio)
        dados = f.read(item["comp"])

    metodo = item["metodo"]
    if metodo in (11, 12, 13, 14) and item["comp"] > 0:
        indice = (~(item["crc"] >> 2)) & 0xF
        iv = montar_iv(item["comp"], item["descomp"], item["crc"])
        print("    cifrado: chave %d da tabela" % indice)
        dados = ctr_decrypt(dados, tabela[indice], iv)

    # 11 e 14 viram deflate; 12 e 13 viram armazenado sem compressao
    if metodo in (8, 11, 14):
        dados = zlib.decompress(dados, -15)
    elif metodo in (0, 12, 13):
        pass
    else:
        raise SystemExit("  metodo %d nao tratado" % metodo)

    return dados


def main():
    caminho_pak, caminho_chave, alvo, saida = sys.argv[1:5]

    info = ler_cabecalhos(caminho_pak, caminho_chave)
    cdr = decifrar_diretorio(info)
    if cdr is None:
        print("  o diretorio nao decifrou")
        return 1

    itens = listar(cdr)

    achado = next((i for i in itens if i["nome"].lower() == alvo.lower()), None)
    if achado is None:
        print("  nao achei '%s' no indice" % alvo)
        return 1

    print("  %s: %d -> %d bytes, metodo %d, crc %08X"
          % (achado["nome"], achado["comp"], achado["descomp"],
             achado["metodo"], achado["crc"]))

    conteudo = extrair(caminho_pak, achado, info["tabela"])
    print("    saiu com %d bytes (esperado %d)" % (len(conteudo), achado["descomp"]))

    with open(saida, "wb") as f:
        f.write(conteudo)
    print("    gravado em %s" % saida)
    return 0


if __name__ == "__main__":
    sys.exit(main())
