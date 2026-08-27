"""Le os nomes das patentes do text_ranks.xml extraido do jogo.

O arquivo e uma planilha em SpreadsheetML, o formato XML do Excel: cada
linha tem uma chave (algo como "rank_20") e a traducao. Este script
transforma isso no patentes.json que o launcher le.

Uso: ler_patentes.py <text_ranks.xml> <patentes.json>
"""
import json
import re
import sys
import xml.etree.ElementTree as ET

NS = {"ss": "urn:schemas-microsoft-com:office:spreadsheet"}


def celulas_da_linha(linha):
    """Devolve o texto de cada celula, respeitando colunas puladas.

    O SpreadsheetML omite celulas vazias e usa ss:Index para dizer em que
    coluna a proxima cai. Ignorar isso desalinha tudo.
    """
    saida = []
    coluna = 0
    for celula in linha.findall("ss:Cell", NS):
        indice = celula.get("{urn:schemas-microsoft-com:office:spreadsheet}Index")
        if indice:
            coluna = int(indice) - 1
        while len(saida) < coluna:
            saida.append("")
        dado = celula.find("ss:Data", NS)
        saida.append("".join(dado.itertext()).strip() if dado is not None else "")
        coluna += 1
    return saida


def main():
    entrada, saida = sys.argv[1], sys.argv[2]
    arvore = ET.parse(entrada)

    linhas = []
    for tabela in arvore.getroot().iter("{urn:schemas-microsoft-com:office:spreadsheet}Table"):
        for linha in tabela.findall("ss:Row", NS):
            linhas.append(celulas_da_linha(linha))

    print("  %d linhas na planilha" % len(linhas))
    if linhas:
        print("  primeira linha (cabecalho): %s" % linhas[0][:6])
        for exemplo in linhas[1:4]:
            print("    exemplo: %s" % exemplo[:4])

    # A planilha e a de traducao da Crytek: uma coluna com a chave
    # (ui_rank_20), outra com o texto em ingles e outra com a traducao.
    # A chave nao esta sempre na primeira coluna, entao procuramos em
    # todas, e ficamos com a traducao; o ingles serve de reserva para o
    # caso de alguma linha ter ficado sem traduzir.
    patentes = {}
    padrao = re.compile(r"ui_rank_(\d{1,3})$", re.IGNORECASE)

    for linha in linhas:
        for coluna, valor in enumerate(linha):
            m = padrao.search(valor or "")
            if not m:
                continue
            numero = int(m.group(1))
            ingles = linha[coluna + 1] if len(linha) > coluna + 1 else ""
            traducao = linha[coluna + 2] if len(linha) > coluna + 2 else ""
            nome = traducao or ingles
            if nome:
                patentes[numero] = nome
            break

    print()
    print("  %d patentes encontradas" % len(patentes))
    if patentes:
        for n in sorted(patentes)[:5]:
            print("    %2d: %s" % (n, patentes[n]))
        if len(patentes) > 5:
            print("    ...")
            for n in sorted(patentes)[-3:]:
                print("    %2d: %s" % (n, patentes[n]))

        tabela = {str(n): patentes[n] for n in sorted(patentes)}
        with open(saida, "w", encoding="utf-8", newline="\n") as f:
            json.dump(tabela, f, ensure_ascii=False, indent=2)
            f.write("\n")
        print()
        print("  gravado em %s" % saida)
    else:
        print("  nenhuma reconhecida; as primeiras chaves da planilha sao:")
        for linha in linhas[1:15]:
            if linha and linha[0]:
                print("    %s" % linha[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
