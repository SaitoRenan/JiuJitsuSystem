using System.Data;
using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Repositories;

public class CampeonatoRepository(BancoDeDados banco)
{
    // Os números vêm de subconsultas: um JOIN com inscrições e lutas ao mesmo tempo contaria repetido.
    private const string Selecionar = """
        SELECT c.*,
               (SELECT MIN(d.inicio) FROM dias d WHERE d.campeonato_id = c.id) AS inicio,
               (SELECT MAX(d.inicio) FROM dias d WHERE d.campeonato_id = c.id) AS fim,
               (SELECT COUNT(*) FROM categorias g WHERE g.campeonato_id = c.id) AS categorias,
               (SELECT COUNT(DISTINCT i.atleta_id) FROM inscricoes i INNER JOIN categorias g ON g.id = i.categoria_id
                WHERE g.campeonato_id = c.id AND i.pagamento = 'Confirmado') AS inscritos,
               (SELECT COUNT(*) FROM lutas l WHERE l.campeonato_id = c.id AND (l.metodo IS NULL OR l.metodo <> 'BYE')) AS lutas,
               (SELECT COUNT(*) FROM lutas l WHERE l.campeonato_id = c.id AND l.metodo <> 'BYE') AS lutas_feitas,
               EXISTS (SELECT 1 FROM lutas l WHERE l.campeonato_id = c.id) AS tem_chaves
        FROM campeonatos c
        """;

    public async Task<List<Campeonato>> ListarAsync()
    {
        await using var con = await banco.AbrirAsync();
        return (await con.QueryAsync<Campeonato>(Selecionar + " ORDER BY inicio DESC, c.id DESC")).ToList();
    }

    public async Task<Campeonato?> BuscarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        var c = await con.QuerySingleOrDefaultAsync<Campeonato>(Selecionar + " WHERE c.id = @id", new { id });
        if (c is not null) c.Dias = (await con.QueryAsync<Dia>("SELECT * FROM dias WHERE campeonato_id = @id ORDER BY inicio, id", new { id })).ToList();
        return c;
    }

    public async Task<int> CriarAsync(CampeonatoPedido c)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteScalarAsync<int>("""
            INSERT INTO campeonatos (nome, cidade, local, descricao, contato, inscricoes_ate, valor, chave_pix, recebedor)
            VALUES (@Nome, @Cidade, @Local, @Descricao, @Contato, @InscricoesAte, @Valor, @ChavePix, @Recebedor);
            SELECT LAST_INSERT_ID();
            """, SemNulos(c));
    }

    public async Task AlterarAsync(int id, CampeonatoPedido c)
    {
        await using var con = await banco.AbrirAsync();
        var p = SemNulos(c);
        p.Add("id", id);
        await con.ExecuteAsync("""
            UPDATE campeonatos
            SET nome = @Nome, cidade = @Cidade, local = @Local, descricao = @Descricao, contato = @Contato,
                inscricoes_ate = @InscricoesAte, valor = @Valor, chave_pix = @ChavePix, recebedor = @Recebedor
            WHERE id = @id
            """, p);
    }

    private static DynamicParameters SemNulos(CampeonatoPedido c) => new(new
    {
        c.Nome, c.Cidade, Local = c.Local ?? "", Descricao = c.Descricao ?? "", Contato = c.Contato ?? "",
        c.InscricoesAte, c.Valor, ChavePix = c.ChavePix?.Trim() ?? "", Recebedor = c.Recebedor?.Trim() ?? ""
    });

    public async Task PublicarAsync(int id, bool publicado)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("UPDATE campeonatos SET publicado = @publicado WHERE id = @id", new { id, publicado });
    }

    // ON DELETE CASCADE nas tabelas: dias, categorias, inscrições e lutas vão junto.
    public async Task<bool> ApagarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.ExecuteAsync("DELETE FROM campeonatos WHERE id = @id", new { id }) > 0;
    }

    /// <summary>Segura o campeonato até o fim da transação: ninguém se inscreve enquanto as chaves são sorteadas.</summary>
    public static Task TravarAsync(int id, IDbConnection con, IDbTransaction t) =>
        con.ExecuteScalarAsync<int>("SELECT id FROM campeonatos WHERE id = @id FOR UPDATE", new { id }, t);

    /// <summary>Muda os dias que já existem, cria os novos e apaga os que sobraram. Assim as categorias continuam no dia delas.</summary>
    public async Task SalvarDiasAsync(int id, List<DiaPedido> dias)
    {
        await using var con = await banco.AbrirAsync();
        await using var t = await con.BeginTransactionAsync();
        var antigos = (await con.QueryAsync<int>("SELECT id FROM dias WHERE campeonato_id = @id ORDER BY inicio, id", new { id }, t)).ToList();
        for (var i = 0; i < dias.Count; i++)
        {
            if (i < antigos.Count) await con.ExecuteAsync("UPDATE dias SET inicio = @Inicio, tatames = @Tatames WHERE id = @diaId", new { dias[i].Inicio, dias[i].Tatames, diaId = antigos[i] }, t);
            else await con.ExecuteAsync("INSERT INTO dias (campeonato_id, inicio, tatames) VALUES (@id, @Inicio, @Tatames)", new { id, dias[i].Inicio, dias[i].Tatames }, t);
        }
        foreach (var diaId in antigos.Skip(dias.Count)) await con.ExecuteAsync("DELETE FROM dias WHERE id = @diaId", new { diaId }, t);
        await t.CommitAsync();
    }
}
