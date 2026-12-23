using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class AcademiaRepository(BancoDeDados banco)
{
    // LEFT JOIN: a academia aparece mesmo sem nenhum atleta. Com INNER JOIN ela sumiria.
    public async Task<IEnumerable<Academia>> ListarAsync()
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Academia>("""
            SELECT ac.id, ac.nome, ac.professor, COUNT(at.id) AS atletas
            FROM academias ac
            LEFT JOIN atletas at ON at.academia_id = ac.id
            GROUP BY ac.id, ac.nome, ac.professor
            ORDER BY ac.nome
            """);
    }

    // Os @nomes são parâmetros. Nunca junte o texto da pessoa no SQL: é assim que acontece SQL Injection.
    public async Task<int> CriarAsync(AcademiaPedido a)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteScalarAsync<int>(
            "INSERT INTO academias (nome, professor) VALUES (@Nome, @Professor); SELECT LAST_INSERT_ID();", a);
    }

    public async Task<bool> AlterarAsync(int id, AcademiaPedido a)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("UPDATE academias SET nome = @Nome, professor = @Professor WHERE id = @id",
            new { id, a.Nome, a.Professor }) > 0;
    }

    public async Task<bool> ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("DELETE FROM academias WHERE id = @id", new { id }) > 0;
    }
}
