import { ler, apagar } from './api.js';
import { $, esc, faixa, periodo, dataBr, hora, diaDaSemana, dinheiro, limite, plural, opcoes, cinto, barraDeFaixas, agruparPor, semAcento, ligar, seAdmin, seMesa, confirmar, copiar, recarregar } from './util.js';
import { abaLutas, agrupar, deVerdade, pronta, nomeDaFase, comoFoi, ligarResultados } from './lutas.js';

// Tela de um campeonato, a parte que todo mundo vê. O endereço guarda tudo: #campeonato/1/chaves/40
export async function telaCampeonato(id, aba, categoriaId) {
    const c = await ler(`campeonatos/${id}`);
    const abas = [['sobre', 'Informações'], ['inscritos', 'Inscritos'], ...(c.temChaves ? [['lutas', 'Lutas'], ['chaves', 'Chaves'], ['podio', 'Pódio']] : [])];
    if (!abas.some(([k]) => k === aba)) aba = c.temChaves ? 'lutas' : 'sobre';

    $('#tela').innerHTML = `
        <header class="tatame">
            <a class="voltar" href="#campeonatos">Todos os campeonatos</a>
            <h1>${esc(c.nome)}</h1>
            <p>${esc(c.cidade)}, ${periodo(c)}. ${plural(c.inscritos, 'atleta', 'atletas')}. ${c.situacao}.</p>
            ${c.temChaves ? `<div class="andamento">${cinto(c.lutasFeitas, c.lutas)}<b>${c.lutasFeitas} de ${c.lutas} lutas</b></div>` : ''}
            <div class="acoes">${c.situacao === 'Inscrições abertas' ? `<a class="botao" href="#inscrever/${id}">Fazer inscrição</a>` : ''}${seAdmin(`<a class="botao claro" href="#organizar/${id}">Organizar</a>`)}${seMesa(c.temChaves ? `<a class="botao claro" href="#mesa/${id}">Abrir a mesa</a>` : '')}</div>
        </header>
        <nav class="abas" aria-label="Partes do campeonato">${abas.map(([k, nome]) => `<a href="#campeonato/${id}/${k}" ${k === aba ? 'aria-current="page"' : ''}>${nome}</a>`).join('')}</nav>
        <div id="parte"></div>`;

    await { sobre: abaSobre, inscritos: abaInscritos, lutas: abaLutas, chaves: abaChaves, podio: abaPodio }[aba](c, categoriaId);
}

// ---------- Informações ----------
async function abaSobre(c) {
    const categorias = await ler(`campeonatos/${c.id}/categorias`);
    const classes = agruparPor(categorias, g => `${g.classe} ${g.sexo.toLowerCase()}`);
    const whats = c.contato.replace(/\D/g, '');
    $('#parte').innerHTML = `
        <dl class="dados">
            <div><dt>${c.dias.length > 1 ? 'Dias' : 'Dia'}</dt><dd>${c.dias.map(d => `${diaDaSemana(d.inicio)}, ${dataBr(d.inicio)}, às ${hora(d.inicio)}`).join('<br>') || 'A definir'}</dd></div>
            <div><dt>Onde</dt><dd>${esc(c.local || c.cidade)}</dd></div>
            <div><dt>Inscrições até</dt><dd>${dataBr(c.inscricoesAte)}</dd></div>
            <div><dt>Valor</dt><dd>${c.valor ? `${dinheiro(c.valor)} por categoria` : 'De graça'}</dd></div>
            ${whats ? `<div><dt>Dúvidas</dt><dd><a href="https://wa.me/${whats.length <= 11 ? '55' : ''}${whats}" target="_blank" rel="noopener">WhatsApp ${esc(c.contato)}</a></dd></div>` : ''}
        </dl>
        ${c.descricao ? `<section><h2>O que você precisa saber</h2><div class="texto">${esc(c.descricao).split(/\n\s*\n/).map(p => `<p>${p.replace(/\n/g, '<br>')}</p>`).join('')}</div></section>` : ''}
        <section><h2>Categorias</h2><p class="leve">A idade conta pelo ano: vale quantos anos o atleta faz em ${(c.inicio ?? c.inscricoesAte).slice(0, 4)}.</p>
            <div class="gavetas">${[...classes].map(([nome, lista]) => `<details><summary><b>${esc(nome)}</b><span class="leve">${lista[0].idadeMax ? `${lista[0].idadeMin} a ${lista[0].idadeMax} anos` : `${lista[0].idadeMin} anos ou mais`}</span></summary>
                ${[...agruparPor(lista, g => g.faixa)].map(([f, pesos]) => `<div class="pesos">${faixa(f)}<ul>${pesos.map(g => `<li>${esc(g.nome.split(', ').at(-1))} <span class="leve">${g.absoluto ? '' : limite(g)}</span></li>`).join('')}</ul></div>`).join('')}</details>`).join('') || '<p class="leve">A organização ainda vai publicar as categorias.</p>'}</div></section>`;
}

