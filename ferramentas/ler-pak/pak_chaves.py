"""Decifra as chaves de um .pak do Warface usando a chave RSA publica.

O esquema, lido do WFPakCrypt: a chave simetrica do arquivo foi cifrada
com a chave RSA **privada** de quem empacotou, e vem embutida no .pak. O
jogo desfaz isso com a chave **publica** (c^e mod n) e depois remove o
preenchimento OAEP-SHA1. E o mesmo mecanismo de uma assinatura, usado
para transportar chave.
"""
import hashlib
import struct
import sys


def ler_chave_hex(caminho):
    """A chave vem como bytes em hexadecimal, separados por espaco."""
    with open(caminho) as f:
        return bytes(int(t, 16) for t in f.read().split())


def der_rsa_publica(der):
    """Extrai modulo e expoente de um RSAPublicKey em DER.

    Estrutura: SEQUENCE { INTEGER n, INTEGER e }. Um parser minimo basta,
    porque o formato aqui e sempre o mesmo.
    """
    def ler_tamanho(d, i):
        n = d[i]
        i += 1
        if n & 0x80:
            octetos = n & 0x7F
            n = int.from_bytes(d[i:i+octetos], "big")
            i += octetos
        return n, i

    i = 0
    assert der[i] == 0x30, "esperava SEQUENCE"
    i += 1
    _, i = ler_tamanho(der, i)

    assert der[i] == 0x02, "esperava INTEGER (modulo)"
    i += 1
    tam_n, i = ler_tamanho(der, i)
    n = int.from_bytes(der[i:i+tam_n], "big")
    i += tam_n

    assert der[i] == 0x02, "esperava INTEGER (expoente)"
    i += 1
    tam_e, i = ler_tamanho(der, i)
    e = int.from_bytes(der[i:i+tam_e], "big")

    return n, e


def mgf1(semente, tamanho, hash_alg=hashlib.sha1):
    """Mascara do OAEP: hash da semente concatenada com um contador."""
    saida = b""
    contador = 0
    while len(saida) < tamanho:
        saida += hash_alg(semente + struct.pack(">I", contador)).digest()
        contador += 1
    return saida[:tamanho]


def oaep_desfazer(bloco, k, hash_alg=hashlib.sha1, rotulo=b""):
    """Remove o preenchimento OAEP e devolve a mensagem.

    O bloco chega com um zero na frente, a semente mascarada e o resto,
    exatamente como o PKCS#1 v2 descreve.
    """
    h_len = hash_alg().digest_size
    if len(bloco) < k:
        bloco = b"\x00" * (k - len(bloco)) + bloco

    if bloco[0] != 0:
        return None

    semente_mascarada = bloco[1:1+h_len]
    db_mascarado = bloco[1+h_len:]

    mascara_semente = mgf1(db_mascarado, h_len, hash_alg)
    semente = bytes(a ^ b for a, b in zip(semente_mascarada, mascara_semente))

    mascara_db = mgf1(semente, len(db_mascarado), hash_alg)
    db = bytes(a ^ b for a, b in zip(db_mascarado, mascara_db))

    if db[:h_len] != hash_alg(rotulo).digest():
        return None

    # depois do hash vem um monte de zeros, um 0x01, e a mensagem
    i = h_len
    while i < len(db) and db[i] == 0:
        i += 1
    if i >= len(db) or db[i] != 1:
        return None
    return db[i+1:]


def decifrar_chave(bloco_cifrado, n, e):
    """c^e mod n, e depois tira o OAEP. Devolve os 16 bytes da chave."""
    c = int.from_bytes(bloco_cifrado, "big")
    m = pow(c, e, n)
    k = (n.bit_length() + 7) // 8
    bruto = m.to_bytes(k, "big")
    return oaep_desfazer(bruto, k)


def main():
    caminho_pak, caminho_chave = sys.argv[1], sys.argv[2]

    der = ler_chave_hex(caminho_chave)
    n, e = der_rsa_publica(der)
    print("  chave RSA: modulo de %d bits, expoente %d" % (n.bit_length(), e))

    # localiza o cabecalho de criptografia
    with open(caminho_pak, "rb") as f:
        f.seek(0, 2)
        tamanho = f.tell()
        f.seek(max(0, tamanho - 66000))
        base = max(0, tamanho - 66000)
        cauda = f.read()
        pos = base + cauda.rfind(b"PK\x05\x06")
        campos = struct.unpack_from("<IHHHHIIH", cauda, pos - base)
        off_cdr, tam_cdr = campos[6], campos[5]

        f.seek(off_cdr + tam_cdr + 22 + 8)   # pula CDREnd e cabecalho estendido
        cab = f.read(4 + 32 + 128 + 16 + 128 + 16 * 128)

    iv_cdr = cab[164:180]
    chave_cifrada = cab[180:308]

    print()
    chave_cdr = decifrar_chave(chave_cifrada, n, e)
    if chave_cdr is None:
        print("  a chave do CDR NAO decifrou: chave RSA errada para este pak?")
        return 1
    print("  chave do CDR decifrada: %d bytes  %s" % (len(chave_cdr), chave_cdr.hex()))
    print("  IV do CDR             : %s" % iv_cdr.hex())

    print()
    print("  tabela de 16 chaves:")
    for i in range(16):
        bloco = cab[308 + i*128: 308 + (i+1)*128]
        k = decifrar_chave(bloco, n, e)
        if k is None:
            print("    %2d: NAO decifrou" % i)
        else:
            print("    %2d: %s" % (i, k.hex()))
    return 0


if __name__ == "__main__":
    sys.exit(main())
