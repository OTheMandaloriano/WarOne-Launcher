// API publica do WarOne.
//
// Por que existe: o launcher precisa saber quantos jogadores estao
// online, quantas contas existem e quais sao os avisos do momento. Essas
// informacoes existem no emulador, mas so atras da porta 8081, que nao
// tem autenticacao nenhuma: quem a alcanca entra como qualquer jogador,
// derruba quem esta online e le senhas. Expor aquela porta para servir
// um contador seria trocar uma conveniencia por um servidor invadido.
//
// Esta API fica na frente. Ela le do emulador pelo loopback e serve para
// fora apenas numeros e texto que qualquer jogador ja veria no jogo.
//
// Regras que ela nao quebra:
//   - so responde GET
//   - nunca toca em senha, token ou login de ninguem
//   - nunca repassa /getaccount, que devolve senha em texto claro
//
// Uso: node _api.js [porta] [locale] [versao]

const http = require("http");
const https = require("https");
const crypto = require("crypto");
const fs = require("fs");
const net = require("net");
const path = require("path");
const { MongoClient } = require("mongodb");

const porta  = Number(process.argv[2]) || 8095;
const locale = process.argv[3] || "br";
const versao = process.argv[4] || "1.11700.452.21500";

const raiz            = __dirname;
const arquivoConfig   = path.join(raiz, "XmppServerTcp", "config.js");
const arquivoNoticias = path.join(raiz, "_noticias.json");
const arquivoCurva    = path.join(raiz, "Masterserver", "gamedata",
                                  locale + "_" + versao, "libs", "config", "ExpCurve.xml");
const certificado     = { chave: path.join(raiz, "XmppServerTcp", "cert.key"),
                          publico: path.join(raiz, "XmppServerTcp", "cert.crt") };
const API_INTERNA     = { host: "127.0.0.1", porta: 8081 };
const MONGO           = "mongodb://127.0.0.1:27017/";

// Quem pode usar comando de administrador. Nao e escolha nossa: esta
// fixo no admin_cmd.js do emulador, que expulsa quem nao for uma destas
// duas contas. Aqui so refletimos o que ja e verdade, para o launcher
// poder mostrar a marca de cargo.
const CONTAS_ADMIN = ["1", "2"];

// ---------------------------------------------------------------------
//  Cache
//
//  O launcher de cada jogador consulta ao abrir e de tempos em tempos.
//  Sem cache, dez launchers viram dez consultas ao Mongo por segundo
//  para devolver o mesmo numero.
// ---------------------------------------------------------------------
function criarCache(segundos, buscar) {
    let valor = null, quando = 0, emVoo = null;
    return async function () {
        const agora = Date.now();
        if (valor !== null && agora - quando < segundos * 1000) return valor;
        // Se ja ha uma busca em andamento, espera aquela em vez de abrir
        // outra: dez chamadas ao mesmo tempo nao viram dez consultas.
        if (emVoo) return emVoo;
        emVoo = (async () => {
            try {
                valor = await buscar();
                quando = Date.now();
                return valor;
            } finally { emVoo = null; }
        })();
        return emVoo;
    };
}

// ---------------------------------------------------------------------
//  Fontes
// ---------------------------------------------------------------------

// Jogadores online: vem do proprio emulador, pelo loopback.
function lerOnline() {
    return new Promise(function (resolve) {
        const req = http.get(
            { host: API_INTERNA.host, port: API_INTERNA.porta, path: "/getonline", timeout: 3000 },
            function (res) {
                let corpo = "";
                res.on("data", function (c) { corpo += c; });
                res.on("end", function () {
                    try {
                        const j = JSON.parse(corpo);
                        resolve(typeof j.online === "number" ? j.online : null);
                    } catch (e) { resolve(null); }
                });
            });
        req.on("timeout", function () { req.destroy(); resolve(null); });
        req.on("error", function () { resolve(null); });
    });
}

