// Organizar > Inscrições: conferir pagamento, trocar categoria, tirar e inscrever direto.
import { ler, criar, alterar, apagar } from './api.js';
import { $, $$, esc, faixa, kg, dinheiro, opcoes, plural, semAcento, ligar, avisar, abrirFormulario, confirmar, recarregar } from './util.js';

const filtro = { texto: '', pagamento: '' };

export async function parteInscricoes(c) {
    const lista = await ler(`campeonatos/${c.id}/inscricoes`);
    const quantas = p => lista.filter(i => i.pagamento === p).length;
    $('#parte').innerHTML = `
        <div class="cabeca"><p>${plural(quantas('Confirmado'), 'confirmada', 'confirmadas')}, ${quantas('Em análise')} em análise, ${quantas('Pendente')} sem pagar.${c.valor ? ` Já confirmado: <b>${dinheiro(quantas('Confirmado') * c.valor)}</b>.` : ''}</p>
            <div class="acoes">${c.temChaves || !c.publicado ? '' : '<button id="inscrever">Inscrever atletas</button>'}<a class="botao claro" href="/api/campeonatos/${c.id}/inscricoes/csv" download>Baixar planilha</a></div></div>
        ${c.temChaves ? '<p class="leve">As chaves já foram sorteadas, então as inscrições estão travadas.</p>' : ''}
        <div class="filtros duas"><label>Procurar<input type="search" id="quem" value="${esc(filtro.texto)}" placeholder="Atleta, academia ou categoria"></label>
            <label>Pagamento<select id="pagamento">${opcoes([['', 'Todos'], ['Em análise', 'Em análise'], ['Pendente', 'Sem pagar'], ['Confirmado', 'Confirmado']], filtro.pagamento)}</select></label></div>
        <div id="lista"></div>`;

    const mostrar = () => {
        const texto = semAcento(filtro.texto.trim());
        const vistas = lista.filter(i => (!filtro.pagamento || i.pagamento === filtro.pagamento) && semAcento(`${i.atleta} ${i.academia} ${i.categoria} ${i.faixa}`).includes(texto));
        const cor = { Confirmado: 'bom', 'Em análise': '', Pendente: 'ruim' }, nome = { Pendente: 'Sem pagar' };
        $('#lista').innerHTML = vistas.length ? `<div class="linhas">${vistas.map(i => `<div class="linha">
            <div><a class="nome" href="#atleta/${i.atletaId}">${esc(i.atleta)}</a> ${faixa(i.faixa)}<br><span class="leve">${esc(i.categoria)}, ${kg(i.peso)}, ${esc(i.academia)}${i.telefone ? `, ${esc(i.telefone)}` : ''}${i.responsavel ? `. Responsável: ${esc(i.responsavel)}` : ''}</span></div>
            <span class="selo ${cor[i.pagamento]}">${nome[i.pagamento] ?? i.pagamento}</span>
            ${c.temChaves ? '' : `<div class="acoes">${i.pagamento === 'Confirmado' ? '' : `<button class="mini" data-confirmar="${i.id}">Confirmar pagamento</button>`}${i.pagamento === 'Em análise' ? `<button class="claro mini" data-negar="${i.id}">Não caiu</button>` : ''}<button class="claro mini" data-trocar="${i.id}">Trocar categoria</button><button class="perigo mini" data-tirar="${i.id}">Tirar</button></div>`}</div>`).join('')}</div>` : '<div class="vazio"><p>Nenhuma inscrição aqui.</p></div>';

        ligar('confirmar', async id => { await alterar(`inscricoes/${id}/pagamento`, { confirmado: true }); recarregar(); });
        ligar('negar', async id => { await alterar(`inscricoes/${id}/pagamento`, { confirmado: false }); avisar('Voltou para "sem pagar". O atleta vê isso na conta dele.'); recarregar(); });
        ligar('trocar', id => trocar(c, lista.find(i => i.id == id)));
        ligar('tirar', id => { const i = lista.find(x => x.id == id); confirmar(`Tirar ${i.atleta}?`, `Ele sai de ${i.categoria}.`, 'Tirar', async () => { await apagar(`inscricoes/${id}`); recarregar(); }); });
    };
    $('#quem').oninput = e => { filtro.texto = e.target.value; mostrar(); };
    $('#pagamento').onchange = e => { filtro.pagamento = e.target.value; mostrar(); };
    $('#inscrever')?.addEventListener('click', () => inscrever(c, lista));
    mostrar();
}

// O administrador pode encaixar em qualquer categoria. As certas para o atleta aparecem primeiro.
async function trocar(c, i) {
    const [todas, certas] = await Promise.all([ler(`campeonatos/${c.id}/categorias`), ler(`campeonatos/${c.id}/opcoes/${i.atletaId}`)]);
    const ids = new Set(certas.map(o => o.id)), servem = todas.filter(o => o.absoluto === i.absoluto);
    const opcao = o => [o.id, `${o.nome}, ${o.faixa}`];
    abrirFormulario(`Trocar a categoria de ${i.atleta}`, `
        <label>Categoria<select name="id"><optgroup label="Certas para ele">${opcoes(servem.filter(o => ids.has(o.id)).map(opcao), i.categoriaId)}</optgroup><optgroup label="Todas as outras">${opcoes(servem.filter(o => !ids.has(o.id)).map(opcao), i.categoriaId)}</optgroup></select></label>`, 'Trocar', async f => {
        await alterar(`inscricoes/${i.id}/categoria`, { categoriaId: Number(f.get('id')) });
        avisar('Categoria trocada.');
        recarregar();
    });
}

// Inscreve vários de uma vez. Cada um vai para a categoria certa do peso dele, já confirmado.
async function inscrever(c, lista) {
    const ja = new Set(lista.map(i => i.atletaId));
    const livres = (await ler('atletas')).filter(a => !ja.has(a.id));
    if (!livres.length) return avisar('Todos os atletas já estão inscritos.');
    abrirFormulario('Inscrever atletas', `
        <p class="leve">Cada um entra na categoria certa para a idade, a faixa e o peso do cadastro, com o pagamento confirmado.</p>
        <label class="opcao"><input type="checkbox" id="todos">Todos os ${livres.length}</label>
        <div class="escolher">${livres.map(a => `<label class="opcao"><input type="checkbox" name="atleta" value="${a.id}"><span>${esc(a.nome)}<br><small>${a.faixa}, ${kg(a.peso)}, ${esc(a.academia)}</small></span></label>`).join('')}</div>`, 'Inscrever', async f => {
        const semCategoria = [];
        let feitos = 0;
        for (const id of f.getAll('atleta')) {
            const certa = (await ler(`campeonatos/${c.id}/opcoes/${id}`)).find(o => !o.absoluto);
            if (!certa) { semCategoria.push(livres.find(a => a.id == id).nome); continue; }
            await criar(`campeonatos/${c.id}/inscricoes`, { atletaId: Number(id), categoriaIds: [certa.id] });
            feitos++;
        }
        avisar(`${plural(feitos, 'inscrito', 'inscritos')}.${semCategoria.length ? ` Sem categoria neste campeonato: ${semCategoria.join(', ')}.` : ''}`);
        recarregar();
    });
    $('#todos').onchange = e => $$('[name=atleta]').forEach(x => { x.checked = e.target.checked; });
}
