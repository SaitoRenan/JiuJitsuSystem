// Pequenas funções usadas em várias telas.

export const FAIXAS = ['Branca', 'Azul', 'Roxa', 'Marrom', 'Preta'];
export const conta = { usuario: null };   // quem entrou; null é visitante

export const $ = seletor => document.querySelector(seletor);

// Todo texto que veio do banco passa por aqui antes de entrar no HTML.
// Sem isso, um atleta chamado "<script>..." rodaria código na tela dos outros.
export const esc = texto => String(texto ?? '').replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);

export const faixa = nome => `<span class="faixa ${nome}">${nome}</span>`;
export const plural = (n, um, varios) => `${n} ${n === 1 ? um : varios}`;
export const dataBr = iso => iso.split('-').reverse().join('/');
export const kg = peso => peso.toLocaleString('pt-BR', { minimumFractionDigits: 1 }) + ' kg';
export const opcoes = (lista, atual) => lista.map(([valor, nome]) => `<option value="${esc(valor)}" ${String(valor) === String(atual ?? '') ? 'selected' : ''}>${esc(nome)}</option>`).join('');

// O andamento de um campeonato, desenhado como uma faixa que vai se enchendo.
export const cinto = (feitas, total) => `<div class="cinto" role="img" aria-label="${feitas} de ${total} lutas feitas"><i style="width:${total ? feitas / total * 100 : 0}%"></i></div>`;

// Uma barra com quantos atletas há em cada faixa. Recebe qualquer lista que tenha a propriedade "faixa".
export function barraDeFaixas(lista) {
    const partes = FAIXAS.map(f => [f, lista.filter(x => x.faixa === f).length]).filter(([, n]) => n);
    return partes.length ? `<div class="composicao" role="img" aria-label="${partes.map(([f, n]) => `${f}: ${n}`).join(', ')}">${partes.map(([f, n]) => `<span class="${f}" style="flex:${n}">${n}</span>`).join('')}</div>` : '';
}

// Desenha a tela de novo, no mesmo endereço, com os dados novos.
export const recarregar = () => dispatchEvent(new HashChangeEvent('hashchange'));

// Só quem entrou vê os botões que mudam alguma coisa. O servidor confere de novo.
export const seEntrou = html => conta.usuario ? html : '';

let relogio;
export function avisar(texto) {
    const a = $('#aviso');
    a.textContent = texto;
    a.classList.add('mostra');
    clearTimeout(relogio);
    relogio = setTimeout(() => a.classList.remove('mostra'), 3500);
}

// Abre a janela com um formulário. "salvar" recebe os campos; se der erro, a janela continua aberta com a mensagem.
export function abrirFormulario(titulo, campos, botao, salvar) {
    const janela = $('#janela');
    janela.innerHTML = `<form><h2>${esc(titulo)}</h2>${campos}<p class="falha" role="alert"></p>
        <div class="acoes"><button>${esc(botao)}</button><button type="button" class="claro" data-fechar>Cancelar</button></div></form>`;
    janela.querySelector('[data-fechar]').onclick = () => janela.close();
    janela.querySelector('form').onsubmit = async evento => {
        evento.preventDefault();
        const enviar = janela.querySelector('button');
        enviar.disabled = true;
        try {
            await salvar(new FormData(evento.target));
            janela.close();
        } catch (erro) {
            janela.querySelector('.falha').textContent = erro.message;
        }
        enviar.disabled = false;
    };
    janela.showModal();
}

export function confirmar(titulo, texto, botao, fazer) {
    abrirFormulario(titulo, `<p>${esc(texto)}</p>`, botao, fazer);
}
