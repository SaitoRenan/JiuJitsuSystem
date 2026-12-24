using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;

namespace JiuJitsuSystem.Services;

/// <summary>Do sorteio das chaves até o resultado da final.</summary>
public class LutaService(BancoDeDados banco, CampeonatoRepository campeonatos, CategoriaRepository categorias, InscricaoRepository inscricoes, LutaRepository lutas, Relogio relogio)
{
    public async Task GerarChavesAsync(int campeonatoId, Random? sorteio = null)
    {
        var c = await campeonatos.BuscarAsync(campeonatoId) ?? throw RegraException.NaoEncontrado("Campeonato");
        if (!c.Publicado) throw new RegraException("Publique o campeonato antes de gerar as chaves.");

        // Transação: ou grava todas as lutas, ou nenhuma. A trava segura novas inscrições durante o sorteio.
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        await CampeonatoRepository.TravarAsync(campeonatoId, con, t);
        if ((await campeonatos.BuscarAsync(campeonatoId))!.TemChaves) throw new RegraException("As chaves já foram geradas.");

        // Só entra quem está confirmado e não passou do peso.
        var chaves = (await inscricoes.DoCampeonatoAsync(campeonatoId))
            .Where(i => i.Pagamento == "Confirmado" && !i.Desclassificado)
            .GroupBy(i => i.CategoriaId)
            .SelectMany(grupo => ChaveamentoService.Montar(grupo.ToList(), sorteio ?? Random.Shared))
            .ToList();
        if (chaves.Count == 0) throw new RegraException("Ainda não tem nenhuma inscrição confirmada.");

        CronogramaService.Montar(chaves, await categorias.ListarAsync(campeonatoId), c.Dias);
        await lutas.GravarAsync(chaves, con, t);
        await t.CommitAsync();
    }

    public async Task ApagarChavesAsync(int campeonatoId)
    {
        await ExigirSemResultado(campeonatoId, "Já existem resultados. Desfaça os resultados antes de apagar as chaves.");
        await lutas.ApagarDoCampeonatoAsync(campeonatoId);
    }

    public async Task RefazerCronogramaAsync(int campeonatoId)
    {
        var c = await ExigirSemResultado(campeonatoId, "As lutas já começaram. Para mudar uma luta de lugar, use o botão de trocar o tatame.");
        var todas = await lutas.DoCampeonatoAsync(campeonatoId);
        CronogramaService.Montar(todas, await categorias.ListarAsync(campeonatoId), c.Dias);
        await lutas.SalvarCronogramaAsync(todas);
    }

