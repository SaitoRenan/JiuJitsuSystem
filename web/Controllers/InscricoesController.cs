using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

[ApiController, Route("api/inscricoes")]
public class InscricoesController(InscricaoRepository inscricoes, InscricaoService servico, CampeonatoService campeonatos) : ControllerBase
{
    /// <summary>A lista de checagem. O público vê quem está confirmado; a organização vê tudo.</summary>
    [HttpGet("/api/campeonatos/{id:int}/inscricoes")]
    public async Task<IActionResult> DoCampeonato(int id)
    {
        await campeonatos.BuscarAsync(id, User.Admin());
        var lista = await inscricoes.DoCampeonatoAsync(id);
        if (User.Admin() || User.IsInRole("mesa")) return Ok(lista);
        return Ok(lista.Where(i => i.Pagamento == "Confirmado").Select(i => new { i.Id, i.CategoriaId, i.Categoria, i.Absoluto, i.AtletaId, i.Atleta, i.AcademiaId, i.Academia, i.Faixa, i.Desclassificado }));
    }

    [HttpGet("/api/campeonatos/{id:int}/inscricoes/csv"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Csv(int id) => File(Planilha.Montar(["Atleta", "Academia", "Categoria", "Faixa", "Peso", "Pagamento", "Pesagem", "Telefone", "Responsável"],
        (await inscricoes.DoCampeonatoAsync(id)).Select(i => new object?[] { i.Atleta, i.Academia, i.Categoria, i.Faixa, i.Peso, i.Pagamento, i.Pesagem, i.Telefone, i.Responsavel })), "text/csv", "inscritos.csv");

    [HttpGet("minhas"), Authorize]
    public async Task<IActionResult> Minhas() => Ok(await inscricoes.DaContaAsync(User.Id()));

    [HttpGet("/api/campeonatos/{id:int}/opcoes/{atletaId:int}"), Authorize]
    public async Task<IActionResult> Opcoes(int id, int atletaId) => Ok(await servico.OpcoesAsync(id, atletaId, User.Pedindo()));

    [HttpPost("/api/campeonatos/{id:int}/inscricoes"), Authorize(Roles = "admin,atleta")]
    public async Task<IActionResult> Inscrever(int id, InscricaoPedido p)
    {
        await servico.InscreverAsync(id, p, User.Pedindo());
        return NoContent();
    }

    [HttpPut("{id:int}/categoria"), Authorize]
    public async Task<IActionResult> MudarCategoria(int id, MudarCategoriaPedido p)
    {
        await servico.MudarCategoriaAsync(id, p.CategoriaId, User.Pedindo());
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Cancelar(int id)
    {
        await servico.CancelarAsync(id, User.Pedindo());
        return NoContent();
    }

    [HttpPost("{id:int}/paguei"), Authorize]
    public async Task<IActionResult> Paguei(int id)
    {
        await servico.AvisarPagamentoAsync(id, User.Pedindo());
        return NoContent();
    }

    [HttpPut("{id:int}/pagamento"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Pagamento(int id, PagamentoPedido p)
    {
        await servico.ConfirmarPagamentoAsync(id, p.Confirmado);
        return NoContent();
    }

    [HttpPut("{id:int}/pesagem"), Authorize(Roles = "admin,mesa")]
    public async Task<IActionResult> Pesagem(int id, PesagemPedido p)
    {
        await servico.PesarAsync(id, p.Peso);
        return NoContent();
    }
}
