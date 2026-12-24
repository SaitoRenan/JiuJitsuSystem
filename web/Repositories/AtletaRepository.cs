using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class AtletaRepository(BancoDeDados banco)
{
    // INNER JOIN com academias, porque todo atleta tem academia.
    private const string Selecionar = """
        SELECT at.*, ac.nome AS academia
        FROM atletas at
        INNER JOIN academias ac ON ac.id = at.academia_id
        """;

    public async Task<List<Atleta>> ListarAsync(string? busca = null, string? faixa = null, int? academiaId = null, int? usuarioId = null)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Atleta>(Selecionar + """

            WHERE (@busca IS NULL OR at.nome LIKE CONCAT('%', @busca, '%'))
              AND (@faixa IS NULL OR at.faixa = @faixa)
              AND (@academiaId IS NULL OR at.academia_id = @academiaId)
              AND (@usuarioId IS NULL OR at.usuario_id = @usuarioId)
            ORDER BY at.nome
            """, new { busca, faixa, academiaId, usuarioId })).ToList();
    }

    public async Task<Atleta?> BuscarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QuerySingleOrDefaultAsync<Atleta>(Selecionar + " WHERE at.id = @id", new { id });
    }

    // Os @nomes são parâmetros. Nunca junte o texto da pessoa no SQL: é assim que acontece SQL Injection.
    public async Task<int> CriarAsync(AtletaPedido a, int? usuarioId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteScalarAsync<int>("""
            INSERT INTO atletas (nome, sexo, nascimento, peso, faixa, academia_id, usuario_id, telefone, responsavel)
            VALUES (@Nome, @Sexo, @Nascimento, @Peso, @Faixa, @AcademiaId, @usuarioId, @Telefone, @Responsavel);
            SELECT LAST_INSERT_ID();
            """, new { a.Nome, a.Sexo, a.Nascimento, a.Peso, a.Faixa, a.AcademiaId, usuarioId, Telefone = a.Telefone ?? "", Responsavel = a.Responsavel ?? "" });
    }

    public async Task AlterarAsync(int id, AtletaPedido a)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("""
            UPDATE atletas
            SET nome = @Nome, sexo = @Sexo, nascimento = @Nascimento, peso = @Peso, faixa = @Faixa,
                academia_id = @AcademiaId, telefone = @Telefone, responsavel = @Responsavel
            WHERE id = @id
            """, new { id, a.Nome, a.Sexo, a.Nascimento, a.Peso, a.Faixa, a.AcademiaId, Telefone = a.Telefone ?? "", Responsavel = a.Responsavel ?? "" });
    }

    public async Task ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("DELETE FROM atletas WHERE id = @id", new { id });
    }
}
