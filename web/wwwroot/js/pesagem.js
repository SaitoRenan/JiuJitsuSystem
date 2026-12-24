// A balança: procura o nome, digita o peso, e a tela responde na hora se passou.
import { ler, alterar } from './api.js';
import { $, $$, esc, faixa, kg, limite, agruparPor, semAcento, avisar } from './util.js';

let texto = '', soFaltam = false;

export async function telaPesagem(id) {
    const [c, lista] = await Promise.all([ler(`campeonatos/${id}`), ler(`campeonatos/${id}/inscricoes`)]);
    // Um cartão por atleta. Quem luta também o absoluto pesa uma vez só.
    const atletas = [...agruparPor(lista.filter(i => i.pagamento === 'Confirmado'), i => i.atletaId).values()].map(g => g.find(i => !i.absoluto) ?? g[0]);

    $('#tela').innerHTML = `
        <a class="voltar" href="#campeonato/${id}">${esc(c.nome)}</a>
        <div class="cabeca"><h1>Pesagem</h1><p id="conta-pesagem"></p></div>
        <div class="filtros duas"><label>Procurar<input type="search" id="quem" value="${esc(texto)}" placeholder="Nome ou academia" autofocus></label>
            <label class="opcao"><input type="checkbox" id="faltam" ${soFaltam ? 'checked' : ''}>Só quem ainda não pesou</label></div>
        <div id="balanca" class="linhas"></div>`;

    const resultado = i => i.pesagem == null ? '' : i.desclassificado ? `<span class="selo ruim">Passou ${kg(Math.round((i.pesagem - i.pesoMax) * 100) / 100)}</span>` : '<span class="selo bom">No peso</span>';
    const contar = () => { $('#conta-pesagem').textContent = `${atletas.filter(i => i.pesagem != null).length} de ${atletas.length} já pesaram`; };

    const mostrar = () => {
        const busca = semAcento(texto.trim());
        const vistos = atletas.filter(i => (!soFaltam || i.pesagem == null) && semAcento(`${i.atleta} ${i.academia}`).includes(busca));
        $('#balanca').innerHTML = vistos.map(i => `<form class="linha pesar" data-id="${i.id}">
            <div><b>${esc(i.atleta)}</b> ${faixa(i.faixa)}<br><span class="leve">${esc(i.categoria)}, <b>${limite(i)}</b>. ${esc(i.academia)}</span></div>
            <span class="resposta">${resultado(i)}</span>
            <div class="acoes"><input name="peso" type="number" step="0.01" min="10" max="300" inputmode="decimal" aria-label="Peso de ${esc(i.atleta)}" value="${i.pesagem ?? ''}" placeholder="kg"><button class="claro">Salvar</button></div></form>`).join('') || '<p>Ninguém aqui.</p>';
        for (const f of $$('.pesar')) f.onsubmit = async e => {
            e.preventDefault();
            const i = atletas.find(x => x.id == f.dataset.id), peso = f.peso.value === '' ? null : Number(f.peso.value);
            try {
                await alterar(`inscricoes/${i.id}/pesagem`, { peso });
                i.pesagem = peso;
                i.desclassificado = peso != null && i.pesoMax != null && peso > i.pesoMax;
                f.querySelector('.resposta').innerHTML = resultado(i);
                contar();
            } catch (erro) { avisar(erro.message); }
        };
        contar();
    };
    $('#quem').oninput = e => { texto = e.target.value; mostrar(); };
    $('#faltam').onchange = e => { soFaltam = e.target.checked; mostrar(); };
    mostrar();
}
