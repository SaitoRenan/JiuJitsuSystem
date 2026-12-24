// Começo de tudo: descobre quem entrou e mostra a tela do endereço (a parte depois do #).
import { ler, criar } from './api.js';
import { $, esc, conta, avisar, abrirFormulario } from './util.js';
import { telaCampeonatos } from './campeonatos.js';
import { telaCampeonato } from './campeonato.js';
import { telaAtletas } from './atletas.js';
import { telaAtleta } from './atleta.js';
import { telaAcademias } from './academias.js';

const telas = { campeonatos: telaCampeonatos, campeonato: telaCampeonato, atletas: telaAtletas, atleta: telaAtleta, academias: telaAcademias };

// Na demonstração da internet qualquer pessoa pode entrar com esta conta e testar tudo.
// O banco de lá volta aos dados de exemplo sozinho. Em um site de verdade, esta conta não existe.
const DEMO = location.hostname === 'jiujitsu-system.onrender.com' ? { usuario: 'visitante', senha: 'visitante' } : null;

let telaAnterior;
async function mostrarTela() {
    const [nome, ...partes] = decodeURIComponent(location.hash.slice(1)).split('/');
    const tela = telas[nome] ? nome : 'campeonatos';
    const menu = { campeonato: 'campeonatos', atleta: 'atletas' }[tela] ?? tela;
    for (const a of document.querySelectorAll('.topo nav a')) a.hash === '#' + menu ? a.setAttribute('aria-current', 'page') : a.removeAttribute('aria-current');

    // Trocou de tela: começa do topo. Só recarregou os dados: fica onde estava.
    const endereco = `${tela}/${partes[0] ?? ''}/${partes[1] ?? ''}`;
    if (telaAnterior && telaAnterior !== endereco) scrollTo(0, 0);
    telaAnterior = endereco;

    try {
        await telas[tela](...partes);
    } catch (erro) {
        $('#tela').innerHTML = `<div class="vazio"><p>${esc(erro.message)}</p><a class="botao" href="#campeonatos">Ver campeonatos</a></div>`;
    }
}

function mostrarConta() {
    $('#conta').innerHTML = conta.usuario ? `<span>${esc(conta.usuario)}</span><button class="mini">Sair</button>` : `<button class="mini">${DEMO ? 'Testar como administrador' : 'Entrar'}</button>`;
    $('#conta button').onclick = conta.usuario ? sair : DEMO ? () => entrarCom(DEMO).catch(erro => avisar(erro.message)) : entrar;
}

async function entrarCom(dados) {
    conta.usuario = (await criar('entrar', dados)).usuario;
    mostrarConta();
    mostrarTela();
    avisar('Pronto. Agora você pode cadastrar e lançar resultados.');
}

const entrar = () => abrirFormulario('Entrar', `
    <label>Usuário<input name="usuario" required autocomplete="username" autocapitalize="none"></label>
    <label>Senha<input name="senha" type="password" required autocomplete="current-password"></label>`, 'Entrar', f => entrarCom(Object.fromEntries(f)));

async function sair() {
    try { await criar('sair'); } catch (erro) { return avisar(erro.message); }
    conta.usuario = null;
    mostrarConta();
    mostrarTela();
}

addEventListener('hashchange', mostrarTela);
conta.usuario = (await ler('eu').catch(() => ({}))).usuario ?? null;
mostrarConta();
mostrarTela();
