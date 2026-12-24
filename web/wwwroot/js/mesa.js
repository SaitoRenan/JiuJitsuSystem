// A tela de quem fica na mesa do tatame: placar grande, relógio e a fila das próximas lutas.
import { ler, alterar, apagar } from './api.js';
import { $, esc, faixa, hora, dataBr, periodo, opcoes, ligar, avisar, abrirFormulario, confirmar, recarregar } from './util.js';
import { deVerdade, pronta, nomeDaFase, comoFoi, registrar, pelaMesa } from './lutas.js';

export async function telaMesa(id, diaId, tatame) {
    if (!id) return escolherCampeonato();
    const c = await ler(`campeonatos/${id}`);
    if (!c.temChaves) throw new Error('As chaves deste campeonato ainda não foram sorteadas.');
    const lutas = (await ler(`campeonatos/${id}/lutas`)).filter(deVerdade);

    // Sem dia no endereço, abre o primeiro que ainda tem luta.
    const dia = c.dias.find(d => d.id == diaId) ?? c.dias.find(d => lutas.some(l => l.diaId === d.id && !l.vencedorId)) ?? c.dias.at(-1);
    const n = Number(tatame ?? 1);
    const fila = lutas.filter(l => l.diaId === dia.id && l.tatame === n).sort((a, b) => a.ordem - b.ordem);
    const atual = fila.find(l => l.comecou && !l.vencedorId) ?? fila.find(pronta);
    const faltam = fila.filter(l => !l.vencedorId && l !== atual), feitas = fila.filter(l => l.vencedorId).reverse();

    $('#tela').innerHTML = `
        <div class="cabeca"><div><a class="voltar" href="#mesa">Trocar de campeonato</a><h1>Tatame ${n}</h1><p class="leve">${esc(c.nome)}, ${dataBr(dia.inicio)}. ${feitas.length} de ${fila.length} lutas feitas.</p></div>
            <div class="acoes">${c.dias.length > 1 ? `<label>Dia<select id="dia">${opcoes(c.dias.map(d => [d.id, dataBr(d.inicio)]), dia.id)}</select></label>` : ''}
            <label>Tatame<select id="tatame">${opcoes(Array.from({ length: dia.tatames }, (_, i) => [i + 1, `Tatame ${i + 1}`]), n)}</select></label><a class="botao claro" href="#pesagem/${id}">Pesagem</a></div></div>
        <div id="placar">${atual ? '' : `<div class="vazio"><p>${faltam.length ? 'A próxima luta espera o resultado de outra. Atualize daqui a pouco.' : 'Acabaram as lutas deste tatame neste dia.'}</p>${faltam.length ? '<button id="atualizar">Atualizar</button>' : ''}</div>`}</div>
        <div class="dois">
            <section><h2>Próximas</h2><ol class="fila">${faltam.map(l => `<li><time>${hora(l.previsto)}</time><div>${nomes(l)}</div>${dia.tatames > 1 ? `<button class="claro mini" data-mudar="${l.id}">Mudar de tatame</button>` : ''}</li>`).join('') || '<li><div>Nenhuma.</div></li>'}</ol></section>
            <section><h2>Já lutaram</h2><ol class="fila">${feitas.map(l => `<li><div>${nomes(l)}<br><small>${esc(l.vencedorId === l.atleta1Id ? l.atleta1 : l.atleta2)} venceu. ${esc(comoFoi(l))}</small></div><button class="claro mini" data-desfazer="${l.id}">Desfazer</button></li>`).join('') || '<li><div>Nenhuma ainda.</div></li>'}</ol></section>
        </div>`;

    const ir = () => { location.hash = `mesa/${id}/${$('#dia')?.value ?? dia.id}/${$('#tatame').value}`; };
    $('#tatame').onchange = ir;
    $('#dia')?.addEventListener('change', ir);
    $('#atualizar')?.addEventListener('click', recarregar);
    if (atual) abrirPlacar(atual);

    ligar('desfazer', x => confirmar('Desfazer o resultado?', 'A luta volta para a fila e o vencedor sai da fase seguinte.', 'Desfazer', async () => { await apagar(`lutas/${x}/resultado`); recarregar(); }));
    ligar('mudar', x => abrirFormulario('Mudar de tatame', `<p class="leve">A luta vai para o fim da fila do outro tatame.</p>
        <label>Tatame<select name="tatame">${opcoes(Array.from({ length: dia.tatames }, (_, i) => i + 1).filter(t => t !== n).map(t => [t, `Tatame ${t}`]))}</select></label>`, 'Mudar', async f => { await alterar(`lutas/${x}/tatame`, { tatame: Number(f.get('tatame')) }); recarregar(); }));
}

