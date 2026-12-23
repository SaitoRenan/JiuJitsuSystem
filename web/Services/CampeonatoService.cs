using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;

namespace JiuJitsuSystem.Services;

/// <summary>As regras do campeonato. O Controller só chama; quem decide se pode é esta classe.</summary>
public class CampeonatoService(BancoDeDados banco, CampeonatoRepository campeonatos, AtletaRepository atletas)
{
    public async Task<int> InscreverAsync(int campeonatoId, int[] atletaIds)
    {
        await ExigirInscricoesAbertas(campeonatoId);
        return await campeonatos.InscreverAsync(campeonatoId, atletaIds);
    }

    public async Task CancelarInscricaoAsync(int campeonatoId, int inscricaoId)
    {
        await ExigirInscricoesAbertas(campeonatoId);
        if (!await campeonatos.CancelarInscricaoAsync(campeonatoId, inscricaoId)) throw RegraException.NaoEncontrado("Atleta inscrito");
    }

    public async Task GerarChavesAsync(int campeonatoId, Random? sorteio = null)
    {
        await ExigirInscricoesAbertas(campeonatoId);
        var inscritos = await campeonatos.ListarInscricoesAsync(campeonatoId);

        var lutas = inscritos
            .GroupBy(i => (i.CategoriaId, i.Faixa))
            .SelectMany(grupo => ChaveamentoService.Montar(grupo.ToList(), sorteio ?? Random.Shared))
            .ToList();
        if (lutas.Count == 0) throw new RegraException("Inscreva os atletas antes de gerar as chaves.");

        // Transação: ou grava todas as lutas, ou nenhuma.
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        await campeonatos.GravarLutasAsync(lutas, con, t);
        await t.CommitAsync();
    }

    public async Task ApagarChavesAsync(int campeonatoId)
    {
        var c = await BuscarAsync(campeonatoId);
        if (c.LutasFeitas > 0) throw new RegraException("Já existem resultados. Desfaça os resultados antes de apagar as chaves.");
        await campeonatos.ApagarLutasAsync(campeonatoId);
    }

    public async Task RegistrarResultadoAsync(int lutaId, ResultadoPedido r)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var (luta, proxima) = await AcharAsync(lutaId, con, t);

        if (luta.Atleta1Id is null || luta.Atleta2Id is null) throw new RegraException("Esta luta ainda não tem os dois atletas.");
        if (luta.VencedorId is not null) throw new RegraException("Esta luta já tem resultado. Desfaça antes de mudar.");
        if (r.VencedorId != luta.Atleta1Id && r.VencedorId != luta.Atleta2Id) throw new RegraException("O vencedor precisa ser um dos dois atletas.", 400);
        ConferirPontos(luta, r);

        luta.VencedorId = r.VencedorId;
        luta.Metodo = r.Metodo;
        luta.Pontos1 = r.Pontos1;
        luta.Pontos2 = r.Pontos2;
        await campeonatos.AtualizarLutaAsync(luta, con, t);

        if (proxima is not null)
        {
            ChaveamentoService.ColocarNaProxima(luta, proxima, r.VencedorId);
            await campeonatos.AtualizarLutaAsync(proxima, con, t);
        }
        await t.CommitAsync();
    }

    public async Task DesfazerResultadoAsync(int lutaId)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var (luta, proxima) = await AcharAsync(lutaId, con, t);

        if (luta.VencedorId is null || luta.Metodo == "BYE") throw new RegraException("Esta luta não tem resultado para desfazer.");
        if (proxima?.VencedorId is not null) throw new RegraException("O vencedor já lutou de novo. Desfaça primeiro a luta seguinte.");

        luta.VencedorId = null;
        luta.Metodo = null;
        luta.Pontos1 = luta.Pontos2 = null;
        await campeonatos.AtualizarLutaAsync(luta, con, t);

        if (proxima is not null)
        {
            ChaveamentoService.ColocarNaProxima(luta, proxima, null);
            await campeonatos.AtualizarLutaAsync(proxima, con, t);
        }
        await t.CommitAsync();
    }

    public async Task<Campeonato> BuscarAsync(int id) => await campeonatos.BuscarAsync(id) ?? throw RegraException.NaoEncontrado("Campeonato");

    /// <summary>Um campeonato já começado, para o site não abrir vazio.</summary>
    public async Task CriarExemploAsync()
    {
        var sorteio = new Random(7);
        var id = await campeonatos.CriarAsync(new CampeonatoPedido("Copa de Exemplo", "Ji-Paraná", new DateOnly(2026, 12, 12)));
        await campeonatos.InscreverAsync(id, (await atletas.ListarAsync(null, null, null)).Select(a => a.Id).ToArray());
        await GerarChavesAsync(id, sorteio);

        // Decide as lutas fase por fase, mas deixa algumas finais em aberto.
        for (var fase = 8; fase >= 1; fase /= 2)
            foreach (var luta in (await campeonatos.ListarLutasAsync(id)).Where(l => l.Fase == fase && l.Atleta1Id != null && l.Atleta2Id != null && l.VencedorId == null))
            {
                if (fase == 1 && luta.Id % 3 == 0) continue;
                var primeiro = sorteio.Next(2) == 0;
                var porPontos = sorteio.Next(2) == 0;
                int maior = sorteio.Next(2, 9), menor = sorteio.Next(0, 2);
                await RegistrarResultadoAsync(luta.Id, new ResultadoPedido((primeiro ? luta.Atleta1Id : luta.Atleta2Id)!.Value,
                    porPontos ? "Pontos" : "Finalização", porPontos ? primeiro ? maior : menor : null, porPontos ? primeiro ? menor : maior : null));
            }
    }

    private async Task ExigirInscricoesAbertas(int campeonatoId)
    {
        if ((await BuscarAsync(campeonatoId)).TemChaves) throw new RegraException("As chaves já foram geradas. Apague as chaves para mudar as inscrições.");
    }

    private async Task<(Luta Luta, Luta? Proxima)> AcharAsync(int lutaId, System.Data.IDbConnection con, System.Data.IDbTransaction t)
    {
        var chave = await campeonatos.TravarChaveAsync(lutaId, con, t);
        var luta = chave.FirstOrDefault(l => l.Id == lutaId) ?? throw RegraException.NaoEncontrado("Luta");
        return (luta, ChaveamentoService.Proxima(luta, chave));
    }

    private static void ConferirPontos(Luta luta, ResultadoPedido r)
    {
        int p1 = r.Pontos1 ?? 0, p2 = r.Pontos2 ?? 0;
        var venceuOPrimeiro = r.VencedorId == luta.Atleta1Id;
        if (r.Metodo == "Pontos" && (venceuOPrimeiro ? p1 <= p2 : p2 <= p1)) throw new RegraException("Por pontos, o vencedor precisa ter mais pontos.", 400);
        if (r.Metodo is "Vantagens" or "Decisão" && p1 != p2) throw new RegraException($"Por {r.Metodo.ToLower()}, os pontos precisam estar empatados.", 400);
    }
}
