// Organizar > Categorias: criar pelo regulamento, corrigir uma por uma, escolher o dia e juntar as que têm uma pessoa só.
import { ler, criar, alterar, apagar } from './api.js';
import { $, $$, esc, faixa, limite, opcoes, plural, dataBr, FAIXAS, FAIXAS_ADULTAS, agruparPor, ligar, avisar, abrirFormulario, confirmar, recarregar } from './util.js';

export async function parteCategorias(c) {
    const [lista, classes] = await Promise.all([ler(`campeonatos/${c.id}/categorias`), ler('classes')]);
    const sozinhos = c.temChaves ? [] : lista.filter(g => g.confirmados === 1);
    const abertas = new Set($$('.gavetas [open]').map(d => d.dataset.grupo));   // ao recarregar, continua aberto o que estava
    const grupos = [...agruparPor(lista, g => `${g.classe}|${g.sexo}`)];

    $('#parte').innerHTML = `
        ${c.temChaves ? '<p class="leve">As chaves já foram sorteadas. Para mudar as categorias, apague as chaves primeiro.</p>' : `
        <form id="gerar" class="formulario"><h2>${lista.length ? 'Criar mais categorias' : 'Criar as categorias'}</h2>
            <p class="leve">Marque o que o campeonato vai ter. O peso e o tempo de luta vêm do regulamento, e dá para corrigir depois.</p>
            ${fichas('Idades', 'classes', classes.map(k => k.nome), ['Adulto', 'Master 1'])}
            ${fichas('Para quem', 'sexos', ['Masculino', 'Feminino'], ['Masculino', 'Feminino'])}
            ${fichas('Faixas', 'faixas', FAIXAS, FAIXAS_ADULTAS)}
            <label class="opcao"><input type="checkbox" name="absoluto" checked>Criar também o absoluto, sem divisão de peso (juvenil, adulto e master)</label>
            <p class="falha" role="alert"></p><div class="acoes"><button>Criar categorias</button><button type="button" class="claro" id="uma">Criar uma só, do meu jeito</button></div></form>`}

        ${sozinhos.length ? `<section><h2>Sem adversário (${sozinhos.length})</h2><p class="leve">Junte com uma categoria vizinha para o atleta ter luta. Combine com ele antes.</p>
            <div class="linhas">${sozinhos.map(g => `<div class="linha"><div><b>${esc(g.nome)}</b> ${faixa(g.faixa)}</div><button class="claro mini" data-juntar="${g.id}">Juntar com outra</button></div>`).join('')}</div></section>` : ''}

        ${lista.length ? `<section><div class="cabeca"><h2>${plural(lista.length, 'categoria', 'categorias')}</h2>${!c.temChaves && c.situacao === 'Inscrições encerradas' && lista.some(g => !g.inscritos) ? '<button class="claro" id="vazias">Apagar as vazias</button>' : ''}</div>
            <div class="gavetas">${grupos.map(([chave, g]) => `<details data-grupo="${chave}" ${abertas.has(chave) ? 'open' : ''}>
                <summary><b>${esc(g[0].classe)} ${g[0].sexo.toLowerCase()}</b><span class="leve">${plural(g.length, 'categoria', 'categorias')}, ${plural(g.reduce((n, x) => n + x.inscritos, 0), 'inscrição', 'inscrições')}</span></summary>
                ${c.dias.length > 1 ? `<label class="escolher-dia">Luta no dia<select data-dia="${chave}">${opcoes(c.dias.map(d => [d.id, dataBr(d.inicio)]), g[0].diaId ?? c.dias[0].id)}</select></label>` : ''}
                <div class="rolar"><table><thead><tr><th>Categoria</th><th>Faixa</th><th class="some">Peso</th><th class="num some">Minutos</th><th class="num">Inscritos</th>${c.temChaves ? '' : '<th></th>'}</tr></thead><tbody>${g.map(x => `
                    <tr><td>${esc(x.nome.split(', ').at(-1))}</td><td>${faixa(x.faixa)}</td><td class="some">${limite(x)}</td><td class="num some">${x.minutos}</td><td class="num">${x.inscritos || ''}</td>
                    ${c.temChaves ? '' : `<td><div class="acoes"><button class="claro mini" data-editar="${x.id}">Editar</button>${x.inscritos ? `<button class="claro mini" data-juntar="${x.id}">Juntar</button>` : `<button class="perigo mini" data-apagar="${x.id}">Apagar</button>`}</div></td>`}</tr>`).join('')}</tbody></table></div></details>`).join('')}</div></section>` : ''}`;

    const achar = id => lista.find(g => g.id == id);
    if ($('#gerar')) $('#gerar').onsubmit = async e => {
        e.preventDefault();
        const f = new FormData(e.target);
        try {
            const { criadas } = await criar(`campeonatos/${c.id}/categorias/gerar`, { classes: f.getAll('classes'), sexos: f.getAll('sexos'), faixas: f.getAll('faixas'), absoluto: f.has('absoluto') });
            avisar(criadas ? `${plural(criadas, 'categoria criada', 'categorias criadas')}.` : 'Todas essas já existiam.');
            recarregar();
        } catch (erro) { $('#gerar .falha').textContent = erro.message; }
    };
    $('#uma')?.addEventListener('click', () => editar(c, null));
    $('#vazias')?.addEventListener('click', () => confirmar('Apagar as categorias vazias?', 'Ficam só as que têm atleta inscrito.', 'Apagar as vazias', async () => {
        const { apagadas } = await apagar(`campeonatos/${c.id}/categorias/vazias`);
        avisar(`${plural(apagadas, 'categoria apagada', 'categorias apagadas')}.`);
        recarregar();
    }));
    ligar('editar', id => editar(c, achar(id)));
    ligar('apagar', async id => { await apagar(`categorias/${id}`); recarregar(); });
    ligar('juntar', id => juntar(achar(id), lista));
    for (const s of $$('[data-dia]')) s.onchange = async () => {
        const [classe, sexo] = s.dataset.dia.split('|');
        try { await alterar(`campeonatos/${c.id}/categorias/dia`, { classe, sexo, diaId: Number(s.value) }); avisar('Dia trocado.'); } catch (erro) { avisar(erro.message); recarregar(); }
    };
}

