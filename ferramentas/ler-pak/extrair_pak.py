"""Le o indice de um .pak do Warface e extrai arquivos por nome.

O dono do servidor forneceu a chave publica oficial (WFPakCrypt, de
n1kodim) para ler os textos do proprio jogo que ele possui. Este script
faz o mesmo caminho que a ferramenta em C++ faz, so que em Python,
porque nao ha compilador C++ utilizavel nesta maquina.

O caminho, lido do codigo da ferramenta:
  1. acha o fim do diretorio ZIP (CDREnd)
  2. le o cabecalho proprio que vem logo depois
  3. desfaz o RSA das chaves (c^e mod n, depois OAEP-SHA1)
  4. decifra o diretorio com Twofish em modo CTR
  5. decifra cada arquivo pedido, com a chave indicada no proprio registro
"""
import struct
import sys
import zlib

sys.path.insert(0, __file__.rsplit("\\", 1)[0])
from twofish import ctr_decrypt                              # noqa: E402
from pak_chaves import (ler_chave_hex, der_rsa_publica,      # noqa: E402
                        decifrar_chave)

TAM_CDREND = 22
TAM_CAB_CRIPTO = 4 + 32 + 128 + 16 + 128 + 16 * 128


def ler_cabecalhos(caminho, caminho_chave):
    n, e = der_rsa_publica(ler_chave_hex(caminho_chave))

    with open(caminho, "rb") as f:
        f.seek(0, 2)
        tamanho = f.tell()
        base = max(0, tamanho - 66000)
        f.seek(base)
        cauda = f.read()

        desloc = cauda.rfind(b"PK\x05\x06")
        if desloc < 0:
            raise SystemExit("  nao achei o fim do diretorio")
        campos = struct.unpack_from("<IHHHHIIH", cauda, desloc)
        tam_cdr, off_cdr = campos[5], campos[6]

        f.seek(off_cdr + tam_cdr + TAM_CDREND + 8)
        cab = f.read(TAM_CAB_CRIPTO)

        f.seek(off_cdr)
        cdr_cifrado = f.read(tam_cdr)

    iv = cab[164:180]
    chave_cdr = decifrar_chave(cab[180:308], n, e)
    tabela = [decifrar_chave(cab[308 + i*128: 308 + (i+1)*128], n, e) for i in range(16)]

    return {
        "arquivo": caminho, "off_cdr": off_cdr, "tam_cdr": tam_cdr,
        "iv": iv, "chave_cdr": chave_cdr, "tabela": tabela,
        "cdr_cifrado": cdr_cifrado,
    }


def decifrar_diretorio(info):
    """A ferramenta tenta a tabela primeiro e, se falhar, a chave do CDR."""
    for rotulo, chave in (("primeira da tabela", info["tabela"][0]),
                          ("chave do CDR", info["chave_cdr"])):
        claro = ctr_decrypt(info["cdr_cifrado"][:64], chave, info["iv"])
        if claro[:4] == b"PK\x01\x02":
            print("  diretorio decifrado com: %s" % rotulo)
            return ctr_decrypt(info["cdr_cifrado"], chave, info["iv"])
    return None


def listar(cdr):
    """Percorre o diretorio central e devolve os registros."""
    itens = []
    off = 0
    while off + 46 <= len(cdr) and cdr[off:off+4] == b"PK\x01\x02":
        metodo, = struct.unpack_from("<H", cdr, off + 10)
        crc, comp, descomp = struct.unpack_from("<III", cdr, off + 16)
        n_nome, n_extra, n_com = struct.unpack_from("<HHH", cdr, off + 28)
        local, = struct.unpack_from("<I", cdr, off + 42)
        nome = cdr[off+46: off+46+n_nome].decode("latin1")
        itens.append({"nome": nome, "metodo": metodo, "comp": comp,
                      "descomp": descomp, "local": local, "crc": crc,
                      "n_nome": n_nome, "n_extra": n_extra})
        off += 46 + n_nome + n_extra + n_com
    return itens


def main():
    caminho, chave, acao = sys.argv[1], sys.argv[2], sys.argv[3]
    info = ler_cabecalhos(caminho, chave)

    cdr = decifrar_diretorio(info)
    if cdr is None:
        print("  o diretorio nao decifrou com nenhuma das chaves")
        return 1

    itens = listar(cdr)
    print("  %d arquivos no indice" % len(itens))

    if acao == "listar":
        filtro = sys.argv[4].lower() if len(sys.argv) > 4 else ""
        mostrados = 0
        for it in itens:
            if filtro and filtro not in it["nome"].lower():
                continue
            print("    %-62s %8d -> %8d  metodo %d"
                  % (it["nome"][:62], it["comp"], it["descomp"], it["metodo"]))
            mostrados += 1
            if mostrados >= 60:
                print("    ... (mostrando os 60 primeiros)")
                break
        if mostrados == 0:
            print("    nenhum arquivo com '%s' no nome" % filtro)
    return 0


if __name__ == "__main__":
    sys.exit(main())
