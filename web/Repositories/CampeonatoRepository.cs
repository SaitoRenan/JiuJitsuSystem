using System.Data;
using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class CampeonatoRepository(BancoDeDados banco)
{
    // Os números vêm de subconsultas: um JOIN com inscrições e lutas ao mesmo tempo contaria repetido.
    private const string Selecionar = """
        SELECT c.id, c.nome, c.cidade, c.data,
               (SELECT COUNT(*) FROM inscricoes i WHERE i.campeonato_id = c.id) AS inscritos,
               (SELECT COUNT(*) FROM lutas l WHERE l.campeonato_id = c.id AND (l.metodo IS NULL OR l.metodo <> 'BYE')) AS lutas,
               (SELECT COUNT(*) FROM lutas l WHERE l.campeonato_id = c.id AND l.metodo <> 'BYE') AS lutas_feitas,
               EXISTS (SELECT 1 FROM lutas l WHERE l.campeonato_id = c.id) AS tem_chaves
        FROM campeonatos c
        """;

    public async Task<IEnumerable<Campeonato>> ListarAsync()
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Campeonato>(Selecionar + " ORDER BY c.data DESC, c.id DESC");
    }

    public async Task<Campeonato?> BuscarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QuerySingleOrDefaultAsync<Campeonato>(Selecionar + " WHERE c.id = @id", new { id });
    }

    public async Task<int> CriarAsync(CampeonatoPedido c)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteScalarAsync<int>(
            "INSERT INTO campeonatos (nome, cidade, data) VALUES (@Nome, @Cidade, @Data); SELECT LAST_INSERT_ID();", c);
    }

    // ON DELETE CASCADE nas tabelas: as inscrições e as lutas dele vão junto.
    public async Task<bool> ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("DELETE FROM campeonatos WHERE id = @id", new { id }) > 0;
    }

    public async Task<IEnumerable<Inscricao>> ListarInscricoesAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Inscricao>("""
            SELECT i.id, i.campeonato_id, i.atleta_id, at.nome AS atleta, ac.id AS academia_id, ac.nome AS academia,
                   i.categoria_id, c.nome AS categoria, i.faixa, i.peso
            FROM inscricoes i
            INNER JOIN atletas at    ON at.id = i.atleta_id
            INNER JOIN academias ac  ON ac.id = at.academia_id
            INNER JOIN categorias c  ON c.id = i.categoria_id
            WHERE i.campeonato_id = @campeonatoId
            ORDER BY c.id, i.faixa, at.nome
            """, new { campeonatoId });
    }

    // INSERT ... SELECT: copia peso e faixa do atleta e já acha a categoria, tudo no banco.
    // Quem já está inscrito fica de fora pelo NOT EXISTS.
    public async Task<int> InscreverAsync(int campeonatoId, int[] atletaIds)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("""
            INSERT INTO inscricoes (campeonato_id, atleta_id, categoria_id, faixa, peso)
            SELECT @campeonatoId, at.id, c.id, at.faixa, at.peso
            FROM atletas at
            INNER JOIN categorias c ON at.peso > c.peso_min AND at.peso <= c.peso_max
            WHERE at.id IN @atletaIds
              AND NOT EXISTS (SELECT 1 FROM inscricoes i WHERE i.campeonato_id = @campeonatoId AND i.atleta_id = at.id)
            """, new { campeonatoId, atletaIds });
    }

    public async Task<bool> CancelarInscricaoAsync(int campeonatoId, int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("DELETE FROM inscricoes WHERE id = @id AND campeonato_id = @campeonatoId", new { id, campeonatoId }) > 0;
    }

    // ---------- Lutas ----------

    // A tabela atletas entra duas vezes, com apelidos diferentes: uma para cada lutador.
    public async Task<IEnumerable<Luta>> ListarLutasAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Luta>("""
            SELECT l.*, c.nome AS categoria,
                   a1.nome AS atleta1, ac1.nome AS academia1,
                   a2.nome AS atleta2, ac2.nome AS academia2
            FROM lutas l
            INNER JOIN categorias c   ON c.id = l.categoria_id
            LEFT JOIN atletas a1      ON a1.id = l.atleta1_id
            LEFT JOIN academias ac1   ON ac1.id = a1.academia_id
            LEFT JOIN atletas a2      ON a2.id = l.atleta2_id
            LEFT JOIN academias ac2   ON ac2.id = a2.academia_id
            WHERE l.campeonato_id = @campeonatoId
            ORDER BY l.categoria_id, l.faixa, l.fase DESC, l.posicao
            """, new { campeonatoId });
    }

    public Task GravarLutasAsync(IEnumerable<Luta> lutas, IDbConnection con, IDbTransaction t) => con.ExecuteAsync("""
        INSERT INTO lutas (campeonato_id, categoria_id, faixa, fase, posicao, atleta1_id, atleta2_id, vencedor_id, metodo)
        VALUES (@CampeonatoId, @CategoriaId, @Faixa, @Fase, @Posicao, @Atleta1Id, @Atleta2Id, @VencedorId, @Metodo)
        """, lutas, t);

    // FOR UPDATE segura as linhas até o fim da transação: dois mesários não gravam por cima um do outro.
    public async Task<List<Luta>> TravarChaveAsync(int lutaId, IDbConnection con, IDbTransaction t) => (await con.QueryAsync<Luta>("""
        SELECT l.*
        FROM lutas l
        INNER JOIN lutas esta ON esta.campeonato_id = l.campeonato_id AND esta.categoria_id = l.categoria_id AND esta.faixa = l.faixa
        WHERE esta.id = @lutaId
        FOR UPDATE
        """, new { lutaId }, t)).ToList();

    public Task AtualizarLutaAsync(Luta luta, IDbConnection con, IDbTransaction t) => con.ExecuteAsync("""
        UPDATE lutas
        SET atleta1_id = @Atleta1Id, atleta2_id = @Atleta2Id, vencedor_id = @VencedorId, metodo = @Metodo, pontos1 = @Pontos1, pontos2 = @Pontos2
        WHERE id = @Id
        """, luta, t);

    public async Task ApagarLutasAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("DELETE FROM lutas WHERE campeonato_id = @campeonatoId", new { campeonatoId });
    }

    // ---------- Pódio ----------

    // Quem ganhou a final leva ouro, quem perdeu leva prata, e os dois que perderam a semifinal levam bronze.
    private const string Medalhas = """
        WITH medalhas AS (
            SELECT categoria_id, faixa, 'Ouro' AS tipo, vencedor_id AS atleta_id, metodo
            FROM lutas WHERE campeonato_id = @campeonatoId AND fase = 1 AND vencedor_id IS NOT NULL
            UNION ALL
            SELECT categoria_id, faixa, CASE fase WHEN 1 THEN 'Prata' ELSE 'Bronze' END,
                   CASE WHEN vencedor_id = atleta1_id THEN atleta2_id ELSE atleta1_id END, metodo
            FROM lutas WHERE campeonato_id = @campeonatoId AND fase IN (1, 2) AND vencedor_id IS NOT NULL AND metodo <> 'BYE'
        )
        """;

    public async Task<IEnumerable<Medalha>> PodioAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Medalha>(Medalhas + """

            SELECT c.nome AS categoria, m.faixa, m.tipo, at.nome AS atleta, ac.nome AS academia
            FROM medalhas m
            INNER JOIN categorias c ON c.id = m.categoria_id
            INNER JOIN atletas at   ON at.id = m.atleta_id
            INNER JOIN academias ac ON ac.id = at.academia_id
            ORDER BY c.id, m.faixa, CASE m.tipo WHEN 'Ouro' THEN 1 WHEN 'Prata' THEN 2 ELSE 3 END, at.nome
            """, new { campeonatoId });
    }

    // Ouro 9, prata 3, bronze 1. Ouro sem nenhuma luta (categoria com um atleta só) não dá ponto.
    public async Task<IEnumerable<LinhaRanking>> RankingAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<LinhaRanking>(Medalhas + """

            SELECT ac.nome AS academia,
                   SUM(CASE WHEN m.tipo = 'Ouro' THEN 1 ELSE 0 END) AS ouro,
                   SUM(CASE WHEN m.tipo = 'Prata' THEN 1 ELSE 0 END) AS prata,
                   SUM(CASE WHEN m.tipo = 'Bronze' THEN 1 ELSE 0 END) AS bronze,
                   SUM(CASE WHEN m.metodo = 'BYE' THEN 0 WHEN m.tipo = 'Ouro' THEN 9 WHEN m.tipo = 'Prata' THEN 3 ELSE 1 END) AS pontos
            FROM medalhas m
            INNER JOIN atletas at   ON at.id = m.atleta_id
            INNER JOIN academias ac ON ac.id = at.academia_id
            GROUP BY ac.id, ac.nome
            ORDER BY pontos DESC, ouro DESC, prata DESC, bronze DESC, ac.nome
            """, new { campeonatoId });
    }
}
