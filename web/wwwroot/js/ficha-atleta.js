// O formulário de atleta. É o mesmo para quem se cadastra e para o administrador.
import { ler, criar, alterar } from './api.js';
import { $, $$, esc, faixa, opcoes, FAIXAS_INFANTIS, FAIXAS_ADULTAS, sessao, avisar, abrirFormulario } from './util.js';

export async function editarAtleta(a, depois) {
    const academias = await ler('academias');
    abrirFormulario(a ? 'Editar atleta' : 'Novo atleta', `
        <label>Nome completo<input name="nome" required maxlength="80" value="${esc(a?.nome ?? (sessao.conta.papel === 'atleta' && depois.sugerirNome ? sessao.conta.nome : ''))}"></label>
        <fieldset class="opcoes fichas"><legend>Categoria</legend>${['Masculino', 'Feminino'].map(s => `<label><input type="radio" name="sexo" value="${s}" required ${a?.sexo === s ? 'checked' : ''}><span>${s}</span></label>`).join('')}</fieldset>
        <div class="dupla"><label>Nascimento<input name="nascimento" type="date" required value="${a?.nascimento ?? ''}"></label>
        <label>Peso (kg)<input name="peso" type="number" step="0.01" min="10" max="300" inputmode="decimal" required value="${a?.peso ?? ''}"><small>Vestindo o kimono.</small></label></div>
        <fieldset class="opcoes escolha-faixa"><legend>Faixa</legend><div id="faixas"></div></fieldset>
        <label>Academia<select name="academiaId" required>${opcoes([['', 'Escolha'], ...academias.map(x => [x.id, x.nome]), ['nova', 'A minha não está na lista']], a?.academiaId)}</select></label>
        <div class="dupla" id="academia-nova" hidden><label>Nome da academia<input name="academiaNome" maxlength="80"></label><label>Professor<input name="academiaProfessor" maxlength="80"></label></div>
        <label>WhatsApp<input name="telefone" type="tel" maxlength="30" autocomplete="tel" value="${esc(a?.telefone)}"></label>
        <label id="menor" hidden>Nome do responsável<input name="responsavel" maxlength="80" value="${esc(a?.responsavel)}"><small>Obrigatório para menor de 18 anos.</small></label>`, 'Salvar atleta', async f => {
        const dados = { ...Object.fromEntries(f), peso: Number(f.get('peso')) };
        if (dados.academiaId === 'nova') dados.academiaId = (await criar('academias', { nome: dados.academiaNome, professor: dados.academiaProfessor })).id;
        dados.academiaId = Number(dados.academiaId);
        if (a) await alterar(`atletas/${a.id}`, dados);
        else await criar('atletas', dados);
        avisar('Atleta salvo.');
        await depois();
    });

    // A idade muda as faixas que existem e pede o nome do responsável.
    const nascimento = $('#janela [name=nascimento]'), academia = $('#janela [name=academiaId]');
    const ajustar = () => {
        const idade = nascimento.value ? new Date().getFullYear() - Number(nascimento.value.slice(0, 4)) : 18;
        const marcada = $('#janela [name=faixa]:checked')?.value ?? a?.faixa ?? 'Branca';
        $('#faixas').innerHTML = (idade < 16 ? FAIXAS_INFANTIS : FAIXAS_ADULTAS).map(x => `<label class="opcao"><input type="radio" name="faixa" value="${x}" required ${x === marcada ? 'checked' : ''}>${faixa(x)}</label>`).join('');
        $('#menor').hidden = idade >= 18;
        $('#menor input').required = idade < 18;
    };
    nascimento.onchange = ajustar;
    academia.onchange = () => {
        $('#academia-nova').hidden = academia.value !== 'nova';
        for (const campo of $$('#academia-nova input')) campo.required = academia.value === 'nova';
    };
    ajustar();
}
