using JiuJitsuSystem.Models;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JiuJitsuSystem.Controllers;

[ApiController, Route("api")]
public class ContaController(UsuarioService usuarios) : ControllerBase
{
    [HttpGet("eu")]
    public async Task<IActionResult> Eu()
    {
        var u = User.Id() == 0 ? null : await usuarios.BuscarAsync(User.Id());
        return Ok(new { conta = u, demonstracao = usuarios.Demonstracao });
    }

    // Depois de entrar, o navegador guarda um cookie e manda em todo pedido. O JavaScript não consegue ler esse cookie.
    [HttpPost("entrar"), EnableRateLimiting("entrar")]
    public async Task<IActionResult> Entrar(EntrarPedido p)
    {
        var u = await usuarios.ConferirAsync(p.Login, p.Senha) ?? throw new RegraException("E-mail ou senha errados.", 401);
        await HttpContext.SignInAsync(Quem.Cracha(u));
        return Ok(u);
    }

    // Quem se cadastra sozinho é sempre atleta. Só o administrador cria mesa e administrador.
    [HttpPost("conta"), EnableRateLimiting("entrar")]
    public async Task<IActionResult> CriarConta(ContaPedido p)
    {
        var u = await usuarios.CriarAsync(p.Nome, p.Email, p.Senha, "atleta");
        await HttpContext.SignInAsync(Quem.Cracha(u));
        return Ok(u);
    }

    [HttpPut("conta/senha"), Authorize, EnableRateLimiting("entrar")]
    public async Task<IActionResult> TrocarSenha(TrocarSenhaPedido p)
    {
        var u = (await usuarios.BuscarAsync(User.Id()))!;
        if (await usuarios.ConferirAsync(u.Login, p.Atual) is null) throw new RegraException("A senha atual está errada.", 400);
        await usuarios.TrocarSenhaAsync(u.Id, p.Nova);
        return NoContent();
    }

    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    // ---------- Só o administrador ----------

    [HttpGet("usuarios"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Listar() => Ok(await usuarios.ListarAsync());

    [HttpPost("usuarios"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Criar(UsuarioPedido p)
    {
        var u = await usuarios.CriarAsync(p.Nome, p.Login, p.Senha, p.Papel);
        return Created($"/api/usuarios/{u.Id}", new { u.Id });
    }

    [HttpPut("usuarios/{id:int}/senha"), Authorize(Roles = "admin")]
    public async Task<IActionResult> SenhaNova(int id, SenhaPedido p)
    {
        await usuarios.TrocarSenhaAsync(id, p.Senha);
        return NoContent();
    }

    [HttpDelete("usuarios/{id:int}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Apagar(int id)
    {
        await usuarios.ApagarAsync(id, User.Id());
        return NoContent();
    }
}
