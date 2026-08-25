// Verifica quais caches ja existem no MongoDB.
// Uso: node verificar-cache.js <locale> <versao>
// Saida: uma linha por cache, "nome=ok" ou "nome=faltando". Codigo 0 se todos ok.
const { MongoClient } = require("mongodb");

const locale = process.argv[2] || "br";
const versao = process.argv[3] || "1.11700.452.21500";

const esperados = [
    { nome: "shop",         colecao: `cache_${locale}_${versao}` },
    { nome: "missions_pve", colecao: `cache_${locale}_${versao}` },
    { nome: "clan_list",    colecao: "cache_all_all" },
];

(async () => {
    let cliente;
    try {
        cliente = await MongoClient.connect("mongodb://127.0.0.1:27017/", {
            useNewUrlParser: true, useUnifiedTopology: true, serverSelectionTimeoutMS: 5000,
        });
    } catch (e) {
        console.log("mongodb=inacessivel");
        process.exit(2);
    }
    const db = cliente.db("warface");
    let faltando = 0;
    for (const item of esperados) {
        const doc = await db.collection(item.colecao).findOne({ _id: item.nome });
        if (doc && doc.hash) {
            console.log(`${item.nome}=ok`);
        } else {
            console.log(`${item.nome}=faltando`);
            faltando++;
        }
    }
    await cliente.close();
    process.exit(faltando > 0 ? 1 : 0);
})();
