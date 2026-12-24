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
    private const string Senha = "senha-do-teste";
    private readonly WebApplicationFactory<Program> _programa;
    private readonly HttpClient _visitante, _admin, _mesa, _ana, _bia;
    private readonly int _ano = DateTime.Today.AddDays(60).Year; // o ano do campeonato dos testes
    private int _academia1, _academia2;

    public ApiTests()
    {
        var servidor = Environment.GetEnvironmentVariable("TESTE_BANCO") ?? "Server=localhost;User=root;Password=";
        _programa = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Banco", $"{servidor.TrimEnd(';')};Database=teste_{Guid.NewGuid():N}");
            b.UseSetting("Admin:Senha", Senha);
            b.UseSetting("DadosDeExemplo", "false");
        });
        (_visitante, _admin, _mesa, _ana, _bia) = (_programa.CreateClient(), _programa.CreateClient(), _programa.CreateClient(), _programa.CreateClient(), _programa.CreateClient());
    }

    public async Task InitializeAsync()
    {
        await Certo(_admin.PostAsJsonAsync("/api/entrar", new { login = "admin", senha = Senha }));
        await Certo(_admin.PostAsJsonAsync("/api/usuarios", new { nome = "Mesa", login = "mesa", senha = Senha, papel = "mesa" }));
        await Certo(_mesa.PostAsJsonAsync("/api/entrar", new { login = "mesa", senha = Senha }));
        await Certo(_ana.PostAsJsonAsync("/api/conta", new { nome = "Ana", email = "Ana@teste.com", senha = Senha }));
        await Certo(_bia.PostAsJsonAsync("/api/conta", new { nome = "Bia", email = "bia@teste.com", senha = Senha }));
        _academia1 = await Id(_admin.PostAsJsonAsync("/api/academias", new { nome = "Legado", professor = "Um" }));
        _academia2 = await Id(_ana.PostAsJsonAsync("/api/academias", new { nome = "Olímpio", professor = "Dois" })); // o atleta também cria
    }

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

    // ---------- Ajudantes ----------

    private static async Task<HttpResponseMessage> Certo(Task<HttpResponseMessage> pedido)
    {
        var r = await pedido;
        Assert.True(r.IsSuccessStatusCode, $"{r.RequestMessage!.Method} {r.RequestMessage.RequestUri}: {(int)r.StatusCode} {await r.Content.ReadAsStringAsync()}");
        return r;
    }

    private static async Task<int> Id(Task<HttpResponseMessage> pedido) => (await (await Certo(pedido)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

    private static async Task<string> Erro(Task<HttpResponseMessage> pedido, HttpStatusCode esperado)
    {
        var r = await pedido;
        Assert.Equal(esperado, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("erro").GetString()!;
    }

    private static async Task<List<JsonElement>> Lista(HttpClient quem, string caminho) => (await quem.GetFromJsonAsync<JsonElement>("/api/" + caminho)).EnumerateArray().ToList();
    private static int N(JsonElement e, string campo) => e.GetProperty(campo).GetInt32();
    private static string? T(JsonElement e, string campo) => e.GetProperty(campo).GetString();

    private object Atleta(string nome = "Novo", int idade = 25, double peso = 74, string faixa = "Azul", int academia = 0, string sexo = "Masculino", string responsavel = "") =>
        new { nome, sexo, nascimento = $"{_ano - idade}-01-10", peso, faixa, academiaId = academia == 0 ? _academia1 : academia, telefone = "69 99999-0000", responsavel };

    private Task<int> NovoAtleta(HttpClient dono, string nome, int academia = 0, double peso = 74) => Id(dono.PostAsJsonAsync("/api/atletas", Atleta(nome, academia: academia, peso: peso)));

    /// <summary>Um campeonato publicado, com as categorias do adulto azul.</summary>
    private async Task<int> Aberto(double valor = 0, int inscricoesEm = 30, int tatames = 2)
    {
        var dia = DateTime.Today.AddDays(60);
        var id = await Id(_admin.PostAsJsonAsync("/api/campeonatos", new { nome = "Copa", cidade = "Ji-Paraná", inscricoesAte = DateTime.Today.AddDays(inscricoesEm).ToString("yyyy-MM-dd"), valor, chavePix = "a@a.com", recebedor = "Copa" }));
        await Certo(_admin.PutAsJsonAsync($"/api/campeonatos/{id}/dias", new { dias = new[] { new { inicio = dia.ToString("yyyy-MM-dd") + "T08:00", tatames } } }));
        await Certo(_admin.PostAsJsonAsync($"/api/campeonatos/{id}/categorias/gerar", new { classes = new[] { "Adulto" }, sexos = new[] { "Masculino" }, faixas = new[] { "Azul" }, absoluto = true }));
        await Certo(_admin.PostAsync($"/api/campeonatos/{id}/publicar", null));
        return id;
    }

    private static async Task<int> Categoria(HttpClient quem, int campeonato, int atleta, bool absoluto = false) =>
        N((await Lista(quem, $"campeonatos/{campeonato}/opcoes/{atleta}")).First(o => o.GetProperty("absoluto").GetBoolean() == absoluto), "id");

    private static async Task Inscrever(HttpClient quem, int campeonato, params int[] atletas)
    {
        foreach (var a in atletas)
            await Certo(quem.PostAsJsonAsync($"/api/campeonatos/{campeonato}/inscricoes", new { atletaId = a, categoriaIds = new[] { await Categoria(quem, campeonato, a) } }));
    }

    private Task<HttpResponseMessage> Resultado(JsonElement luta, int vencedor, string metodo = "Finalização", int p1 = 0, int p2 = 0, int v1 = 0, int v2 = 0) =>
        _mesa.PutAsJsonAsync($"/api/lutas/{N(luta, "id")}/resultado", new { vencedorId = vencedor, metodo, placar = new { pontos1 = p1, pontos2 = p2, vantagens1 = v1, vantagens2 = v2, punicoes1 = 0, punicoes2 = 0 } });

    // ---------- Quem pode o quê ----------

    [Fact]
    public async Task Cada_conta_so_faz_o_que_pode()
    {
        var id = await Aberto();
        var daAna = await NovoAtleta(_ana, "Atleta da Ana");

        // O visitante lê, mas não muda nada.
        await Erro(_visitante.PostAsJsonAsync("/api/academias", new { nome = "X", professor = "Y" }), HttpStatusCode.Unauthorized);
        await Erro(_visitante.GetAsync("/api/atletas/meus"), HttpStatusCode.Unauthorized);
        await Erro(_visitante.PostAsJsonAsync("/api/entrar", new { login = "admin", senha = "errada" }), HttpStatusCode.Unauthorized);

        // O atleta não mexe no campeonato, e a mesa não sorteia nem vê as contas.
        await Erro(_ana.PostAsync($"/api/campeonatos/{id}/chaves", null), HttpStatusCode.Forbidden);
        await Erro(_ana.DeleteAsync($"/api/campeonatos/{id}"), HttpStatusCode.Forbidden);
        await Erro(_ana.GetAsync($"/api/campeonatos/{id}/inscricoes/csv"), HttpStatusCode.Forbidden);
        await Erro(_mesa.PostAsync($"/api/campeonatos/{id}/chaves", null), HttpStatusCode.Forbidden);
        await Erro(_mesa.GetAsync("/api/usuarios"), HttpStatusCode.Forbidden);

        // A Bia não mexe no atleta nem na inscrição da Ana.
        await Inscrever(_ana, id, daAna);
        var inscricao = N((await Lista(_ana, "inscricoes/minhas")).Single(), "id");
        await Erro(_bia.PutAsJsonAsync($"/api/atletas/{daAna}", Atleta("Roubado")), HttpStatusCode.NotFound);
        await Erro(_bia.DeleteAsync($"/api/inscricoes/{inscricao}"), HttpStatusCode.NotFound);
        await Erro(_bia.PostAsJsonAsync($"/api/campeonatos/{id}/inscricoes", new { atletaId = daAna, categoriaIds = new[] { 1 } }), HttpStatusCode.NotFound);

        // Telefone, peso e nascimento não saem para o público.
        foreach (var quem in new[] { _visitante, _bia })
        {
            Assert.DoesNotContain("99999", await quem.GetStringAsync("/api/atletas"));
            Assert.DoesNotContain("nascimento", await quem.GetStringAsync($"/api/atletas/{daAna}"));
            Assert.DoesNotContain("99999", await quem.GetStringAsync($"/api/campeonatos/{id}/inscricoes"));
        }
        Assert.Contains("99999", await _ana.GetStringAsync($"/api/atletas/{daAna}"));
    }

    [Fact]
    public async Task Contas_e_senhas()
    {
        await Erro(_visitante.PostAsJsonAsync("/api/conta", new { nome = "Outra", email = "ana@teste.com", senha = Senha }), HttpStatusCode.Conflict); // maiúscula não importa
        await Erro(_ana.PutAsJsonAsync("/api/conta/senha", new { atual = "errada", nova = "senha-nova-1" }), HttpStatusCode.BadRequest);
        await Certo(_ana.PutAsJsonAsync("/api/conta/senha", new { atual = Senha, nova = "senha-nova-1" }));
        await Certo(_visitante.PostAsJsonAsync("/api/entrar", new { login = "ana@teste.com", senha = "senha-nova-1" }));
        Assert.DoesNotContain("senha", (await _ana.GetStringAsync("/api/eu")).ToLower());

        // Conta apagada sai na hora, mesmo com o cookie guardado. A principal não pode ser apagada.
        var contas = await Lista(_admin, "usuarios");
        int IdDe(string login) => N(contas.Single(c => T(c, "login") == login), "id");
        await Certo(_admin.DeleteAsync($"/api/usuarios/{IdDe("bia@teste.com")}"));
        await Erro(_bia.GetAsync("/api/atletas/meus"), HttpStatusCode.Unauthorized);
        await Erro(_admin.DeleteAsync($"/api/usuarios/{IdDe("admin")}"), HttpStatusCode.Conflict);
    }

    // ---------- Cadastros ----------

    [Fact]
    public async Task Cadastro_de_atleta_confere_os_dados()
    {
        async Task Recusa(string trecho, object pedido) => Assert.Contains(trecho, await Erro(_ana.PostAsJsonAsync("/api/atletas", pedido), HttpStatusCode.BadRequest));
        await Recusa("Escreva o nome do atleta.", Atleta(nome: ""));
        await Recusa("peso", Atleta(peso: 5));
        await Recusa("faixa", Atleta(faixa: "Rosa"));
        await Recusa("academia", Atleta(academia: 999));
        await Recusa("nascimento", Atleta(idade: 2));
        await Recusa("16 anos", Atleta(idade: 10, faixa: "Azul", responsavel: "Mãe"));
        await Recusa("16 anos", Atleta(idade: 30, faixa: "Verde"));
        await Recusa("responsável", Atleta(idade: 10, faixa: "Cinza"));
        await Certo(_ana.PostAsJsonAsync("/api/atletas", Atleta(idade: 10, faixa: "Cinza", responsavel: "Mãe", peso: 34)));

        Assert.Contains("já está cadastrado", await Erro(_admin.PostAsJsonAsync("/api/academias", new { nome = "Legado", professor = "Outro" }), HttpStatusCode.Conflict));
        Assert.Contains("sendo usado", await Erro(_admin.DeleteAsync($"/api/academias/{_academia1}"), HttpStatusCode.Conflict));

        // Texto com aspas e SQL é só texto.
        const string nome = "Robert'); DROP TABLE atletas;--";
        var id = await Id(_admin.PostAsJsonAsync("/api/atletas", Atleta(nome: nome)));
        Assert.Equal(nome, T((await Lista(_admin, "atletas?busca=drop%20table")).Single(), "nome"));
        await Certo(_admin.DeleteAsync($"/api/atletas/{id}"));
        await Erro(_admin.DeleteAsync($"/api/atletas/{id}"), HttpStatusCode.NotFound);
    }

    // ---------- Montar o campeonato ----------

    [Fact]
    public async Task Rascunho_so_o_admin_ve_e_publicar_exige_o_que_falta()
    {
        var id = await Id(_admin.PostAsJsonAsync("/api/campeonatos", new { nome = "Copa", cidade = "Cacoal", inscricoesAte = DateTime.Today.AddDays(10).ToString("yyyy-MM-dd"), valor = 50 }));
        await Erro(_visitante.GetAsync($"/api/campeonatos/{id}"), HttpStatusCode.NotFound);
        await Erro(_visitante.GetAsync($"/api/campeonatos/{id}/categorias"), HttpStatusCode.NotFound);
        Assert.Empty(await Lista(_visitante, "campeonatos"));

        async Task Falta(string o) => Assert.Contains(o, await Erro(_admin.PostAsync($"/api/campeonatos/{id}/publicar", null), HttpStatusCode.Conflict));
        await Falta("dias");
        await Certo(_admin.PutAsJsonAsync($"/api/campeonatos/{id}/dias", new { dias = new[] { new { inicio = DateTime.Today.AddDays(5).ToString("yyyy-MM-dd") + "T08:00", tatames = 1 } } }));
        await Falta("categorias");
        await Certo(_admin.PostAsJsonAsync($"/api/campeonatos/{id}/categorias/gerar", new { classes = new[] { "Adulto" }, sexos = new[] { "Feminino" }, faixas = new[] { "Roxa" }, absoluto = false }));
        await Falta("primeiro dia"); // o prazo termina depois das lutas
        await Certo(_admin.PutAsJsonAsync($"/api/campeonatos/{id}/dias", new { dias = new[] { new { inicio = DateTime.Today.AddDays(20).ToString("yyyy-MM-dd") + "T08:00", tatames = 1 } } }));
        await Falta("Pix");
        await Certo(_admin.PutAsJsonAsync($"/api/campeonatos/{id}", new { nome = "Copa", cidade = "Cacoal", inscricoesAte = DateTime.Today.AddDays(10).ToString("yyyy-MM-dd"), valor = 50, chavePix = "a@a.com", recebedor = "Eu" }));
        await Certo(_admin.PostAsync($"/api/campeonatos/{id}/publicar", null));

        var publico = (await Lista(_visitante, "campeonatos")).Single();
        Assert.Equal(("Inscrições abertas", 8), (T(publico, "situacao"), N(publico, "categorias")));
    }

    // ---------- Inscrição ----------

    [Fact]
    public async Task Inscricao_do_pedido_ao_pagamento()
    {
        var id = await Aberto(valor: 80);
        var a = await NovoAtleta(_ana, "Lia", peso: 74);
        var (peso, absoluto) = (await Categoria(_ana, id, a), await Categoria(_ana, id, a, absoluto: true));
        Task<HttpResponseMessage> Pedir(params int[] categorias) => _ana.PostAsJsonAsync($"/api/campeonatos/{id}/inscricoes", new { atletaId = a, categoriaIds = categorias });

        var opcoes = await Lista(_ana, $"campeonatos/{id}/opcoes/{a}");
        Assert.Equal("Adulto masculino, Leve", T(opcoes[0], "nome"));       // até 76 kg
        Assert.DoesNotContain(opcoes, o => T(o, "nome")!.EndsWith("Pena")); // até 70 kg: não dá para descer
        var pena = N((await Lista(_visitante, $"campeonatos/{id}/categorias")).Single(c => T(c, "nome")!.EndsWith("Pena")), "id");
        await Erro(Pedir(pena), HttpStatusCode.BadRequest);
        Assert.Contains("também precisa", await Erro(Pedir(absoluto), HttpStatusCode.BadRequest));

        await Certo(Pedir(peso, absoluto));
        await Erro(Pedir(N(opcoes[1], "id")), HttpStatusCode.Conflict); // já está em uma categoria de peso
        Assert.Empty(await Lista(_visitante, $"campeonatos/{id}/inscricoes")); // sem pagar, ainda não aparece

        var minhas = await Lista(_ana, "inscricoes/minhas");
        Assert.Equal(["Pendente", "Pendente"], minhas.Select(i => T(i, "pagamento")));
        foreach (var i in minhas) await Certo(_ana.PostAsync($"/api/inscricoes/{N(i, "id")}/paguei", null));
        await Erro(_ana.PutAsJsonAsync($"/api/inscricoes/{N(minhas[0], "id")}/pagamento", new { confirmado = true }), HttpStatusCode.Forbidden); // ela mesma não confirma
        Assert.Contains("já foi paga", await Erro(_ana.DeleteAsync($"/api/inscricoes/{N(minhas[1], "id")}"), HttpStatusCode.Conflict));
        foreach (var i in minhas) await Certo(_admin.PutAsJsonAsync($"/api/inscricoes/{N(i, "id")}/pagamento", new { confirmado = true }));
        Assert.Equal(2, (await Lista(_visitante, $"campeonatos/{id}/inscricoes")).Count);

        // Corrigir: subir pode, descer não. O administrador encaixa onde quiser.
        var inscricao = N(minhas.Single(i => !i.GetProperty("absoluto").GetBoolean()), "id");
        await Certo(_ana.PutAsJsonAsync($"/api/inscricoes/{inscricao}/categoria", new { categoriaId = N(opcoes[1], "id") }));
        await Erro(_ana.PutAsJsonAsync($"/api/inscricoes/{inscricao}/categoria", new { categoriaId = pena }), HttpStatusCode.BadRequest);
        await Certo(_admin.PutAsJsonAsync($"/api/inscricoes/{inscricao}/categoria", new { categoriaId = pena }));
        Assert.Contains("Lia;", await _admin.GetStringAsync($"/api/campeonatos/{id}/inscricoes/csv"));
    }

    [Fact]
    public async Task Depois_do_prazo_so_a_organizacao_inscreve()
    {
        var id = await Aberto(inscricoesEm: -1);
        var a = await NovoAtleta(_ana, "Atrasada");
        var categoria = await Categoria(_ana, id, a);
        Assert.Contains("não estão abertas", await Erro(_ana.PostAsJsonAsync($"/api/campeonatos/{id}/inscricoes", new { atletaId = a, categoriaIds = new[] { categoria } }), HttpStatusCode.Conflict));
        await Inscrever(_admin, id, a);
        Assert.Contains("não estão abertas", await Erro(_ana.DeleteAsync($"/api/inscricoes/{N((await Lista(_ana, "inscricoes/minhas")).Single(), "id")}"), HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Juntar_categorias_de_quem_esta_sozinho()
    {
        var id = await Aberto(inscricoesEm: -1);
        await Inscrever(_admin, id, await NovoAtleta(_ana, "Leve", peso: 74), await NovoAtleta(_bia, "Médio", peso: 80));
        var ocupadas = (await Lista(_admin, $"campeonatos/{id}/categorias")).Where(c => N(c, "confirmados") == 1).ToList();
        Assert.Contains("Junte", await Erro(_admin.DeleteAsync($"/api/categorias/{N(ocupadas[0], "id")}"), HttpStatusCode.Conflict));

        await Certo(_admin.PostAsJsonAsync($"/api/categorias/{N(ocupadas[0], "id")}/juntar", new { destinoId = N(ocupadas[1], "id") }));
        await Certo(_admin.DeleteAsync($"/api/campeonatos/{id}/categorias/vazias"));
        Assert.Equal(2, N((await Lista(_admin, $"campeonatos/{id}/categorias")).Single(), "confirmados"));
    }

    // ---------- O dia das lutas ----------

    [Fact]
    public async Task Das_chaves_ao_podio()
    {
        var id = await Aberto(tatames: 1);
        var atletas = new List<int>();
        foreach (var (nome, academia) in new[] { ("Um", _academia1), ("Dois", _academia1), ("Três", _academia2), ("Quatro", _academia2) }) atletas.Add(await NovoAtleta(_ana, nome, academia));
        await Inscrever(_ana, id, [.. atletas]);
        await Certo(_admin.PostAsync($"/api/campeonatos/{id}/chaves", null));
        await Erro(_admin.PostAsync($"/api/campeonatos/{id}/chaves", null), HttpStatusCode.Conflict);
        Assert.Contains("já saíram", await Erro(_ana.DeleteAsync($"/api/inscricoes/{N((await Lista(_ana, "inscricoes/minhas"))[0], "id")}"), HttpStatusCode.Conflict));

        var lutas = await Lista(_visitante, $"campeonatos/{id}/lutas");
        Assert.Equal([2, 2, 1], lutas.Select(l => N(l, "fase")));
        Assert.Equal([1, 2, 3], lutas.Select(l => N(l, "ordem")));
        Assert.EndsWith("T08:00:00", T(lutas[0], "previsto"));
        Assert.All(lutas.Take(2), l => Assert.NotEqual(T(l, "academia1"), T(l, "academia2"))); // colegas só se encontram na final
        Assert.Equal(1, (await Lista(_ana, "lutas/minhas")).Count(l => N(l, "aFrente") == 1));
        int A(JsonElement l, int n) => N(l, $"atleta{n}Id");

        await Erro(Resultado(lutas[2], atletas[0]), HttpStatusCode.Conflict);                         // a final ainda não tem atletas
        await Erro(Resultado(lutas[0], 99999), HttpStatusCode.BadRequest);                            // não está na luta
        await Erro(Resultado(lutas[0], A(lutas[0], 1), "Pontos", 0, 4), HttpStatusCode.BadRequest);   // venceu com menos pontos
        await Erro(Resultado(lutas[0], A(lutas[0], 1), "Vantagens", 2, 2), HttpStatusCode.BadRequest); // sem vantagem a mais
        await Erro(_ana.PutAsJsonAsync($"/api/lutas/{N(lutas[0], "id")}/resultado", new { vencedorId = A(lutas[0], 1), metodo = "WO" }), HttpStatusCode.Forbidden);

        // O placar vai aparecendo para o público durante a luta.
        await Certo(_mesa.PutAsJsonAsync($"/api/lutas/{N(lutas[0], "id")}/placar", new { pontos1 = 2, pontos2 = 0, vantagens1 = 0, vantagens2 = 1, punicoes1 = 0, punicoes2 = 0 }));
        var aoVivo = (await Lista(_visitante, $"campeonatos/{id}/lutas"))[0];
        Assert.Equal((2, 1), (N(aoVivo, "pontos1"), N(aoVivo, "vantagens2")));
        Assert.NotNull(T(aoVivo, "comecou"));

        await Certo(Resultado(lutas[0], A(lutas[0], 1), "Vantagens", 2, 2, 1, 0));
        await Certo(Resultado(lutas[1], A(lutas[1], 2)));
        await Erro(Resultado(lutas[0], A(lutas[0], 2)), HttpStatusCode.Conflict); // já tem resultado
        var final = (await Lista(_visitante, $"campeonatos/{id}/lutas"))[2];
        Assert.Equal((A(lutas[0], 1), A(lutas[1], 2)), (A(final, 1), A(final, 2)));
        await Certo(Resultado(final, A(final, 1)));
        Assert.Contains("luta seguinte", await Erro(_mesa.DeleteAsync($"/api/lutas/{N(lutas[0], "id")}/resultado"), HttpStatusCode.Conflict));

        var podio = await _visitante.GetFromJsonAsync<JsonElement>($"/api/campeonatos/{id}/podio");
        Assert.Equal(["Ouro", "Prata", "Bronze", "Bronze"], podio.GetProperty("medalhas").EnumerateArray().Select(m => T(m, "tipo")));
        Assert.Equal(9 + 3 + 1 + 1, podio.GetProperty("ranking").EnumerateArray().Sum(r => N(r, "pontos")));
        Assert.Equal("Encerrado", T(await _visitante.GetFromJsonAsync<JsonElement>($"/api/campeonatos/{id}"), "situacao"));
        var historico = (await _visitante.GetFromJsonAsync<JsonElement>($"/api/atletas/{A(final, 1)}")).GetProperty("lutas").EnumerateArray().ToList();
        Assert.Equal([true, true], historico.Select(h => h.GetProperty("venceu").GetBoolean()));

        // Desfaz a final: o campeonato volta a andar.
        await Certo(_mesa.DeleteAsync($"/api/lutas/{N(final, "id")}/resultado"));
        Assert.Equal("Em andamento", T(await _visitante.GetFromJsonAsync<JsonElement>($"/api/campeonatos/{id}"), "situacao"));
        await Erro(_admin.DeleteAsync($"/api/campeonatos/{id}/chaves"), HttpStatusCode.Conflict);
        await Erro(_ana.DeleteAsync($"/api/atletas/{atletas[0]}"), HttpStatusCode.Conflict); // está em um campeonato
        await Certo(_admin.DeleteAsync($"/api/campeonatos/{id}"));
    }

    [Fact]
    public async Task Quem_passa_do_peso_perde_por_WO_e_fica_sem_medalha()
    {
        var id = await Aberto();
        await Inscrever(_ana, id, await NovoAtleta(_ana, "Pesado", _academia1), await NovoAtleta(_ana, "Certinho", _academia2));
        await Certo(_admin.PostAsync($"/api/campeonatos/{id}/chaves", null));

        foreach (var i in await Lista(_mesa, $"campeonatos/{id}/inscricoes"))
            await Certo(_mesa.PutAsJsonAsync($"/api/inscricoes/{N(i, "id")}/pesagem", new { peso = T(i, "atleta") == "Pesado" ? 76.01 : 76.0 }));
        var inscritos = await Lista(_admin, $"campeonatos/{id}/inscricoes");
        Assert.Equal("Pesado", T(inscritos.Single(i => i.GetProperty("desclassificado").GetBoolean()), "atleta"));

        var luta = (await Lista(_mesa, $"campeonatos/{id}/lutas")).Single();
        var (pesado, certo) = luta.GetProperty("fora1").GetBoolean() ? (N(luta, "atleta1Id"), N(luta, "atleta2Id")) : (N(luta, "atleta2Id"), N(luta, "atleta1Id"));
        Assert.Contains("WO", await Erro(Resultado(luta, pesado), HttpStatusCode.Conflict));
        await Certo(Resultado(luta, certo, "WO"));
        Assert.Single((await _visitante.GetFromJsonAsync<JsonElement>($"/api/campeonatos/{id}/podio")).GetProperty("medalhas").EnumerateArray());
    }

    [Fact]
    public async Task O_campeonato_guarda_a_faixa_do_dia_e_ouro_sem_luta_nao_da_ponto()
    {
        var id = await Aberto();
        var a = await NovoAtleta(_ana, "Sozinha");
        await Inscrever(_ana, id, a);
        await Certo(_ana.PutAsJsonAsync($"/api/atletas/{a}", Atleta("Sozinha", peso: 99, faixa: "Roxa")));
        Assert.Equal("Azul", T((await Lista(_visitante, $"campeonatos/{id}/inscricoes")).Single(), "faixa"));

        await Certo(_admin.PostAsync($"/api/campeonatos/{id}/chaves", null));
        var linha = (await _visitante.GetFromJsonAsync<JsonElement>($"/api/campeonatos/{id}/podio")).GetProperty("ranking").EnumerateArray().Single();
        Assert.Equal((1, 0), (N(linha, "ouro"), N(linha, "pontos")));
    }

    [Fact]
    public async Task Dois_ao_mesmo_tempo_so_um_vale()
    {
        // Dois cliques em "Fazer inscrição".
        var id = await Aberto();
        var (um, dois) = (await NovoAtleta(_ana, "Um", _academia1), await NovoAtleta(_ana, "Dois", _academia2));
        var categoria = await Categoria(_ana, id, um);
        var pedidos = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => _ana.PostAsJsonAsync($"/api/campeonatos/{id}/inscricoes", new { atletaId = um, categoriaIds = new[] { categoria } })));
        Assert.Single(pedidos, r => r.IsSuccessStatusCode);
        await Inscrever(_ana, id, dois);
        await Certo(_admin.PostAsync($"/api/campeonatos/{id}/chaves", null));

        // Dois mesários na mesma luta.
        var luta = (await Lista(_mesa, $"campeonatos/{id}/lutas")).Single();
        var respostas = await Task.WhenAll(Resultado(luta, um), Resultado(luta, dois));
        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Conflict);

        // Trocar o tatame de uma luta que já acabou não pode.
        await Erro(_mesa.PutAsJsonAsync($"/api/lutas/{N(luta, "id")}/tatame", new { tatame = 2 }), HttpStatusCode.Conflict);
    }
}
