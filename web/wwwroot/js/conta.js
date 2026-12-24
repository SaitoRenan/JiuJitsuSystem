// Entrar, criar conta e a área do atleta: as próximas lutas, os atletas da conta e os pagamentos.
import { ler, criar, alterar, apagar } from './api.js';
import { $, esc, sessao, faixa, plural, dataBr, hora, kg, dinheiro, agruparPor, ligar, avisar, copiar, abrirFormulario, confirmar, recarregar } from './util.js';
import { copiaECola } from './pix.js';
import { editarAtleta } from './ficha-atleta.js';
import { nomeDaFase } from './lutas.js';

// ---------- O canto direito do topo ----------
export function mostrarConta() {
    const c = sessao.conta;
    $('#conta').innerHTML = c
        ? `<a href="#minha" class="quem">${esc(c.nome.split(' ')[0])}</a><button class="mini claro" id="sair">Sair</button>`
        : '<button class="mini" id="entrar">Entrar</button>';
    $('#entrar')?.addEventListener('click', () => entrar());
    $('#sair')?.addEventListener('click', async () => {
        await criar('sair').catch(erro => avisar(erro.message));
        sessao.conta = null;
        mostrarConta();
        location.hash === '#campeonatos' ? recarregar() : location.hash = 'campeonatos';
    });
}

// Depois de entrar, cada um vai para a sua tela. Quem estava no meio de uma inscrição continua nela.
function entrou(conta) {
    sessao.conta = conta;
    mostrarConta();
    const casa = { admin: 'organizar', mesa: 'mesa', atleta: 'minha' }[conta.papel];
    if (location.hash.startsWith('#inscrever')) recarregar(); else location.hash = casa;
    avisar(`Oi, ${conta.nome.split(' ')[0]}.`);
}

export function entrar() {
    // Na demonstração as três contas são públicas, e o banco volta ao exemplo sozinho.
    const testar = sessao.demonstracao ? `<div class="testar"><p>Esta é uma demonstração. Escolha quem você quer ser:</p>
        <div class="acoes">${[['atleta', 'Atleta'], ['mesa', 'Mesa do tatame'], ['visitante', 'Organização']].map(([login, nome]) => `<button type="button" class="claro" data-testar="${login}">${nome}</button>`).join('')}</div></div>` : '';
    abrirFormulario('Entrar', `${testar}
        <label>E-mail<input name="login" required autocomplete="username" autocapitalize="none"></label>
        <label>Senha<input name="senha" type="password" required autocomplete="current-password"></label>
        <p>Ainda não tem conta? <a href="#" id="criar-conta">Criar conta de atleta</a></p>`, 'Entrar', async f => entrou(await criar('entrar', Object.fromEntries(f))));
    $('#criar-conta').onclick = e => { e.preventDefault(); criarConta(); };
    ligar('testar', async login => { entrou(await criar('entrar', { login, senha: 'visitante' })); $('#janela').close(); });
}

export function criarConta() {
    abrirFormulario('Criar conta de atleta', `
        ${sessao.demonstracao ? '<p class="leve">Isto é uma demonstração. Use dados inventados.</p>' : ''}
        <label>Seu nome<input name="nome" required maxlength="80" autocomplete="name"></label>
        <label>E-mail<input name="email" type="email" required maxlength="120" autocomplete="email"></label>
        <label>Senha<input name="senha" type="password" required minlength="8" autocomplete="new-password"><small>Pelo menos 8 letras ou números.</small></label>
        <p>Já tem conta? <a href="#" id="ja-tenho">Entrar</a></p>`, 'Criar conta', async f => entrou(await criar('conta', Object.fromEntries(f))));
    $('#ja-tenho').onclick = e => { e.preventDefault(); entrar(); };
}