// Contas de jogador: lidas do config.js como TEXTO, de proposito.
//
// Um require() traria as senhas para a memoria deste processo sem
// necessidade, e o Node guarda o modulo em cache, entao contas criadas
// depois nao apareceriam ate reiniciar. Contar as chaves numericas
// resolve os dois: as contas de servico (masterserver, dedicated) tem
// nome, e as de jogador sao numeros.
function contarContas() {
    try {
        const texto = fs.readFileSync(arquivoConfig, "utf8");
        const inicio = texto.indexOf("localAccounts");
        if (inicio < 0) return null;
        const abre = texto.indexOf("{", inicio);
        if (abre < 0) return null;
        let nivel = 0, fim = -1;
        for (let i = abre; i < texto.length; i++) {
            if (texto[i] === "{") { nivel++; }
            else if (texto[i] === "}") { nivel--; if (nivel === 0) { fim = i; break; } }
        }
        if (fim < 0) return null;
        const trecho = texto.slice(abre, fim);
        const achados = trecho.match(/"(\d+)"\s*:/g);
        return achados ? achados.length : 0;
    } catch (e) { return null; }
}

// ---------------------------------------------------------------------
//  Perfil do jogador
// ---------------------------------------------------------------------

// A senha vem do mesmo config.js que o XmppServerTcp usa para autenticar,
// entao nao existe uma segunda lista de senhas para sair de sincronia.
//
// Le como TEXTO, e nao com require, pelos mesmos motivos de contarContas:
// o cache de modulos do Node esconderia contas criadas depois, e nao ha
// por que trazer todas as senhas para a memoria deste processo.
function senhaDaConta(login) {
    try {
        if (!/^\d+$/.test(String(login))) return null;   // so contas de jogador
        const texto = fs.readFileSync(arquivoConfig, "utf8");
        const busca = new RegExp('"' + login + '"\\s*:\\s*\\{[^}]*"password"\\s*:\\s*"([^"]+)"');
        const m = texto.match(busca);
        return m ? m[1] : null;
    } catch (e) { return null; }
}

// Comparacao que leva o mesmo tempo com senha certa e errada. Para um
// servidor entre amigos e exagero, mas custa tres linhas.
function senhaConfere(informada, correta) {
    if (typeof informada !== "string" || typeof correta !== "string") return false;
    const a = Buffer.from(informada, "utf8");
    const b = Buffer.from(correta, "utf8");
    if (a.length !== b.length) return false;
    try { return crypto.timingSafeEqual(a, b); } catch (e) { return false; }
}

// A tabela de experiencia do proprio jogo. Ela vai de level1 a level76
// nesta build, e nao ate 100 como as insignias que baixamos sugerem.
let curvaEmMemoria = null;
function curvaDeExperiencia() {
    if (curvaEmMemoria) return curvaEmMemoria;
    try {
        const texto = fs.readFileSync(arquivoCurva, "utf8");
        const pares = [];
        const re = /level(\d+)\s+exp="(\d+)"/g;
        let m;
        while ((m = re.exec(texto)) !== null) pares.push([Number(m[1]), Number(m[2])]);
        pares.sort((x, y) => x[0] - y[0]);
        curvaEmMemoria = pares;
    } catch (e) {
        curvaEmMemoria = [];
    }
    return curvaEmMemoria;
}

// Mesma regra do getLevelByExp do servidor (Masterserver/scripts/tools.js):
// o ultimo nivel cuja exigencia cabe na experiencia. Repetir a regra e
// inevitavel aqui, mas inventar outra faria o launcher mostrar uma
// patente diferente da que o jogo mostra, que e pior.
function patentePorExperiencia(exp) {
    const curva = curvaDeExperiencia();
    if (!curva.length) return null;

    let nivel = 1, base = 0, proxima = null;
    for (const [lv, req] of curva) {
        if (req <= exp) { nivel = lv; base = req; }
        else { proxima = { nivel: lv, exigencia: req }; break; }
    }

    const info = { numero: nivel, maxima: curva[curva.length - 1][0] };
    if (proxima) {
        info.proxima = proxima.nivel;
        info.faltam = proxima.exigencia - exp;
        info.progresso = Math.round(100 * (exp - base) / (proxima.exigencia - base));
    } else {
        info.progresso = 100;   // ja esta no topo da tabela
    }
    return info;
}

