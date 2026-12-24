import { ler, criar } from './api.js';
import { $, esc, dataBr, plural, cinto, faixa, conta, seEntrou, abrirFormulario } from './util.js';
import { pronta, linhaDeLuta, ligarResultados } from './lutas.js';

// A primeira tela: o campeonato do momento em destaque e a lista dos outros.
export async function telaCampeonatos() {
    const lista = await ler('campeonatos');
    // O destaque é o que está acontecendo. Se não tiver nenhum, é o mais recente.
    const atual = lista.find(c => c.situacao === 'Em andamento') ?? lista[0];
    const outros = lista.filter(c => c !== atual);

    $('#tela').innerHTML = `
        ${atual ? destaque(atual) : '<div class="tatame"><h1>Campeonatos de jiu-jitsu</h1><p>Inscrições, chaves, resultados e pódio.</p></div>'}
        <div id="resumo"></div>
        ${outros.length || conta.usuario || !atual ? `<section>
            <div class="cabeca"><h2>${outros.length ? 'Outros campeonatos' : atual ? 'Mais campeonatos' : 'Nenhum campeonato ainda'}</h2>${seEntrou('<button id="novo">Novo campeonato</button>')}</div>
            <div class="lista">${outros.map(linha).join('')}</div>
        </section>` : ''}`;

    $('#novo')?.addEventListener('click', () => abrirFormulario('Novo campeonato', `
        <label>Nome<input name="nome" required maxlength="80"></label>
        <label>Cidade<input name="cidade" required maxlength="80"></label>
        <label>Data<input name="data" type="date" required></label>`, 'Criar campeonato', async f => {
        const { id } = await criar('campeonatos', Object.fromEntries(f));
        location.hash = `campeonato/${id}/inscritos`;
    }));
    if (atual?.temChaves) await mostrarResumo(atual);
}

const inicioDe = c => `#campeonato/${c.id}/${!c.temChaves ? 'inscritos' : c.situacao === 'Encerrado' ? 'podio' : 'lutas'}`;

const destaque = c => `
    <header class="tatame grande">
        <p class="situacao">${c.situacao}</p>
        <h1>${esc(c.nome)}</h1>
        <p>${esc(c.cidade)}, ${dataBr(c.data)}. ${plural(c.inscritos, 'atleta', 'atletas')}.</p>
        ${c.temChaves ? `<div class="andamento">${cinto(c.lutasFeitas, c.lutas)}<b>${c.lutasFeitas} de ${c.lutas} lutas</b></div>` : ''}
        <div class="acoes">${c.temChaves ? `<a class="botao" href="#campeonato/${c.id}/chaves">Ver as chaves</a><a class="botao claro" href="#campeonato/${c.id}/podio">Ver o pódio</a>` : `<a class="botao" href="${inicioDe(c)}">Ver os inscritos</a>`}</div>
    </header>`;

// Embaixo do destaque: o que falta lutar, quem está na frente e os últimos campeões.
async function mostrarResumo(c) {
    const [lutas, { medalhas, ranking }] = await Promise.all([ler(`campeonatos/${c.id}/lutas`), ler(`campeonatos/${c.id}/podio`)]);
    if (!$('#resumo')) return;   // a pessoa já saiu desta tela
    const proximas = lutas.filter(pronta), ouros = medalhas.filter(m => m.tipo === 'Ouro').slice(0, 6), maior = ranking[0]?.pontos || 1;

    $('#resumo').innerHTML = `
        ${proximas.length ? `<section><div class="cabeca"><h2>Próximas lutas</h2><a href="#campeonato/${c.id}/lutas">Ver todas as lutas</a></div><div class="duelos">${proximas.slice(0, 3).map(linhaDeLuta).join('')}</div></section>` : ''}
        ${ranking.length ? `<div class="dois">
            <section><h2>Quem está na frente</h2><div class="ranking">${ranking.slice(0, 5).map((r, i) => `<div><span class="num">${i + 1}</span><b>${esc(r.academia)}</b><span class="barra"><i style="width:${r.pontos / maior * 100}%"></i></span><strong>${r.pontos}</strong></div>`).join('')}</div></section>
            <section><h2>Já são campeões</h2><div class="campeoes">${ouros.map(m => `<div class="medalha Ouro"><b>${esc(m.atleta)}</b><small>${esc(m.categoria)}</small>${faixa(m.faixa)}</div>`).join('')}</div></section>
        </div>` : ''}`;
    ligarResultados(lutas);
}

const linha = c => `
    <a href="${inicioDe(c)}">
        <h3>${esc(c.nome)}</h3>
        <span class="situacao ${c.situacao}">${c.situacao}</span>
        <span class="leve">${esc(c.cidade)}, ${dataBr(c.data)}. ${plural(c.inscritos, 'atleta', 'atletas')}${c.temChaves ? `, ${c.lutasFeitas} de ${c.lutas} lutas feitas` : ''}</span>
    </a>`;
