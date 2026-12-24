using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;

namespace JiuJitsuSystem.Services;

/// <summary>Quem está usando o site agora.</summary>
public record QuemPede(int Id, bool Admin);

/// <summary>Do pedido de inscrição até a balança.</summary>
public class InscricaoService(BancoDeDados banco, CampeonatoRepository campeonatos, CategoriaRepository categorias, InscricaoRepository inscricoes, AtletaRepository atletas, Relogio relogio)
{
    /// <summary>As categorias em que o atleta cabe, da mais certa para o peso dele até as mais pesadas.</summary>
    public async Task<List<Categoria>> OpcoesAsync(int campeonatoId, int atletaId, QuemPede quem)
    {
        var (c, a) = (await BuscarAsync(campeonatoId), await BuscarAtletaAsync(atletaId, quem));
        return (await categorias.ListarAsync(campeonatoId)).Where(g => g.Aceita(a, a.IdadeEm(AnoDe(c)))).OrderBy(g => g.Absoluto).ThenBy(g => g.PesoMax ?? 999).ToList();
    }

    public async Task InscreverAsync(int campeonatoId, InscricaoPedido p, QuemPede quem)
    {
        var c = await BuscarAsync(campeonatoId);
        var a = await BuscarAtletaAsync(p.AtletaId, quem);
        ExigirPrazo(c, quem);
        if (a.IdadeEm(relogio.Hoje.Year) < 18 && a.Responsavel == "") throw new RegraException("Atleta menor de idade precisa do nome do responsável no cadastro.", 400);

        var opcoes = await OpcoesAsync(campeonatoId, p.AtletaId, quem);
        var escolhidas = p.CategoriaIds.Distinct().Select(id => opcoes.FirstOrDefault(o => o.Id == id)
            ?? throw new RegraException("Essa categoria não combina com a idade, a faixa ou o peso do atleta.", 400)).ToList();

        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        await CampeonatoRepository.TravarAsync(campeonatoId, con, t); // dois cliques ao mesmo tempo viram uma fila
        ExigirPrazo(await BuscarAsync(campeonatoId), quem);           // as chaves podem ter saído enquanto esperava
        var todas = (await InscricaoRepository.DoAtletaAsync(campeonatoId, a.Id, con, t)).Select(i => i.Absoluto).Concat(escolhidas.Select(e => e.Absoluto)).ToList();
        if (todas.Count(absoluto => !absoluto) > 1) throw new RegraException($"{a.Nome} já está em uma categoria de peso neste campeonato.");
        if (todas.Count(absoluto => absoluto) > 1) throw new RegraException($"{a.Nome} já está no absoluto.");
        if (todas.All(absoluto => absoluto)) throw new RegraException("Para lutar o absoluto, o atleta também precisa estar em uma categoria de peso.", 400);

        var pagamento = c.Valor == 0 || quem.Admin ? "Confirmado" : "Pendente";
        foreach (var categoria in escolhidas) await InscricaoRepository.CriarAsync(categoria.Id, a, pagamento, con, t);
        await t.CommitAsync();
    }

    /// <summary>A checagem: até o fim do prazo o atleta corrige sozinho. Depois, só a organização, até as chaves saírem.</summary>
    public async Task MudarCategoriaAsync(int id, int categoriaId, QuemPede quem)
    {
        var i = await BuscarInscricaoAsync(id, quem);
        ExigirPrazo(await BuscarAsync(i.CampeonatoId), quem);

        var todas = await categorias.ListarAsync(i.CampeonatoId);
        var nova = todas.FirstOrDefault(g => g.Id == categoriaId) ?? throw RegraException.NaoEncontrado("Categoria");
        if (nova.Absoluto != i.Absoluto) throw new RegraException("O absoluto é uma inscrição separada.", 400);
        // O administrador pode encaixar o atleta em qualquer categoria.
        if (!quem.Admin && (await OpcoesAsync(i.CampeonatoId, i.AtletaId, quem)).All(o => o.Id != categoriaId))
            throw new RegraException("Essa categoria não combina com a idade, a faixa ou o peso do atleta.", 400);
        await inscricoes.MudarCategoriaAsync(id, categoriaId);
    }

