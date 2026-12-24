using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;

namespace JiuJitsuSystem.Services;

/// <summary>Montar o campeonato: dados, dias, categorias e publicar. O Controller só chama; quem decide se pode é esta classe.</summary>
public class CampeonatoService(CampeonatoRepository campeonatos, CategoriaRepository categorias, InscricaoRepository inscricoes, LutaService lutas, Relogio relogio)
{
    public async Task<List<Campeonato>> ListarAsync(bool admin) =>
        (await campeonatos.ListarAsync()).Where(c => c.Publicado || admin).Select(c => c.NoDia(relogio.Hoje)).ToList();

    /// <summary>Rascunho só existe para o administrador.</summary>
    public async Task<Campeonato> BuscarAsync(int id, bool admin = true)
    {
        var c = await campeonatos.BuscarAsync(id);
        return c is not null && (c.Publicado || admin) ? c.NoDia(relogio.Hoje) : throw RegraException.NaoEncontrado("Campeonato");
    }

    public async Task<int> CriarAsync(CampeonatoPedido p) => await campeonatos.CriarAsync(p);

    public async Task AlterarAsync(int id, CampeonatoPedido p)
    {
        var c = await BuscarAsync(id);
        if (c.Publicado) ConferirPix(p.Valor, p.ChavePix, p.Recebedor);
        await campeonatos.AlterarAsync(id, p);
    }

    public async Task PublicarAsync(int id)
    {
        var c = await BuscarAsync(id);
        if (c.Dias.Count == 0) throw new RegraException("Antes de publicar, escolha os dias do campeonato.");
        if (c.Categorias == 0) throw new RegraException("Antes de publicar, crie as categorias.");
        if (c.InscricoesAte > DateOnly.FromDateTime(c.Dias[0].Inicio)) throw new RegraException("As inscrições precisam terminar até o primeiro dia de lutas.");
        ConferirPix(c.Valor, c.ChavePix, c.Recebedor);
        await campeonatos.PublicarAsync(id, true);
    }

    public async Task DespublicarAsync(int id)
    {
        await BuscarAsync(id);
        if ((await inscricoes.DoCampeonatoAsync(id)).Count > 0) throw new RegraException("Já tem atleta inscrito. Ele precisa continuar vendo o campeonato.");
        await campeonatos.PublicarAsync(id, false);
    }

    private static void ConferirPix(decimal valor, string? chave, string? recebedor)
    {
        if (valor > 0 && (string.IsNullOrWhiteSpace(chave) || string.IsNullOrWhiteSpace(recebedor)))
            throw new RegraException("A inscrição é paga. Escreva a chave Pix e o nome de quem recebe.");
    }

    // ---------- Dias ----------

    public async Task SalvarDiasAsync(int id, DiaPedido[] dias)
    {
        var c = await BuscarAsync(id);
        if (c.LutasFeitas > 0) throw new RegraException("As lutas já começaram. Não dá mais para mudar os dias.");
        var ordenados = dias.OrderBy(d => d.Inicio).ToList();
        if (ordenados.DistinctBy(d => d.Inicio.Date).Count() < dias.Length) throw new RegraException("Tem dois dias com a mesma data.", 400);

        await campeonatos.SalvarDiasAsync(id, ordenados);
        if (c.TemChaves) await lutas.RefazerCronogramaAsync(id); // as horas previstas mudam junto
    }

    // ---------- Categorias ----------

    public async Task<int> GerarCategoriasAsync(int id, GerarCategoriasPedido p)
    {
        await ExigirSemChaves(id);
        var novas = TabelaDeCategorias.Montar(id, p);
        if (novas.Count == 0) throw new RegraException("Nenhuma categoria com essa escolha. Confira se as faixas combinam com as idades.", 400);
        return await categorias.CriarAsync(novas);
    }

    public async Task CriarCategoriaAsync(int id, CategoriaPedido c)
    {
        await ExigirSemChaves(id);
        ConferirIdades(c);
        var criadas = await categorias.CriarAsync([new Categoria
        {
            CampeonatoId = id, Nome = c.Nome, Classe = c.Classe, Sexo = c.Sexo, Faixa = c.Faixa, IdadeMin = c.IdadeMin, IdadeMax = c.IdadeMax,
            PesoMax = c.PesoMax, Absoluto = c.Absoluto, Minutos = c.Minutos
        }]);
        if (criadas == 0) throw new RegraException("Já existe uma categoria com esse nome e essa faixa.");
    }

    public async Task AlterarCategoriaAsync(int categoriaId, CategoriaPedido p)
    {
        await ExigirSemChaves((await BuscarCategoriaAsync(categoriaId)).CampeonatoId);
        ConferirIdades(p);
        await categorias.AlterarAsync(categoriaId, p);
    }

    public async Task ApagarCategoriaAsync(int categoriaId)
    {
        var c = await BuscarCategoriaAsync(categoriaId);
        await ExigirSemChaves(c.CampeonatoId);
        if (c.Inscritos > 0) throw new RegraException("Tem atleta inscrito nela. Junte com outra categoria.");
        await categorias.ApagarAsync(categoriaId);
    }

    public async Task<int> ApagarVaziasAsync(int id)
    {
        var c = await BuscarAsync(id);
        await ExigirSemChaves(id);
        if (c.Situacao is "Rascunho" or "Inscrições abertas") throw new RegraException("Espere as inscrições terminarem. Ainda pode entrar alguém.");
        return await categorias.ApagarVaziasAsync(id);
    }

    /// <summary>Quando só uma pessoa se inscreve, a organização junta a categoria com a vizinha para ela ter luta.</summary>
    public async Task JuntarAsync(int origemId, int destinoId)
    {
        var origem = await BuscarCategoriaAsync(origemId);
        var destino = await BuscarCategoriaAsync(destinoId);
        await ExigirSemChaves(origem.CampeonatoId);
        if (origemId == destinoId || origem.CampeonatoId != destino.CampeonatoId) throw new RegraException("Escolha outra categoria deste campeonato.", 400);
        if (origem.Sexo != destino.Sexo || origem.Absoluto != destino.Absoluto) throw new RegraException("Só dá para juntar categorias do mesmo tipo: masculino com masculino, absoluto com absoluto.", 400);
        await categorias.JuntarAsync(origemId, destinoId);
    }

    public async Task MudarDiaAsync(int id, DiaDaClassePedido p)
    {
        var c = await BuscarAsync(id);
        if (c.LutasFeitas > 0) throw new RegraException("As lutas já começaram. Não dá mais para mudar os dias.");
        if (c.Dias.All(d => d.Id != p.DiaId)) throw new RegraException("Escolha um dia deste campeonato.", 400);
        await categorias.MudarDiaAsync(id, p);
        if (c.TemChaves) await lutas.RefazerCronogramaAsync(id);
    }

    private async Task<Categoria> BuscarCategoriaAsync(int id) => await categorias.BuscarAsync(id) ?? throw RegraException.NaoEncontrado("Categoria");

    private async Task ExigirSemChaves(int id)
    {
        if ((await BuscarAsync(id)).TemChaves) throw new RegraException("As chaves já foram geradas. Apague as chaves para mudar as categorias.");
    }

    private static void ConferirIdades(CategoriaPedido c)
    {
        if (c.IdadeMax < c.IdadeMin) throw new RegraException("A idade máxima precisa ser maior que a mínima.", 400);
    }
}