async function perfilDe(login) {
    let cliente = null;
    try {
        cliente = await MongoClient.connect(MONGO, { serverSelectionTimeoutMS: 3000 });
        const p = await cliente.db("warface").collection("profiles")
                               .findOne({ _id: Number(login) });
        if (!p) return null;

        const exp = Number(p.experience) || 0;
        return {
            login: String(login),
            nick: p.nick || "",
            // O emulador so deixa usar comando de administrador para as
            // contas 1 e 2, e o launcher precisa disso para mostrar a marca.
            admin: CONTAS_ADMIN.includes(String(login)),
            experiencia: exp,
            patente: patentePorExperiencia(exp),
            classe: Number(p.current_class) || 0,
            moedas: {
                gp: Number(p.game_money) || 0,
                cash: Number(p.cry_money) || 0,
                coroa: Number(p.crown_money) || 0,
            },
            cla: {
                nome: p.clan_name || "",
                pontos: Number(p.clan_points) || 0,
                cargo: Number(p.clan_role) || 0,
            },
            pvp: { pontos: Number(p.pvp_rating_points) || 0 },
        };
    } catch (e) {
        return null;
    } finally {
        if (cliente) { try { await cliente.close(); } catch (e) {} }
    }
}

// ---------------------------------------------------------------------
//  Rankings
//
//  Sao publicos de proposito: o proprio jogo mostra nick e patente de
//  qualquer um no lobby. Saldo nao entra aqui, e por isso estas rotas
//  nao exigem senha.
// ---------------------------------------------------------------------
async function rankingDeJogadores(quantos) {
    let cliente = null;
    try {
        cliente = await MongoClient.connect(MONGO, { serverSelectionTimeoutMS: 3000 });
        const perfis = await cliente.db("warface").collection("profiles")
            .find({}, { projection: { nick: 1, experience: 1, clan_name: 1 } })
            .sort({ experience: -1 })
            .limit(quantos)
            .toArray();

        return perfis.map(function (p, i) {
            const exp = Number(p.experience) || 0;
            const patente = patentePorExperiencia(exp);
            return {
                posicao: i + 1,
                nick: p.nick || "",
                experiencia: exp,
                patente: patente ? patente.numero : 0,
                cla: p.clan_name || "",
            };
        });
    } catch (e) {
        return null;
    } finally {
        if (cliente) { try { await cliente.close(); } catch (e) {} }
    }
}

async function rankingDeClas(quantos) {
    let cliente = null;
    try {
        cliente = await MongoClient.connect(MONGO, { serverSelectionTimeoutMS: 3000 });
        const clas = await cliente.db("warface").collection("clans")
            .find({}, { projection: { name: 1, clanPoints: 1, members: 1 } })
            .sort({ clanPoints: -1 })
            .limit(quantos)
            .toArray();

        return clas.map(function (c, i) {
            return {
                posicao: i + 1,
                nome: c.name || "",
                pontos: Number(c.clanPoints) || 0,
                membros: Array.isArray(c.members) ? c.members.length : 0,
            };
        });
    } catch (e) {
        return null;
    } finally {
        if (cliente) { try { await cliente.close(); } catch (e) {} }
    }
}

// Perfis criados: quantas contas chegaram a criar personagem. Nem toda
// conta tem perfil, porque o perfil nasce dentro do jogo e nao no
// cadastro.
async function contarPerfis() {
    let cliente = null;
    try {
        cliente = await MongoClient.connect(MONGO, { serverSelectionTimeoutMS: 3000 });
        return await cliente.db("warface").collection("profiles").countDocuments();
    } catch (e) {
        return null;
    } finally {
        if (cliente) { try { await cliente.close(); } catch (e) {} }
    }
}

function portaResponde(host, p) {
    return new Promise(function (resolve) {
        const s = new net.Socket();
        const fim = function (ok) { s.destroy(); resolve(ok); };
        s.setTimeout(2000);
        s.once("connect", function () { fim(true); });
        s.once("timeout", function () { fim(false); });
        s.once("error", function () { fim(false); });
        s.connect(p, host);
    });
}

function lerNoticias() {
    try {
        if (!fs.existsSync(arquivoNoticias)) return [];
        const j = lerJson(arquivoNoticias);
        return Array.isArray(j) ? j : [];
    } catch (e) { return []; }
}

const online   = criarCache(5, lerOnline);
const contas   = criarCache(30, async function () { return contarContas(); });
const perfis   = criarCache(30, contarPerfis);
const noticias = criarCache(15, async function () { return lerNoticias(); });
// O ranking muda devagar e e consultado por todo launcher aberto, entao
// meio minuto de cache poupa muita consulta sem ninguem notar atraso.
const ranking  = criarCache(30, async function () { return rankingDeJogadores(20); });
const clas     = criarCache(60, async function () { return rankingDeClas(20); });
const servicos = criarCache(10, async function () {
    return {
        login: await portaResponde("127.0.0.1", 5222),
        banco: await portaResponde("127.0.0.1", 27017),
    };
});

