// A área do administrador: criar o campeonato e levar ele passo a passo até o pódio.
import { ler, criar, alterar, apagar } from './api.js';
import { $, $$, esc, periodo, dataBr, plural, cinto, avisar, copiar, abrirFormulario, confirmar, recarregar } from './util.js';
import { parteCategorias } from './categorias.js';
import { parteInscricoes } from './inscricoes.js';

export async function telaOrganizar(id, parte = 'passos') {
    if (!id) return telaLista();
    const c = await ler(`campeonatos/${id}`);
    const partes = [['passos', 'Passo a passo'], ['dados', 'Dados e dias'], ['categorias', 'Categorias'], ['inscricoes', 'Inscrições']];
    $('#tela').innerHTML = `
        <div class="cabeca"><div><a class="voltar" href="#organizar">Todos os campeonatos</a><h1>${esc(c.nome)}</h1><p class="leve">${esc(c.cidade)}, ${periodo(c)}. ${c.situacao}.</p></div>
            <a class="botao claro" href="#campeonato/${id}">Ver como o público vê</a></div>
        <nav class="abas" aria-label="Partes da organização">${partes.map(([k, nome]) => `<a href="#organizar/${id}/${k}" ${k === parte ? 'aria-current="page"' : ''}>${nome}</a>`).join('')}<a href="#pesagem/${id}">Pesagem</a>${c.temChaves ? `<a href="#campeonato/${id}/chaves">Chaves</a><a href="#mesa/${id}">Mesa</a>` : ''}</nav>
        <div id="parte"></div>`;
    await ({ passos: partePassos, dados: parteDados, categorias: parteCategorias, inscricoes: parteInscricoes }[parte] ?? partePassos)(c);
}