// ---------- Minhas lutas ----------
export async function telaMinha() {
    const [atletas, inscricoes, lutas, campeonatos] = await Promise.all([ler('atletas/meus'), ler('inscricoes/minhas'), ler('lutas/minhas'), ler('campeonatos')]);
    const meus = new Set(atletas.map(a => a.id));
    const proximas = lutas.filter(l => !l.vencedorId).reverse();
    const abertos = campeonatos.filter(c => c.situacao === 'Inscrições abertas');

    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Oi, ${esc(sessao.conta.nome.split(' ')[0])}</h1><button class="claro mini" id="senha">Trocar a senha</button></div>
        ${proximas.length ? `<section><h2>${proximas.length === 1 ? 'Sua próxima luta' : 'Suas próximas lutas'}</h2><div class="chamadas">${proximas.map(l => chamada(l, meus)).join('')}</div></section>` : ''}
        ${abertos.length ? `<section><h2>Inscrições abertas</h2><div class="lista">${abertos.map(c => `
            <div class="aberto"><div><h3><a class="nome" href="#campeonato/${c.id}/sobre">${esc(c.nome)}</a></h3><span class="leve">${esc(c.cidade)}, ${dataBr(c.inicio)}. Inscreva-se até ${dataBr(c.inscricoesAte)}.</span></div><a class="botao" href="#inscrever/${c.id}">Fazer inscrição</a></div>`).join('')}</div></section>` : ''}
        <section><div class="cabeca"><h2>Inscrições</h2></div>
            ${inscricoes.length ? [...agruparPor(inscricoes, i => i.campeonatoId).values()].map(lista => inscricoesDe(campeonatos.find(c => c.id === lista[0].campeonatoId), lista)).join('') : '<div class="vazio"><p>Você ainda não se inscreveu em nenhum campeonato.</p></div>'}</section>
        <section><div class="cabeca"><h2>Atletas desta conta</h2><button class="claro" id="novo">Adicionar atleta</button></div>
            <p class="leve">Uma conta pode ter vários atletas: você, os seus filhos ou os seus alunos.</p>
            <div class="cartoes">${atletas.map(a => `<article class="academia"><h3><a class="nome" href="#atleta/${a.id}">${esc(a.nome)}</a></h3>
                <p>${faixa(a.faixa)} <span>${kg(a.peso)}, ${esc(a.academia)}</span></p>
                <div class="acoes"><button class="claro mini" data-editar="${a.id}">Editar</button><button class="perigo mini" data-apagar="${a.id}">Apagar</button></div></article>`).join('')}</div></section>`;

    $('#novo').onclick = () => editarAtleta(null, recarregar);
    $('#senha').onclick = trocarSenha;
    ligar('editar', id => editarAtleta(atletas.find(a => a.id == id), recarregar));
    ligar('apagar', id => confirmar(`Apagar ${atletas.find(a => a.id == id).nome}?`, 'Quem já se inscreveu em algum campeonato não pode ser apagado.', 'Apagar', async () => {
        await apagar(`atletas/${id}`);
        recarregar();
    }));
    ligar('cancelar', id => confirmar('Cancelar a inscrição?', 'O atleta sai da lista deste campeonato.', 'Cancelar inscrição', async () => {
        await apagar(`inscricoes/${id}`);
        avisar('Inscrição cancelada.');
        recarregar();
    }));
    ligar('trocar', id => trocarCategoria(inscricoes.find(i => i.id == id)));
    ligar('pagar', id => pagar(campeonatos.find(c => c.id == id), inscricoes.filter(i => i.campeonatoId == id && i.pagamento === 'Pendente')));
}

// O cartão grande que responde: quando, onde e contra quem.
function chamada(l, meus) {
    const n = meus.has(l.atleta1Id) ? 1 : 2, outro = 3 - n;
    const espera = l.comecou ? 'É agora' : l.aFrente === 0 ? 'Você é o próximo' : `${plural(l.aFrente, 'luta', 'lutas')} antes da sua`;
    return `<article class="chamada ${l.aFrente < 2 ? 'perto' : ''}">
        <p class="situacao">${espera}</p>
        <h3>${esc(l[`atleta${n}`])}</h3>
        <p>contra <b>${l[`atleta${outro}`] ? esc(l[`atleta${outro}`]) : 'quem vencer a outra luta'}</b></p>
        <dl><div><dt>Tatame</dt><dd>${l.tatame}</dd></div><div><dt>Hora prevista</dt><dd>${hora(l.previsto)}</dd></div><div><dt>Dia</dt><dd>${dataBr(l.previsto).slice(0, 5)}</dd></div></dl>
        <p>${esc(l.campeonato)}, ${esc(l.categoria)}, ${nomeDaFase(l.fase).toLowerCase()}. <a href="#campeonato/${l.campeonatoId}/chaves/${l.categoriaId}">Ver a chave</a></p>
    </article>`;
}

function inscricoesDe(c, lista) {
    if (!c) return '';
    const abertas = c.situacao === 'Inscrições abertas', pendentes = lista.filter(i => i.pagamento === 'Pendente');
    const estado = i => i.desclassificado ? '<span class="selo ruim">Passou do peso</span>'
        : { Pendente: '<span class="selo ruim">Falta pagar</span>', 'Em análise': '<span class="selo">Pagamento em análise</span>', Confirmado: '<span class="selo bom">Confirmada</span>' }[i.pagamento];
    return `<article class="inscricao">
        <div class="cabeca"><div><h3><a class="nome" href="#campeonato/${c.id}">${esc(c.nome)}</a></h3><span class="leve">${esc(c.cidade)}, ${dataBr(c.inicio)}. ${c.situacao}.</span></div>
        ${pendentes.length && !c.temChaves ? `<button data-pagar="${c.id}">Pagar ${dinheiro(c.valor * pendentes.length)}</button>` : ''}</div>
        ${lista.map(i => `<div class="linha"><div><b>${esc(i.atleta)}</b><br><span class="leve">${esc(i.categoria)}, faixa ${i.faixa.toLowerCase()}</span></div>${estado(i)}
            ${abertas ? `<div class="acoes">${i.absoluto ? '' : `<button class="claro mini" data-trocar="${i.id}">Trocar categoria</button>`}${i.pagamento === 'Pendente' || !c.valor ? `<button class="perigo mini" data-cancelar="${i.id}">Cancelar</button>` : ''}</div>` : ''}</div>`).join('')}
    </article>`;
}

async function trocarCategoria(i) {
    const lista = (await ler(`campeonatos/${i.campeonatoId}/opcoes/${i.atletaId}`)).filter(o => !o.absoluto);
    abrirFormulario(`Trocar a categoria de ${i.atleta}`, `
        <p class="leve">Estas são as categorias que aceitam a idade, a faixa e o peso do cadastro. Se o peso ou a faixa mudou, edite o atleta primeiro.</p>
        <div class="opcoes">${lista.map(o => `<label class="opcao"><input type="radio" name="id" value="${o.id}" required ${o.id === i.categoriaId ? 'checked' : ''}><span>${esc(o.nome)}<br><small>${o.pesoMax ? `até ${kg(o.pesoMax)}` : 'sem limite de peso'}</small></span></label>`).join('')}</div>`, 'Trocar', async f => {
        await alterar(`inscricoes/${i.id}/categoria`, { categoriaId: Number(f.get('id')) });
        avisar('Categoria trocada.');
        recarregar();
    });
}

// ---------- Pagamento ----------
export function pagar(c, pendentes) {
    const total = c.valor * pendentes.length;
    const codigo = copiaECola({ chave: c.chavePix, recebedor: c.recebedor, cidade: c.cidade, valor: total });
    abrirFormulario(`Pagar ${dinheiro(total)} por Pix`, `
        ${sessao.demonstracao ? '<p class="falha">Demonstração: a chave é inventada. Não pague de verdade.</p>' : ''}
        <ol class="passos"><li>Copie o código abaixo.</li><li>No aplicativo do banco, escolha "Pix copia e cola".</li><li>Volte aqui e avise que pagou.</li></ol>
        <textarea readonly rows="4" aria-label="Código Pix">${esc(codigo)}</textarea>
        <button type="button" class="claro" id="copiar">Copiar código Pix</button>
        <p class="leve">Recebe: ${esc(c.recebedor)}. A organização confere a conta e confirma a inscrição.</p>`, 'Já paguei', async () => {
        for (const i of pendentes) await criar(`inscricoes/${i.id}/paguei`);
        avisar('Avisamos a organização. Agora é só esperar a confirmação.');
        recarregar();
    });
    $('#copiar').onclick = () => copiar(codigo, 'Código copiado.');
}

const trocarSenha = () => abrirFormulario('Trocar a senha', `
    <label>Senha atual<input name="atual" type="password" required autocomplete="current-password"></label>
    <label>Senha nova<input name="nova" type="password" required minlength="8" autocomplete="new-password"></label>`, 'Trocar', async f => {
    await alterar('conta/senha', Object.fromEntries(f));
    avisar('Senha trocada.');
});
