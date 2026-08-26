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
const API_INTERNA     = { host: "127.0.0.1", porta: 8081 };
const MONGO           = "mongodb://127.0.0.1:27017/";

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
        const j = JSON.parse(fs.readFileSync(arquivoNoticias, "utf8"));
        return Array.isArray(j) ? j : [];
    } catch (e) { return []; }
}

const online   = criarCache(5, lerOnline);
const contas   = criarCache(30, async function () { return contarContas(); });
const perfis   = criarCache(30, contarPerfis);
const noticias = criarCache(15, async function () { return lerNoticias(); });
const servicos = criarCache(10, async function () {
    return {
        login: await portaResponde("127.0.0.1", 5222),
        banco: await portaResponde("127.0.0.1", 27017),
    };
});

// ---------------------------------------------------------------------
//  Servidor
// ---------------------------------------------------------------------
function responder(res, codigo, corpo) {
    const texto = JSON.stringify(corpo);
    res.writeHead(codigo, {
        "Content-Type": "application/json; charset=utf-8",
        "Content-Length": Buffer.byteLength(texto, "utf8"),
        "Cache-Control": "no-store",
    });
    res.end(texto);
}

const servidor = http.createServer(async function (req, res) {
    if (req.method !== "GET") { return responder(res, 405, { erro: "somente GET" }); }

    // A rota vem sem a query: nenhum endpoint aceita parametro, entao
    // nao ha entrada de quem consulta para tratar.
    const rota = (req.url || "/").split("?")[0].replace(/\/+$/, "") || "/";

    try {
        if (rota === "/" || rota === "/status") {
            const s = await servicos();
            return responder(res, 200, {
                servidor: "WarOne",
                versao: versao,
                locale: locale,
                noAr: s.login && s.banco,
                servicos: s,
                online: await online(),
                contas: await contas(),
                perfis: await perfis(),
            });
        }
        if (rota === "/online")   { return responder(res, 200, { online: await online() }); }
        if (rota === "/contas")   { return responder(res, 200, { contas: await contas(), perfis: await perfis() }); }
        if (rota === "/noticias") { return responder(res, 200, { noticias: await noticias() }); }
        return responder(res, 404, { erro: "rota desconhecida" });
    } catch (e) {
        // Um erro aqui nunca deve derrubar a API nem vazar caminho de
        // arquivo para quem consulta.
        console.log("[API]:Erro em " + rota + ": " + e.message);
        return responder(res, 500, { erro: "falha interna" });
    }
});

servidor.on("error", function (e) {
    console.log("[API]:Falhou ao subir: " + e.message);
    process.exit(1);
});

servidor.listen(porta, "0.0.0.0", function () {
    console.log("[API]:Rotas /status /online /contas /noticias");
    console.log("[API]:Online na porta " + porta);
});
