// Pequenas funções usadas em várias telas.

export const FAIXAS = ['Branca', 'Cinza', 'Amarela', 'Laranja', 'Verde', 'Azul', 'Roxa', 'Marrom', 'Preta'];
export const FAIXAS_INFANTIS = ['Branca', 'Cinza', 'Amarela', 'Laranja', 'Verde'];   // até 15 anos
export const FAIXAS_ADULTAS = ['Branca', 'Azul', 'Roxa', 'Marrom', 'Preta'];         // de 16 em diante

export const sessao = { conta: null, demonstracao: false };   // conta null é visitante

export const $ = seletor => document.querySelector(seletor);
export const $$ = seletor => [...document.querySelectorAll(seletor)];

// Todo texto que veio do banco passa por aqui antes de entrar no HTML.
// Sem isso, um atleta chamado "<script>..." rodaria código na tela dos outros.
export const esc = texto => String(texto ?? '').replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);

// ---------- Quem pode ver o quê ----------
// Aqui só escolhemos os botões que aparecem. Quem protege de verdade é o servidor, que confere de novo.
export const ehAdmin = () => sessao.conta?.papel === 'admin';
export const ehMesa = () => ehAdmin() || sessao.conta?.papel === 'mesa';
export const seAdmin = html => ehAdmin() ? html : '';
export const seMesa = html => ehMesa() ? html : '';

// ---------- Textos ----------
export const faixa = nome => `<span class="faixa ${nome}">${nome}</span>`;
export const plural = (n, um, varios) => `${n} ${n === 1 ? um : varios}`;
export const dataBr = iso => iso ? iso.slice(0, 10).split('-').reverse().join('/') : '';
export const hora = iso => iso ? iso.slice(11, 16) : '';
export const diaDaSemana = iso => new Date(iso.slice(0, 10) + 'T12:00').toLocaleDateString('pt-BR', { weekday: 'long' });
export const periodo = c => !c.inicio ? 'data a definir' : dataBr(c.inicio) + (dataBr(c.fim) !== dataBr(c.inicio) ? ` a ${dataBr(c.fim)}` : '');
export const kg = peso => peso.toLocaleString('pt-BR', { minimumFractionDigits: 1 }) + ' kg';
export const dinheiro = valor => valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
export const limite = c => c.pesoMax ? `até ${kg(c.pesoMax)}` : 'sem limite de peso';
export const semAcento = texto => texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
export const opcoes = (lista, atual) => lista.map(([valor, nome]) => `<option value="${esc(valor)}" ${String(valor) === String(atual ?? '') ? 'selected' : ''}>${esc(nome)}</option>`).join('');

// O andamento, desenhado como uma faixa que vai se enchendo.
export const cinto = (feitas, total, oQue = 'lutas feitas') => `<div class="cinto" role="img" aria-label="${feitas} de ${total} ${oQue}"><i style="width:${total ? feitas / total * 100 : 0}%"></i></div>`;

// Uma barra com quantos atletas há em cada faixa. Recebe qualquer lista que tenha a propriedade "faixa".
export function barraDeFaixas(lista) {
    const partes = FAIXAS.map(f => [f, lista.filter(x => x.faixa === f).length]).filter(([, n]) => n);
    return partes.length ? `<div class="composicao" role="img" aria-label="${partes.map(([f, n]) => `${f}: ${n}`).join(', ')}">${partes.map(([f, n]) => `<span class="${f}" style="flex:${n}">${n}</span>`).join('')}</div>` : '';
}

// Separa uma lista em grupos: agruparPor(lutas, l => l.tatame)
export const agruparPor = (lista, chave) => {
    const grupos = new Map();
    for (const x of lista) grupos.has(chave(x)) ? grupos.get(chave(x)).push(x) : grupos.set(chave(x), [x]);
    return grupos;
};

// Desenha a tela de novo, no mesmo endereço, com os dados novos.
export const recarregar = () => dispatchEvent(new HashChangeEvent('hashchange'));

// Liga uma função em todos os botões que têm data-<nome>. A função recebe o valor e o botão.
// Se der erro, a mensagem do servidor aparece no aviso.
export function ligar(nome, fazer) {
    for (const b of $$(`[data-${nome}]`)) b.onclick = async () => {
        b.disabled = true;
        try { await fazer(b.getAttribute(`data-${nome}`), b); } catch (erro) { avisar(erro.message); }
        b.disabled = false;
    };
}

let relogio;
export function avisar(texto) {
    const a = $('#aviso');
    a.textContent = texto;
    a.classList.add('mostra');
    clearTimeout(relogio);
    relogio = setTimeout(() => a.classList.remove('mostra'), 4000);
}

export async function copiar(texto, aviso) {
    try { await navigator.clipboard.writeText(texto); avisar(aviso); }
    catch { prompt('Copie o texto:', texto); }   // navegador que não deixa copiar sozinho
}

// Abre a janela com um formulário. "salvar" recebe os campos; se der erro, a janela continua aberta com a mensagem.
export function abrirFormulario(titulo, campos, botao, salvar) {
    const janela = $('#janela');
    janela.innerHTML = `<form><h2>${esc(titulo)}</h2>${campos}<p class="falha" role="alert"></p>
        <div class="acoes"><button>${esc(botao)}</button><button type="button" class="claro" data-fechar>Cancelar</button></div></form>`;
    janela.querySelector('[data-fechar]').onclick = () => janela.close();
    janela.querySelector('form').onsubmit = async evento => {
        evento.preventDefault();
        const enviar = janela.querySelector('.acoes button');
        enviar.disabled = true;
        try {
            await salvar(new FormData(evento.target));
            janela.close();
        } catch (erro) {
            janela.querySelector('.falha').textContent = erro.message;
        }
        enviar.disabled = false;
    };
    if (!janela.open) janela.showModal();
}

export function confirmar(titulo, texto, botao, fazer) {
    abrirFormulario(titulo, `<p>${esc(texto)}</p>`, botao, fazer);
}
