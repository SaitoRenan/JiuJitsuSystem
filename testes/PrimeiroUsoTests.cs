using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JiuJitsuSystem.Testes;

/// <summary>Sem a senha do MySQL, o programa abre uma tela que pede a senha em vez de fechar com erro.</summary>
public class PrimeiroUsoTests
{
    private static WebApplicationFactory<Program> SemSenha() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        var servidor = Environment.GetEnvironmentVariable("TESTE_BANCO") ?? "Server=localhost;User=root;Password=";
        b.UseSetting("ConnectionStrings:Banco", $"{servidor.TrimEnd(';')};Password=senha-errada;Database=nunca_criado");
    });

    [Fact]
    public async Task Mostra_a_tela_da_senha_em_qualquer_endereco()
    {
        await using var programa = SemSenha();
        var site = programa.CreateClient();

        foreach (var endereco in new[] { "/", "/api/campeonatos" })
        {
            var r = await site.GetAsync(endereco);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
            Assert.Contains("O MySQL não aceitou o usuário ou a senha.", WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync()));
        }
    }

    [Fact]
    public async Task Senha_errada_mostra_a_tela_de_novo()
    {
        await using var programa = SemSenha();
        var pedido = new HttpRequestMessage(HttpMethod.Post, "/configurar") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["usuario"] = "root", ["senha"] = "outra-errada" }) };
        pedido.Headers.Add("Origin", "http://localhost");

        var r = await programa.CreateClient().SendAsync(pedido);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
        Assert.DoesNotContain("outra-errada", await r.Content.ReadAsStringAsync());
    }
}
