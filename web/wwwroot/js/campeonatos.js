import { ler } from './api.js';
import { $, esc, dataBr, periodo, plural, cinto, faixa, seAdmin } from './util.js';
import { acontecendo, linhaDeLuta } from './lutas.js';

// A primeira tela: o campeonato do momento em destaque, as inscrições abertas e os outros.
export async function telaCampeonatos() {
    const lista = await ler('campeonatos');
    // O destaque é o que está acontecendo. Se não tiver nenhum, o que está com inscrição aberta.
    const atual = lista.find(c => c.situacao === 'Em andamento') ?? lista.find(c => c.situacao === 'Inscrições abertas') ?? lista[0];
    const outros = lista.filter(c => c !== atual);
    const abertos = outros.filter(c => c.situacao === 'Inscrições abertas'), resto = outros.filter(c => !abertos.includes(c));

    $('#tela').innerHTML = `
        ${atual ? destaque(atual) : '<div class="tatame"><h1>Campeonatos de jiu-jitsu</h1><p>Inscrição, checagem, chaves, lutas e pódio.</p></div>'}
        ${abertos.length ? `<section><h2>Inscrições abertas</h2><div class="lista">${abertos.map(c => `
            <div class="aberto"><div><h3><a class="nome" href="#campeonato/${c.id}/sobre">${esc(c.nome)}</a></h3><span class="leve">${esc(c.cidade)}, ${periodo(c)}. Inscreva-se até ${dataBr(c.inscricoesAte)}.</span></div><a class="botao" href="#inscrever/${c.id}">Fazer inscrição</a></div>`).join('')}</div></section>` : ''}
        <div id="resumo"></div>
        ${resto.length ? `<section><h2>Outros campeonatos</h2><div class="lista">${resto.map(linha).join('')}</div></section>` : ''}
        ${seAdmin('<div><a class="botao" href="#organizar">Organizar campeonatos</a></div>')}`;
    if (atual?.temChaves) await mostrarResumo(atual);
}

const destaque = c => `
    <header class="tatame grande">
        <p class="situacao">${c.situacao}</p>
        <h1>${esc(c.nome)}</h1>
        <p>${esc(c.cidade)}, ${periodo(c)}. ${plural(c.inscritos, 'atleta', 'atletas')}.</p>
        ${c.temChaves ? `<div class="andamento">${cinto(c.lutasFeitas, c.lutas)}<b>${c.lutasFeitas} de ${c.lutas} lutas</b></div>` : ''}
        <div class="acoes">${c.situacao === 'Inscrições abertas' ? `<a class="botao" href="#inscrever/${c.id}">Fazer inscrição</a>` : c.temChaves ? `<a class="botao" href="#campeonato/${c.id}/${c.situacao === 'Encerrado' ? 'podio' : 'lutas'}">${c.situacao === 'Encerrado' ? 'Ver o pódio' : 'Acompanhar as lutas'}</a><a class="botao claro" href="#campeonato/${c.id}/chaves">Ver as chaves</a>` : ''}
        ${c.temChaves ? '' : `<a class="botao claro" href="#campeonato/${c.id}/sobre">Ver as informações</a>`}</div>
    </header>`;

// Embaixo do destaque: o que está acontecendo, quem está na frente e os últimos campeões.
async function mostrarResumo(c) {
    const [lutas, { medalhas, ranking }] = await Promise.all([ler(`campeonatos/${c.id}/lutas`), ler(`campeonatos/${c.id}/podio`)]);
    if (!$('#resumo')) return;   // a pessoa já saiu desta tela
    const agora = lutas.filter(acontecendo), ouros = medalhas.filter(m => m.tipo === 'Ouro').slice(0, 6), maior = ranking[0]?.pontos || 1;

    $('#resumo').innerHTML = `
        ${agora.length ? `<section><div class="cabeca"><h2>Lutando agora</h2><a href="#campeonato/${c.id}/lutas">Ver todas as lutas</a></div><div class="duelos">${agora.map(linhaDeLuta).join('')}</div></section>` : ''}
        ${ranking.length ? `<div class="dois">
            <section><h2>${c.situacao === 'Encerrado' ? 'As melhores academias' : 'Quem está na frente'}</h2><div class="ranking">${ranking.slice(0, 5).map((r, i) => `<div><span class="num">${i + 1}</span><b>${esc(r.academia)}</b><span class="barra"><i style="width:${r.pontos / maior * 100}%"></i></span><strong>${r.pontos}</strong></div>`).join('')}</div></section>
            <section><h2>Já são campeões</h2><div class="campeoes">${ouros.map(m => `<div class="medalha Ouro"><b>${esc(m.atleta)}</b><small>${esc(m.categoria)}</small>${faixa(m.faixa)}</div>`).join('')}</div></section>
        </div>` : ''}`;
}

const linha = c => `
    <a href="#campeonato/${c.id}/${c.situacao === 'Encerrado' ? 'podio' : 'sobre'}">
        <h3>${esc(c.nome)}</h3>
        <span class="situacao ${c.situacao}">${c.situacao}</span>
        <span class="leve">${esc(c.cidade)}, ${periodo(c)}. ${plural(c.inscritos, 'atleta', 'atletas')}${c.temChaves ? `, ${c.lutasFeitas} de ${c.lutas} lutas feitas` : ''}</span>
    </a>`;
