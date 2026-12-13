# Referência visual do launcher original

O que foi possível extrair dos executáveis originais, para servir de base ao nosso launcher.

---

## O que existe e o que não existe

Investigando os dois executáveis, a situação é esta:

| Arquivo | O que tem dentro |
|---|---|
| `LUGPatch.exe` | Só o atualizador. A interface dele tem **180 bytes** de recursos: é uma janela simples com barra de progresso. |
| `Launcher\Launcher.exe` | Uma janela de **convite para o beta**, não o launcher de verdade. |

**O launcher bonito não está nos arquivos.** Ele seria baixado pela atualização, que nunca chega porque os servidores da Level Up foram desligados. Não há XAML dele para extrair.

O que temos é melhor do que nada: dentro do convite beta havia um **screenshot em alta resolução do launcher real**, mostrando o layout completo. É a nossa referência.

Arquivo: `imagens/beta invitation-bg.png` (1024 x 610)

---

## O layout do original

Lendo o screenshot, de cima para baixo:

```
┌────────────────────────────────────────────────────────────────┐
│ [LP]  Versão [número da versão]                         ─   ✕  │  barra de título
├────────────────────────────────────────────────────────────────┤
│ [CRIE SUA CONTA] [CONHEÇA O JOGO]  WARFACE  [COMPRE WARCASH]   │  navegação
│                                             [f] [tw] [yt] [..] │  + ícones sociais
├────────────────────────────────────────────────────────────────┤
│                                                                │
│   ┌──────────────────────┐    ┌──────────────────────┐         │
│   │   banner promocional │    │   banner promocional │         │  conteúdo
│   └──────────────────────┘    └──────────────────────┘         │
│                                                                │
│   texto corrido                                                │
│                                                                │
├────────────────────────────────────────────────────────────────┤
│                          [ JOGAR ]                             │  ação
└────────────────────────────────────────────────────────────────┘
```

Observações sobre as escolhas deles:

- **Sem barra de título do Windows.** A janela é sem borda, com os botões de minimizar e fechar desenhados. Isso dá o ar de "aplicativo de jogo" em vez de "programa comum".
- **A logo fica no centro da barra de navegação**, não no canto. Os botões se distribuem à esquerda e à direita dela.
- **O botão de compra é o único colorido** em toda a barra. Todo o resto é cinza neutro. É o clássico "gaste sua ousadia em um lugar só".
- **Os banners dominam a área de conteúdo.** O launcher é, na prática, uma vitrine de notícias com um botão de jogar.
- **Densidade baixa.** Bastante espaço entre os elementos, o oposto de um painel de administração.

---

## Paleta, medida do próprio screenshot

Cores amostradas pixel a pixel, não estimadas:

| Onde | Cor | Uso |
|---|---|---|
| Fundo da página | `#101519` | O ground mais escuro, quase preto com viés azul |
| Barra de título | `#131516` | Neutro escuro, quase sem cor |
| Barra de navegação | `#16232B` | Azul-petróleo escuro, mais frio que o resto |
| Área de conteúdo | `#242424` | Cinza-carvão, neutro puro |
| Rodapé | `#1F2020` | Entre o conteúdo e a barra de título |
| Botão neutro | `#595C5D` | Cinza médio, sem cor |
| Ícone social | `#757778` | Cinza mais claro |
| **Acento (comprar)** | `#2F5F54` → `#478470` | Verde-petróleo, com gradiente |
| **Destaque (confirmar)** | `#00FF72` | Verde neon, usado só em botão de ação |

O sistema deles, resumido: **carvão azulado como base, cinza neutro para o que não é importante, e verde como única cor viva.** O verde aparece em duas intensidades: apagado (`#2F5F54`) para o que está sempre visível, e neon (`#00FF72`) para o que pede clique.

O verde neon é bem saturado. No botão original ele aparece só como contorno e texto sobre fundo escuro, nunca preenchendo área grande. É o que o torna utilizável: em bloco cheio ele cansaria a vista.

---

## Arquivos extraídos

```
referencia/
├── imagens/
│   ├── beta invitation-bg.png    1024x610   o screenshot do launcher
│   ├── bt-confirm.png            227x45     botão verde neon
│   ├── bt-refuse.png                        botão recusar
│   └── default.ico                          ícone do Warface
└── recursos/
    └── mainwindow.baml           1540 b     XAML compilado do convite
```

O `mainwindow.baml` é o XAML da janela de convite, não do launcher. Serve para ver como eles montavam janela sem borda em WPF, que é um detalhe que vamos precisar.

---

## Três caminhos de identidade

Agora que dá para ver o original, a decisão fica concreta.

**Reproduzir fielmente.** Mesmo layout, mesmas cores, mesma logo. Fica idêntico ao que vocês lembram. O custo é carregar a marca da Level Up junto, o que amarra o projeto se ele um dia sair do círculo de amigos.

**Mesmo layout, identidade nossa.** Mantém a estrutura (janela sem borda, logo ao centro, banners, botão de jogar embaixo) porque ela funciona e é familiar, mas com nome, logo e paleta próprios. O verde pode continuar, já que é a cor do Warface e não da Level Up especificamente.

**Repensar do zero.** O layout deles é de 2015 e reflete o que um launcher precisava na época: vender cash e mostrar promoção. Para um servidor entre amigos, metade dessa área é inútil. Um launcher mais enxuto (login, notícias do servidor, quem está online, botão jogar) usaria melhor o espaço.

Minha inclinação é a segunda, com um pedaço da terceira: manter a estrutura visual que é familiar, mas trocar a vitrine de promoções por informação que interessa a vocês, como quem está online agora e o que mudou no servidor.
