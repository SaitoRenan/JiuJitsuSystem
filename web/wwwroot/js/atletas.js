import { ler, apagar } from './api.js';
import { $, esc, faixa, kg, opcoes, plural, FAIXAS, barraDeFaixas, ligar, ehAdmin, seAdmin, avisar, confirmar } from './util.js';
import { editarAtleta } from './ficha-atleta.js';

const filtro = { busca: '', faixa: '', academiaId: '' };

// O endereço pode trazer a academia: #atletas/3 abre só com os atletas da academia 3.
export async function telaAtletas(academiaId) {
    if (academiaId) Object.assign(filtro, { busca: '', faixa: '', academiaId });
    const academias = await ler('academias');

    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Atletas</h1>${seAdmin('<div class="acoes"><button id="novo">Novo atleta</button><a class="botao claro" href="/api/atletas/csv" download>Baixar planilha</a></div>')}</div>
        <form class="filtros" id="filtros">
            <label>Procurar<input name="busca" type="search" placeholder="Nome do atleta" value="${esc(filtro.busca)}"></label>
            <label>Faixa<select name="faixa">${opcoes([['', 'Todas'], ...FAIXAS.map(f => [f, f])], filtro.faixa)}</select></label>
            <label>Academia<select name="academiaId">${opcoes([['', 'Todas'], ...academias.map(a => [a.id, a.nome])], filtro.academiaId)}</select></label>
        </form>
        <div id="lista"></div>`;

    $('#filtros').oninput = e => { filtro[e.target.name] = e.target.value; mostrar(); };
    $('#filtros').onsubmit = e => e.preventDefault();
    $('#novo')?.addEventListener('click', () => editarAtleta(null, mostrar));
    await mostrar();
}

let pedido = 0;
async function mostrar() {
    const este = ++pedido;
    const atletas = await ler('atletas?' + new URLSearchParams(Object.entries(filtro).filter(([, v]) => v)));
    if (este !== pedido || !$('#lista')) return;   // a pessoa já digitou outra letra ou saiu da tela

    // Peso e botões só existem para o administrador: o servidor nem manda o peso para os outros.
    $('#lista').innerHTML = atletas.length ? `
        <p class="leve">${plural(atletas.length, 'atleta', 'atletas')}</p>
        ${barraDeFaixas(atletas)}
        <div class="rolar"><table>
            <thead><tr><th>Nome</th><th>Faixa</th><th class="some">Academia</th>${ehAdmin() ? '<th class="num some">Peso</th><th></th>' : ''}</tr></thead>
            <tbody>${atletas.map(a => `<tr>
                <td><a class="nome" href="#atleta/${a.id}">${esc(a.nome)}</a></td><td>${faixa(a.faixa)}</td><td class="some">${esc(a.academia)}</td>
                ${ehAdmin() ? `<td class="num some">${kg(a.peso)}</td><td><div class="acoes"><button class="claro mini" data-editar="${a.id}">Editar</button><button class="perigo mini" data-apagar="${a.id}">Apagar</button></div></td>` : ''}</tr>`).join('')}</tbody>
        </table></div>` : '<div class="vazio"><p>Nenhum atleta encontrado.</p></div>';

    const achar = id => atletas.find(a => a.id == id);
    ligar('editar', id => editarAtleta(achar(id), mostrar));
    ligar('apagar', id => confirmar(`Apagar ${achar(id).nome}?`, 'Quem já está em algum campeonato não pode ser apagado.', 'Apagar', async () => {
        await apagar(`atletas/${id}`);
        avisar('Atleta apagado.');
        mostrar();
    }));
}
