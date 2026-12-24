using JiuJitsuSystem.Models;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JiuJitsuSystem.Controllers;

[ApiController, Route("api/atletas")]
public class AtletasController(AtletaRepository atletas, LutaRepository lutas, Relogio relogio) : ControllerBase
{
    // O público vê nome, faixa e academia. Nascimento, peso e telefone só o administrador recebe.
    [HttpGet]
    public async Task<IActionResult> Listar(string? busca, string? faixa, int? academiaId)
    {
        var lista = await atletas.ListarAsync(busca, faixa, academiaId);
        return Ok(User.Admin() ? lista : lista.Select(Publico));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Buscar(int id)
    {
        var a = await atletas.BuscarAsync(id) ?? throw RegraException.NaoEncontrado("Atleta");
        return Ok(new { atleta = PodeMexer(a) ? (object)a : Publico(a), lutas = await lutas.HistoricoAsync(id) });
    }

    [HttpGet("meus"), Authorize]
    public async Task<IActionResult> Meus() => Ok(await atletas.ListarAsync(usuarioId: User.Id()));

    [HttpGet("csv"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Csv() => File(Planilha.Montar(["Nome", "Sexo", "Nascimento", "Peso", "Faixa", "Academia", "Telefone", "Responsável"],
        (await atletas.ListarAsync()).Select(a => new object?[] { a.Nome, a.Sexo, a.Nascimento.ToString("dd/MM/yyyy"), a.Peso, a.Faixa, a.Academia, a.Telefone, a.Responsavel })), "text/csv", "atletas.csv");

    // O atleta que a pessoa cria fica na conta dela. O que o administrador cria fica sem conta.
    [HttpPost, Authorize(Roles = "admin,atleta")]
    public async Task<IActionResult> Criar(AtletaPedido pedido)
    {
        Conferir(pedido);
        if (!User.Admin() && (await atletas.ListarAsync(usuarioId: User.Id())).Count >= 200) throw new RegraException("Esta conta já tem 200 atletas.");
        var id = await atletas.CriarAsync(pedido, User.Admin() ? null : User.Id());
        return Created($"/api/atletas/{id}", new { id });
    }

    [HttpPut("{id:int}"), Authorize]
    public async Task<IActionResult> Alterar(int id, AtletaPedido pedido)
    {
        Conferir(pedido);
        await ExigirMeu(id);
        await atletas.AlterarAsync(id, pedido);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Apagar(int id)
    {
        await ExigirMeu(id);
        await atletas.ApagarAsync(id);
        return NoContent();
    }

    private bool PodeMexer(Atleta a) => User.Admin() || (User.Id() != 0 && a.UsuarioId == User.Id());

    private async Task ExigirMeu(int id)
    {
        if (await atletas.BuscarAsync(id) is not { } a || !PodeMexer(a)) throw RegraException.NaoEncontrado("Atleta");
    }

    private static AtletaPublico Publico(Atleta a) => new() { Id = a.Id, Nome = a.Nome, Sexo = a.Sexo, Faixa = a.Faixa, AcademiaId = a.AcademiaId, Academia = a.Academia };

    private void Conferir(AtletaPedido a)
    {
        var idade = relogio.Hoje.Year - a.Nascimento.Year;
        if (idade is < 4 or > 100) throw new RegraException("Confira a data de nascimento. A idade mínima é 4 anos.", 400);
        if (idade < 16 && a.Faixa is ("Azul" or "Roxa" or "Marrom" or "Preta")) throw new RegraException("Antes dos 16 anos as faixas são branca, cinza, amarela, laranja e verde.", 400);
        if (idade >= 16 && a.Faixa is ("Cinza" or "Amarela" or "Laranja" or "Verde")) throw new RegraException("A partir dos 16 anos as faixas são branca, azul, roxa, marrom e preta.", 400);
        if (idade < 18 && string.IsNullOrWhiteSpace(a.Responsavel)) throw new RegraException("Atleta menor de idade precisa do nome do responsável.", 400);
    }
}
