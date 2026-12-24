import { ler, criar, apagar } from './api.js';
import { $, esc, faixa, dataBr, kg, opcoes, cinto, barraDeFaixas, seEntrou, avisar, abrirFormulario, confirmar, recarregar } from './util.js';
import { abaLutas, agrupar, deVerdade, pronta, nomeDaFase, comoFoi, ligarResultados } from './lutas.js';

// Tela de um campeonato, com quatro abas. O endereço guarda tudo: #campeonato/1/chaves/4-Azul
export async function telaCampeonato(id, aba = 'chaves', grupo) {
    const c = await ler(`campeonatos/${id}`);
    const abas = [['lutas', 'Lutas'], ['chaves', 'Chaves'], ['inscritos', `Inscritos (${c.inscritos})`], ['podio', 'Pódio']];

    $('#tela').innerHTML = `
        <header class="tatame">
            <a class="voltar" href="#campeonatos">Todos os campeonatos</a>
            <h1>${esc(c.nome)}</h1>
            <p>${esc(c.cidade)}, ${dataBr(c.data)}. ${c.inscritos} atletas. ${c.situacao}.</p>
            ${c.temChaves ? `<div class="andamento">${cinto(c.lutasFeitas, c.lutas)}<b>${c.lutasFeitas} de ${c.lutas} lutas</b></div>` : ''}
            <div class="acoes" id="acoes"></div>
        </header>
        <nav class="abas" aria-label="Partes do campeonato">${abas.map(([k, nome]) => `<a href="#campeonato/${id}/${k}" ${k === aba ? 'aria-current="page"' : ''}>${nome}</a>`).join('')}</nav>
        <div id="parte"></div>`;

    await ({ lutas: abaLutas, chaves: abaChaves, inscritos: abaInscritos, podio: abaPodio }[aba] ?? abaChaves)(c, grupo);
}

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
                <div class="amarra ${atual.faixa}"><h2>${esc(atual.categoria)}, ${atual.faixa}</h2><button class="mini" id="imprimir">Imprimir</button></div>
                <div class="chave" tabindex="0" aria-label="Chave de ${esc(atual.categoria)}, faixa ${atual.faixa}">${atual.fases.map(fase => `
                    <div class="fase"><h3>${nomeDaFase(fase[0].fase)}</h3><div class="lutas">${fase.map(l => `<div class="lugar">${cartao(l)}</div>`).join('')}</div></div>`).join('')}${campeao(atual)}</div>
            </section>
        </div>`;

    $('#trocar').onchange = e => { location.hash = e.target.value; };
    $('#imprimir').onclick = () => print();
    ligarResultados(lutas);
    seguirAtleta();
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

// O último quadro da chave: quem ganhou a final.
function campeao(g) {
    const final = g.lutas.at(-1), nome = final.vencedorId === final.atleta1Id ? final.atleta1 : final.atleta2;
    return `<div class="fase fim"><h3>Campeão</h3><div class="lutas"><div class="lugar"><div class="campeao ${final.vencedorId ? '' : 'falta'}">${final.vencedorId ? `<b>${esc(nome)}</b><small>${esc(final.vencedorId === final.atleta1Id ? final.academia1 : final.academia2)}</small>` : '<span>A definir</span>'}</div></div></div></div>`;
}

// Passar o mouse em um atleta destaca o caminho dele na chave inteira.
function seguirAtleta() {
    const chave = $('.chave');
    const destacar = id => { for (const x of chave.querySelectorAll('[data-atleta]')) x.classList.toggle('seguido', x.dataset.atleta === id); };
    chave.onpointerover = e => destacar(e.target.closest('[data-atleta]')?.dataset.atleta);
    chave.onpointerleave = () => destacar();
}

function andamento(g) {
    const total = g.lutas.filter(deVerdade).length;
    return total ? `${g.lutas.filter(l => deVerdade(l) && l.vencedorId).length} de ${total}` : 'sem luta';
}

function cartao(l) {
    const lutador = n => {
        const id = l[`atleta${n}Id`], resultado = !l.vencedorId ? '' : l.vencedorId === id ? 'venceu' : 'perdeu';
        if (!id) return `<div class="lutador"><span class="leve">${l.metodo === 'BYE' ? 'Sem adversário' : 'A definir'}</span></div>`;
        return `<div class="lutador ${resultado}" data-atleta="${id}"><a href="#atleta/${id}">${esc(l[`atleta${n}`])}</a><small>${esc(l[`academia${n}`])}</small>${l[`pontos${n}`] != null ? `<b>${l[`pontos${n}`]}</b>` : ''}</div>`;
    };
    const pe = l.metodo === 'BYE' ? 'Avança sem lutar'
        : l.vencedorId ? `<span>${esc(comoFoi(l))}</span>${seEntrou(`<button class="claro mini" data-desfazer="${l.id}">Desfazer</button>`)}`
        : pronta(l) ? `<span>Pronta para lutar</span>${seEntrou(`<button class="mini" data-resultado="${l.id}">Resultado</button>`)}` : '';
    return `<article class="luta ${pronta(l) ? 'pronta' : ''}">${lutador(1)}${lutador(2)}${pe ? `<div class="pe">${pe}</div>` : ''}</article>`;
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
        ${barraDeFaixas(inscritos)}
        <div class="rolar"><table>
            <thead><tr><th>Atleta</th><th>Faixa</th><th>Categoria</th><th class="num some">Peso</th><th class="some">Academia</th>${seEntrou(abertas ? '<th></th>' : '')}</tr></thead>
            <tbody>${inscritos.map(i => `<tr><td><a class="nome" href="#atleta/${i.atletaId}">${esc(i.atleta)}</a></td><td>${faixa(i.faixa)}</td><td>${esc(i.categoria)}</td><td class="num some">${kg(i.peso)}</td><td class="some">${esc(i.academia)}</td>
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
    const maior = ranking[0].pontos || 1;
    $('#parte').innerHTML = `
        <section class="palco" aria-label="As três melhores academias">${[1, 0, 2].map(i => ranking[i] ? `
            <div class="degrau lugar${i + 1}"><b>${esc(ranking[i].academia)}</b><span>${ranking[i].pontos} pontos</span><i>${i + 1}</i></div>` : '').join('')}</section>
        <section><h2>Todas as academias</h2>
            <div class="ranking">${ranking.map((r, i) => `<div><span class="num">${i + 1}</span><b>${esc(r.academia)}</b>
                <span class="barra"><i style="width:${r.pontos / maior * 100}%"></i></span><strong>${r.pontos}</strong>
                <small>${r.ouro} de ouro, ${r.prata} de prata, ${r.bronze} de bronze</small></div>`).join('')}</div>
            <p class="leve">Ouro vale 9, prata 3 e bronze 1. Ouro sem luta não dá ponto.</p></section>
        <section><h2>Medalhas por categoria</h2><div class="medalhas">${[...grupos.values()].map(g => `
            <article><div class="amarra ${g[0].faixa}"><h3>${esc(g[0].categoria)}</h3></div>${g.map(m => `
                <div class="medalha ${m.tipo}"><b>${esc(m.atleta)}</b><small>${m.tipo}, ${esc(m.academia)}</small></div>`).join('')}</article>`).join('')}</div></section>`;
}
