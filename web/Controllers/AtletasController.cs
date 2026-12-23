using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

[ApiController, Route("api/atletas")]
public class AtletasController(AtletaRepository atletas) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(string? busca, string? faixa, int? academiaId) => Ok(await atletas.ListarAsync(busca, faixa, academiaId));

    [HttpGet("/api/categorias")]
    public async Task<IActionResult> Categorias() => Ok(await atletas.ListarCategoriasAsync());

    // A mesma ideia do GenericService da versão de console, agora baixada pelo navegador.
    [HttpGet("csv")]
    public async Task<IActionResult> Csv()
    {
        var linhas = (await atletas.ListarAsync(null, null, null)).Select(a =>
            string.Join(';', new object?[] { a.Id, a.Nome, a.Idade, a.Peso.ToString("0.00"), a.Faixa, a.Categoria, a.Academia }.Select(Celula)));
        var texto = "Id;Nome;Idade;Peso;Faixa;Categoria;Academia\r\n" + string.Join("\r\n", linhas);
        return File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(texto)).ToArray(), "text/csv", "atletas.csv");
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Criar(AtletaPedido pedido)
    {
        ConferirNascimento(pedido);
        var id = await atletas.CriarAsync(pedido);
        return Created($"/api/atletas/{id}", new { id });
    }

    [HttpPut("{id:int}"), Authorize]
    public async Task<IActionResult> Alterar(int id, AtletaPedido pedido)
    {
        ConferirNascimento(pedido);
        return await atletas.AlterarAsync(id, pedido) ? NoContent() : throw RegraException.NaoEncontrado("Atleta");
    }

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Apagar(int id) =>
        await atletas.ApagarAsync(id) ? NoContent() : throw RegraException.NaoEncontrado("Atleta");

    private static void ConferirNascimento(AtletaPedido a)
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        if (a.Nascimento > hoje.AddYears(-4) || a.Nascimento < hoje.AddYears(-100)) throw new RegraException("Confira a data de nascimento.", 400);
    }

    // Protege o ponto e vírgula, as aspas e textos que o Excel leria como fórmula.
    private static string Celula(object? valor)
    {
        var t = valor?.ToString() ?? "";
        if (t.Length > 0 && "=+-@\t\r".Contains(t[0])) t = "'" + t;
        return t.IndexOfAny([';', '"', '\n']) >= 0 ? $"\"{t.Replace("\"", "\"\"")}\"" : t;
    }
}
