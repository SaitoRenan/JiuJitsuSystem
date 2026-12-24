// Tudo sobre uma luta: as contas que várias telas usam, o formulário de resultado e a aba "Lutas".
import { ler, alterar } from './api.js';
import { $, esc, faixa, hora, dataBr, diaDaSemana, opcoes, agruparPor, semAcento, ligar, avisar, abrirFormulario, recarregar } from './util.js';

// A API manda uma lista reta de lutas. Aqui ela vira grupos (um por categoria), e cada grupo vira fases.
export const agrupar = lutas => [...agruparPor(lutas, l => l.categoriaId).values()].map(lista => ({
    id: lista[0].categoriaId, categoria: lista[0].categoria, faixa: lista[0].faixa, lutas: lista, fases: [...agruparPor(lista, l => l.fase).values()]
}));

export const deVerdade = l => l.metodo !== 'BYE';
export const pronta = l => l.atleta1Id && l.atleta2Id && !l.vencedorId;
export const acontecendo = l => l.comecou && !l.vencedorId;
export const nomeDaFase = n => ({ 1: 'Final', 2: 'Semifinal', 4: 'Quartas de final', 8: 'Oitavas de final' })[n] ?? `Fase de ${n * 2}`;

// "Pontos, 4 a 2" ou só "Finalização".
export const comoFoi = l => ['Pontos', 'Vantagens', 'Punições', 'Decisão'].includes(l.metodo) ? `${l.metodo}, ${Math.max(l.pontos1, l.pontos2)} a ${Math.min(l.pontos1, l.pontos2)}` : l.metodo;

const lado = (l, n) => `<div class="lado ${l.vencedorId ? l.vencedorId === l[`atleta${n}Id`] ? 'venceu' : 'perdeu' : ''}">${l[`atleta${n}Id`] ? `<a href="#atleta/${l[`atleta${n}Id`]}">${esc(l[`atleta${n}`])}</a><small>${esc(l[`academia${n}`])}</small>` : '<span class="leve">A definir</span>'}</div>`;

// Uma luta em uma linha: um atleta de cada lado e, no meio, o x, o placar ou o resultado.
export const linhaDeLuta = l => `
    <article class="duelo ${acontecendo(l) ? 'agora' : ''}">
        <header>${faixa(l.faixa)}<span>${esc(l.categoria)}, ${nomeDaFase(l.fase).toLowerCase()}</span></header>
        ${lado(l, 1)}<div class="meio">${l.vencedorId ? esc(comoFoi(l)) : l.comecou ? `${l.pontos1} x ${l.pontos2}` : 'x'}</div>${lado(l, 2)}
        <footer>${l.vencedorId ? '' : l.comecou ? `Lutando agora no tatame ${l.tatame}` : `Tatame ${l.tatame}, prevista para ${hora(l.previsto)}`}</footer>
    </article>`;

export const ligarResultados = lutas => ligar('resultado', id => registrar(lutas.find(l => l.id == id)));

// ---------- Aba "Lutas" ----------
const filtro = { dia: null, texto: '' };
let atualizar;

