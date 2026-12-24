using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

/// <summary>Montar o campeonato. Qualquer um lê; só o administrador muda.</summary>
[ApiController, Route("api/campeonatos")]
public class CampeonatosController(CampeonatoRepository campeonatos, CategoriaRepository categorias, CampeonatoService servico) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await servico.ListarAsync(User.Admin()));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Buscar(int id) => Ok(await servico.BuscarAsync(id, User.Admin()));

    [HttpPost, Authorize(Roles = "admin")]
    public async Task<IActionResult> Criar(CampeonatoPedido p)
    {
        var id = await servico.CriarAsync(p);
        return Created($"/api/campeonatos/{id}", new { id });
    }

    [HttpPut("{id:int}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Alterar(int id, CampeonatoPedido p)
    {
        await servico.AlterarAsync(id, p);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Apagar(int id) =>
        await campeonatos.ApagarAsync(id) ? NoContent() : throw RegraException.NaoEncontrado("Campeonato");

    [HttpPost("{id:int}/publicar"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Publicar(int id)
    {
        await servico.PublicarAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:int}/publicar"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Despublicar(int id)
    {
        await servico.DespublicarAsync(id);
        return NoContent();
    }

    [HttpPut("{id:int}/dias"), Authorize(Roles = "admin")]
    public async Task<IActionResult> SalvarDias(int id, DiasPedido p)
    {
        await servico.SalvarDiasAsync(id, p.Dias);
        return NoContent();
    }

    // ---------- Categorias ----------

    /// <summary>O que dá para marcar na tela de criar categorias: as idades do regulamento e as faixas de cada uma.</summary>
    [HttpGet("/api/classes")]
    public IActionResult Classes() => Ok(TabelaDeCategorias.Classes.Select(c => new { c.Nome, c.IdadeMin, c.IdadeMax, c.Faixas }));

    [HttpGet("{id:int}/categorias")]
    public async Task<IActionResult> Categorias(int id)
    {
        await servico.BuscarAsync(id, User.Admin());
        return Ok(await categorias.ListarAsync(id));
    }

    [HttpPost("{id:int}/categorias/gerar"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Gerar(int id, GerarCategoriasPedido p) => Ok(new { criadas = await servico.GerarCategoriasAsync(id, p) });

    [HttpPost("{id:int}/categorias"), Authorize(Roles = "admin")]
    public async Task<IActionResult> CriarCategoria(int id, CategoriaPedido p)
    {
        await servico.CriarCategoriaAsync(id, p);
        return NoContent();
    }

    [HttpDelete("{id:int}/categorias/vazias"), Authorize(Roles = "admin")]
    public async Task<IActionResult> ApagarVazias(int id) => Ok(new { apagadas = await servico.ApagarVaziasAsync(id) });

    [HttpPut("{id:int}/categorias/dia"), Authorize(Roles = "admin")]
    public async Task<IActionResult> MudarDia(int id, DiaDaClassePedido p)
    {
        await servico.MudarDiaAsync(id, p);
        return NoContent();
    }

    [HttpPut("/api/categorias/{id:int}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> AlterarCategoria(int id, CategoriaPedido p)
    {
        await servico.AlterarCategoriaAsync(id, p);
        return NoContent();
    }

    [HttpDelete("/api/categorias/{id:int}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> ApagarCategoria(int id)
    {
        await servico.ApagarCategoriaAsync(id);
        return NoContent();
    }

    [HttpPost("/api/categorias/{id:int}/juntar"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Juntar(int id, JuntarPedido p)
    {
        await servico.JuntarAsync(id, p.DestinoId);
        return NoContent();
    }
}
