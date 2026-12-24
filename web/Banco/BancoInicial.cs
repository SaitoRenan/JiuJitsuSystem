using Dapper;
using JiuJitsuSystem.Services;
using MySqlConnector;

namespace JiuJitsuSystem.Banco;

/// <summary>Prepara o banco quando o programa liga: cria o que falta e nunca apaga nada.</summary>
public class BancoInicial(BancoDeDados banco, UsuarioService usuarios, ExemploService exemplo, IConfiguration config, ILogger<BancoInicial> log)
{
    public async Task PrepararAsync()
    {
        await CriarBancoAsync();
        await using var con = await banco.AbrirAsync();
        await GuardarVersao1Async(con);
        await con.ExecuteAsync(LerSql("01-tabelas.sql"));

        var senha = config["Admin:Senha"];
        if (!string.IsNullOrWhiteSpace(senha)) await usuarios.GarantirAsync(config["Admin:Usuario"] ?? "admin", "Organização", senha, "admin");
        else log.LogWarning("Admin:Senha não foi definida. O site abre, mas ninguém consegue entrar como administrador.");

        if (await con.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM academias") == 0 && config.GetValue("DadosDeExemplo", true))
        {
            await con.ExecuteAsync(LerSql("02-dados.sql"));
            await exemplo.CriarAsync();
            log.LogInformation("Banco criado com os dados de exemplo.");
        }
        if (usuarios.Demonstracao) await CriarContasDaDemonstracaoAsync(con);
    }

    // As contas públicas de quem só quer testar: uma da mesa e uma de atleta, com dois atletas no nome dela.
    private async Task CriarContasDaDemonstracaoAsync(MySqlConnection con)
    {
        await usuarios.GarantirAsync("mesa", "Mesa do tatame", "visitante", "mesa");
        var id = await usuarios.GarantirAsync("atleta", "Lucas Andrade", "visitante", "atleta");
        await con.ExecuteAsync("UPDATE atletas SET usuario_id = @id WHERE nome IN ('Lucas Andrade', 'Miguel Arantes')", new { id });
    }

    /// <summary>
    /// Quem já usava a versão 1 tem tabelas com os mesmos nomes e outras colunas.
    /// Elas não são apagadas: ganham "v1_" na frente do nome e ficam guardadas no banco.
    /// </summary>
    private async Task GuardarVersao1Async(MySqlConnection con)
    {
        const string temColuna = "SELECT COUNT(*) FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tabela AND column_name = @coluna";
        var ehVersao1 = await con.ExecuteScalarAsync<int>(temColuna, new { tabela = "categorias", coluna = "peso_min" }) > 0;
        if (!ehVersao1) return;
        var tabelas = new[] { "lutas", "inscricoes", "campeonatos", "atletas", "categorias", "academias", "usuarios" };
        await con.ExecuteAsync("RENAME TABLE " + string.Join(", ", tabelas.Select(t => $"{t} TO v1_{t}")));
        log.LogWarning("As tabelas da versão 1 foram guardadas com v1_ na frente do nome.");
    }

    private async Task CriarBancoAsync()
    {
        var c = new MySqlConnectionStringBuilder(banco.Conexao);
        var nome = c.Database;
        c.Database = "";
        await using var con = new MySqlConnection(c.ConnectionString);
        await con.OpenAsync();
        await con.ExecuteAsync($"CREATE DATABASE IF NOT EXISTS `{nome.Replace("`", "")}` CHARACTER SET utf8mb4");
    }

    // Os arquivos .sql vão junto dentro do programa (EmbeddedResource no .csproj).
    private static string LerSql(string arquivo)
    {
        var tipo = typeof(BancoInicial);
        using var fluxo = tipo.Assembly.GetManifestResourceStream($"{tipo.Namespace}.{arquivo}")!;
        return new StreamReader(fluxo).ReadToEnd();
    }
}