const fichas = (titulo, nome, lista, marcadas) => `<fieldset class="opcoes fichas"><legend>${titulo}</legend>${lista.map(x => `<label><input type="checkbox" name="${nome}" value="${esc(x)}" ${marcadas.includes(x) ? 'checked' : ''}><span>${esc(x)}</span></label>`).join('')}</fieldset>`;

function editar(c, g) {
    abrirFormulario(g ? 'Editar categoria' : 'Nova categoria', `
        <label>Nome<input name="nome" required maxlength="80" value="${esc(g?.nome)}" placeholder="Adulto masculino, até 90 kg"></label>
        <div class="dupla"><label>Idade<input name="classe" required maxlength="40" value="${esc(g?.classe ?? 'Adulto')}"></label>
        <label>Tipo<select name="sexo">${opcoes([['Masculino', 'Masculino'], ['Feminino', 'Feminino']], g?.sexo)}</select></label>
        <label>De (anos)<input name="idadeMin" type="number" min="4" max="99" required value="${g?.idadeMin ?? 18}"></label>
        <label>Até (anos)<input name="idadeMax" type="number" min="4" max="99" value="${g?.idadeMax ?? ''}" placeholder="sem limite"></label>
        <label>Faixa<select name="faixa">${opcoes(FAIXAS.map(x => [x, x]), g?.faixa)}</select></label>
        <label>Peso máximo (kg)<input name="pesoMax" type="number" step="0.01" min="10" max="300" value="${g?.pesoMax ?? ''}" placeholder="sem limite"></label>
        <label>Minutos de luta<input name="minutos" type="number" min="1" max="20" required value="${g?.minutos ?? 5}"></label></div>
        <label class="opcao"><input type="checkbox" name="absoluto" ${g?.absoluto ? 'checked' : ''}>É absoluto</label>`, 'Salvar', async f => {
        const numero = campo => f.get(campo) === '' ? null : Number(f.get(campo));
        const dados = { ...Object.fromEntries(f), idadeMin: numero('idadeMin'), idadeMax: numero('idadeMax'), pesoMax: numero('pesoMax'), minutos: numero('minutos'), absoluto: f.has('absoluto') };
        if (g) await alterar(`categorias/${g.id}`, dados);
        else await criar(`campeonatos/${c.id}/categorias`, dados);
        avisar('Categoria salva.');
        recarregar();
    });
}

// Só aparece categoria que já tem gente. As mais parecidas vêm primeiro: mesma idade, faixa e peso.
function juntar(g, lista) {
    const distancia = x => (x.classe === g.classe ? 0 : 10) + Math.abs(FAIXAS.indexOf(x.faixa) - FAIXAS.indexOf(g.faixa)) * 3 + Math.abs((x.pesoMax ?? 110) - (g.pesoMax ?? 110)) / 10;
    const vizinhas = lista.filter(x => x.id !== g.id && x.confirmados && x.sexo === g.sexo && x.absoluto === g.absoluto).sort((a, b) => distancia(a) - distancia(b)).slice(0, 12);
    if (!vizinhas.length) return avisar('Nenhuma outra categoria do mesmo tipo tem atleta para juntar.');
    abrirFormulario(`Juntar ${g.nome}`, `
        <p class="leve">${plural(g.inscritos, 'inscrito passa', 'inscritos passam')} para a categoria escolhida, e esta some.</p>
        <div class="escolher">${vizinhas.map(x => `<label class="opcao"><input type="radio" name="destino" value="${x.id}" required><span>${esc(x.nome)}, ${x.faixa}<br><small>${limite(x)}, ${plural(x.confirmados, 'confirmado', 'confirmados')}</small></span></label>`).join('')}</div>`, 'Juntar', async f => {
        await criar(`categorias/${g.id}/juntar`, { destinoId: Number(f.get('destino')) });
        avisar('Categorias juntadas.');
        recarregar();
    });
}
