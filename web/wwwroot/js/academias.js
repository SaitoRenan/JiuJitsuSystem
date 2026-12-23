import { ler, criar, alterar, apagar } from './api.js';
import { $, esc, seEntrou, avisar, abrirFormulario, confirmar } from './util.js';

// A tela mais simples do sistema. É a melhor para começar a ler o código.
export async function telaAcademias() {
    const academias = await ler('academias');

    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Academias</h1>${seEntrou('<button id="nova">Nova academia</button>')}</div>
        <div class="rolar"><table>
            <thead><tr><th>Nome</th><th>Professor</th><th class="num">Atletas</th>${seEntrou('<th></th>')}</tr></thead>
            <tbody>${academias.map(a => `<tr>
                <td><b>${esc(a.nome)}</b></td><td>${esc(a.professor)}</td><td class="num">${a.atletas}</td>
                ${seEntrou(`<td><div class="acoes"><button class="claro mini" data-editar="${a.id}">Editar</button><button class="perigo mini" data-apagar="${a.id}">Apagar</button></div></td>`)}</tr>`).join('')}</tbody>
        </table></div>`;

    $('#nova')?.addEventListener('click', () => editar());
    for (const b of document.querySelectorAll('[data-editar]')) b.onclick = () => editar(academias.find(a => a.id == b.dataset.editar));
    for (const b of document.querySelectorAll('[data-apagar]')) b.onclick = () => confirmar('Apagar a academia?', 'Só dá para apagar uma academia sem atletas.', 'Apagar', async () => {
        await apagar(`academias/${b.dataset.apagar}`);
        avisar('Academia apagada.');
        telaAcademias();
    });
}

function editar(a) {
    abrirFormulario(a ? 'Editar academia' : 'Nova academia', `
        <label>Nome<input name="nome" required maxlength="80" value="${esc(a?.nome)}"></label>
        <label>Professor<input name="professor" required maxlength="80" value="${esc(a?.professor)}"></label>`, 'Salvar', async f => {
        const dados = Object.fromEntries(f);
        if (a) await alterar(`academias/${a.id}`, dados);
        else await criar('academias', dados);
        avisar('Academia salva.');
        telaAcademias();
    });
}
