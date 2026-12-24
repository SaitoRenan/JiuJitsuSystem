// Tudo sobre uma luta: as contas que várias telas usam, o formulário de resultado e a aba "Lutas".
import { ler, alterar } from './api.js';
import { $, esc, faixa, seEntrou, avisar, abrirFormulario, recarregar } from './util.js';

// A API manda uma lista reta de lutas. Aqui ela vira grupos (categoria + faixa), e cada grupo vira fases.
export function agrupar(lutas) {
    const grupos = new Map();
    for (const l of lutas) {
        const chave = `${l.categoriaId}-${l.faixa}`;
        if (!grupos.has(chave)) grupos.set(chave, { chave, categoria: l.categoria, faixa: l.faixa, lutas: [], fases: [] });
        const g = grupos.get(chave);
        if (g.fases.at(-1)?.[0].fase !== l.fase) g.fases.push([]);
        g.fases.at(-1).push(l);
        g.lutas.push(l);
    }
    return [...grupos.values()];
}

export const deVerdade = l => l.metodo !== 'BYE';
export const pronta = l => l.atleta1Id && l.atleta2Id && !l.vencedorId;
export const nomeDaFase = n => ({ 1: 'Final', 2: 'Semifinal', 4: 'Quartas de final', 8: 'Oitavas de final' })[n] ?? `Fase de ${n * 2}`;

// "Pontos, 4 a 2" ou só "Finalização".
export const comoFoi = l => l.pontos1 == null || l.pontos2 == null ? l.metodo : `${l.metodo}, ${Math.max(l.pontos1, l.pontos2)} a ${Math.min(l.pontos1, l.pontos2)}`;

const lado = (l, n) => `<div class="lado ${l.vencedorId ? l.vencedorId === l[`atleta${n}Id`] ? 'venceu' : 'perdeu' : ''}"><a href="#atleta/${l[`atleta${n}Id`]}">${esc(l[`atleta${n}`])}</a><small>${esc(l[`academia${n}`])}</small></div>`;

// Uma luta em uma linha: um atleta de cada lado e, no meio, o x ou o resultado.
export const linhaDeLuta = l => `
    <article class="duelo ${pronta(l) ? 'pronta' : ''}">
        <header>${faixa(l.faixa)}<span>${esc(l.categoria)}, ${nomeDaFase(l.fase).toLowerCase()}</span></header>
        ${lado(l, 1)}<div class="meio">${l.vencedorId ? esc(comoFoi(l)) : 'x'}</div>${lado(l, 2)}
        ${pronta(l) ? seEntrou(`<button data-resultado="${l.id}">Lançar resultado</button>`) : ''}
    </article>`;

// Liga os botões "Lançar resultado" que já estão na tela.
export function ligarResultados(lutas) {
    for (const b of document.querySelectorAll('[data-resultado]')) b.onclick = () => registrar(lutas.find(l => l.id == b.dataset.resultado));
}

// ---------- Aba "Lutas" ----------
export async function abaLutas(c) {
    if (!c.temChaves) {
        $('#parte').innerHTML = '<div class="vazio"><p>As lutas aparecem aqui depois que as chaves forem geradas.</p></div>';
        return;
    }
    const lutas = (await ler(`campeonatos/${c.id}/lutas`)).filter(l => deVerdade(l) && l.atleta1Id && l.atleta2Id);
    $('#parte').innerHTML = `
        <label class="procurar">Procurar<input type="search" id="quem" placeholder="Atleta, academia ou categoria"></label>
        <div id="duelos"></div>`;

    const mostrar = () => {
        const texto = $('#quem').value.trim().toLowerCase();
        const vistas = lutas.filter(l => `${l.atleta1} ${l.atleta2} ${l.academia1} ${l.academia2} ${l.categoria} ${l.faixa}`.toLowerCase().includes(texto));
        const prontas = vistas.filter(pronta), feitas = vistas.filter(l => l.vencedorId);
        $('#duelos').innerHTML = `
            <section><h2>${prontas.length ? `Prontas para lutar (${prontas.length})` : 'Nenhuma luta esperando'}</h2><div class="duelos">${prontas.map(linhaDeLuta).join('')}</div></section>
            ${feitas.length ? `<section><h2>Já lutaram (${feitas.length})</h2><div class="duelos">${feitas.map(linhaDeLuta).join('')}</div></section>` : ''}`;
        ligarResultados(lutas);
    };
    $('#quem').oninput = mostrar;
    mostrar();
}

// ---------- Resultado ----------
export function registrar(l) {
    abrirFormulario('Resultado da luta', `
        <fieldset class="opcoes placar"><legend>Quem venceu?</legend>${[1, 2].map(n => `
            <div><label class="opcao"><input type="radio" name="vencedorId" value="${l[`atleta${n}Id`]}" required><span>${esc(l[`atleta${n}`])}<br><small>${esc(l[`academia${n}`])}</small></span></label>
            <label>Pontos<input name="pontos${n}" type="number" min="0" max="99" inputmode="numeric" placeholder="0"></label></div>`).join('')}</fieldset>
        <fieldset class="opcoes fichas"><legend>Como terminou?</legend>${['Pontos', 'Finalização', 'Vantagens', 'Decisão', 'WO'].map((m, i) => `
            <label><input type="radio" name="metodo" value="${m}" ${i ? '' : 'checked'}><span>${m}</span></label>`).join('')}</fieldset>`,
        'Salvar resultado', async f => {
            const numero = nome => f.get(nome) === '' ? null : Number(f.get(nome));
            await alterar(`lutas/${l.id}/resultado`, { vencedorId: numero('vencedorId'), metodo: f.get('metodo'), pontos1: numero('pontos1'), pontos2: numero('pontos2') });
            avisar('Resultado salvo.');
            recarregar();
        });
}
