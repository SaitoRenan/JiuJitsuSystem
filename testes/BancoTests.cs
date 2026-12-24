using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;

namespace JiuJitsuSystem.Testes;

/// <summary>O que acontece com o banco quando o programa liga.</summary>
public class BancoTests : IAsyncLifetime
{
    private readonly string _servidor = (Environment.GetEnvironmentVariable("TESTE_BANCO") ?? "Server=localhost;User=root;Password=").TrimEnd(';');
    private readonly string _nome = $"teste_{Guid.NewGuid():N}";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var con = new MySqlConnection(_servidor);
        await con.ExecuteAsync($"DROP DATABASE IF EXISTS `{_nome}`");
    }

    private WebApplicationFactory<Program> Ligar(bool exemplo) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseSetting("ConnectionStrings:Banco", $"{_servidor};Database={_nome}");
        b.UseSetting("DadosDeExemplo", exemplo.ToString());
        b.UseSetting("Demonstracao", exemplo.ToString());
    });

    [Fact]
    public async Task Os_dados_de_exemplo_mostram_um_campeonato_em_cada_momento()
    {
        await using var programa = Ligar(exemplo: true);
        var site = programa.CreateClient();
        var campeonatos = await site.GetFromJsonAsync<JsonElement>("/api/campeonatos");
        Assert.Equal(["Em andamento", "Encerrado", "Inscrições abertas"], campeonatos.EnumerateArray().Select(c => c.GetProperty("situacao").GetString()).Order());
        Assert.Equal(72, (await site.GetFromJsonAsync<JsonElement>("/api/atletas")).GetArrayLength());

        // As contas públicas funcionam e não podem ser mudadas.
        foreach (var login in new[] { "mesa", "atleta" }) (await site.PostAsJsonAsync("/api/entrar", new { login, senha = "visitante" })).EnsureSuccessStatusCode();
        Assert.Equal(2, (await site.GetFromJsonAsync<JsonElement>("/api/atletas/meus")).GetArrayLength());
        Assert.False((await site.PutAsJsonAsync("/api/conta/senha", new { atual = "visitante", nova = "outra-senha" })).IsSuccessStatusCode);
    }

    [Fact]
    public async Task As_tabelas_da_versao_1_ficam_guardadas()
    {
        await using var con = new MySqlConnection(_servidor);
        await con.ExecuteAsync($"CREATE DATABASE `{_nome}`");
        await con.ExecuteAsync($"""
            USE `{_nome}`;
            CREATE TABLE academias (id INT PRIMARY KEY, nome VARCHAR(80), professor VARCHAR(80));
            CREATE TABLE categorias (id INT PRIMARY KEY, nome VARCHAR(40), peso_min DECIMAL(5, 2), peso_max DECIMAL(5, 2));
            CREATE TABLE atletas (id INT PRIMARY KEY, nome VARCHAR(80), academia_id INT, CONSTRAINT fk_atleta_academia FOREIGN KEY (academia_id) REFERENCES academias (id));
            CREATE TABLE campeonatos (id INT PRIMARY KEY); CREATE TABLE inscricoes (id INT PRIMARY KEY);
            CREATE TABLE lutas (id INT PRIMARY KEY); CREATE TABLE usuarios (id INT PRIMARY KEY);
            INSERT INTO academias VALUES (1, 'Antiga', 'Professor'); INSERT INTO atletas VALUES (1, 'Guardado', 1);
            """);

        await using var programa = Ligar(exemplo: false);
        Assert.Equal(0, (await programa.CreateClient().GetFromJsonAsync<JsonElement>("/api/atletas")).GetArrayLength());
        Assert.Equal("Guardado", await con.ExecuteScalarAsync<string>($"SELECT nome FROM `{_nome}`.v1_atletas"));
    }
}
