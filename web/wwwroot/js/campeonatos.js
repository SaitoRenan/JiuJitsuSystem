import { ler, criar } from './api.js';
import { $, esc, dataBr, seEntrou, abrirFormulario } from './util.js';

const plural = (n, um, varios) => `${n} ${n === 1 ? um : varios}`;

export async function telaCampeonatos() {
    const lista = await ler('campeonatos');
    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Campeonatos</h1>${seEntrou('<button id="novo">Novo campeonato</button>')}</div>
        ${lista.length ? `<div class="lista">${lista.map(linha).join('')}</div>` : '<div class="vazio"><p>Nenhum campeonato ainda.</p></div>'}`;

    $('#novo')?.addEventListener('click', () => abrirFormulario('Novo campeonato', `
        <label>Nome<input name="nome" required maxlength="80"></label>
        <label>Cidade<input name="cidade" required maxlength="80"></label>
        <label>Data<input name="data" type="date" required></label>`, 'Criar campeonato', async f => {
        const { id } = await criar('campeonatos', Object.fromEntries(f));
        location.hash = `campeonato/${id}/inscritos`;
    }));
}

const linha = c => `
    <a href="#campeonato/${c.id}/${c.temChaves ? 'chaves' : 'inscritos'}">
        <h2>${esc(c.nome)}</h2>
        <span class="situacao ${c.situacao}">${c.situacao}</span>
        <span class="leve">${esc(c.cidade)}, ${dataBr(c.data)}. ${plural(c.inscritos, 'atleta', 'atletas')}${c.temChaves ? `, ${c.lutasFeitas} de ${c.lutas} lutas feitas` : ''}</span>
    </a>`;
