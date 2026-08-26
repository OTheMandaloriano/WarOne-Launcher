// Renova os caches dinamicos em intervalos fixos.
//
// Por que existe: o Masterserver consome cache mas nunca o gera. Ele rele
// o MongoDB a cada 10 segundos e recarrega quando o hash muda. Se ninguem
// regravar, o cache fica congelado no estado da primeira geracao, e o
// ranking de clas para no tempo.
//
// O material original resolvia isso com os TimerCache*.bat, que sao o
// mesmo comando num laco infinito. Este script faz o mesmo trabalho num
// processo so, que o PARAR-SERVIDOR ja sabe encerrar porque roda com o
// node.exe da propria instalacao.
//
// Uso: node _renovar-cache.js <locale> <versao>

const { spawn } = require("child_process");
const path = require("path");

const locale = process.argv[2] || "br";
const versao = process.argv[3] || "1.11700.452.21500";
const pastaCache = path.join(__dirname, "Tools", "Cache");
const node = process.execPath;

// Os intervalos vem dos TimerCache originais. O clan_list muda a cada
// partida de cla; as missoes PvE mudam muito devagar.
//
// O 'shop' fica de fora de proposito: ele so muda quando alguem edita a
// loja no gamedata, e regenerar 200 KB a toa a cada poucos minutos custa
// mais do que resolve. Quando a loja mudar, INICIAR-SERVIDOR o regera.
const tarefas = [
    { modulo: "clan_list",    locale: "all",  versao: "all", intervalo: 240 },
    { modulo: "missions_pve", locale: locale, versao: versao, intervalo: 7200 },
];

function gerar(t) {
    if (t.rodando) {
        // A geracao anterior ainda nao terminou. Pular e mais seguro que
        // empilhar dois processos escrevendo o mesmo documento.
        console.log(`[Renovador] '${t.modulo}' ainda rodando, pulando este ciclo`);
        return;
    }
    t.rodando = true;
    const inicio = Date.now();
    const p = spawn(node, ["index.js", `modules=${t.modulo}`, `version=${t.versao}`, `locale=${t.locale}`],
                    { cwd: pastaCache, stdio: "ignore" });
    p.on("exit", (code) => {
        t.rodando = false;
        const seg = ((Date.now() - inicio) / 1000).toFixed(1);
        if (code === 0) console.log(`[Renovador] '${t.modulo}' renovado em ${seg}s`);
        else           console.log(`[Renovador] '${t.modulo}' falhou (codigo ${code}) apos ${seg}s`);
    });
    p.on("error", (e) => { t.rodando = false; console.log(`[Renovador] '${t.modulo}' erro: ${e.message}`); });
}

for (const t of tarefas) {
    // Sem disparo imediato: quem inicia o servidor ja garantiu que os
    // caches existem. O primeiro ciclo vem no intervalo normal.
    setInterval(() => gerar(t), t.intervalo * 1000);
    console.log(`[Renovador] '${t.modulo}' a cada ${t.intervalo}s (locale=${t.locale})`);
}

console.log("[Renovador] Online");