    public async Task MudarTatameAsync(int lutaId, int tatame)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var (luta, _) = await AcharAsync(lutaId, con, t);
        await t.CommitAsync();
        var c = (await campeonatos.BuscarAsync(luta.CampeonatoId))!;
        if (luta.VencedorId is not null) throw new RegraException("Esta luta já terminou.");
        if (tatame > (c.Dias.FirstOrDefault(d => d.Id == luta.DiaId)?.Tatames ?? 0)) throw new RegraException("Esse dia não tem esse tatame.", 400);
        await lutas.MudarTatameAsync(luta, tatame);
    }

    // ---------- Mesa ----------

    public Task ComecarAsync(int lutaId) => MudarAsync(lutaId, l => l.Comecou ??= relogio.Agora);

    /// <summary>O placar vai sendo salvo durante a luta, e o público acompanha pelo site.</summary>
    public Task SalvarPlacarAsync(int lutaId, Placar p) => MudarAsync(lutaId, l => { l.Comecou ??= relogio.Agora; Copiar(p, l); });

    private async Task MudarAsync(int lutaId, Action<Luta> mudanca)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var (luta, _) = await AcharAsync(lutaId, con, t);
        ExigirLutaAberta(luta);
        mudanca(luta);
        await lutas.AtualizarAsync(luta, con, t);
        await t.CommitAsync();
    }

    public async Task RegistrarResultadoAsync(int lutaId, ResultadoPedido r)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var (luta, proxima) = await AcharAsync(lutaId, con, t);

        ExigirLutaAberta(luta);
        if (r.VencedorId != luta.Atleta1Id && r.VencedorId != luta.Atleta2Id) throw new RegraException("O vencedor precisa ser um dos dois atletas.", 400);
        var fora = await lutas.ForaAsync(luta.CategoriaId, con, t);
        var perdedor = r.VencedorId == luta.Atleta1Id ? luta.Atleta2Id : luta.Atleta1Id;
        if (fora.Contains(r.VencedorId) && !fora.Contains(perdedor!.Value)) throw new RegraException("Esse atleta foi desclassificado na pesagem. A vitória é do outro, por WO.");

        if (r.Placar is { } p) Copiar(p, luta);
        ConferirPlacar(luta, r);
        luta.VencedorId = r.VencedorId;
        luta.Metodo = r.Metodo;
        await lutas.AtualizarAsync(luta, con, t);

        if (proxima is not null)
        {
            ChaveamentoService.ColocarNaProxima(luta, proxima, r.VencedorId);
            await lutas.AtualizarAsync(proxima, con, t);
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
        if (proxima?.Comecou is not null) throw new RegraException("A luta seguinte já começou.");

        luta.VencedorId = null;
        luta.Metodo = null;
        luta.Comecou = null;
        Copiar(new Placar(0, 0, 0, 0, 0, 0), luta);
        await lutas.AtualizarAsync(luta, con, t);

        if (proxima is not null)
        {
            ChaveamentoService.ColocarNaProxima(luta, proxima, null);
            await lutas.AtualizarAsync(proxima, con, t);
        }
        await t.CommitAsync();
    }

    // ---------- Conferências ----------

    private async Task<Campeonato> ExigirSemResultado(int campeonatoId, string aviso)
    {
        var c = await campeonatos.BuscarAsync(campeonatoId) ?? throw RegraException.NaoEncontrado("Campeonato");
        return c.LutasFeitas == 0 ? c : throw new RegraException(aviso);
    }

    private async Task<(Luta Luta, Luta? Proxima)> AcharAsync(int lutaId, System.Data.IDbConnection con, System.Data.IDbTransaction t)
    {
        var chave = await lutas.TravarChaveAsync(lutaId, con, t);
        var luta = chave.FirstOrDefault(l => l.Id == lutaId) ?? throw RegraException.NaoEncontrado("Luta");
        return (luta, ChaveamentoService.Proxima(luta, chave));
    }

    private static void ExigirLutaAberta(Luta luta)
    {
        if (luta.Atleta1Id is null || luta.Atleta2Id is null) throw new RegraException("Esta luta ainda não tem os dois atletas.");
        if (luta.VencedorId is not null) throw new RegraException("Esta luta já tem resultado. Desfaça antes de mudar.");
    }

    private static void Copiar(Placar p, Luta l)
    {
        (l.Pontos1, l.Pontos2) = (p.Pontos1, p.Pontos2);
        (l.Vantagens1, l.Vantagens2) = (p.Vantagens1, p.Vantagens2);
        (l.Punicoes1, l.Punicoes2) = (p.Punicoes1, p.Punicoes2);
    }

    /// <summary>A ordem do desempate: pontos, depois vantagens, depois menos punições, e só então o árbitro decide.</summary>
    private static void ConferirPlacar(Luta l, ResultadoPedido r)
    {
        var lado = r.VencedorId == l.Atleta1Id ? 1 : -1; // positivo é a favor do vencedor
        int pontos = (l.Pontos1 - l.Pontos2) * lado, vantagens = (l.Vantagens1 - l.Vantagens2) * lado, punicoes = (l.Punicoes2 - l.Punicoes1) * lado;
        var certo = r.Metodo switch
        {
            "Pontos" => pontos > 0,
            "Vantagens" => pontos == 0 && vantagens > 0,
            "Punições" => pontos == 0 && vantagens == 0 && punicoes > 0,
            "Decisão" => pontos == 0 && vantagens == 0 && punicoes == 0,
            _ => true // finalização, desclassificação e WO valem com qualquer placar
        };
        if (!certo) throw new RegraException(r.Metodo switch
        {
            "Pontos" => "Por pontos, o vencedor precisa ter mais pontos.",
            "Vantagens" => "Por vantagens, os pontos empatam e o vencedor tem mais vantagens.",
            "Punições" => "Por punições, pontos e vantagens empatam e o vencedor tem menos punições.",
            _ => "Por decisão, o placar inteiro precisa estar empatado."
        }, 400);
    }
}