// ---------------------------------------------------------------------
//  Servidor
// ---------------------------------------------------------------------
// ---------------------------------------------------------------------
//  Manifesto e download dos arquivos
//
//  O manifesto e a lista do que o cliente deveria ter: caminho, tamanho e
//  hash de cada arquivo. Quem o gera e o GERAR-MANIFESTO.ps1, que varre a
//  pasta do jogo e escreve _manifesto.json aqui do lado.
//
//  Duas decisoes de seguranca que valem explicacao:
//
//  1. **A raiz nunca sai daqui.** O _manifesto.json guarda o caminho local
//     da pasta do jogo, porque a API precisa dele para achar os arquivos.
//     Esse campo e removido antes de responder: dizer a quem baixa que o
//     servidor guarda o jogo em D:\alguma\coisa nao ajuda ninguem a jogar
//     e ajuda alguem a atacar.
//
//  2. **So sai o que esta no manifesto.** A rota de download nao monta
//     caminho a partir do que foi pedido: ela procura o pedido num indice
//     construido do manifesto, e devolve 404 para qualquer coisa fora
//     dele. E por isso que nao ha aqui nenhuma checagem de "..": um indice
//     fechado torna a travessia de diretorio impossivel em vez de
//     detectavel, e o que e impossivel nao depende da checagem estar
//     certa.

const arquivoManutencao = path.join(raiz, "_manutencao.json");

// ---------------------------------------------------------------------
//  Manutencao
//
//  Um arquivo, e nao uma flag no config.js, porque entrar e sair de
//  manutencao precisa ser instantaneo e sem reiniciar nada: reiniciar o
//  servico derruba todo mundo que esta online, que e exatamente o oposto
//  do que se quer ao avisar que vai haver manutencao.
//
//  Criar o arquivo liga; apagar desliga. O conteudo e opcional:
//    { "mensagem": "Volta as 22h", "previsao": "2026-08-27 22:00" }

function lerManutencao() {
    try {
        if (!fs.existsSync(arquivoManutencao)) return null;
        const j = lerJson(arquivoManutencao);
        return {
            emManutencao: true,
            mensagem: typeof j.mensagem === "string" ? j.mensagem : "",
            previsao: typeof j.previsao === "string" ? j.previsao : "",
        };
    } catch (e) {
        // Arquivo existe mas esta torto. Continua valendo como aviso de
        // manutencao: quem o criou queria dizer alguma coisa, e um JSON
        // malformado nao e motivo para deixar gente entrar no meio de
        // uma atualizacao do banco.
        return { emManutencao: true, mensagem: "", previsao: "" };
    }
}

// Cinco segundos. E o unico estado que precisa mudar rapido: quem acabou
// de ligar a manutencao quer que os launchers saibam agora.
const manutencao = criarCache(5, async function () { return lerManutencao(); });

const arquivoManifesto = path.join(raiz, "_manifesto.json");

// O Bloco de Ordem de Bytes que o PowerShell escreve no comeco de um
// arquivo UTF-8 nao e JSON, e o JSON.parse recusa o arquivo inteiro por
// causa dele. Quem editar o _noticias.json ou o _manifesto.json no Bloco
// de Notas vai reintroduzi-lo, entao tirar aqui e mais confiavel do que
// confiar em todo mundo gravar do jeito certo.
function lerJson(caminho) {
    const texto = fs.readFileSync(caminho, "utf8");
    return JSON.parse(texto.charCodeAt(0) === 0xFEFF ? texto.slice(1) : texto);
}

function lerManifesto() {
    try {
        if (!fs.existsSync(arquivoManifesto)) return null;
        const j = lerJson(arquivoManifesto);
        if (!j || !Array.isArray(j.arquivos) || j.arquivos.length === 0) return null;
        return j;
    } catch (e) { return null; }
}

// Trinta segundos. O manifesto so muda quando alguem publica atualizacao,
// e ate 900 arquivos em JSON custam para reler a cada consulta.
const manifesto = criarCache(30, async function () { return lerManifesto(); });

function indiceDeArquivos(m) {
    const indice = new Map();
    if (!m || typeof m.raiz !== "string" || m.raiz.length === 0) return indice;
    for (const item of m.arquivos) {
        if (!item || typeof item.caminho !== "string") continue;
        indice.set(item.caminho.replace(/\\/g, "/").toLowerCase(),
                   path.join(m.raiz, item.caminho));
    }
    return indice;
}

