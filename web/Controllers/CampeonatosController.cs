using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

[ApiController, Route("api/campeonatos")]
public class CampeonatosController(CampeonatoRepository campeonatos, CampeonatoService servico) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await campeonatos.ListarAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Buscar(int id) => Ok(await servico.BuscarAsync(id));

    [HttpGet("{id:int}/inscricoes")]
    public async Task<IActionResult> Inscricoes(int id) => Ok(await campeonatos.ListarInscricoesAsync(id));

    [HttpGet("{id:int}/lutas")]
    public async Task<IActionResult> Lutas(int id) => Ok(await campeonatos.ListarLutasAsync(id));

    [HttpGet("{id:int}/podio")]
    public async Task<IActionResult> Podio(int id) =>
        Ok(new { medalhas = await campeonatos.PodioAsync(id), ranking = await campeonatos.RankingAsync(id) });

    [HttpPost, Authorize]
    public async Task<IActionResult> Criar(CampeonatoPedido pedido)
    {
        var id = await campeonatos.CriarAsync(pedido);
        return Created($"/api/campeonatos/{id}", new { id });
    }

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Apagar(int id) =>
        await campeonatos.ApagarAsync(id) ? NoContent() : throw RegraException.NaoEncontrado("Campeonato");

    [HttpPost("{id:int}/inscricoes"), Authorize]
    public async Task<IActionResult> Inscrever(int id, InscricaoPedido pedido) => Ok(new { inscritos = await servico.InscreverAsync(id, pedido.AtletaIds) });

    [HttpDelete("{id:int}/inscricoes/{inscricaoId:int}"), Authorize]
    public async Task<IActionResult> Cancelar(int id, int inscricaoId)
    {
        await servico.CancelarInscricaoAsync(id, inscricaoId);
        return NoContent();
    }

    [HttpPost("{id:int}/chaves"), Authorize]
    public async Task<IActionResult> GerarChaves(int id)
    {
        await servico.GerarChavesAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:int}/chaves"), Authorize]
    public async Task<IActionResult> ApagarChaves(int id)
    {
        await servico.ApagarChavesAsync(id);
        return NoContent();
    }

    [HttpPut("/api/lutas/{lutaId:int}/resultado"), Authorize]
    public async Task<IActionResult> Registrar(int lutaId, ResultadoPedido pedido)
    {
        await servico.RegistrarResultadoAsync(lutaId, pedido);
        return NoContent();
    }

    [HttpDelete("/api/lutas/{lutaId:int}/resultado"), Authorize]
    public async Task<IActionResult> Desfazer(int lutaId)
    {
        await servico.DesfazerResultadoAsync(lutaId);
        return NoContent();
    }
}
