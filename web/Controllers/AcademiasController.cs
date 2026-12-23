using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

// GET lê, POST cria, PUT altera e DELETE apaga. Ler é livre; mudar exige entrar ([Authorize]).
[ApiController, Route("api/academias")]
public class AcademiasController(AcademiaRepository academias) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await academias.ListarAsync());

    [HttpPost, Authorize]
    public async Task<IActionResult> Criar(AcademiaPedido pedido)
    {
        var id = await academias.CriarAsync(pedido);
        return Created($"/api/academias/{id}", new { id });
    }

    [HttpPut("{id:int}"), Authorize]
    public async Task<IActionResult> Alterar(int id, AcademiaPedido pedido) =>
        await academias.AlterarAsync(id, pedido) ? NoContent() : throw RegraException.NaoEncontrado("Academia");

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Apagar(int id) =>
        await academias.ApagarAsync(id) ? NoContent() : throw RegraException.NaoEncontrado("Academia");
}
