using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;

namespace JiuJitsuSystem.Services;

/// <summary>
/// Quatro campeonatos inventados, um em cada momento, para o site não abrir vazio.
/// As datas são contadas a partir de hoje, então o exemplo nunca envelhece.
/// </summary>
public class ExemploService(CampeonatoService campeonatos, InscricaoService inscricao, LutaService lutas,
    InscricaoRepository inscricoes, LutaRepository listaDeLutas, AtletaRepository atletas, Relogio relogio)
{
    private static readonly QuemPede Organizacao = new(0, true);
    private readonly Random _sorteio = new(7);

    public async Task CriarAsync()
    {
        const string regras = """
            Campeonato de exemplo, com atletas inventados. Não faça nenhum pagamento.

            Leve um documento com foto e o kimono limpo. A pesagem é de kimono, até 30 minutos antes da primeira luta, e quem passa do peso é desclassificado.
            Ouro soma 9 pontos para a academia, prata 3 e bronze 1.
            """;
        var hoje = relogio.Hoje;

        var oitoHoras = hoje.ToDateTime(new TimeOnly(8, 0));
        var passado = await NovoAsync("Copa Rio Machado", "Ji-Paraná", oitoHoras.AddDays(-35), 7, 0, regras, 1);
        await InscreverTodosAsync(passado);
        await campeonatos.ApagarVaziasAsync(passado);
        await lutas.GerarChavesAsync(passado, _sorteio);
        await LutarAsync(passado, 1.0);

        // Começou há pouco mais de uma hora, então sempre tem luta acontecendo.
        var andamento = await NovoAsync("Copa de Exemplo", "Ji-Paraná", relogio.Agora.Date.AddHours(relogio.Agora.Hour - 1), 5, 0, regras, 2);
        await InscreverTodosAsync(andamento);
        await campeonatos.ApagarVaziasAsync(andamento);
        await lutas.GerarChavesAsync(andamento, _sorteio);
        await PesarAsync(andamento);
        await LutarAsync(andamento, 0.45);
        await ComecarUmaEmCadaTatameAsync(andamento);

        var aberto = await NovoAsync("Open Vale do Jaru", "Jaru", oitoHoras.AddDays(45), 10, 80, regras, 2);
        await InscreverTodosAsync(aberto, metade: true);

        await campeonatos.CriarAsync(new CampeonatoPedido("Interacademias de Inverno", "Ouro Preto do Oeste", "", "", "", hoje.AddDays(110), 60, "", ""));
    }

    private async Task<int> NovoAsync(string nome, string cidade, DateTime inicio, int prazoAntes, decimal valor, string regras, int dias)
    {
        var id = await campeonatos.CriarAsync(new CampeonatoPedido(nome, cidade, "Ginásio de exemplo, Avenida Brasil, 1000", regras, "", DateOnly.FromDateTime(inicio).AddDays(-prazoAntes), valor, "exemplo@exemplo.com", "Campeonato de Exemplo"));
        await campeonatos.SalvarDiasAsync(id, Enumerable.Range(0, dias).Select(d => new DiaPedido(inicio.AddDays(d), 2)).ToArray());
        await campeonatos.GerarCategoriasAsync(id, new GerarCategoriasPedido(["Infantil", "Infanto-Juvenil 1", "Juvenil", "Adulto", "Master 1", "Master 2", "Master 3"],
            ["Masculino", "Feminino"], ["Branca", "Amarela", "Azul", "Roxa", "Marrom", "Preta"], Absoluto: true));
        await campeonatos.PublicarAsync(id);
        return id;
    }

    private async Task InscreverTodosAsync(int id, bool metade = false)
    {
        var n = 0;
        foreach (var a in await atletas.ListarAsync())
        {
            if (++n % 5 == 0 || (metade && (n % 2 == 0 || a.Nome == "Lucas Andrade"))) continue;
            var opcoes = await inscricao.OpcoesAsync(id, a.Id, Organizacao);
            var peso = opcoes.FirstOrDefault(o => !o.Absoluto);
            if (peso is null) continue;
            var absoluto = a.Faixa == "Preta" || n % 7 == 0 ? opcoes.FirstOrDefault(o => o.Absoluto) : null;
            await inscricao.InscreverAsync(id, new InscricaoPedido(a.Id, absoluto is null ? [peso.Id] : [peso.Id, absoluto.Id]), Organizacao);
        }
        if (!metade) return;
        // No campeonato pago, alguns ainda não pagaram e outros esperam a confirmação.
        foreach (var i in await inscricoes.DoCampeonatoAsync(id))
            if (i.Id % 3 == 0 || i.Atleta == "Miguel Arantes") await inscricoes.MudarPagamentoAsync(i.Id, i.Id % 2 == 0 || i.Atleta == "Miguel Arantes" ? "Pendente" : "Em análise");
    }

    /// <summary>Quase todos já passaram na balança.</summary>
    private async Task PesarAsync(int id)
    {
        foreach (var i in (await inscricoes.DoCampeonatoAsync(id)).Where(i => i.Id % 6 != 0)) await inscricao.PesarAsync(i.Id, i.Peso);
    }

    private async Task ComecarUmaEmCadaTatameAsync(int id)
    {
        foreach (var fila in (await listaDeLutas.DoCampeonatoAsync(id)).Where(l => l.VencedorId is null && l.Atleta1Id is not null && l.Atleta2Id is not null).GroupBy(l => (l.DiaId, l.Tatame)))
            await lutas.SalvarPlacarAsync(fila.MinBy(l => l.Ordem)!.Id, new Placar(2, 0, 0, 1, 0, 0));
    }

    /// <summary>Decide as primeiras lutas de cada tatame. parte = 1 decide todas.</summary>
    private async Task LutarAsync(int id, double parte)
    {
        var limite = (await listaDeLutas.DoCampeonatoAsync(id)).Where(l => l.Ordem is not null)
            .GroupBy(l => (l.DiaId, l.Tatame)).ToDictionary(g => g.Key, g => g.Count() * parte);
        var primeiroDia = (await campeonatos.BuscarAsync(id)).Dias[0].Id;

        while (true)
        {
            var luta = (await listaDeLutas.DoCampeonatoAsync(id))
                .Where(l => l.VencedorId is null && l.Atleta1Id is not null && l.Atleta2Id is not null && l.Ordem <= limite[(l.DiaId, l.Tatame)] && (parte == 1 || l.DiaId == primeiroDia))
                .OrderBy(l => l.Previsto).FirstOrDefault();
            if (luta is null) return;

            var primeiro = _sorteio.Next(2) == 0;
            int maior = _sorteio.Next(2, 9), menor = _sorteio.Next(0, 2);
            var placar = primeiro ? new Placar(maior, menor, 1, 0, 0, 0) : new Placar(menor, maior, 0, 1, 0, 0);
            await lutas.RegistrarResultadoAsync(luta.Id, new ResultadoPedido((primeiro ? luta.Atleta1Id : luta.Atleta2Id)!.Value, _sorteio.Next(2) == 0 ? "Pontos" : "Finalização", placar));
        }
    }
}