const nomes = l => `<b>${l.atleta1 ? esc(l.atleta1) : 'A definir'}</b> x <b>${l.atleta2 ? esc(l.atleta2) : 'A definir'}</b><br><small>${esc(l.categoria)}, ${l.faixa}, ${nomeDaFase(l.fase).toLowerCase()}</small>`;

async function escolherCampeonato() {
    const lista = (await ler('campeonatos')).filter(c => c.temChaves && c.situacao !== 'Encerrado');
    $('#tela').innerHTML = `<h1>Mesa</h1><div class="lista">${lista.map(c => `<a href="#mesa/${c.id}"><h3>${esc(c.nome)}</h3><span class="situacao">${c.situacao}</span><span class="leve">${esc(c.cidade)}, ${periodo(c)}. ${c.lutasFeitas} de ${c.lutas} lutas feitas.</span></a>`).join('') || '<div class="vazio"><p>Nenhum campeonato com lutas marcadas agora.</p></div>'}</div>`;
}

// ---------- O placar ----------
const GOLPES = [[2, 'Queda, raspagem, joelho na barriga'], [3, 'Passagem de guarda'], [4, 'Montada, costas']];
let tique;

function abrirPlacar(l) {
    const p = Object.fromEntries(['pontos1', 'pontos2', 'vantagens1', 'vantagens2', 'punicoes1', 'punicoes2'].map(k => [k, l[k]]));
    const lado = n => `<div class="canto canto${n}">
        <div class="quem-luta"><b>${esc(l[`atleta${n}`])}</b><small>${esc(l[`academia${n}`])}${l[`fora${n}`] ? '. Passou do peso' : ''}</small></div>
        <output class="pontos" id="pontos${n}"></output>
        <div class="golpes">${GOLPES.map(([v, nome]) => `<button data-somar="pontos${n}:${v}" title="${nome}" aria-label="${nome}, ${v} pontos">+${v}</button>`).join('')}<button class="menos" data-somar="pontos${n}:-1" aria-label="Tirar 1 ponto">−1</button></div>
        <div class="extras">${[['vantagens', 'Vantagem'], ['punicoes', 'Punição']].map(([campo, nome]) => `<div><button data-somar="${campo}${n}:1">${nome}</button><output id="${campo}${n}"></output><button class="menos" data-somar="${campo}${n}:-1" aria-label="Tirar ${nome.toLowerCase()}">−</button></div>`).join('')}</div>
    </div>`;

    $('#placar').innerHTML = `<section class="marcador" aria-label="Placar">
        <header>${faixa(l.faixa)}<span>${esc(l.categoria)}, ${nomeDaFase(l.fase).toLowerCase()}</span></header>
        ${lado(1)}
        <div class="relogio"><output id="tempo"></output><button id="relogio"></button><button class="claro" id="zerar">Voltar ao começo</button><button class="encerrar" id="encerrar">Encerrar a luta</button></div>
        ${lado(2)}
    </section>`;

    const pintar = () => { for (const k in p) $('#' + k).textContent = p[k]; };
    pintar();

    // Cada toque muda a tela na hora e manda o placar para o servidor. O público vê no site.
    // As gravações vão uma de cada vez, para a última valer.
    let gravando = Promise.resolve();
    const gravar = () => { gravando = gravando.then(() => alterar(`lutas/${l.id}/placar`, p)).catch(erro => avisar(erro.message)); };
    for (const b of document.querySelectorAll('[data-somar]')) b.onclick = () => {
        const [campo, valor] = b.dataset.somar.split(':');
        somar(p, campo, Number(valor));
        pintar();
        gravar();
        if (p.punicoes1 === 4 || p.punicoes2 === 4) avisar('Quarta punição: é desclassificação. Encerre a luta.');
    };

    const tempo = relogioDaLuta(l);
    const mostrarTempo = () => {
        if (!$('#tempo')) return clearInterval(tique);   // saiu da tela
        const s = tempo.restante();
        $('#tempo').textContent = `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
        $('#tempo').classList.toggle('acabou', s === 0);
        $('#relogio').textContent = tempo.rodando() ? 'Parar' : s < l.minutos * 60 ? 'Continuar' : 'Começar';
        $('#relogio').disabled = s === 0;
    };
    $('#relogio').onclick = () => {
        if (tempo.rodando()) tempo.parar(); else { tempo.andar(); if (!l.comecou) { l.comecou = true; alterar(`lutas/${l.id}/comecar`).catch(erro => avisar(erro.message)); } }
        mostrarTempo();
    };
    $('#zerar').onclick = () => { tempo.zerar(); mostrarTempo(); };
    $('#encerrar').onclick = async () => {
        tempo.parar();
        mostrarTempo();
        await gravando;
        const quarta = p.punicoes1 === 4 ? 2 : p.punicoes2 === 4 ? 1 : null;
        registrar({ ...l, ...p }, quarta ? { vencedor: quarta, metodo: 'Desclassificação' } : pelaMesa(p), () => { tempo.esquecer(); recarregar(); });
    };
    clearInterval(tique);
    tique = setInterval(mostrarTempo, 250);
    mostrarTempo();
}

// Soma no placar. A punição também mexe no do outro: a segunda dá uma vantagem e a terceira dá dois pontos.
function somar(p, campo, valor) {
    const antes = p[campo];
    p[campo] = Math.min(campo.startsWith('punicoes') ? 4 : 99, Math.max(0, antes + valor));
    if (!campo.startsWith('punicoes') || p[campo] === antes) return;
    const outro = campo.endsWith('1') ? 2 : 1, degrau = Math.max(antes, p[campo]), sinal = Math.sign(valor);
    if (degrau === 2) p[`vantagens${outro}`] = Math.max(0, p[`vantagens${outro}`] + sinal);
    if (degrau === 3) p[`pontos${outro}`] = Math.max(0, p[`pontos${outro}`] + 2 * sinal);
}

// O relógio guarda no navegador quanto falta e desde quando está andando. Recarregar a página não perde o tempo.
function relogioDaLuta(l) {
    const chave = `luta-${l.id}`, cheio = l.minutos * 60000;
    let r = { falta: cheio, desde: null };
    try { r = JSON.parse(localStorage.getItem(chave)) ?? r; } catch { /* navegador sem memória: o relógio funciona até recarregar */ }
    const guardar = () => { try { localStorage.setItem(chave, JSON.stringify(r)); } catch { /* idem */ } };
    const falta = () => Math.max(0, r.falta - (r.desde ? Date.now() - r.desde : 0));
    return {
        restante: () => Math.ceil(falta() / 1000),
        rodando: () => r.desde !== null && falta() > 0,
        andar() { r = { falta: falta(), desde: Date.now() }; guardar(); },
        parar() { r = { falta: falta(), desde: null }; guardar(); },
        zerar() { r = { falta: cheio, desde: null }; guardar(); },
        esquecer() { try { localStorage.removeItem(chave); } catch { /* idem */ } }
    };
}
