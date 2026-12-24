using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

/// <summary>Chaves, cronograma e resultados. A mesa registra as lutas; sortear as chaves é só do administrador.</summary>
[ApiController, Route("api/lutas")]
public class LutasController(LutaRepository lutas, LutaService servico, CampeonatoService campeonatos) : ControllerBase
{
    [HttpGet("/api/campeonatos/{id:int}/lutas")]
    public async Task<IActionResult> DoCampeonato(int id)
    {
        await campeonatos.BuscarAsync(id, User.Admin());
        return Ok(await lutas.DoCampeonatoAsync(id));
    }

    [HttpGet("/api/campeonatos/{id:int}/podio")]
    public async Task<IActionResult> Podio(int id)
    {
        await campeonatos.BuscarAsync(id, User.Admin());
        return Ok(new { medalhas = await lutas.PodioAsync(id), ranking = await lutas.RankingAsync(id) });
    }

    [HttpGet("minhas"), Authorize]
    public async Task<IActionResult> Minhas() => Ok(await lutas.DaContaAsync(User.Id()));

    [HttpPost("/api/campeonatos/{id:int}/chaves"), Authorize(Roles = "admin")]
    public async Task<IActionResult> GerarChaves(int id)
    {
        await servico.GerarChavesAsync(id);
        return NoContent();
    }

    [HttpDelete("/api/campeonatos/{id:int}/chaves"), Authorize(Roles = "admin")]
    public async Task<IActionResult> ApagarChaves(int id)
    {
        await servico.ApagarChavesAsync(id);
        return NoContent();
    }

    [HttpPut("{id:int}/tatame"), Authorize(Roles = "admin,mesa")]
    public async Task<IActionResult> MudarTatame(int id, TatamePedido p)
    {
        await servico.MudarTatameAsync(id, p.Tatame);
        return NoContent();
    }

    [HttpPut("{id:int}/comecar"), Authorize(Roles = "admin,mesa")]
    public async Task<IActionResult> Comecar(int id)
    {
        await servico.ComecarAsync(id);
        return NoContent();
    }

    [HttpPut("{id:int}/placar"), Authorize(Roles = "admin,mesa")]
    public async Task<IActionResult> SalvarPlacar(int id, Placar p)
    {
        await servico.SalvarPlacarAsync(id, p);
        return NoContent();
    }

    [HttpPut("{id:int}/resultado"), Authorize(Roles = "admin,mesa")]
    public async Task<IActionResult> Registrar(int id, ResultadoPedido p)
    {
        await servico.RegistrarResultadoAsync(id, p);
        return NoContent();
    }

    [HttpDelete("{id:int}/resultado"), Authorize(Roles = "admin,mesa")]
    public async Task<IActionResult> Desfazer(int id)
    {
        await servico.DesfazerResultadoAsync(id);
        return NoContent();
    }
}
