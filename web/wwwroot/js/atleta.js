import { ler } from './api.js';
import { $, esc, faixa, dataBr, kg, plural } from './util.js';
import { deVerdade, linhaDeLuta } from './lutas.js';

// A página de um atleta: quem ele é e tudo o que já lutou.
export async function telaAtleta(id) {
    const [atletas, campeonatos] = await Promise.all([ler('atletas'), ler('campeonatos')]);
    const a = atletas.find(x => x.id == id);
    if (!a) throw new Error('Atleta não encontrado.');

    // Busca as lutas de todos os campeonatos de uma vez e fica só com as dele.
    const participou = (await Promise.all(campeonatos.filter(c => c.temChaves).map(async c => ({
        ...c, lutas: (await ler(`campeonatos/${c.id}/lutas`)).filter(l => l.atleta1Id === a.id || l.atleta2Id === a.id)
    })))).filter(c => c.lutas.length);

    const feitas = participou.flatMap(c => c.lutas).filter(l => deVerdade(l) && l.vencedorId);
    const vitorias = feitas.filter(l => l.vencedorId === a.id).length;

    $('#tela').innerHTML = `
        <a class="voltar" href="#atletas">Todos os atletas</a>
        <header class="perfil">
            <div class="amarra ${a.faixa}"><h1>${esc(a.nome)}</h1></div>
            <p>${faixa(a.faixa)}<span>${esc(a.academia)}</span><span>${a.idade} anos</span><span>${kg(a.peso)}, ${esc(a.categoria)}</span></p>
            ${feitas.length ? `<p class="cartel"><b>${plural(vitorias, 'vitória', 'vitórias')}</b> e <b>${plural(feitas.length - vitorias, 'derrota', 'derrotas')}</b></p>` : ''}
        </header>
        ${participou.map(c => `<section>
            <div class="cabeca"><div><h2>${esc(c.nome)}</h2><p class="leve">${esc(c.cidade)}, ${dataBr(c.data)}. ${situacaoNele(c, a.id)}</p></div>
            <a href="#campeonato/${c.id}/chaves/${c.lutas[0].categoriaId}-${c.lutas[0].faixa}">Ver a chave</a></div>
            <div class="duelos">${c.lutas.filter(l => deVerdade(l) && l.atleta1Id && l.atleta2Id).map(linhaDeLuta).join('')}</div>
        </section>`).join('') || '<div class="vazio"><p>Ainda não lutou em nenhum campeonato.</p></div>'}`;
    for (const b of document.querySelectorAll('[data-resultado]')) b.remove();   // aqui é só para ver
}

// Em que pé ele está naquele campeonato.
function situacaoNele(c, id) {
    const ultima = c.lutas.at(-1);
    if (!ultima.vencedorId) return ultima.atleta1Id && ultima.atleta2Id ? 'Tem luta marcada.' : 'Espera o próximo adversário.';
    if (ultima.vencedorId === id) return 'Medalha de ouro.';
    return ultima.fase === 1 ? 'Medalha de prata.' : ultima.fase === 2 ? 'Medalha de bronze.' : 'Parou antes das medalhas.';
}
