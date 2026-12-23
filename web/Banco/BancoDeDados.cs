using System.Data;
using Dapper;
using MySqlConnector;

namespace JiuJitsuSystem.Banco;

/// <summary>Abre conexões com o MySQL/MariaDB. Quem abre fecha, com "using".</summary>
public class BancoDeDados(string conexao)
{
    public async Task<MySqlConnection> AbrirAsync()
    {
        var con = new MySqlConnection(Conexao);
        await con.OpenAsync();
        return con;
    }

    // Só muda no primeiro uso, quando a pessoa informa a senha do MySQL na tela.
    public string Conexao { get; set; } = conexao;

    public static void ConfigurarDapper()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true; // academia_id -> AcademiaId
        SqlMapper.AddTypeHandler(new DataSemHora());
    }

    // Ensina o Dapper a ler e gravar DateOnly (uma data sem hora).
    private class DataSemHora : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object valor) => valor is DateOnly d ? d : DateOnly.FromDateTime((DateTime)valor);
        public override void SetValue(IDbDataParameter parametro, DateOnly valor)
        {
            parametro.DbType = DbType.Date;
            parametro.Value = valor.ToDateTime(TimeOnly.MinValue);
        }
    }
}
