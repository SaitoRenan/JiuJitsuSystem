using System.Numerics;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Services;

/// <summary>
/// Monta a chave de um grupo (mesma categoria e mesma faixa).
/// Só faz conta: não usa banco nem tela, por isso é fácil de testar.
/// </summary>
public static class ChaveamentoService
{
    public static List<Luta> Montar(IReadOnlyCollection<Inscricao> grupo, Random sorteio)
    {
        if (grupo.Count == 0) return [];

        // A chave sempre tem 2, 4, 8, 16... lugares. O que sobra vira BYE.
        var lugares = 2;
        while (lugares < grupo.Count) lugares *= 2;

        var ordem = Sortear(grupo, sorteio);
        var chave = new Inscricao?[lugares];
        for (var i = 0; i < ordem.Count; i++) chave[LugarNaChave(i, lugares)] = ordem[i];

        // Cria todas as lutas, da primeira fase até a final. As próximas fases começam vazias.
        var lutas = new List<Luta>();
        for (var fase = lugares / 2; fase >= 1; fase /= 2)
            for (var posicao = 0; posicao < fase; posicao++)
                lutas.Add(new Luta
                {
                    CampeonatoId = ordem[0].CampeonatoId, CategoriaId = ordem[0].CategoriaId, Faixa = ordem[0].Faixa,
                    Fase = fase, Posicao = posicao
                });

        foreach (var luta in lutas.Where(l => l.Fase == lugares / 2).ToList())
        {
            luta.Atleta1Id = chave[luta.Posicao * 2]?.AtletaId;
            luta.Atleta2Id = chave[luta.Posicao * 2 + 1]?.AtletaId;
            if (luta.Atleta2Id is not null) continue;

            // BYE: não tem adversário, avança sem lutar.
            luta.VencedorId = luta.Atleta1Id;
            luta.Metodo = "BYE";
            if (Proxima(luta, lutas) is { } proxima) ColocarNaProxima(luta, proxima, luta.VencedorId);
        }
        return lutas;
    }

    /// <summary>A luta para onde vai o vencedor, ou null se esta já é a final.</summary>
    public static Luta? Proxima(Luta luta, IEnumerable<Luta> lutas) =>
        lutas.FirstOrDefault(l => l.CategoriaId == luta.CategoriaId && l.Faixa == luta.Faixa && l.Fase * 2 == luta.Fase && l.Posicao == luta.Posicao / 2);

    /// <summary>Quem vem de uma posição par entra em cima; de posição ímpar, embaixo.</summary>
    public static void ColocarNaProxima(Luta luta, Luta proxima, int? atletaId)
    {
        if (luta.Posicao % 2 == 0) proxima.Atleta1Id = atletaId;
        else proxima.Atleta2Id = atletaId;
    }

    // Sorteia a ordem, mas deixa os atletas da mesma academia um do lado do outro na fila.
    // Isso parece errado, mas é o que faz LugarNaChave mandar cada um para um lado da chave.
    private static List<Inscricao> Sortear(IReadOnlyCollection<Inscricao> grupo, Random sorteio) => grupo
        .GroupBy(i => i.AcademiaId)
        .Select(academia => (Atletas: academia.OrderBy(_ => sorteio.Next()).ToList(), Desempate: sorteio.Next()))
        .OrderByDescending(a => a.Atletas.Count).ThenBy(a => a.Desempate)
        .SelectMany(a => a.Atletas)
        .ToList();

    /// <summary>
    /// Lugar do i-ésimo da fila. Lê os bits do número de trás para frente:
    /// com 8 lugares, a fila 0,1,2,3,4,5,6,7 vai para 0,4,2,6,1,5,3,7.
    /// Vizinhos na fila caem em metades diferentes, e nenhuma luta fica com dois BYEs.
    /// </summary>
    public static int LugarNaChave(int i, int lugares)
    {
        var lugar = 0;
        for (var bit = 0; bit < BitOperations.Log2((uint)lugares); bit++)
        {
            lugar = lugar * 2 + i % 2;
            i /= 2;
        }
        return lugar;
    }
}