// ---------- Todos os campeonatos ----------
async function telaLista() {
    const lista = await ler('campeonatos');
    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Organizar</h1><button id="novo">Novo campeonato</button></div>
        <div class="lista">${lista.map(c => `<a href="#organizar/${c.id}"><h3>${esc(c.nome)}</h3><span class="situacao ${c.situacao}">${c.situacao}</span>
            <span class="leve">${esc(c.cidade)}, ${periodo(c)}. ${plural(c.inscritos, 'atleta confirmado', 'atletas confirmados')}.</span></a>`).join('') || '<div class="vazio"><p>Crie o primeiro campeonato. Ele começa como rascunho, e só você vê.</p></div>'}</div>`;

    $('#novo').onclick = () => abrirFormulario('Novo campeonato', `
        <p class="leve">Só o básico. O resto você completa depois, e ninguém vê antes de você publicar.</p>
        <label>Nome<input name="nome" required maxlength="80"></label>
        <label>Cidade<input name="cidade" required maxlength="80"></label>
        <label>Primeiro dia de lutas<input name="dia" type="date" required></label>`, 'Criar campeonato', async f => {
        // Sugere fechar as inscrições 10 dias antes. Dá para mudar na tela de dados.
        const prazo = new Date(f.get('dia') + 'T12:00');
        prazo.setDate(prazo.getDate() - 10);
        const { id } = await criar('campeonatos', { nome: f.get('nome'), cidade: f.get('cidade'), inscricoesAte: prazo.toISOString().slice(0, 10), valor: 0 });
        await alterar(`campeonatos/${id}/dias`, { dias: [{ inicio: f.get('dia') + 'T08:00', tatames: 2 }] });
        location.hash = `organizar/${id}`;
    });
}

// ---------- Passo a passo ----------
async function partePassos(c) {
    const [inscricoes, categorias] = await Promise.all([ler(`campeonatos/${c.id}/inscricoes`), ler(`campeonatos/${c.id}/categorias`)]);
    const confirmadas = inscricoes.filter(i => i.pagamento === 'Confirmado'), analise = inscricoes.filter(i => i.pagamento === 'Em análise'), pendentes = inscricoes.filter(i => i.pagamento === 'Pendente');
    const pesadas = confirmadas.filter(i => i.pesagem != null), sozinhos = categorias.filter(g => g.confirmados === 1);
    const aberto = c.situacao === 'Inscrições abertas', ir = parte => `#organizar/${c.id}/${parte}`;
    const link = `${location.origin}${location.pathname}#inscrever/${c.id}`;

    // Cada passo: já terminou?, título, o que está acontecendo, botões.
    const passos = [
        [c.local && c.dias.length, 'Complete os dados e os dias', c.local ? `${esc(c.local)}. ${plural(c.dias.length, 'dia', 'dias')} de lutas.` : 'Falta dizer o local do campeonato.', `<a class="botao claro" href="${ir('dados')}">Abrir os dados</a>`],
        [c.categorias, 'Crie as categorias', c.categorias ? `${c.categorias} categorias.` : 'Marque as idades e as faixas, e o sistema cria todas com o peso do regulamento.', `<a class="botao claro" href="${ir('categorias')}">Abrir as categorias</a>`],
        [c.publicado, 'Publique', c.publicado ? 'O campeonato está no site.' : 'Depois disso todo mundo vê e pode se inscrever.', c.publicado ? (inscricoes.length ? '' : '<button class="claro" id="despublicar">Voltar para rascunho</button>') : '<button id="publicar">Publicar campeonato</button>'],
        [c.publicado && !aberto && !analise.length, 'Receba as inscrições', !c.publicado ? '' : `${plural(confirmadas.length, 'confirmada', 'confirmadas')}, ${analise.length} para conferir o Pix, ${pendentes.length} sem pagar. ${aberto ? `Aberto até ${dataBr(c.inscricoesAte)}.` : 'O prazo terminou.'}`, c.publicado ? `${aberto ? '<button class="claro" id="link">Copiar link de inscrição</button>' : ''}<a class="botao ${analise.length ? '' : 'claro'}" href="${ir('inscricoes')}">${analise.length ? 'Conferir pagamentos' : 'Ver as inscrições'}</a>` : ''],
        [c.temChaves || (c.publicado && !aberto && !sozinhos.length), 'Junte as categorias com uma pessoa só', sozinhos.length ? `${plural(sozinhos.length, 'atleta está', 'atletas estão')} sem adversário.` : 'Quem fica sozinho na categoria não luta.', sozinhos.length && !c.temChaves ? `<a class="botao claro" href="${ir('categorias')}">Ver quais são</a>` : ''],
        [c.temChaves, 'Sorteie as chaves', c.temChaves ? `${plural(c.lutas, 'luta', 'lutas')}, com tatame e hora marcados.` : 'O sorteio separa quem é da mesma academia e já monta o horário.', c.temChaves ? `<a class="botao claro" href="#campeonato/${c.id}/chaves">Ver as chaves</a>${c.lutasFeitas ? '' : '<button class="perigo" id="apagar-chaves">Apagar as chaves</button>'}` : confirmadas.length ? `<button id="gerar" ${aberto ? 'class="claro"' : ''}>Sortear as chaves</button>` : ''],
        [c.temChaves && confirmadas.length && pesadas.length === confirmadas.length, 'Faça a pesagem', confirmadas.length ? `${pesadas.length} de ${confirmadas.length} já passaram na balança.` : '', confirmadas.length ? `<a class="botao claro" href="#pesagem/${c.id}">Abrir a pesagem</a>` : ''],
        [c.situacao === 'Encerrado', 'Rode as lutas', c.temChaves ? `${c.lutasFeitas} de ${c.lutas} lutas feitas.` : 'Cada tatame abre a sua mesa, com placar e relógio.', c.temChaves ? `<a class="botao claro" href="#mesa/${c.id}">Abrir a mesa</a>` : ''],
        [c.situacao === 'Encerrado', 'Entregue as medalhas', c.situacao === 'Encerrado' ? 'O pódio está pronto.' : 'O pódio e a soma das academias aparecem sozinhos.', c.lutasFeitas ? `<a class="botao claro" href="#campeonato/${c.id}/podio">Ver o pódio</a>` : '']
    ];
    const atual = passos.findIndex(([feito]) => !feito), feitos = passos.filter(([feito]) => feito).length;

    $('#parte').innerHTML = `
        <div class="tatame andamento-passos">${cinto(feitos, passos.length, 'passos prontos')}<b>${feitos} de ${passos.length} passos prontos</b></div>
        <ol class="trilha">${passos.map(([feito, titulo, texto, botoes], i) => `<li class="${feito ? 'feito' : i === atual ? 'atual' : ''}">
            <span class="numero">${feito ? '✓' : i + 1}</span><div><h3>${titulo}</h3><p>${texto}</p></div><div class="acoes">${botoes}</div></li>`).join('')}</ol>
        <div class="acoes"><button class="perigo" id="apagar">Apagar campeonato</button></div>`;

    const clicar = (botao, fazer) => $(botao)?.addEventListener('click', fazer);
    clicar('#link', () => copiar(link, 'Link copiado. Mande no grupo da academia.'));
    clicar('#publicar', () => confirmar('Publicar o campeonato?', 'Ele aparece no site para todo mundo, com as inscrições abertas até o prazo.', 'Publicar', async () => { await criar(`campeonatos/${c.id}/publicar`); avisar('Campeonato publicado.'); recarregar(); }));
    clicar('#despublicar', () => apagar(`campeonatos/${c.id}/publicar`).then(recarregar, erro => avisar(erro.message)));
    clicar('#gerar', () => confirmar('Sortear as chaves?', `Entram ${confirmadas.length} inscrições confirmadas.${pendentes.length + analise.length ? ` ${pendentes.length + analise.length} sem confirmação ficam de fora.` : ''}${aberto ? ' As inscrições ainda estão abertas e vão fechar agora.' : ''}`, 'Sortear', async () => {
        await criar(`campeonatos/${c.id}/chaves`);
        avisar('Chaves sorteadas e horários marcados.');
        recarregar();
    }));
    clicar('#apagar-chaves', () => confirmar('Apagar as chaves?', 'As inscrições continuam. Depois você pode sortear de novo.', 'Apagar as chaves', async () => { await apagar(`campeonatos/${c.id}/chaves`); recarregar(); }));
    clicar('#apagar', () => confirmar(`Apagar ${c.nome}?`, 'As inscrições, as chaves e os resultados dele somem. Não dá para voltar.', 'Apagar campeonato', async () => { await apagar(`campeonatos/${c.id}`); location.hash = 'organizar'; }));
}

