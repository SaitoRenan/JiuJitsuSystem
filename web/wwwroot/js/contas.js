// Quem pode entrar no site. O atleta cria a própria conta; mesa e administrador são criados aqui.
import { ler, criar, alterar, apagar } from './api.js';
import { $, esc, sessao, plural, agruparPor, ligar, avisar, abrirFormulario, confirmar, recarregar } from './util.js';

const PAPEIS = { admin: ['Organização', 'Faz tudo: campeonatos, inscrições, pagamentos e contas.'], mesa: ['Mesa', 'Só pesagem, placar e resultado das lutas.'], atleta: ['Atletas', 'Cada um cuida só das próprias inscrições.'] };

export async function telaContas() {
    const grupos = agruparPor(await ler('usuarios'), u => u.papel);
    $('#tela').innerHTML = `
        <div class="cabeca"><h1>Contas</h1><button id="nova">Nova conta da equipe</button></div>
        ${Object.entries(PAPEIS).filter(([papel]) => grupos.has(papel)).map(([papel, [nome, texto]]) => `<section><h2>${nome}</h2><p class="leve">${texto} ${plural(grupos.get(papel).length, 'conta', 'contas')}.</p>
            <div class="linhas">${grupos.get(papel).map(u => `<div class="linha"><div><b>${esc(u.nome)}</b><br><span class="leve">${esc(u.login)}</span></div><div class="acoes"><button class="claro mini" data-senha="${u.id}">Senha nova</button>${u.id === sessao.conta.id ? '' : `<button class="perigo mini" data-apagar="${u.id}">Apagar</button>`}</div></div>`).join('')}</div></section>`).join('')}`;

    $('#nova').onclick = () => abrirFormulario('Nova conta da equipe', `
        <label>Nome<input name="nome" required maxlength="80"></label>
        <label>Usuário para entrar<input name="login" required minlength="3" maxlength="120" autocapitalize="none" autocomplete="off"></label>
        <label>Senha<input name="senha" type="password" required minlength="8" autocomplete="new-password"></label>
        <fieldset class="opcoes"><legend>O que ela pode fazer</legend>${['mesa', 'admin'].map((p, i) => `<label class="opcao"><input type="radio" name="papel" value="${p}" ${i ? '' : 'checked'}><span>${PAPEIS[p][0]}<br><small>${PAPEIS[p][1]}</small></span></label>`).join('')}</fieldset>`, 'Criar conta', async f => {
        await criar('usuarios', Object.fromEntries(f));
        avisar('Conta criada.');
        recarregar();
    });
    ligar('senha', id => abrirFormulario('Senha nova', '<p class="leve">Para quem esqueceu. Combine a senha com a pessoa e peça para ela trocar depois.</p><label>Senha nova<input name="senha" type="password" required minlength="8" autocomplete="new-password"></label>', 'Salvar', async f => {
        await alterar(`usuarios/${id}/senha`, Object.fromEntries(f));
        avisar('Senha trocada.');
    }));
    ligar('apagar', id => confirmar('Apagar a conta?', 'A pessoa não entra mais. Os atletas dela continuam no sistema.', 'Apagar conta', async () => {
        await apagar(`usuarios/${id}`);
        recarregar();
    }));
}
