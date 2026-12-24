using System.Data;
using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class CategoriaRepository(BancoDeDados banco)
{
    // LEFT JOIN: a categoria aparece mesmo sem nenhum inscrito. Com INNER JOIN ela sumiria.
    private const string Selecionar = """
        SELECT g.id, g.campeonato_id, g.nome, g.classe, g.sexo, g.faixa, g.idade_min, g.idade_max, g.peso_max, g.absoluto, g.minutos, g.dia_id,
               COUNT(i.id) AS inscritos,
               COALESCE(SUM(CASE WHEN i.pagamento = 'Confirmado' THEN 1 ELSE 0 END), 0) AS confirmados
        FROM categorias g
        LEFT JOIN inscricoes i ON i.categoria_id = g.id
        """;

    private const string Agrupar = """

        GROUP BY g.id, g.campeonato_id, g.nome, g.classe, g.sexo, g.faixa, g.idade_min, g.idade_max, g.peso_max, g.absoluto, g.minutos, g.dia_id
        ORDER BY g.idade_min, g.sexo DESC, g.faixa, g.absoluto, g.peso_max IS NULL, g.peso_max, g.id
        """;

    public async Task<List<Categoria>> ListarAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Categoria>(Selecionar + " WHERE g.campeonato_id = @campeonatoId" + Agrupar, new { campeonatoId })).ToList();
    }

    public async Task<Categoria?> BuscarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Categoria>(Selecionar + " WHERE g.id = @id" + Agrupar, new { id })).SingleOrDefault();
    }

    // IGNORE: se a categoria já existe com esse nome e essa faixa, ela fica como está.
    public async Task<int> CriarAsync(IEnumerable<Categoria> categorias)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var criadas = await con.ExecuteAsync("""
            INSERT IGNORE INTO categorias (campeonato_id, nome, classe, sexo, faixa, idade_min, idade_max, peso_max, absoluto, minutos)
            VALUES (@CampeonatoId, @Nome, @Classe, @Sexo, @Faixa, @IdadeMin, @IdadeMax, @PesoMax, @Absoluto, @Minutos)
            """, categorias, t);
        await t.CommitAsync();
        return criadas;
    }

    public async Task AlterarAsync(int id, CategoriaPedido c)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("""
            UPDATE categorias
            SET nome = @Nome, classe = @Classe, sexo = @Sexo, faixa = @Faixa, idade_min = @IdadeMin, idade_max = @IdadeMax,
                peso_max = @PesoMax, absoluto = @Absoluto, minutos = @Minutos
            WHERE id = @id
            """, new { id, c.Nome, c.Classe, c.Sexo, c.Faixa, c.IdadeMin, c.IdadeMax, c.PesoMax, c.Absoluto, c.Minutos });
    }

    public async Task MudarDiaAsync(int campeonatoId, DiaDaClassePedido p)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("UPDATE categorias SET dia_id = @DiaId WHERE campeonato_id = @campeonatoId AND classe = @Classe AND sexo = @Sexo",
            new { campeonatoId, p.DiaId, p.Classe, p.Sexo });
    }

    public async Task ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("DELETE FROM categorias WHERE id = @id", new { id });
    }

    public async Task<int> ApagarVaziasAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("""
            DELETE FROM categorias
            WHERE campeonato_id = @campeonatoId AND NOT EXISTS (SELECT 1 FROM inscricoes i WHERE i.categoria_id = categorias.id)
            """, new { campeonatoId });
    }

    /// <summary>Passa os inscritos para outra categoria e apaga a que ficou vazia.</summary>
    public async Task JuntarAsync(int origemId, int destinoId)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        // Quem já estava nas duas fica só com a inscrição do destino.
        await con.ExecuteAsync("""
            DELETE FROM inscricoes
            WHERE categoria_id = @origemId AND atleta_id IN (SELECT atleta_id FROM (SELECT atleta_id FROM inscricoes WHERE categoria_id = @destinoId) AS ja)
            """, new { origemId, destinoId }, t);
        await con.ExecuteAsync("UPDATE inscricoes SET categoria_id = @destinoId WHERE categoria_id = @origemId", new { origemId, destinoId }, t);
        await con.ExecuteAsync("DELETE FROM categorias WHERE id = @origemId", new { origemId }, t);
        await t.CommitAsync();
    }
}