// ---------- Dados e dias ----------
async function parteDados(c) {
    const linhaDeDia = d => `<div class="dia"><label>Começa em<input type="datetime-local" name="inicio" required value="${d?.inicio.slice(0, 16) ?? ''}"></label><label>Tatames<input type="number" name="tatames" min="1" max="20" required value="${d?.tatames ?? 2}"></label><button type="button" class="claro mini" data-tirar>Tirar</button></div>`;
    $('#parte').innerHTML = `
        <form id="dados" class="formulario"><h2>Dados</h2>
            <label>Nome<input name="nome" required maxlength="80" value="${esc(c.nome)}"></label>
            <div class="dupla"><label>Cidade<input name="cidade" required maxlength="80" value="${esc(c.cidade)}"></label>
            <label>Inscrições até<input name="inscricoesAte" type="date" required value="${c.inscricoesAte}"></label></div>
            <label>Local e endereço<input name="local" maxlength="120" value="${esc(c.local)}"></label>
            <label>WhatsApp para dúvidas<input name="contato" type="tel" maxlength="30" value="${esc(c.contato)}"></label>
            <label>O que o atleta precisa saber<textarea name="descricao" rows="7" maxlength="5000" placeholder="Pesagem, premiação, documento, regra de devolução">${esc(c.descricao)}</textarea></label>
            <div class="tres"><label>Valor por categoria (R$)<input name="valor" type="number" min="0" max="9999" step="0.01" required value="${c.valor}"></label>
            <label>Chave Pix<input name="chavePix" maxlength="77" value="${esc(c.chavePix)}"></label>
            <label>Quem recebe<input name="recebedor" maxlength="25" value="${esc(c.recebedor)}"></label></div>
            <p class="falha" role="alert"></p><div class="acoes"><button>Salvar dados</button></div></form>
        <form id="dias" class="formulario"><h2>Dias de luta</h2><div id="lista-dias">${(c.dias.length ? c.dias : [null]).map(linhaDeDia).join('')}</div>
            <p class="falha" role="alert"></p><div class="acoes"><button>Salvar dias</button><button type="button" class="claro" id="mais">Mais um dia</button></div></form>`;

    const salvar = (form, fazer) => {
        $(form).onsubmit = async e => {
            e.preventDefault();
            const falha = $(`${form} .falha`);
            falha.textContent = '';
            try { await fazer(new FormData(e.target)); avisar('Salvo.'); recarregar(); } catch (erro) { falha.textContent = erro.message; }
        };
    };
    salvar('#dados', f => alterar(`campeonatos/${c.id}`, { ...Object.fromEntries(f), valor: Number(f.get('valor')) }));
    salvar('#dias', f => { const tatames = f.getAll('tatames'); return alterar(`campeonatos/${c.id}/dias`, { dias: f.getAll('inicio').map((inicio, i) => ({ inicio, tatames: Number(tatames[i]) })) }); });
    $('#mais').onclick = () => $('#lista-dias').insertAdjacentHTML('beforeend', linhaDeDia());
    $('#lista-dias').onclick = e => { if (e.target.matches('[data-tirar]') && $$('.dia').length > 1) e.target.closest('.dia').remove(); };
}