// O endereco de download e montado com o host que o cliente usou para
// chegar aqui. Fixar um IP no manifesto quebraria o dia em que o servidor
// mudar de endereco, e obrigaria a regerar o manifesto por causa disso.
function manifestoParaOCliente(m, req) {
    const host = (req.headers.host || "").replace(/[^A-Za-z0-9\.\-:\[\]]/g, "");
    return {
        versao: m.versao || versao,
        geradoEm: m.geradoEm || "",
        baseDeDownload: host ? "http://" + host + "/arquivos" : null,
        arquivos: m.arquivos,
    };
}

function tipoDoArquivo(nome) {
    const ext = path.extname(nome).toLowerCase();
    if (ext === ".txt" || ext === ".xml" || ext === ".cfg") return "text/plain; charset=utf-8";
    if (ext === ".json") return "application/json; charset=utf-8";
    return "application/octet-stream";
}

async function tratarDownload(req, res, rota) {
    const m = await manifesto();
    if (!m) return responder(res, 404, { erro: "sem manifesto publicado" });

    let pedido;
    try {
        pedido = decodeURIComponent(rota.slice("/arquivos/".length));
    } catch (e) {
        return responder(res, 400, { erro: "caminho invalido" });
    }

    const caminho = indiceDeArquivos(m).get(pedido.replace(/\\/g, "/").toLowerCase());
    if (!caminho) return responder(res, 404, { erro: "arquivo nao publicado" });

    let informacao;
    try {
        informacao = fs.statSync(caminho);
        if (!informacao.isFile()) throw new Error("nao e arquivo");
    } catch (e) {
        // Esta no manifesto mas sumiu do disco. Do lado de quem baixa isso
        // e indistinguivel de um arquivo que nunca existiu, e do lado de
        // quem administra e o sinal de que o manifesto precisa ser gerado
        // de novo.
        console.log("[API]:No manifesto mas ausente do disco: " + pedido);
        return responder(res, 404, { erro: "arquivo indisponivel" });
    }

    res.writeHead(200, {
        "Content-Type": tipoDoArquivo(caminho),
        "Content-Length": informacao.size,
        "Cache-Control": "no-store",
    });

    const fluxo = fs.createReadStream(caminho);
    fluxo.on("error", function (e) {
        console.log("[API]:Falha lendo " + pedido + ": " + e.message);
        res.destroy();
    });
    fluxo.pipe(res);
}

function responder(res, codigo, corpo) {
    const texto = JSON.stringify(corpo);
    res.writeHead(codigo, {
        "Content-Type": "application/json; charset=utf-8",
        "Content-Length": Buffer.byteLength(texto, "utf8"),
        "Cache-Control": "no-store",
    });
    res.end(texto);
}

// ---------------------------------------------------------------------
//  Perfil: a unica rota que exige senha
//
//  Nick, patente e cla qualquer jogador ja ve no lobby. O saldo nao, e e
//  por causa dele que esta rota pede autenticacao.
//
//  A senha viaja no cabecalho, e por isso a rota **so responde sobre
//  conexao cifrada**. Em HTTP simples ela recusa e diz por que, em vez
//  de funcionar e deixar a senha passar em texto claro na rede.
// ---------------------------------------------------------------------
async function tratarPerfil(req, res, cifrada) {
    if (!cifrada) {
        return responder(res, 400, {
            erro: "esta rota exige conexao cifrada",
            porque: "a senha viaja nela, e em HTTP simples qualquer um na rede a leria",
        });
    }

    const login = String(req.headers["x-login"] || "");
    const senha = String(req.headers["x-senha"] || "");
    if (!login || !senha) {
        return responder(res, 401, { erro: "informe login e senha" });
    }

    const correta = senhaDaConta(login);
    if (!correta || !senhaConfere(senha, correta)) {
        // A mesma resposta para conta inexistente e senha errada: dizer
        // qual dos dois falhou entrega quais contas existem.
        return responder(res, 401, { erro: "login ou senha invalidos" });
    }

    const perfil = await perfilDe(login);
    if (!perfil) {
        return responder(res, 200, {
            temPerfil: false,
            login: login,
            admin: CONTAS_ADMIN.includes(login),
            aviso: "a conta existe, mas o personagem ainda nao foi criado no jogo",
        });
    }

    perfil.temPerfil = true;
    return responder(res, 200, perfil);
}

