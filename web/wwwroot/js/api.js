// Conversa com o servidor. Todas as telas usam estas quatro funções.

async function pedir(metodo, caminho, corpo) {
    const resposta = await fetch('/api/' + caminho, {
        method: metodo,
        headers: corpo ? { 'Content-Type': 'application/json' } : {},
        body: corpo ? JSON.stringify(corpo) : undefined
    }).catch(() => { throw new Error('Sem resposta do servidor. Confira a internet.'); });

    if (resposta.status === 204) return null;              // deu certo e não há nada para ler
    const dados = await resposta.json().catch(() => ({}));
    if (!resposta.ok) throw new Error(dados.erro ?? 'Não deu certo. Tente de novo.');
    return dados;
}

export const ler = caminho => pedir('GET', caminho);
export const criar = (caminho, corpo) => pedir('POST', caminho, corpo);
export const alterar = (caminho, corpo) => pedir('PUT', caminho, corpo);
export const apagar = caminho => pedir('DELETE', caminho);
