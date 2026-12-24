import { ler, criar, alterar, apagar } from './api.js';
import { $, esc, faixa, kg, opcoes, FAIXAS, barraDeFaixas, seEntrou, avisar, abrirFormulario, confirmar } from './util.js';

const filtro = { busca: '', faixa: '', academiaId: '' };

// O endereço pode trazer a academia: #atletas/3 abre só com os atletas da academia 3.
export async function telaAtletas(academiaId) {
    if (academiaId) Object.assign(filtro, { busca: '', faixa: '', academiaId });
    const academias = await ler('academias');
    const lista = academias.map(a => [a.id, a.nome]);

    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Atletas</h1><div class="acoes">${seEntrou('<button id="novo">Novo atleta</button>')}<a class="botao claro" href="/api/atletas/csv" download>Baixar CSV</a></div></div>
        <form class="filtros" id="filtros">
            <label>Procurar<input name="busca" type="search" placeholder="Nome do atleta" value="${esc(filtro.busca)}"></label>
            <label>Faixa<select name="faixa">${opcoes([['', 'Todas'], ...FAIXAS.map(f => [f, f])], filtro.faixa)}</select></label>
            <label>Academia<select name="academiaId">${opcoes([['', 'Todas'], ...lista], filtro.academiaId)}</select></label>
        </form>
        <div id="lista"></div>`;

    $('#filtros').oninput = e => { filtro[e.target.name] = e.target.value; mostrar(lista); };
    $('#filtros').onsubmit = e => e.preventDefault();
    $('#novo')?.addEventListener('click', () => editar(null, lista));
    await mostrar(lista);
}

let pedido = 0;
async function mostrar(academias) {
    const este = ++pedido;
    const atletas = await ler('atletas?' + new URLSearchParams(Object.entries(filtro).filter(([, v]) => v)));
    if (este !== pedido || !$('#lista')) return;   // a pessoa já digitou outra letra ou saiu da tela

    $('#lista').innerHTML = atletas.length ? `
        <p class="leve">${atletas.length} ${atletas.length === 1 ? 'atleta' : 'atletas'}</p>
        ${barraDeFaixas(atletas)}
        <div class="rolar"><table>
            <thead><tr><th>Nome</th><th>Faixa</th><th class="num some">Idade</th><th class="num">Peso</th><th class="some">Categoria</th><th class="some">Academia</th>${seEntrou('<th></th>')}</tr></thead>
            <tbody>${atletas.map(a => `<tr>
                <td><a class="nome" href="#atleta/${a.id}">${esc(a.nome)}</a></td><td>${faixa(a.faixa)}</td><td class="num some">${a.idade}</td><td class="num">${kg(a.peso)}</td><td class="some">${esc(a.categoria)}</td><td class="some">${esc(a.academia)}</td>
                ${seEntrou(`<td><div class="acoes"><button class="claro mini" data-editar="${a.id}">Editar</button><button class="perigo mini" data-apagar="${a.id}">Apagar</button></div></td>`)}</tr>`).join('')}</tbody>
        </table></div>` : '<div class="vazio"><p>Nenhum atleta encontrado.</p></div>';

    const achar = id => atletas.find(a => a.id == id);
    for (const b of document.querySelectorAll('[data-editar]')) b.onclick = () => editar(achar(b.dataset.editar), academias);
    for (const b of document.querySelectorAll('[data-apagar]')) b.onclick = () => confirmar(`Apagar ${achar(b.dataset.apagar).nome}?`, 'Quem já está em algum campeonato não pode ser apagado.', 'Apagar', async () => {
        await apagar(`atletas/${b.dataset.apagar}`);
        avisar('Atleta apagado.');
        mostrar(academias);
    });
}

async function editar(a, academias) {
    const categorias = await ler('categorias');
    abrirFormulario(a ? 'Editar atleta' : 'Novo atleta', `
        <label>Nome<input name="nome" required maxlength="80" value="${esc(a?.nome)}"></label>
        <div class="dupla"><label>Nascimento<input name="nascimento" type="date" required value="${a?.nascimento ?? ''}"></label>
        <label>Peso (kg)<input name="peso" type="number" step="0.01" min="20" max="300" required value="${a?.peso ?? ''}"><small id="categoria"></small></label></div>
        <fieldset class="opcoes escolha-faixa"><legend>Faixa</legend>${FAIXAS.map(f => `<label class="opcao"><input type="radio" name="faixa" value="${f}" required ${f === (a?.faixa ?? 'Branca') ? 'checked' : ''}>${faixa(f)}</label>`).join('')}</fieldset>
        <label>Academia<select name="academiaId">${opcoes(academias, a?.academiaId)}</select></label>`, 'Salvar', async f => {
        const dados = { ...Object.fromEntries(f), peso: Number(f.get('peso')), academiaId: Number(f.get('academiaId')) };
        if (a) await alterar(`atletas/${a.id}`, dados);
        else await criar('atletas', dados);
        avisar('Atleta salvo.');
        mostrar(academias);
    });

    // Mostra a categoria enquanto a pessoa digita o peso.
    const peso = $('#janela [name=peso]');
    const mostrarCategoria = () => { $('#categoria').textContent = peso.value && categorias.find(c => peso.value >= c.pesoMin && peso.value < c.pesoMax)?.nome || ''; };
    peso.oninput = mostrarCategoria;
    mostrarCategoria();
}