// ---------- Inscritos: a lista de checagem ----------
async function abaInscritos(c) {
    const inscritos = (await ler(`campeonatos/${c.id}/inscricoes`)).filter(i => (i.pagamento ?? 'Confirmado') === 'Confirmado');
    if (!inscritos.length) {
        $('#parte').innerHTML = '<div class="vazio"><p>Ainda não tem ninguém confirmado.</p></div>';
        return;
    }
    $('#parte').innerHTML = `
        <p class="leve">${c.situacao === 'Inscrições abertas' ? `Achou o seu nome na categoria errada? Corrija em "Minhas lutas" até ${dataBr(c.inscricoesAte)}.` : 'Só aparece aqui quem está com a inscrição confirmada.'}</p>
        ${barraDeFaixas(inscritos)}
        <label class="procurar">Procurar<input type="search" id="quem" placeholder="Atleta, academia ou categoria"></label>
        <div id="grupos" class="medalhas"></div>`;
    const mostrar = () => {
        const texto = semAcento($('#quem').value.trim());
        const vistos = inscritos.filter(i => semAcento(`${i.atleta} ${i.academia} ${i.categoria} ${i.faixa}`).includes(texto));
        $('#grupos').innerHTML = [...agruparPor(vistos, i => i.categoriaId).values()].sort((a, b) => a[0].categoria.localeCompare(b[0].categoria)).map(g => `
            <article><div class="amarra ${g[0].faixa}"><h3>${esc(g[0].categoria)}</h3></div>${g.map(i => `<div class="inscrito ${i.desclassificado ? 'fora' : ''}"><a class="nome" href="#atleta/${i.atletaId}">${esc(i.atleta)}</a><small>${esc(i.academia)}${i.desclassificado ? ', passou do peso' : ''}</small></div>`).join('')}</article>`).join('') || '<p>Ninguém com esse nome.</p>';
    };
    $('#quem').oninput = mostrar;
    mostrar();
}

// ---------- Chaves ----------
async function abaChaves(c, categoriaId) {
    const lutas = await ler(`campeonatos/${c.id}/lutas`);
    const grupos = agrupar(lutas);
    const atual = grupos.find(g => g.id == categoriaId) ?? maior(grupos.filter(g => g.lutas.some(pronta))) ?? maior(grupos);
    const link = g => `#campeonato/${c.id}/chaves/${g.id}`;

    $('#parte').innerHTML = `
        <div class="chaveamento">
            <nav class="grupos" aria-label="Categorias">${grupos.map(g => `
                <a href="${link(g)}" ${g === atual ? 'aria-current="page"' : ''}><b>${esc(g.categoria)}</b>${faixa(g.faixa)}<small>${andamento(g)}</small></a>`).join('')}</nav>
            <label class="so-celular">Categoria<select id="trocar">${opcoes(grupos.map(g => [link(g), `${g.categoria}, ${g.faixa}: ${andamento(g)}`]), link(atual))}</select></label>
            <section>
                <div class="amarra ${atual.faixa}"><h2>${esc(atual.categoria)}, ${atual.faixa}</h2></div>
                <div class="acoes"><button class="claro mini" id="compartilhar">Copiar link</button><button class="claro mini" id="imprimir">Imprimir</button></div>
                <div class="chave" tabindex="0" aria-label="Chave de ${esc(atual.categoria)}, faixa ${atual.faixa}">${atual.fases.map(fase => `
                    <div class="fase"><h3>${nomeDaFase(fase[0].fase)}</h3><div class="lutas">${fase.map(l => `<div class="lugar">${cartao(l)}</div>`).join('')}</div></div>`).join('')}${campeao(atual)}</div>
            </section>
        </div>`;

    $('.grupos [aria-current]')?.scrollIntoView({ block: 'nearest' });
    $('#trocar').onchange = e => { location.hash = e.target.value; };
    $('#imprimir').onclick = () => print();
    $('#compartilhar').onclick = () => copiar(location.origin + location.pathname + link(atual), 'Link copiado. Agora é só colar na conversa.');
    ligarResultados(lutas);
    seguirAtleta();
    ligar('desfazer', id => confirmar('Desfazer resultado?', 'O vencedor sai da fase seguinte.', 'Desfazer', async () => {
        await apagar(`lutas/${id}/resultado`);
        recarregar();
    }));
}