async function tratar(req, res, cifrada) {
    if (req.method !== "GET") { return responder(res, 405, { erro: "somente GET" }); }

    // A rota vem sem a query: nenhum endpoint aceita parametro, entao
    // nao ha entrada de quem consulta para tratar.
    const rota = (req.url || "/").split("?")[0].replace(/\/+$/, "") || "/";

    try {
        if (rota === "/perfil") { return await tratarPerfil(req, res, cifrada); }
        if (rota === "/" || rota === "/status") {
            const s = await servicos();
            const m = await manutencao();
            return responder(res, 200, {
                servidor: "WarOne",
                versao: versao,
                locale: locale,
                noAr: s.login && s.banco,
                manutencao: m ? true : false,
                manutencaoMensagem: m ? m.mensagem : "",
                manutencaoPrevisao: m ? m.previsao : "",
                servicos: s,
                online: await online(),
                contas: await contas(),
                perfis: await perfis(),
            });
        }
        if (rota === "/online") {
            // A manutencao viaja junto com a contagem porque e a rota que
            // o launcher ja consulta de tempos em tempos. Numa rota so
            // proria, ele demoraria um ciclo inteiro a mais para
            // descobrir que o servidor entrou em manutencao.
            const m = await manutencao();
            return responder(res, 200, {
                online: await online(),
                manutencao: m ? true : false,
                manutencaoMensagem: m ? m.mensagem : "",
            });
        }
        if (rota === "/contas")   { return responder(res, 200, { contas: await contas(), perfis: await perfis() }); }
        if (rota === "/noticias") { return responder(res, 200, { noticias: await noticias() }); }
        if (rota === "/ranking")  { return responder(res, 200, { jogadores: await ranking() }); }
        if (rota === "/clas")     { return responder(res, 200, { clas: await clas() }); }

        // A lista do que o cliente deveria ter, e de onde tirar o que
        // faltar. Publica de proposito: e a mesma informacao que qualquer
        // jogador obtem olhando a propria pasta do jogo.
        if (rota === "/manifesto") {
            const m = await manifesto();
            if (!m) return responder(res, 404, { erro: "sem manifesto publicado" });
            return responder(res, 200, manifestoParaOCliente(m, req));
        }
        if (rota.startsWith("/arquivos/")) { return await tratarDownload(req, res, rota); }
        return responder(res, 404, { erro: "rota desconhecida" });
    } catch (e) {
        // Um erro aqui nunca deve derrubar a API nem vazar caminho de
        // arquivo para quem consulta.
        console.log("[API]:Erro em " + rota + ": " + e.message);
        return responder(res, 500, { erro: "falha interna" });
    }
}

// ---------------------------------------------------------------------
//  Dois servidores: um em claro e um cifrado
//
//  O cifrado usa o mesmo certificado do XmppServerTcp. Ele esta vencido
//  e emitido para outro dominio, entao nenhum navegador vai aceita-lo, e
//  o launcher aceita porque e nosso e sabe disso. Isso NAO autentica o
//  servidor, mas cifra o caminho, que e o que impede alguem na mesma
//  rede de ler a senha. Um certificado proprio de verdade resolveria os
//  dois, e fica anotado no plano.
//
//  A porta em claro continua servindo tudo que e publico, para nada
//  quebrar se o certificado sumir.
// ---------------------------------------------------------------------
function subir(servidor, p, rotulo) {
    servidor.on("error", function (e) {
        console.log("[API]:" + rotulo + " falhou: " + e.message);
    });
    servidor.listen(p, "0.0.0.0", function () {
        console.log("[API]:" + rotulo + " na porta " + p);
    });
}

subir(http.createServer(function (req, res) { tratar(req, res, false); }),
      porta, "Publica (sem cifra)");

try {
    const opcoes = {
        key: fs.readFileSync(certificado.chave),
        cert: fs.readFileSync(certificado.publico),
    };
    subir(https.createServer(opcoes, function (req, res) { tratar(req, res, true); }),
          porta + 1, "Cifrada");
} catch (e) {
    console.log("[API]:Sem certificado, a rota /perfil fica indisponivel: " + e.message);
}

console.log("[API]:Rotas /status /online /contas /noticias /ranking /clas /manifesto /arquivos /perfil");
console.log("[API]:Online");
