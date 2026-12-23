import { ler, criar, alterar, apagar } from './api.js';
import { $, esc, faixa, dataBr, kg, opcoes, seEntrou, conta, avisar, abrirFormulario, confirmar } from './util.js';

// Tela de um campeonato, com três abas. O endereço guarda tudo: #campeonato/1/chaves/4-Azul
export async function telaCampeonato(id, aba = 'chaves', grupo) {
    const c = await ler(`campeonatos/${id}`);
    const abas = [['chaves', 'Chaves'], ['inscritos', `Inscritos (${c.inscritos})`], ['podio', 'Pódio']];

    $('#tela').innerHTML = `
        <div class="cabeca">
            <div><a class="voltar" href="#campeonatos">Voltar para campeonatos</a><h1>${esc(c.nome)}</h1>
            <p class="leve">${esc(c.cidade)}, ${dataBr(c.data)}. ${c.situacao}${c.temChaves ? `, ${c.lutasFeitas} de ${c.lutas} lutas feitas` : ''}.</p></div>
            <div class="acoes" id="acoes"></div>
        </div>
        <nav class="abas" aria-label="Partes do campeonato">${abas.map(([k, nome]) => `<a href="#campeonato/${id}/${k}" ${k === aba ? 'aria-current="page"' : ''}>${nome}</a>`).join('')}</nav>
        <div id="parte"></div>`;

    await ({ chaves: abaChaves, inscritos: abaInscritos, podio: abaPodio }[aba] ?? abaChaves)(c, grupo);
}

// Desenha a tela de novo, no mesmo endereço, com os dados novos.
const recarregar = () => dispatchEvent(new HashChangeEvent('hashchange'));

// ---------- Chaves ----------
async function abaChaves(c, grupo) {
    if (!c.temChaves) {
        $('#parte').innerHTML = `<div class="vazio"><p>${c.inscritos ? `As chaves ainda não foram geradas. São ${c.inscritos} atletas inscritos.` : 'Nenhum atleta inscrito ainda.'}</p>
            ${seEntrou(c.inscritos ? '<button id="gerar">Gerar chaves</button>' : `<a class="botao" href="#campeonato/${c.id}/inscritos">Inscrever atletas</a>`)}</div>`;
        $('#gerar')?.addEventListener('click', () => gerar(c));
        return;
    }

    const lutas = await ler(`campeonatos/${c.id}/lutas`);
    const grupos = agrupar(lutas);
    const atual = grupos.find(g => g.chave === grupo) ?? grupos.find(g => g.lutas.some(pronta)) ?? grupos[0];
    const link = g => `#campeonato/${c.id}/chaves/${g.chave}`;

    $('#parte').innerHTML = `
        <div class="chaveamento">
            <nav class="grupos" aria-label="Categorias">${grupos.map(g => `
                <a href="${link(g)}" ${g === atual ? 'aria-current="page"' : ''}><b>${esc(g.categoria)}</b>${faixa(g.faixa)}<small>${andamento(g)}</small></a>`).join('')}</nav>
            <label class="so-celular">Categoria<select id="trocar">${opcoes(grupos.map(g => [link(g), `${g.categoria}, ${g.faixa}: ${andamento(g)}`]), link(atual))}</select></label>
            <section>
                <div class="amarra ${atual.faixa}"><h2>${esc(atual.categoria)}, ${atual.faixa}</h2></div>
                <div class="chave" tabindex="0" aria-label="Chave de ${esc(atual.categoria)}, faixa ${atual.faixa}">${atual.fases.map(fase => `
                    <div class="fase"><h3>${nomeDaFase(fase[0].fase)}</h3><div class="lutas">${fase.map(l => `<div class="lugar">${cartao(l)}</div>`).join('')}</div></div>`).join('')}</div>
            </section>
        </div>`;

    $('#trocar').onchange = e => { location.hash = e.target.value; };
    for (const b of document.querySelectorAll('[data-resultado]')) b.onclick = () => registrar(lutas.find(l => l.id == b.dataset.resultado));
    for (const b of document.querySelectorAll('[data-desfazer]')) b.onclick = () => confirmar('Desfazer resultado?', 'O vencedor sai da fase seguinte.', 'Desfazer', async () => {
        await apagar(`lutas/${b.dataset.desfazer}/resultado`);
        recarregar();
    });

    $('#acoes').innerHTML = seEntrou(c.lutasFeitas ? '' : '<button class="perigo" id="apagar-chaves">Apagar chaves</button>');
    $('#apagar-chaves')?.addEventListener('click', () => confirmar('Apagar as chaves?', 'As inscrições continuam. Depois você pode gerar um sorteio novo.', 'Apagar chaves', async () => {
        await apagar(`campeonatos/${c.id}/chaves`);
        recarregar();
    }));
}

