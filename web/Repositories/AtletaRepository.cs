using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class AtletaRepository(BancoDeDados banco)
{
    // INNER JOIN com academias, porque todo atleta tem academia.
    // A categoria não é uma chave estrangeira: o JOIN encontra a faixa de peso em que ele cabe.
    private const string Selecionar = """
        SELECT at.id, at.nome, at.nascimento, at.peso, at.faixa, at.academia_id,
               ac.nome AS academia, c.nome AS categoria
        FROM atletas at
        INNER JOIN academias ac ON ac.id = at.academia_id
        LEFT JOIN categorias c ON at.peso > c.peso_min AND at.peso <= c.peso_max
        """;

    public async Task<IEnumerable<Atleta>> ListarAsync(string? busca, string? faixa, int? academiaId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Atleta>(Selecionar + """

            WHERE (@busca IS NULL OR at.nome LIKE CONCAT('%', @busca, '%'))
              AND (@faixa IS NULL OR at.faixa = @faixa)
              AND (@academiaId IS NULL OR at.academia_id = @academiaId)
            ORDER BY at.nome
            """, new { busca, faixa, academiaId });
    }

    public async Task<int> CriarAsync(AtletaPedido a)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteScalarAsync<int>("""
            INSERT INTO atletas (nome, nascimento, peso, faixa, academia_id)
            VALUES (@Nome, @Nascimento, @Peso, @Faixa, @AcademiaId);
            SELECT LAST_INSERT_ID();
            """, a);
    }

    public async Task<bool> AlterarAsync(int id, AtletaPedido a)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("""
            UPDATE atletas
            SET nome = @Nome, nascimento = @Nascimento, peso = @Peso, faixa = @Faixa, academia_id = @AcademiaId
            WHERE id = @id
            """, new { id, a.Nome, a.Nascimento, a.Peso, a.Faixa, a.AcademiaId }) > 0;
    }

    public async Task<bool> ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("DELETE FROM atletas WHERE id = @id", new { id }) > 0;
    }

    public async Task<IEnumerable<Categoria>> ListarCategoriasAsync()
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Categoria>("SELECT id, nome, peso_min, peso_max FROM categorias ORDER BY id");
    }
}
