using System.Security.Claims;
using JiuJitsuSystem.Models;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JiuJitsuSystem.Controllers;

[ApiController, Route("api")]
public class ContaController(UsuarioService usuarios) : ControllerBase
{
    [HttpGet("eu")]
    public IActionResult Eu() => Ok(new { usuario = User.Identity?.Name });

    // Depois de entrar, o navegador guarda um cookie e manda em todo pedido. O JavaScript não consegue ler esse cookie.
    [HttpPost("entrar"), EnableRateLimiting("entrar")]
    public async Task<IActionResult> Entrar(EntrarPedido pedido)
    {
        var u = await usuarios.ConferirAsync(pedido.Usuario, pedido.Senha) ?? throw new RegraException("Usuário ou senha errados.", 401);
        await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, u.Login)], "Cookies")));
        return Ok(new { usuario = u.Login });
    }

    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}
