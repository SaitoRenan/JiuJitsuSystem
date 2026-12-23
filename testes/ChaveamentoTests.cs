using JiuJitsuSystem.Models;
using JiuJitsuSystem.Services;

namespace JiuJitsuSystem.Testes;

/// <summary>Testes da conta das chaves. Não precisam de banco.</summary>
public class ChaveamentoTests
{
    // Cria n atletas; academias[i] diz de qual academia é o atleta i.
    private static List<Inscricao> Grupo(params int[] academias) => academias
        .Select((academia, i) => new Inscricao { AtletaId = i + 1, AcademiaId = academia, CampeonatoId = 1, CategoriaId = 4, Faixa = "Azul" })
        .ToList();

    private static List<Inscricao> Grupo(int quantos) => Grupo(Enumerable.Range(1, quantos).ToArray());

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 3)]
    [InlineData(4, 3)]
    [InlineData(5, 7)]
    [InlineData(8, 7)]
    [InlineData(9, 15)]
    [InlineData(16, 15)]
    public void Cria_todas_as_lutas_ate_a_final(int atletas, int lutas)
    {
        var chave = ChaveamentoService.Montar(Grupo(atletas), new Random(1));

        Assert.Equal(lutas, chave.Count);
        Assert.Single(chave, l => l.Fase == 1);
    }

    [Fact]
    public void Para_qualquer_tamanho_ninguem_some_e_nenhuma_luta_fica_vazia()
    {
        for (var n = 2; n <= 40; n++)
        {
            var chave = ChaveamentoService.Montar(Grupo(n), new Random(n));
            var primeira = chave.Where(l => l.Fase == chave.Max(x => x.Fase)).ToList();
            var ids = primeira.SelectMany(l => new[] { l.Atleta1Id, l.Atleta2Id }).Where(id => id != null).ToList();

            Assert.Equal(n, ids.Distinct().Count());
            Assert.Equal(n, ids.Count);
            Assert.All(primeira, l => Assert.NotNull(l.Atleta1Id)); // nunca BYE contra BYE
            Assert.Equal(primeira.Count * 2 - n, chave.Count(l => l.Metodo == "BYE"));
        }
    }

    [Fact]
    public void Quem_tem_bye_ja_aparece_na_fase_seguinte()
    {
        var chave = ChaveamentoService.Montar(Grupo(3), new Random(1));
        var bye = Assert.Single(chave, l => l.Metodo == "BYE");
        var final = Assert.Single(chave, l => l.Fase == 1);

        Assert.Equal(bye.Atleta1Id, bye.VencedorId);
        Assert.Contains(bye.VencedorId, new[] { final.Atleta1Id, final.Atleta2Id });
        Assert.Null(final.VencedorId);
    }

    [Fact]
    public void Atleta_sozinho_ja_e_campeao()
    {
        var luta = Assert.Single(ChaveamentoService.Montar(Grupo(1), new Random(1)));

        Assert.Equal(1, luta.Fase);
        Assert.Equal(1, luta.VencedorId);
    }

    [Fact]
    public void Dois_da_mesma_academia_so_se_encontram_na_final()
    {
        for (var semente = 0; semente < 50; semente++)
        {
            // Atletas 1 e 2 são da academia 1. Os outros seis são de academias diferentes.
            var chave = ChaveamentoService.Montar(Grupo(1, 1, 2, 3, 4, 5, 6, 7), new Random(semente));
            int Metade(int atleta) => chave.Single(l => l.Fase == 4 && (l.Atleta1Id == atleta || l.Atleta2Id == atleta)).Posicao / 2;

            Assert.NotEqual(Metade(1), Metade(2));
        }
    }

    [Fact]
    public void Colegas_nao_lutam_na_primeira_fase_se_a_academia_tem_ate_metade_dos_lugares()
    {
        for (var semente = 0; semente < 50; semente++)
        {
            int[] academias = [1, 1, 1, 1, 2, 2, 3, 4];
            var chave = ChaveamentoService.Montar(Grupo(academias), new Random(semente));

            Assert.All(chave.Where(l => l.Fase == 4), l => Assert.NotEqual(academias[l.Atleta1Id!.Value - 1], academias[l.Atleta2Id!.Value - 1]));
        }
    }

    [Fact]
    public void Grupo_vazio_nao_tem_chave() => Assert.Empty(ChaveamentoService.Montar([], new Random(1)));
}
