// A inscrição, em três perguntas: quem vai lutar, em qual categoria e se quer o absoluto.
import { ler, criar } from './api.js';
import { $, esc, sessao, faixa, periodo, dataBr, dinheiro, kg, limite, avisar, recarregar } from './util.js';
import { entrar, criarConta, pagar } from './conta.js';
import { editarAtleta } from './ficha-atleta.js';

const escolha = {};   // { campeonato, atleta } fica guardado enquanto a pessoa está na tela

export async function telaInscrever(id) {
    const c = await ler(`campeonatos/${id}`);
    const topo = `<a class="voltar" href="#campeonato/${id}/sobre">Voltar ao campeonato</a>
        <div class="cabeca"><div><h1>Inscrição</h1><p>${esc(c.nome)}, ${esc(c.cidade)}, ${periodo(c)}. ${c.valor ? `${dinheiro(c.valor)} por categoria.` : 'De graça.'}</p></div></div>`;

    if (c.situacao !== 'Inscrições abertas') {
        $('#tela').innerHTML = `${topo}<div class="vazio"><p>As inscrições deste campeonato não estão abertas.</p><a class="botao" href="#campeonatos">Ver outros campeonatos</a></div>`;
        return;
    }
    if (sessao.conta?.papel !== 'atleta') {
        $('#tela').innerHTML = `${topo}<div class="vazio"><h2>Primeiro, a sua conta</h2><p>Com ela você acompanha o pagamento, corrige a categoria e vê a hora de cada luta.</p>
            <div class="acoes"><button id="criar">Criar conta</button><button class="claro" id="ja">Já tenho conta</button></div></div>`;
        $('#criar').onclick = criarConta;
        $('#ja').onclick = entrar;
        return;
    }

    const [atletas, minhas] = await Promise.all([ler('atletas/meus'), ler('inscricoes/minhas')]);
    const inscrito = a => minhas.some(i => i.campeonatoId === c.id && i.atletaId === a.id);
    if (escolha.campeonato !== c.id) Object.assign(escolha, { campeonato: c.id, atleta: atletas.find(a => !inscrito(a))?.id });
    const atleta = atletas.find(a => a.id === escolha.atleta && !inscrito(a));

    $('#tela').innerHTML = `${topo}
        <section><h2>1. Quem vai lutar?</h2>
            <div class="opcoes grade">${atletas.map(a => `<label class="opcao ${inscrito(a) ? 'usada' : ''}"><input type="radio" name="atleta" value="${a.id}" ${inscrito(a) ? 'disabled' : ''} ${a === atleta ? 'checked' : ''}>
                <span>${esc(a.nome)}<br><small>${inscrito(a) ? 'Já está inscrito' : `${a.faixa}, ${kg(a.peso)}, ${esc(a.academia)}`}</small></span></label>`).join('')}</div>
            <div class="acoes"><button class="claro" id="novo">${atletas.length ? 'Adicionar outro atleta' : 'Cadastrar atleta'}</button>${atleta ? '<button class="claro" id="editar">Corrigir peso ou faixa</button>' : ''}</div></section>
        <div id="resto"></div>`;

    const depois = Object.assign(async () => { escolha.atleta = (await ler('atletas/meus')).reduce((x, a) => a.id > (x?.id ?? 0) ? a : x, null)?.id; recarregar(); }, { sugerirNome: !atletas.length });
    $('#novo').onclick = () => editarAtleta(null, depois);
    $('#editar')?.addEventListener('click', () => editarAtleta(atleta, recarregar));
    for (const r of document.querySelectorAll('[name=atleta]')) r.onchange = () => { escolha.atleta = Number(r.value); recarregar(); };
    if (atleta) await escolherCategoria(c, atleta);
}

async function escolherCategoria(c, atleta) {
    const lista = await ler(`campeonatos/${c.id}/opcoes/${atleta.id}`);
    const pesos = lista.filter(o => !o.absoluto), absoluto = lista.find(o => o.absoluto);
    if (!pesos.length) {
        $('#resto').innerHTML = `<div class="vazio"><p>Este campeonato não tem categoria para ${esc(atleta.nome)}: ${atleta.sexo.toLowerCase()}, faixa ${atleta.faixa.toLowerCase()}, ${kg(atleta.peso)}, nascido em ${atleta.nascimento.slice(0, 4)}.</p></div>`;
        return;
    }
    $('#resto').innerHTML = `<form id="inscricao">
        <section><h2>2. Qual categoria?</h2><p class="leve">A primeira é a certa para o peso do cadastro. Você pode subir de peso, mas não descer.</p>
            <div class="opcoes grade">${pesos.map((o, i) => `<label class="opcao"><input type="radio" name="peso" value="${o.id}" ${i ? '' : 'checked'}><span>${esc(o.nome)}<br><small>${limite(o)}, luta de ${o.minutos} minutos</small></span></label>`).join('')}</div></section>
        ${absoluto ? `<section><h2>3. Quer lutar o absoluto?</h2><p class="leve">No absoluto não tem divisão de peso. É uma inscrição a mais.</p>
            <label class="opcao"><input type="checkbox" name="absoluto" value="${absoluto.id}"><span>Sim, também no absoluto<br><small>${faixa(atleta.faixa)}</small></span></label></section>` : ''}
        <section class="fechar"><h2 id="total"></h2>
            <label class="opcao"><input type="checkbox" required><span>Li as informações do campeonato. Sei que quem passa do peso na balança é desclassificado, e que a inscrição não garante adversário.</span></label>
            <p class="falha" role="alert"></p><button>Fazer inscrição</button><p class="leve">Dá para corrigir a categoria até ${dataBr(c.inscricoesAte)}.</p></section>
    </form>`;

    const form = $('#inscricao');
    const somar = () => { $('#total').textContent = c.valor ? `Total: ${dinheiro(c.valor * (form.absoluto?.checked ? 2 : 1))}` : 'Inscrição de graça'; };
    form.onchange = somar;
    somar();
    form.onsubmit = async e => {
        e.preventDefault();
        const f = new FormData(form), ids = [f.get('peso'), f.get('absoluto')].filter(Boolean).map(Number);
        try {
            await criar(`campeonatos/${c.id}/inscricoes`, { atletaId: atleta.id, categoriaIds: ids });
        } catch (erro) {
            form.querySelector('.falha').textContent = erro.message;
            return;
        }
        escolha.campeonato = null;
        avisar(`${atleta.nome} está inscrito.`);
        location.hash = 'minha';
        if (c.valor) pagar(c, (await ler('inscricoes/minhas')).filter(i => i.campeonatoId === c.id && i.pagamento === 'Pendente'));
    };
}
