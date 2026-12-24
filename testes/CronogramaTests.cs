using JiuJitsuSystem.Models;
using JiuJitsuSystem.Services;

namespace JiuJitsuSystem.Testes;

/// <summary>Testes da conta dos horários e da tabela de categorias. Não precisam de banco.</summary>
public class CronogramaTests
{
    private static readonly DateTime Oito = new(2027, 3, 20, 8, 0, 0);

    // Uma chave com n atletas de academias diferentes.
    private static List<Luta> Chave(int categoriaId, int n) => ChaveamentoService.Montar(
        Enumerable.Range(1, n).Select(i => new Inscricao { AtletaId = categoriaId * 100 + i, AcademiaId = i, CategoriaId = categoriaId }).ToList(), new Random(1));

    [Fact]
    public void Ninguem_luta_sem_descansar_e_nenhum_tatame_tem_duas_lutas_juntas()
    {
        List<Categoria> categorias = [.. Enumerable.Range(1, 6).Select(i => new Categoria { Id = i, Minutos = 4 + i, Absoluto = i == 6 })];
        var lutas = categorias.SelectMany(c => Chave(c.Id, c.Id + 3)).ToList();

        CronogramaService.Montar(lutas, categorias, [new Dia { Id = 1, Inicio = Oito, Tatames = 2 }]);

        var marcadas = lutas.Where(l => l.Metodo != "BYE").ToList();
        Assert.All(marcadas, l => Assert.NotNull(l.Previsto));
        Assert.All(lutas.Except(marcadas), l => Assert.Null(l.Tatame));
        foreach (var fila in marcadas.GroupBy(l => l.Tatame))
        {
            var ordenada = fila.OrderBy(l => l.Ordem).ToList();
            Assert.Equal(Enumerable.Range(1, ordenada.Count), ordenada.Select(l => l.Ordem!.Value));
            Assert.All(ordenada.Zip(ordenada.Skip(1)), par => Assert.True(par.First.Previsto!.Value.AddMinutes(par.First.Minutos) <= par.Second.Previsto));
        }
        foreach (var luta in marcadas)
            if (ChaveamentoService.Proxima(luta, lutas) is { } proxima)
                Assert.True(luta.Previsto!.Value.AddMinutes(luta.Minutos * 2) <= proxima.Previsto, "o vencedor precisa descansar o tempo de uma luta");

        // O absoluto só começa depois das categorias de peso.
        Assert.True(marcadas.Where(l => l.CategoriaId == 6).Min(l => l.Previsto) > marcadas.Where(l => l.CategoriaId != 6).Max(l => l.Previsto));
    }

    [Fact]
    public void Cada_categoria_luta_no_dia_escolhido()
    {
        List<Categoria> categorias = [new() { Id = 1, Minutos = 5 }, new() { Id = 2, Minutos = 5, DiaId = 20 }];
        var lutas = Chave(1, 4).Concat(Chave(2, 4)).ToList();

        CronogramaService.Montar(lutas, categorias, [new Dia { Id = 20, Inicio = Oito.AddDays(1), Tatames = 1 }, new Dia { Id = 10, Inicio = Oito, Tatames = 1 }]);

        Assert.All(lutas, l => Assert.Equal(l.CategoriaId == 1 ? 10 : 20, l.DiaId)); // sem escolha, vai para o primeiro dia
    }

    [Fact]
    public void Todo_adulto_cabe_em_uma_categoria_de_peso_e_a_mais_leve_vem_primeiro()
    {
        var todas = TabelaDeCategorias.Montar(1, new GerarCategoriasPedido(["Adulto"], ["Masculino", "Feminino"], ["Azul", "Cinza"], Absoluto: true));
        Assert.Equal(9 + 8 + 2, todas.Count); // cinza não existe no adulto

        for (var peso = 40m; peso <= 160; peso += 0.5m)
        {
            var atleta = new Atleta { Sexo = "Masculino", Faixa = "Azul", Peso = peso, Nascimento = new DateOnly(2000, 12, 31) };
            Assert.Contains(todas, c => !c.Absoluto && c.Aceita(atleta, atleta.IdadeEm(2027)));
        }
        var leve = new Atleta { Sexo = "Masculino", Faixa = "Azul", Peso = 76.0m };
        Assert.Equal("Adulto masculino, Leve", todas.Where(c => c.Aceita(leve, 20)).MinBy(c => c.PesoMax ?? 999)!.Nome);
        Assert.DoesNotContain(todas, c => c.Aceita(leve, 30)); // 30 anos já é master
    }
}
