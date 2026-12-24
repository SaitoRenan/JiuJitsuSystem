using System.Data;
using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class LutaRepository(BancoDeDados banco)
{
    // A tabela atletas entra duas vezes, com apelidos diferentes: uma para cada lutador.
    private const string Selecionar = """
        SELECT l.*, g.nome AS categoria, g.faixa, g.minutos, c.nome AS campeonato,
               a1.nome AS atleta1, ac1.nome AS academia1, COALESCE(i1.desclassificado, FALSE) AS fora1,
               a2.nome AS atleta2, ac2.nome AS academia2, COALESCE(i2.desclassificado, FALSE) AS fora2
        FROM lutas l
        INNER JOIN categorias g   ON g.id = l.categoria_id
        INNER JOIN campeonatos c  ON c.id = l.campeonato_id
        LEFT JOIN atletas a1      ON a1.id = l.atleta1_id
        LEFT JOIN academias ac1   ON ac1.id = a1.academia_id
        LEFT JOIN inscricoes i1   ON i1.categoria_id = l.categoria_id AND i1.atleta_id = l.atleta1_id
        LEFT JOIN atletas a2      ON a2.id = l.atleta2_id
        LEFT JOIN academias ac2   ON ac2.id = a2.academia_id
        LEFT JOIN inscricoes i2   ON i2.categoria_id = l.categoria_id AND i2.atleta_id = l.atleta2_id
        """;

    public async Task<List<Luta>> DoCampeonatoAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Luta>(Selecionar + """

            WHERE l.campeonato_id = @campeonatoId
            ORDER BY g.idade_min, g.sexo DESC, g.faixa, g.absoluto, g.peso_max IS NULL, g.peso_max, g.id, l.fase DESC, l.posicao
            """, new { campeonatoId })).ToList();
    }

    /// <summary>As lutas dos atletas desta conta. AFrente = quantas ainda faltam no mesmo tatame antes dela.</summary>
    public async Task<List<Luta>> DaContaAsync(int usuarioId)
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Luta>(Selecionar.Replace("SELECT l.*,", """
            SELECT l.*,
                   (SELECT COUNT(*) FROM lutas f WHERE f.dia_id = l.dia_id AND f.tatame = l.tatame AND f.ordem < l.ordem AND f.vencedor_id IS NULL) AS a_frente,
            """) + """

            WHERE (a1.usuario_id = @usuarioId OR a2.usuario_id = @usuarioId) AND (l.metodo IS NULL OR l.metodo <> 'BYE')
            ORDER BY l.previsto DESC
            """, new { usuarioId })).ToList();
    }

    public Task GravarAsync(IEnumerable<Luta> lutas, IDbConnection con, IDbTransaction t) => con.ExecuteAsync("""
        INSERT INTO lutas (campeonato_id, categoria_id, fase, posicao, atleta1_id, atleta2_id, vencedor_id, metodo, dia_id, tatame, ordem, previsto)
        VALUES (@CampeonatoId, @CategoriaId, @Fase, @Posicao, @Atleta1Id, @Atleta2Id, @VencedorId, @Metodo, @DiaId, @Tatame, @Ordem, @Previsto)
        """, lutas, t);

    // FOR UPDATE segura as linhas até o fim da transação: dois mesários não gravam por cima um do outro.
    public async Task<List<Luta>> TravarChaveAsync(int lutaId, IDbConnection con, IDbTransaction t) => (await con.QueryAsync<Luta>("""
        SELECT l.*
        FROM lutas l
        INNER JOIN lutas esta ON esta.categoria_id = l.categoria_id
        WHERE esta.id = @lutaId
        FOR UPDATE
        """, new { lutaId }, t)).ToList();

    public Task AtualizarAsync(Luta luta, IDbConnection con, IDbTransaction t) => con.ExecuteAsync("""
        UPDATE lutas
        SET atleta1_id = @Atleta1Id, atleta2_id = @Atleta2Id, vencedor_id = @VencedorId, metodo = @Metodo,
            pontos1 = @Pontos1, pontos2 = @Pontos2, vantagens1 = @Vantagens1, vantagens2 = @Vantagens2,
            punicoes1 = @Punicoes1, punicoes2 = @Punicoes2, comecou = @Comecou
        WHERE id = @Id
        """, luta, t);

    /// <summary>Quem dos dois foi desclassificado na pesagem.</summary>
    public async Task<HashSet<int>> ForaAsync(int categoriaId, IDbConnection con, IDbTransaction t) =>
        (await con.QueryAsync<int>("SELECT atleta_id FROM inscricoes WHERE categoria_id = @categoriaId AND desclassificado", new { categoriaId }, t)).ToHashSet();

    public async Task SalvarCronogramaAsync(IEnumerable<Luta> lutas)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        await con.ExecuteAsync("UPDATE lutas SET dia_id = @DiaId, tatame = @Tatame, ordem = @Ordem, previsto = @Previsto WHERE id = @Id", lutas, t);
        await t.CommitAsync();
    }

    /// <summary>Passa a luta para o fim da fila de outro tatame, no mesmo dia.</summary>
    public async Task MudarTatameAsync(Luta luta, int tatame)
    {
        await using var con = await banco.AbrirAsync();
        var ultima = await con.ExecuteScalarAsync<int?>("SELECT MAX(ordem) FROM lutas WHERE dia_id = @DiaId AND tatame = @tatame", new { luta.DiaId, tatame }) ?? 0;
        await con.ExecuteAsync("UPDATE lutas SET tatame = @tatame, ordem = @ordem WHERE id = @Id", new { luta.Id, tatame, ordem = ultima + 1 });
    }

    public async Task ApagarDoCampeonatoAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("DELETE FROM lutas WHERE campeonato_id = @campeonatoId", new { campeonatoId });
    }

    // ---------- Pódio ----------

    // Quem ganhou a final leva ouro, quem perdeu leva prata, e os dois que perderam a semifinal levam bronze.
    // Quem foi desclassificado na pesagem não leva medalha.
    private const string Medalhas = """
        WITH todas AS (
            SELECT categoria_id, 'Ouro' AS tipo, vencedor_id AS atleta_id, metodo
            FROM lutas WHERE campeonato_id = @campeonatoId AND fase = 1 AND vencedor_id IS NOT NULL
            UNION ALL
            SELECT categoria_id, CASE fase WHEN 1 THEN 'Prata' ELSE 'Bronze' END,
                   CASE WHEN vencedor_id = atleta1_id THEN atleta2_id ELSE atleta1_id END, metodo
            FROM lutas WHERE campeonato_id = @campeonatoId AND fase IN (1, 2) AND vencedor_id IS NOT NULL AND metodo <> 'BYE'
        ), medalhas AS (
            SELECT t.*
            FROM todas t
            INNER JOIN inscricoes i ON i.categoria_id = t.categoria_id AND i.atleta_id = t.atleta_id
            WHERE NOT i.desclassificado
        )
        """;

    public async Task<IEnumerable<Medalha>> PodioAsync(int campeonatoId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Medalha>(Medalhas + """

            SELECT g.id AS categoria_id, g.nome AS categoria, g.faixa, m.tipo, at.id AS atleta_id, at.nome AS atleta, ac.nome AS academia
            FROM medalhas m
            INNER JOIN categorias g ON g.id = m.categoria_id
            INNER JOIN atletas at   ON at.id = m.atleta_id
            INNER JOIN academias ac ON ac.id = at.academia_id
            ORDER BY g.idade_min, g.sexo DESC, g.faixa, g.absoluto, g.peso_max IS NULL, g.peso_max, g.id,
                     CASE m.tipo WHEN 'Ouro' THEN 1 WHEN 'Prata' THEN 2 ELSE 3 END, at.nome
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

    /// <summary>As lutas que o atleta já fez, em todos os campeonatos publicados.</summary>
    public async Task<IEnumerable<Historico>> HistoricoAsync(int atletaId)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Historico>("""
            SELECT l.id AS luta_id, l.campeonato_id, c.nome AS campeonato, l.previsto, g.nome AS categoria, g.faixa, l.fase, l.metodo,
                   l.vencedor_id = @atletaId AS venceu, o.id AS adversario_id, o.nome AS adversario,
                   CASE WHEN l.atleta1_id = @atletaId THEN l.pontos1 ELSE l.pontos2 END AS pontos,
                   CASE WHEN l.atleta1_id = @atletaId THEN l.pontos2 ELSE l.pontos1 END AS pontos_dele
            FROM lutas l
            INNER JOIN categorias g  ON g.id = l.categoria_id
            INNER JOIN campeonatos c ON c.id = l.campeonato_id
            LEFT JOIN atletas o      ON o.id = CASE WHEN l.atleta1_id = @atletaId THEN l.atleta2_id ELSE l.atleta1_id END
            WHERE (l.atleta1_id = @atletaId OR l.atleta2_id = @atletaId) AND l.vencedor_id IS NOT NULL AND c.publicado
            ORDER BY l.previsto DESC, l.fase
            """, new { atletaId });
    }
}