// Sem categoria no endereço, abre a chave com mais lutas.
const maior = grupos => grupos.reduce((a, b) => a && a.lutas.length >= b.lutas.length ? a : b, undefined);

// O último quadro da chave: quem ganhou a final.
function campeao(g) {
    const final = g.lutas.at(-1), n = final.vencedorId === final.atleta1Id ? 1 : 2;
    return `<div class="fase fim"><h3>${g.lutas[0].categoria.includes('feminino') ? 'Campeã' : 'Campeão'}</h3><div class="lutas"><div class="lugar"><div class="campeao ${final.vencedorId ? '' : 'falta'}">${final.vencedorId ? `<b>${esc(final[`atleta${n}`])}</b><small>${esc(final[`academia${n}`])}</small>` : '<span>A definir</span>'}</div></div></div></div>`;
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
        return `<div class="lutador ${resultado}" data-atleta="${id}"><a href="#atleta/${id}">${esc(l[`atleta${n}`])}</a><small>${esc(l[`academia${n}`])}${l[`fora${n}`] ? ', passou do peso' : ''}</small>${deVerdade(l) && (l.vencedorId || l.comecou) ? `<b>${l[`pontos${n}`]}</b>` : ''}</div>`;
    };
    const pe = l.metodo === 'BYE' ? 'Avança sem lutar'
        : l.vencedorId ? `<span>${esc(comoFoi(l))}</span>${seMesa(`<button class="claro mini" data-desfazer="${l.id}">Desfazer</button>`)}`
        : `<span>${l.comecou ? 'Lutando agora' : `Tatame ${l.tatame}, ${hora(l.previsto)}`}</span>${pronta(l) ? seMesa(`<button class="mini" data-resultado="${l.id}">Resultado</button>`) : ''}`;
    return `<article class="luta ${pronta(l) ? 'pronta' : ''}">${lutador(1)}${lutador(2)}<div class="pe">${pe}</div></article>`;
}

// ---------- Pódio ----------
async function abaPodio(c) {
    const { medalhas, ranking } = await ler(`campeonatos/${c.id}/podio`);
    if (!medalhas.length) {
        $('#parte').innerHTML = '<div class="vazio"><p>As medalhas aparecem aqui conforme as lutas terminam.</p></div>';
        return;
    }
    const topo = ranking[0].pontos || 1;
    $('#parte').innerHTML = `
        <section class="palco" aria-label="As três melhores academias">${[1, 0, 2].map(i => ranking[i] ? `
            <div class="degrau lugar${i + 1}"><b>${esc(ranking[i].academia)}</b><span>${ranking[i].pontos} pontos</span><i>${i + 1}</i></div>` : '').join('')}</section>
        <section><h2>Todas as academias</h2>
            <div class="ranking">${ranking.map((r, i) => `<div><span class="num">${i + 1}</span><b>${esc(r.academia)}</b>
                <span class="barra"><i style="width:${r.pontos / topo * 100}%"></i></span><strong>${r.pontos}</strong>
                <small>${r.ouro} de ouro, ${r.prata} de prata, ${r.bronze} de bronze</small></div>`).join('')}</div>
            <p class="leve">Ouro vale 9, prata 3 e bronze 1. Ouro sem luta não dá ponto.</p></section>
        <section><h2>Medalhas por categoria</h2><div class="medalhas">${[...agruparPor(medalhas, m => m.categoriaId).values()].map(g => `
            <article><div class="amarra ${g[0].faixa}"><h3>${esc(g[0].categoria)}</h3></div>${g.map(m => `
                <div class="medalha ${m.tipo}"><a class="nome" href="#atleta/${m.atletaId}">${esc(m.atleta)}</a><small>${m.tipo}, ${esc(m.academia)}</small></div>`).join('')}</article>`).join('')}</div></section>`;
}
