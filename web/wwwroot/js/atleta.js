import { ler } from './api.js';
import { $, esc, faixa, dataBr, kg, plural, agruparPor } from './util.js';
import { nomeDaFase } from './lutas.js';

// A página de um atleta: quem ele é e tudo o que já lutou.
export async function telaAtleta(id) {
    const { atleta: a, lutas } = await ler(`atletas/${id}`);
    const feitas = lutas.filter(l => l.metodo !== 'BYE');
    const vitorias = feitas.filter(l => l.venceu).length;
    const categorias = [...agruparPor(lutas, l => `${l.campeonatoId}/${l.categoria}/${l.faixa}`).values()];
    const medalhas = categorias.map(medalhaDe).filter(Boolean);

    $('#tela').innerHTML = `
        <a class="voltar" href="#atletas">Todos os atletas</a>
        <header class="perfil">
            <div class="amarra ${a.faixa}"><h1>${esc(a.nome)}</h1></div>
            <p>${faixa(a.faixa)}<span>${esc(a.academia)}</span>${a.peso ? `<span>${kg(a.peso)}</span><span>Nasceu em ${dataBr(a.nascimento)}</span>` : ''}</p>
            ${feitas.length ? `<p class="cartel"><b>${plural(vitorias, 'vitória', 'vitórias')}</b> e <b>${plural(feitas.length - vitorias, 'derrota', 'derrotas')}</b>${medalhas.length ? `. ${['Ouro', 'Prata', 'Bronze'].map(t => [t, medalhas.filter(m => m === t).length]).filter(([, n]) => n).map(([t, n]) => `<span class="conta-medalha ${t}">${n} de ${t.toLowerCase()}</span>`).join(' ')}` : ''}</p>` : ''}
        </header>
        ${categorias.map(grupo => {
            const l = grupo[0], medalha = medalhaDe(grupo);
            return `<section>
                <div class="cabeca"><div><h2>${esc(l.campeonato)}</h2><p class="leve">${esc(l.categoria)}, ${l.faixa}. ${medalha ? `Medalha de ${medalha.toLowerCase()}.` : ''}</p></div>
                <a href="#campeonato/${l.campeonatoId}/chaves">Ver as chaves</a></div>
                <ul class="historico">${grupo.map(x => x.metodo === 'BYE' ? `<li><b>Avançou</b><span>${nomeDaFase(x.fase)}, sem adversário</span></li>` : `
                    <li class="${x.venceu ? 'venceu' : ''}"><b>${x.venceu ? 'Venceu' : 'Perdeu'}</b><span>${nomeDaFase(x.fase)}, contra <a href="#atleta/${x.adversarioId}">${esc(x.adversario)}</a><br><small>${esc(x.metodo)}${x.metodo === 'WO' ? '' : `, ${x.pontos} a ${x.pontosDele}`}</small></span></li>`).join('')}</ul>
            </section>`;
        }).join('') || '<div class="vazio"><p>Ainda não lutou em nenhum campeonato.</p></div>'}`;
}

// A última luta dele na categoria diz a medalha.
function medalhaDe(lutas) {
    const ultima = lutas.reduce((a, b) => b.fase < a.fase ? b : a);
    if (ultima.fase === 1) return ultima.venceu ? 'Ouro' : 'Prata';
    return ultima.fase === 2 && !ultima.venceu ? 'Bronze' : null;
}
