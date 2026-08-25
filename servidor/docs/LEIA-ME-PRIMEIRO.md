# Warface em VPS: comece por aqui

Tudo o que é preciso para hospedar o servidor numa VPS Windows e distribuir o jogo para os amigos.

## Qual arquivo ler

| Se você quer... | Leia |
|---|---|
| Fazer funcionar, do zero, sem saber de servidor | **[INSTRUCOES-SERVIDOR.md](INSTRUCOES-SERVIDOR.md)** |
| Mandar para um amigo junto com o jogo | [INSTRUCOES-AMIGO.md](INSTRUCOES-AMIGO.md) |
| Consultar detalhe técnico, portas, segurança | [README-SERVIDOR.md](README-SERVIDOR.md) |
| Discutir o launcher e o painel próprios | [PROJETO-LAUNCHER-E-PAINEL.md](PROJETO-LAUNCHER-E-PAINEL.md) |

## O caminho mais curto

Na VPS, extraia os dois pacotes em `C:\WarfaceServer\`, clique com o botão direito em **`INSTALAR-TUDO.bat`** e escolha "Executar como administrador". Ele faz o resto e mostra no final os dados de cada amigo.

O amigo extrai o jogo, roda **`INSTALAR.bat`** como administrador, digita os três dados que você mandou, e joga.

## Estrutura

```
WF-Deploy\
├── LEIA-ME-PRIMEIRO.md            este arquivo
├── INSTRUCOES-SERVIDOR.md         passo a passo completo, para leigo
├── INSTRUCOES-AMIGO.md            passo a passo do jogador
├── README-SERVIDOR.md             referência técnica
├── PROJETO-LAUNCHER-E-PAINEL.md   revisão do projeto do launcher
│
├── pacotes\                       prontos para enviar
│   ├── Warface-Cliente.zip            ~5 GB   VPS E amigos
│   ├── Warface-Servidor.zip           44 MB   só VPS
│   └── Warface-Amigo.zip              KB      só amigos
│
├── servidor\                      conteúdo do Warface-Servidor.zip
│   ├── INSTALAR-TUDO.bat              faz tudo sozinho
│   ├── INICIAR-SERVIDOR.bat
│   ├── PARAR-SERVIDOR.bat
│   ├── VERIFICAR-SAUDE.bat            diz o que está errado
│   ├── CONFIGURAR.bat                 só o endereço
│   ├── FIREWALL.bat                   só o firewall
│   ├── IgEmulator\
│   └── _scripts\
│
└── amigo\                         conteúdo do Warface-Amigo.zip
    ├── INSTALAR.bat                   faz tudo sozinho
    ├── AJUSTAR-HOSTS.bat
    └── _scripts\
```

## Quem recebe o quê

| Destino | Pacotes |
|---|---|
| VPS | `Warface-Cliente.zip` + `Warface-Servidor.zip`, extraídos na **mesma pasta** |
| Cada amigo | `Warface-Cliente.zip` + `Warface-Amigo.zip` + os dados de acesso dele |

O `Warface-Cliente.zip` é o mesmo arquivo nos dois casos. Suba uma vez no Google Drive ou MEGA e reaproveite o link.

A VPS precisa do jogo inteiro porque o servidor de partidas é o próprio `Game.exe` rodando em modo servidor: ele carrega os mapas e as regras dos mesmos arquivos que o cliente usa.

## Uma coisa que salva tempo

Se alguém entrar no lobby mas a partida não abrir, não é firewall. É o endereço do servidor, e o `VERIFICAR-SAUDE.bat` aponta isso direto. Rodar o `INSTALAR-TUDO.bat` de novo corrige.