// A API manda uma lista reta de lutas. Aqui ela vira grupos (categoria + faixa), e cada grupo vira fases.
function agrupar(lutas) {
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

const deVerdade = l => l.metodo !== 'BYE';
const pronta = l => l.atleta1Id && l.atleta2Id && !l.vencedorId;
const nomeDaFase = n => ({ 1: 'Final', 2: 'Semifinal', 4: 'Quartas de final', 8: 'Oitavas de final' })[n] ?? `Fase de ${n * 2}`;
function andamento(g) {
    const total = g.lutas.filter(deVerdade).length;
    return total ? `${g.lutas.filter(l => deVerdade(l) && l.vencedorId).length} de ${total}` : 'sem luta';
}

function cartao(l) {
    const lutador = n => {
        const id = l[`atleta${n}Id`], resultado = !l.vencedorId ? '' : l.vencedorId === id ? 'venceu' : 'perdeu';
        if (!id) return `<div class="lutador"><span class="leve">${l.metodo === 'BYE' ? 'Sem adversário' : 'A definir'}</span></div>`;
        return `<div class="lutador ${resultado}"><span>${esc(l[`atleta${n}`])}</span><small>${esc(l[`academia${n}`])}</small>${l[`pontos${n}`] != null ? `<b>${l[`pontos${n}`]}</b>` : ''}</div>`;
    };
    const pe = l.metodo === 'BYE' ? 'Avança sem lutar'
        : l.vencedorId ? `${esc(l.metodo)}${seEntrou(`<button class="claro mini" data-desfazer="${l.id}">Desfazer</button>`)}`
        : pronta(l) ? `Pronta para lutar${seEntrou(`<button class="mini" data-resultado="${l.id}">Resultado</button>`)}` : '';
    return `<article class="luta ${pronta(l) ? 'pronta' : ''}">${lutador(1)}${lutador(2)}${pe ? `<div class="pe">${pe}</div>` : ''}</article>`;
}

function registrar(l) {
    abrirFormulario('Resultado da luta', `
        <fieldset class="opcoes"><legend>Quem venceu?</legend>${[1, 2].map(n => `
            <label class="opcao"><input type="radio" name="vencedorId" value="${l[`atleta${n}Id`]}" required>${esc(l[`atleta${n}`])}</label>`).join('')}</fieldset>
        <label>Como terminou<select name="metodo">${opcoes(['Finalização', 'Pontos', 'Vantagens', 'Decisão', 'WO'].map(m => [m, m]), 'Pontos')}</select></label>
        <div class="dupla">${[1, 2].map(n => `<label>Pontos de ${esc(l[`atleta${n}`].split(' ')[0])}<input name="pontos${n}" type="number" min="0" max="99" inputmode="numeric"></label>`).join('')}</div>`,
        'Salvar resultado', async f => {
            const numero = nome => f.get(nome) === '' ? null : Number(f.get(nome));
            await alterar(`lutas/${l.id}/resultado`, { vencedorId: numero('vencedorId'), metodo: f.get('metodo'), pontos1: numero('pontos1'), pontos2: numero('pontos2') });
            avisar('Resultado salvo.');
            recarregar();
        });
}

const gerar = c => confirmar('Gerar as chaves?', `São ${c.inscritos} atletas. O sorteio separa quem é da mesma academia. Depois disso, as inscrições fecham.`, 'Gerar chaves', async () => {
    await criar(`campeonatos/${c.id}/chaves`);
    if (location.hash.endsWith('/chaves')) recarregar(); else location.hash = `campeonato/${c.id}/chaves`;
});

// ---------- Inscritos ----------
async function abaInscritos(c) {
    const inscritos = await ler(`campeonatos/${c.id}/inscricoes`);
    const abertas = !c.temChaves;

    $('#acoes').innerHTML = seEntrou(`${abertas ? '<button id="inscrever">Inscrever atletas</button>' : ''}${abertas && inscritos.length ? '<button id="gerar" class="claro">Gerar chaves</button>' : ''}<button class="perigo" id="apagar">Apagar campeonato</button>`);
    $('#parte').innerHTML = inscritos.length ? `
        <div class="rolar"><table>
            <thead><tr><th>Atleta</th><th>Faixa</th><th>Categoria</th><th class="num some">Peso</th><th class="some">Academia</th>${seEntrou(abertas ? '<th></th>' : '')}</tr></thead>
            <tbody>${inscritos.map(i => `<tr><td><b>${esc(i.atleta)}</b></td><td>${faixa(i.faixa)}</td><td>${esc(i.categoria)}</td><td class="num some">${kg(i.peso)}</td><td class="some">${esc(i.academia)}</td>
                ${seEntrou(abertas ? `<td><div class="acoes"><button class="claro mini" data-tirar="${i.id}">Tirar</button></div></td>` : '')}</tr>`).join('')}</tbody>
        </table></div>` : '<div class="vazio"><p>Nenhum atleta inscrito ainda.</p></div>';

    $('#gerar')?.addEventListener('click', () => gerar(c));
    $('#inscrever')?.addEventListener('click', () => inscrever(c, inscritos));
    $('#apagar')?.addEventListener('click', () => confirmar('Apagar o campeonato?', 'As inscrições, as chaves e os resultados dele somem. Não dá para voltar.', 'Apagar campeonato', async () => {
        await apagar(`campeonatos/${c.id}`);
        location.hash = 'campeonatos';
    }));
    for (const b of document.querySelectorAll('[data-tirar]')) b.onclick = () => apagar(`campeonatos/${c.id}/inscricoes/${b.dataset.tirar}`).then(recarregar, e => avisar(e.message));
}

async function inscrever(c, inscritos) {
    const ja = new Set(inscritos.map(i => i.atletaId));
    const livres = (await ler('atletas')).filter(a => !ja.has(a.id));
    if (!livres.length) return avisar('Todos os atletas já estão inscritos.');

    abrirFormulario('Inscrever atletas', `
        <label class="opcao"><input type="checkbox" id="todos">Todos os ${livres.length}</label>
        <div class="escolher">${livres.map(a => `<label class="opcao"><input type="checkbox" name="atleta" value="${a.id}"><span>${esc(a.nome)}<br><small>${a.faixa}, ${kg(a.peso)}, ${esc(a.academia)}</small></span></label>`).join('')}</div>`,
        'Inscrever', async f => {
            const { inscritos } = await criar(`campeonatos/${c.id}/inscricoes`, { atletaIds: f.getAll('atleta').map(Number) });
            avisar(`${inscritos} ${inscritos === 1 ? 'atleta inscrito' : 'atletas inscritos'}.`);
            recarregar();
        });
    $('#todos').onchange = e => document.querySelectorAll('[name=atleta]').forEach(x => { x.checked = e.target.checked; });
}

// ---------- Pódio ----------
async function abaPodio(c) {
    const { medalhas, ranking } = await ler(`campeonatos/${c.id}/podio`);
    if (!medalhas.length) {
        $('#parte').innerHTML = '<div class="vazio"><p>As medalhas aparecem aqui conforme as lutas terminam.</p></div>';
        return;
    }
    const grupos = Map.groupBy(medalhas, m => `${m.categoria}|${m.faixa}`);
    $('#parte').innerHTML = `
        <div class="podio">
            <section><h2>Academias</h2>
                <table><thead><tr><th>Academia</th><th class="num">Ouro</th><th class="num">Prata</th><th class="num">Bronze</th><th class="num">Pontos</th></tr></thead>
                <tbody>${ranking.map(r => `<tr><td><b>${esc(r.academia)}</b></td><td class="num">${r.ouro}</td><td class="num">${r.prata}</td><td class="num">${r.bronze}</td><td class="num"><b>${r.pontos}</b></td></tr>`).join('')}</tbody></table>
                <p class="leve">Ouro vale 9, prata 3 e bronze 1. Ouro sem luta não dá ponto.</p></section>
            <section><h2>Medalhas por categoria</h2><div>${[...grupos.values()].map(g => `
                <div class="medalhas"><div>${esc(g[0].categoria)}${faixa(g[0].faixa)}</div>${g.map(m => `<div class="medalha ${m.tipo}"><span>${esc(m.atleta)} <small>${m.tipo}, ${esc(m.academia)}</small></span></div>`).join('')}</div>`).join('')}</div></section>
        </div>`;
}