    public async Task CancelarAsync(int id, QuemPede quem)
    {
        var i = await BuscarInscricaoAsync(id, quem);
        ExigirPrazo(await BuscarAsync(i.CampeonatoId), quem);
        if (!quem.Admin && i.Valor > 0 && i.Pagamento != "Pendente") throw new RegraException("Essa inscrição já foi paga. Fale com a organização para cancelar.");
        if (!i.Absoluto && (await inscricoes.DoCampeonatoAsync(i.CampeonatoId)).Any(o => o.AtletaId == i.AtletaId && o.Absoluto))
            throw new RegraException("Cancele primeiro a inscrição dele no absoluto.");
        await inscricoes.ApagarAsync(id);
    }

    // ---------- Pagamento ----------

    /// <summary>O atleta avisa que fez o Pix. Quem confirma é a organização, olhando a conta.</summary>
    public async Task AvisarPagamentoAsync(int id, QuemPede quem)
    {
        var i = await BuscarInscricaoAsync(id, quem);
        if (i.Pagamento == "Pendente") await inscricoes.MudarPagamentoAsync(id, "Em análise");
    }

    public async Task ConfirmarPagamentoAsync(int id, bool confirmado)
    {
        var i = await BuscarInscricaoAsync(id, new QuemPede(0, true));
        if ((await BuscarAsync(i.CampeonatoId)).TemChaves) throw new RegraException("As chaves já foram geradas. Apague as chaves para mudar as inscrições.");
        await inscricoes.MudarPagamentoAsync(id, confirmado ? "Confirmado" : "Pendente");
    }

    // ---------- Pesagem ----------

    public async Task PesarAsync(int id, decimal? peso)
    {
        var i = await BuscarInscricaoAsync(id, new QuemPede(0, true));
        var c = await BuscarAsync(i.CampeonatoId);
        if (i.Pagamento != "Confirmado") throw new RegraException("A inscrição ainda não foi confirmada.");
        if (c.Situacao == "Encerrado") throw new RegraException("O campeonato já terminou.");
        await inscricoes.PesarAsync(i.CampeonatoId, i.AtletaId, peso);
    }

    // ---------- Conferências ----------

    /// <summary>A idade conta pelo ano em que o campeonato acontece.</summary>
    private static int AnoDe(Campeonato c) => c.Inicio?.Year ?? c.InscricoesAte.Year;

    private async Task<Campeonato> BuscarAsync(int id) =>
        (await campeonatos.BuscarAsync(id))?.NoDia(relogio.Hoje) ?? throw RegraException.NaoEncontrado("Campeonato");

    private async Task<Atleta> BuscarAtletaAsync(int id, QuemPede quem)
    {
        var a = await atletas.BuscarAsync(id);
        return a is not null && (quem.Admin || a.UsuarioId == quem.Id) ? a : throw RegraException.NaoEncontrado("Atleta");
    }

    private async Task<Inscricao> BuscarInscricaoAsync(int id, QuemPede quem)
    {
        var i = await inscricoes.BuscarAsync(id);
        return i is not null && (quem.Admin || i.UsuarioId == quem.Id) ? i : throw RegraException.NaoEncontrado("Inscrição");
    }

    private static void ExigirPrazo(Campeonato c, QuemPede quem)
    {
        if (c.TemChaves) throw new RegraException(quem.Admin ? "As chaves já foram geradas. Apague as chaves para mudar as inscrições." : "As chaves já saíram. Fale com a organização.");
        if (!quem.Admin && c.Situacao != "Inscrições abertas") throw new RegraException("As inscrições deste campeonato não estão abertas.");
    }
}
