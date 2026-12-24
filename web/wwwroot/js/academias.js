import { ler, criar, alterar, apagar } from './api.js';
import { $, esc, plural, barraDeFaixas, seEntrou, avisar, abrirFormulario, confirmar } from './util.js';

// A tela mais simples do sistema. É a melhor para começar a ler o código.
export async function telaAcademias() {
    const [academias, atletas] = await Promise.all([ler('academias'), ler('atletas')]);

    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Academias</h1>${seEntrou('<button id="nova">Nova academia</button>')}</div>
        <div class="cartoes">${academias.map(a => `
            <article class="academia">
                <h2>${esc(a.nome)}</h2>
                <p>Professor ${esc(a.professor)}</p>
                ${barraDeFaixas(atletas.filter(x => x.academiaId === a.id))}
                <div class="acoes">${a.atletas ? `<a href="#atletas/${a.id}">Ver ${plural(a.atletas, 'atleta', 'atletas')}</a>` : '<span class="leve">Sem atletas ainda</span>'}
                ${seEntrou(`<button class="claro mini" data-editar="${a.id}">Editar</button><button class="perigo mini" data-apagar="${a.id}">Apagar</button>`)}</div>
            </article>`).join('')}
        </div>`;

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
