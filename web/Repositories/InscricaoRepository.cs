using System.Data;
using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class InscricaoRepository(BancoDeDados banco)
{
    private const string Selecionar = """
        SELECT i.id, g.campeonato_id, i.categoria_id, g.nome AS categoria, g.absoluto, g.peso_max, i.atleta_id, at.nome AS atleta,
               ac.id AS academia_id, ac.nome AS academia, i.faixa, i.peso, i.pagamento, i.pesagem, i.desclassificado,
               at.telefone, at.responsavel, at.usuario_id, c.nome AS campeonato, c.valor
        FROM inscricoes i
        INNER JOIN categorias g   ON g.id = i.categoria_id
        INNER JOIN campeonatos c  ON c.id = g.campeonato_id
        INNER JOIN atletas at     ON at.id = i.atleta_id
        INNER JOIN academias ac   ON ac.id = at.academia_id
        """;

    public async Task<List<Inscricao>> DoCampeonatoAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Inscricao>(Selecionar + " WHERE g.campeonato_id = @campeonatoId ORDER BY at.nome, g.absoluto", new { campeonatoId })).ToList();
    }

    public async Task<List<Inscricao>> DaContaAsync(int usuarioId)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Inscricao>(Selecionar + " WHERE at.usuario_id = @usuarioId ORDER BY c.id DESC, at.nome, g.absoluto", new { usuarioId })).ToList();
    }

    public async Task<Inscricao?> BuscarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QuerySingleOrDefaultAsync<Inscricao>(Selecionar + " WHERE i.id = @id", new { id });
    }

    /// <summary>As categorias em que o atleta já está neste campeonato.</summary>
    public static async Task<List<Inscricao>> DoAtletaAsync(int campeonatoId, int atletaId, IDbConnection con, IDbTransaction t) =>
        (await con.QueryAsync<Inscricao>(Selecionar + " WHERE g.campeonato_id = @campeonatoId AND i.atleta_id = @atletaId", new { campeonatoId, atletaId }, t)).ToList();

    // O peso e a faixa são copiados do cadastro neste momento.
    public static Task CriarAsync(int categoriaId, Atleta a, string pagamento, IDbConnection con, IDbTransaction t) => con.ExecuteAsync("""
        INSERT INTO inscricoes (categoria_id, atleta_id, faixa, peso, pagamento)
        VALUES (@categoriaId, @Id, @Faixa, @Peso, @pagamento)
        """, new { categoriaId, a.Id, a.Faixa, a.Peso, pagamento }, t);

    public async Task MudarCategoriaAsync(int id, int categoriaId)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("UPDATE inscricoes SET categoria_id = @categoriaId WHERE id = @id", new { id, categoriaId });
    }

    public async Task MudarPagamentoAsync(int id, string pagamento)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("UPDATE inscricoes SET pagamento = @pagamento WHERE id = @id", new { id, pagamento });
    }

    /// <summary>Grava a balança em todas as categorias do atleta. Passou do limite em uma, está fora dela.</summary>
    public async Task PesarAsync(int campeonatoId, int atletaId, decimal? peso)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("""
            UPDATE inscricoes i
            INNER JOIN categorias g ON g.id = i.categoria_id
            SET i.pesagem = @peso, i.desclassificado = COALESCE(@peso > g.peso_max, FALSE)
            WHERE g.campeonato_id = @campeonatoId AND i.atleta_id = @atletaId
            """, new { campeonatoId, atletaId, peso });
    }

    public async Task ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("DELETE FROM inscricoes WHERE id = @id", new { id });
    }
}
