// Começo de tudo: descobre quem entrou e mostra a tela do endereço (a parte depois do #).
import { ler } from './api.js';
import { $, esc, sessao, ehAdmin, ehMesa } from './util.js';
import { mostrarConta, telaMinha } from './conta.js';
import { telaCampeonatos } from './campeonatos.js';
import { telaCampeonato } from './campeonato.js';
import { telaInscrever } from './inscrever.js';
import { telaAtletas } from './atletas.js';
import { telaAtleta } from './atleta.js';
import { telaAcademias } from './academias.js';
import { telaOrganizar } from './organizar.js';
import { telaMesa } from './mesa.js';
import { telaPesagem } from './pesagem.js';
import { telaContas } from './contas.js';

// Cada tela tem a função que desenha, o item do menu que fica marcado e quem pode abrir.
const telas = {
    campeonatos: { abrir: telaCampeonatos },
    campeonato: { abrir: telaCampeonato, menu: 'campeonatos' },
    inscrever: { abrir: telaInscrever, menu: 'campeonatos' },
    atletas: { abrir: telaAtletas },
    atleta: { abrir: telaAtleta, menu: 'atletas' },
    academias: { abrir: telaAcademias },
    minha: { abrir: telaMinha, pode: () => sessao.conta },
    organizar: { abrir: telaOrganizar, pode: ehAdmin },
    mesa: { abrir: telaMesa, pode: ehMesa },
    pesagem: { abrir: telaPesagem, menu: 'mesa', pode: ehMesa },
    contas: { abrir: telaContas, pode: ehAdmin }
};

function mostrarMenu(atual) {
    const itens = [['campeonatos', 'Campeonatos'], ['atletas', 'Atletas'], ['academias', 'Academias']];
    if (sessao.conta?.papel === 'atleta') itens.unshift(['minha', 'Minhas lutas']);
    if (ehAdmin()) itens.push(['organizar', 'Organizar']);
    if (ehMesa()) itens.push(['mesa', 'Mesa']);
    if (ehAdmin()) itens.push(['contas', 'Contas']);
    $('#menu').innerHTML = itens.map(([endereco, nome]) => `<a href="#${endereco}" ${endereco === atual ? 'aria-current="page"' : ''}>${nome}</a>`).join('');
    const marcado = $('#menu [aria-current]');   // no celular o menu corre para o lado: deixa o item atual à vista
    if (marcado) $('#menu').scrollLeft = marcado.offsetLeft - 60;
}

let telaAnterior;
async function mostrarTela() {
    const [nome, ...partes] = decodeURIComponent(location.hash.slice(1)).split('/');
    const endereco = telas[nome] ? nome : 'campeonatos', tela = telas[endereco];
    mostrarMenu(tela.menu ?? endereco);

    // Trocou de tela: começa do topo. Só recarregou os dados: fica onde estava.
    const lugar = [endereco, ...partes.slice(0, 2)].join('/');
    if (telaAnterior && telaAnterior !== lugar) scrollTo(0, 0);
    telaAnterior = lugar;

    try {
        if (tela.pode && !tela.pode()) throw new Error('Entre com a conta certa para abrir esta tela.');
        await tela.abrir(...partes);
    } catch (erro) {
        $('#tela').innerHTML = `<div class="vazio"><p>${esc(erro.message)}</p><a class="botao" href="#campeonatos">Ver campeonatos</a></div>`;
    }
}

addEventListener('hashchange', mostrarTela);
const eu = await ler('eu').catch(() => ({}));
sessao.conta = eu.conta ?? null;
sessao.demonstracao = eu.demonstracao ?? false;
mostrarConta();
mostrarTela();
