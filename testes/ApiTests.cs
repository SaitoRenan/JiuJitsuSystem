using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JiuJitsuSystem.Testes;

/// <summary>
/// Liga o programa inteiro, com um banco de verdade, e usa a API como a tela usa.
/// Precisa da variável TESTE_BANCO, por exemplo: Server=localhost;User=root;Password=
/// </summary>
public class ApiTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _programa;
    private readonly HttpClient _visitante;
    private readonly HttpClient _admin;

    public ApiTests()
    {
        var servidor = Environment.GetEnvironmentVariable("TESTE_BANCO") ?? "Server=localhost;User=root;Password=";
        _programa = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Banco", $"{servidor.TrimEnd(';')};Database=teste_{Guid.NewGuid():N}");
            b.UseSetting("Admin:Senha", "senha-do-teste");
            b.UseSetting("DadosDeExemplo", "false");
        });
        _visitante = _programa.CreateClient();
        _admin = _programa.CreateClient();
    }

    public async Task InitializeAsync() =>
        (await _admin.PostAsJsonAsync("/api/entrar", new { usuario = "admin", senha = "senha-do-teste" })).EnsureSuccessStatusCode();

    public async Task DisposeAsync()
    {
        // Apaga o banco que só existiu para este teste.
        var banco = (Banco.BancoDeDados)_programa.Services.GetService(typeof(Banco.BancoDeDados))!;
        await using (var con = await banco.AbrirAsync())
        {
            var comando = con.CreateCommand();
            comando.CommandText = $"DROP DATABASE `{con.Database}`";
            await comando.ExecuteNonQueryAsync();
        }
        await _programa.DisposeAsync();
    }

    private async Task<JsonElement> Ler(string caminho) => await _visitante.GetFromJsonAsync<JsonElement>("/api/" + caminho);

    private static async Task<string> Erro(HttpResponseMessage r, HttpStatusCode esperado)
    {
        Assert.Equal(esperado, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("erro").GetString()!;
    }

    private async Task<int> NovoCampeonato(params int[] atletas)
    {
        var r = await _admin.PostAsJsonAsync("/api/campeonatos", new { nome = "Copa", cidade = "Ji-Paraná", data = "2027-03-20" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        if (atletas.Length > 0) (await _admin.PostAsJsonAsync($"/api/campeonatos/{id}/inscricoes", new { atletaIds = atletas })).EnsureSuccessStatusCode();
        return id;
    }

    [Fact]
    public async Task Os_dados_da_versao_de_console_vieram_para_o_banco()
    {
        var atletas = await Ler("atletas");
        Assert.Equal(48, atletas.GetArrayLength());

        var lucas = atletas.EnumerateArray().Single(a => a.GetProperty("nome").GetString() == "Lucas Andrade");
        Assert.Equal("Peso Leve", lucas.GetProperty("categoria").GetString()); // 72,5 kg
        Assert.Equal("Marcio Frank", lucas.GetProperty("academia").GetString());
        Assert.All((await Ler("academias")).EnumerateArray(), a => Assert.Equal(12, a.GetProperty("atletas").GetInt32()));

        // Achou mesmo escrevendo com letra minúscula.
        Assert.Equal(1, (await Ler("atletas?busca=lucas&faixa=Azul&academiaId=1")).GetArrayLength());
        Assert.Contains("Lucas Andrade;", await _visitante.GetStringAsync("/api/atletas/csv"));
    }

    [Fact]
    public async Task Visitante_le_mas_nao_muda_nada()
    {
        await Erro(await _visitante.PostAsJsonAsync("/api/academias", new { nome = "X", professor = "Y" }), HttpStatusCode.Unauthorized);
        await Erro(await _visitante.DeleteAsync("/api/atletas/1"), HttpStatusCode.Unauthorized);
        await Erro(await _visitante.PostAsJsonAsync("/api/entrar", new { usuario = "admin", senha = "errada" }), HttpStatusCode.Unauthorized);
        await Erro(await _visitante.PostAsJsonAsync("/api/entrar", new { usuario = "ninguem", senha = "errada" }), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cadastros_conferem_os_dados()
    {
        object Atleta(string nome = "Novo", string nascimento = "2000-05-10", double peso = 80, string faixa = "Azul", int academiaId = 1) => new { nome, nascimento, peso, faixa, academiaId };

        Assert.Equal("Escreva o nome do atleta.", await Erro(await _admin.PostAsJsonAsync("/api/atletas", Atleta(nome: "")), HttpStatusCode.BadRequest));
        Assert.Contains("peso", await Erro(await _admin.PostAsJsonAsync("/api/atletas", Atleta(peso: 5)), HttpStatusCode.BadRequest));
        Assert.Contains("faixa", await Erro(await _admin.PostAsJsonAsync("/api/atletas", Atleta(faixa: "Verde")), HttpStatusCode.BadRequest));
        Assert.Contains("nascimento", await Erro(await _admin.PostAsJsonAsync("/api/atletas", Atleta(nascimento: "2090-01-01")), HttpStatusCode.BadRequest));
        Assert.Contains("academia", await Erro(await _admin.PostAsJsonAsync("/api/atletas", Atleta(academiaId: 999)), HttpStatusCode.BadRequest));
        Assert.Contains("Já existe", await Erro(await _admin.PostAsJsonAsync("/api/academias", new { nome = "Legado", professor = "Outro" }), HttpStatusCode.Conflict));
        Assert.Contains("sendo usado", await Erro(await _admin.DeleteAsync("/api/academias/1"), HttpStatusCode.Conflict));

        // Texto com aspas e SQL é só texto.
        const string nome = "Robert'); DROP TABLE atletas;--";
        var r = await _admin.PostAsJsonAsync("/api/atletas", Atleta(nome: nome, peso: 57.1));
        var id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var salvo = (await Ler("atletas?busca=DROP%20TABLE")).EnumerateArray().Single();
        Assert.Equal(nome, salvo.GetProperty("nome").GetString());
        Assert.Equal("Peso Galo", salvo.GetProperty("categoria").GetString()); // 57,1 é o limite do Galo

        Assert.Equal(HttpStatusCode.NoContent, (await _admin.PutAsJsonAsync($"/api/atletas/{id}", Atleta(nome: "Zulmiro", peso: 57.2))).StatusCode);
        Assert.Equal("Peso Pluma", (await Ler("atletas?busca=Zulmiro&faixa=Azul")).EnumerateArray().Single().GetProperty("categoria").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await _admin.DeleteAsync($"/api/atletas/{id}")).StatusCode);
        await Erro(await _admin.DeleteAsync($"/api/atletas/{id}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Campeonato_do_comeco_ao_podio()
    {
        // Quatro atletas do Peso Leve, faixa azul: 1 e 9 da Marcio Frank, 13 da Olímpio, 25 da Legado.
        var id = await NovoCampeonato(1, 9, 13, 25);
        Assert.Equal("Inscrições", (await Ler($"campeonatos/{id}")).GetProperty("situacao").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await _admin.PostAsync($"/api/campeonatos/{id}/chaves", null)).StatusCode);
        Assert.Contains("já foram geradas", await Erro(await _admin.PostAsJsonAsync($"/api/campeonatos/{id}/inscricoes", new { atletaIds = new[] { 21 } }), HttpStatusCode.Conflict));

        var lutas = (await Ler($"campeonatos/{id}/lutas")).EnumerateArray().ToList();
        Assert.Equal([2, 2, 1], lutas.Select(l => l.GetProperty("fase").GetInt32()));
        int Id(JsonElement l) => l.GetProperty("id").GetInt32();
        int Atleta(JsonElement l, int n) => l.GetProperty($"atleta{n}Id").GetInt32();
        Task<HttpResponseMessage> Resultado(JsonElement l, int vencedor, string metodo = "Finalização", int? p1 = null, int? p2 = null) =>
            _admin.PutAsJsonAsync($"/api/lutas/{Id(l)}/resultado", new { vencedorId = vencedor, metodo, pontos1 = p1, pontos2 = p2 });

        await Erro(await Resultado(lutas[2], 1), HttpStatusCode.Conflict);                                      // a final ainda não tem atletas
        await Erro(await Resultado(lutas[0], 48), HttpStatusCode.BadRequest);                                   // não está na luta
        await Erro(await Resultado(lutas[0], Atleta(lutas[0], 1), "Pontos", 0, 4), HttpStatusCode.BadRequest);  // venceu com menos pontos

        Assert.Equal(HttpStatusCode.NoContent, (await Resultado(lutas[0], Atleta(lutas[0], 1), "Pontos", 4, 2)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Resultado(lutas[1], Atleta(lutas[1], 2))).StatusCode);
        await Erro(await Resultado(lutas[0], Atleta(lutas[0], 2)), HttpStatusCode.Conflict);                     // já tem resultado

        var final = (await Ler($"campeonatos/{id}/lutas")).EnumerateArray().Last();
        Assert.Equal((Atleta(lutas[0], 1), Atleta(lutas[1], 2)), (Atleta(final, 1), Atleta(final, 2)));
        Assert.Equal(HttpStatusCode.NoContent, (await Resultado(final, Atleta(final, 1))).StatusCode);
        Assert.Contains("luta seguinte", await Erro(await _admin.DeleteAsync($"/api/lutas/{Id(lutas[0])}/resultado"), HttpStatusCode.Conflict));

        var podio = await Ler($"campeonatos/{id}/podio");
        Assert.Equal(["Ouro", "Prata", "Bronze", "Bronze"], podio.GetProperty("medalhas").EnumerateArray().Select(m => m.GetProperty("tipo").GetString()));
        Assert.Equal(9 + 3 + 1 + 1, podio.GetProperty("ranking").EnumerateArray().Sum(r => r.GetProperty("pontos").GetInt32()));
        Assert.Equal("Encerrado", (await Ler($"campeonatos/{id}")).GetProperty("situacao").GetString());

        // Desfaz a final: o campeonato volta a ficar em andamento.
        Assert.Equal(HttpStatusCode.NoContent, (await _admin.DeleteAsync($"/api/lutas/{Id(final)}/resultado")).StatusCode);
        Assert.Equal("Em andamento", (await Ler($"campeonatos/{id}")).GetProperty("situacao").GetString());
        await Erro(await _admin.DeleteAsync($"/api/campeonatos/{id}/chaves"), HttpStatusCode.Conflict);
        await Erro(await _admin.DeleteAsync("/api/atletas/1"), HttpStatusCode.Conflict);                         // está em um campeonato
        Assert.Equal(HttpStatusCode.NoContent, (await _admin.DeleteAsync($"/api/campeonatos/{id}")).StatusCode);
    }

    [Fact]
    public async Task O_campeonato_guarda_o_peso_e_a_faixa_do_dia()
    {
        var id = await NovoCampeonato(1);
        (await _admin.PutAsJsonAsync("/api/atletas/1", new { nome = "Lucas Andrade", nascimento = "2002-02-02", peso = 99, faixa = "Roxa", academiaId = 1 })).EnsureSuccessStatusCode();

        var i = (await Ler($"campeonatos/{id}/inscricoes")).EnumerateArray().Single();
        Assert.Equal(("Azul", "Peso Leve"), (i.GetProperty("faixa").GetString(), i.GetProperty("categoria").GetString()));

        // Atleta sozinho leva ouro, mas não dá ponto para a academia.
        (await _admin.PostAsync($"/api/campeonatos/{id}/chaves", null)).EnsureSuccessStatusCode();
        var linha = (await Ler($"campeonatos/{id}/podio")).GetProperty("ranking").EnumerateArray().Single();
        Assert.Equal((1, 0), (linha.GetProperty("ouro").GetInt32(), linha.GetProperty("pontos").GetInt32()));
    }

    [Fact]
    public async Task Dois_mesarios_ao_mesmo_tempo_so_um_resultado_vale()
    {
        var id = await NovoCampeonato(1, 13);
        (await _admin.PostAsync($"/api/campeonatos/{id}/chaves", null)).EnsureSuccessStatusCode();
        var luta = (await Ler($"campeonatos/{id}/lutas")).EnumerateArray().Single().GetProperty("id").GetInt32();

        var respostas = await Task.WhenAll(new[] { 1, 13 }.Select(v => _admin.PutAsJsonAsync($"/api/lutas/{luta}/resultado", new { vencedorId = v, metodo = "Finalização" })));
        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Conflict);
    }
}
