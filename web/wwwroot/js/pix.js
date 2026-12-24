// O "Pix copia e cola" é um texto com um formato definido pelo Banco Central.
// Cada pedaço é: código de 2 números + tamanho de 2 números + conteúdo. No fim vai uma conta (CRC16) que acusa erro de digitação.

const pedaco = (codigo, conteudo) => codigo + String(conteudo.length).padStart(2, '0') + conteudo;
const simples = (texto, maximo) => texto.normalize('NFD').replace(/[^A-Za-z0-9 .-]/g, '').slice(0, maximo).trim();   // o banco não aceita acento

function crc16(texto) {
    let conta = 0xFFFF;
    for (const letra of texto) {
        conta ^= letra.charCodeAt(0) << 8;
        for (let i = 0; i < 8; i++) conta = conta & 0x8000 ? (conta << 1) ^ 0x1021 : conta << 1;
    }
    return (conta & 0xFFFF).toString(16).toUpperCase().padStart(4, '0');
}

export function copiaECola({ chave, recebedor, cidade, valor }) {
    const texto = pedaco('00', '01')
        + pedaco('26', pedaco('00', 'br.gov.bcb.pix') + pedaco('01', chave))
        + pedaco('52', '0000') + pedaco('53', '986')                       // 986 é o código do real
        + (valor ? pedaco('54', valor.toFixed(2)) : '')
        + pedaco('58', 'BR') + pedaco('59', simples(recebedor, 25)) + pedaco('60', simples(cidade, 15))
        + pedaco('62', pedaco('05', '***')) + '6304';
    return texto + crc16(texto);
}