export async function abaLutas(c) {
    let lutas = (await ler(`campeonatos/${c.id}/lutas`)).filter(deVerdade);
    const dias = c.dias.filter(d => lutas.some(l => l.diaId === d.id));
    // Abre no primeiro dia que ainda tem luta para acontecer.
    if (!dias.some(d => d.id === filtro.dia)) filtro.dia = (dias.find(d => lutas.some(l => l.diaId === d.id && !l.vencedorId)) ?? dias.at(-1))?.id;

    $('#parte').innerHTML = `
        <div class="filtros lutas-filtro">
            <label>Procurar<input type="search" id="quem" placeholder="Seu nome, academia ou categoria" value="${esc(filtro.texto)}"></label>
            ${dias.length > 1 ? `<label>Dia<select id="dia">${opcoes(dias.map(d => [d.id, `${diaDaSemana(d.inicio)}, ${dataBr(d.inicio)}`]), filtro.dia)}</select></label>` : ''}
        </div>
        <div id="duelos"></div>`;

    const mostrar = () => {
        const texto = semAcento(filtro.texto.trim());
        // Quem procura um nome vê todas as lutas dele, em qualquer dia.
        const vistas = lutas.filter(l => texto ? semAcento(`${l.atleta1} ${l.atleta2} ${l.academia1} ${l.academia2} ${l.categoria} ${l.faixa}`).includes(texto) : l.diaId === filtro.dia).sort((a, b) => a.previsto.localeCompare(b.previsto) || a.ordem - b.ordem);
        const agora = vistas.filter(acontecendo), proximas = vistas.filter(l => !l.vencedorId && !l.comecou), feitas = vistas.filter(l => l.vencedorId).reverse();
        const tatames = [...agruparPor(proximas, l => l.tatame)].sort((a, b) => a[0] - b[0]);
        $('#duelos').innerHTML = `
            ${agora.length ? `<section><h2>Lutando agora</h2><div class="duelos">${agora.map(linhaDeLuta).join('')}</div></section>` : ''}
            ${tatames.length ? `<div class="tatames">${tatames.map(([n, fila]) => `<section><h2>Tatame ${n}</h2><ol class="fila">${fila.sort((a, b) => a.ordem - b.ordem).map(l => `<li><time>${hora(l.previsto)}</time><div><b>${l.atleta1 ? esc(l.atleta1) : 'A definir'}</b> x <b>${l.atleta2 ? esc(l.atleta2) : 'A definir'}</b><br><small>${esc(l.categoria)}, ${l.faixa}, ${nomeDaFase(l.fase).toLowerCase()}</small></div></li>`).join('')}</ol></section>`).join('')}</div>` : ''}
            ${feitas.length ? `<section><h2>Já lutaram</h2><div class="duelos">${feitas.map(linhaDeLuta).join('')}</div></section>` : ''}
            ${vistas.length ? '' : '<p>Nenhuma luta encontrada.</p>'}`;
    };
    $('#quem').oninput = e => { filtro.texto = e.target.value; mostrar(); };
    $('#dia')?.addEventListener('change', e => { filtro.dia = Number(e.target.value); mostrar(); });
    mostrar();

    // Durante o campeonato, a tela busca os resultados novos sozinha.
    clearInterval(atualizar);
    if (c.situacao === 'Em andamento') atualizar = setInterval(async () => {
        if (location.hash !== `#campeonato/${c.id}/lutas` && location.hash !== `#campeonato/${c.id}`) return clearInterval(atualizar);
        if (document.hidden) return;
        lutas = (await ler(`campeonatos/${c.id}/lutas`).catch(() => lutas)).filter(deVerdade);
        if ($('#duelos')) mostrar();
    }, 10000);
}

// ---------- Resultado ----------
const METODOS = ['Pontos', 'Finalização', 'Vantagens', 'Punições', 'Decisão', 'Desclassificação', 'WO'];

// Quem está ganhando pelo placar, na ordem do desempate: pontos, vantagens, menos punições.
export function pelaMesa(p) {
    for (const [metodo, diferenca] of [['Pontos', p.pontos1 - p.pontos2], ['Vantagens', p.vantagens1 - p.vantagens2], ['Punições', p.punicoes2 - p.punicoes1]])
        if (diferenca) return { metodo, vencedor: diferenca > 0 ? 1 : 2 };
    return { metodo: 'Decisão', vencedor: null };
}

export function registrar(l, sugestao = {}, depois = recarregar) {
    const fora = l.fora1 !== l.fora2 ? (l.fora1 ? 2 : 1) : null;   // só um passou do peso: o outro vence
    const vencedor = fora ?? sugestao.vencedor, metodo = fora ? 'WO' : sugestao.metodo ?? 'Pontos';
    const campos = [['pontos', 'Pontos', 99], ['vantagens', 'Vantagens', 99], ['punicoes', 'Punições', 4]];
    abrirFormulario('Resultado da luta', `
        ${fora ? `<p class="falha">${esc(l[`atleta${3 - fora}`])} passou do peso na balança.</p>` : ''}
        <fieldset class="opcoes placar"><legend>Quem venceu?</legend>${[1, 2].map(n => `
            <div><label class="opcao"><input type="radio" name="vencedorId" value="${l[`atleta${n}Id`]}" required ${vencedor === n ? 'checked' : ''}><span>${esc(l[`atleta${n}`])}<br><small>${esc(l[`academia${n}`])}</small></span></label>
            <div class="tres">${campos.map(([campo, nome, maximo]) => `<label>${nome}<input name="${campo}${n}" type="number" min="0" max="${maximo}" inputmode="numeric" value="${l[campo + n]}"></label>`).join('')}</div></div>`).join('')}</fieldset>
        <fieldset class="opcoes fichas"><legend>Como terminou?</legend>${METODOS.map(m => `
            <label><input type="radio" name="metodo" value="${m}" ${m === metodo ? 'checked' : ''}><span>${m}</span></label>`).join('')}</fieldset>`,
        'Salvar resultado', async f => {
            const placar = Object.fromEntries(campos.flatMap(([campo]) => [1, 2].map(n => [campo + n, Number(f.get(campo + n))])));
            await alterar(`lutas/${l.id}/resultado`, { vencedorId: Number(f.get('vencedorId')), metodo: f.get('metodo'), placar });
            avisar('Resultado salvo.');
            depois();
        });
}
