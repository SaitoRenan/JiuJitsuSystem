using System.Security.Claims;
using JiuJitsuSystem.Models;
using JiuJitsuSystem.Services;

namespace JiuJitsuSystem.Controllers;

/// <summary>Lê do cookie quem está usando o site. O cookie é assinado pelo servidor, então ninguém consegue inventar um.</summary>
public static class Quem
{
    public static int Id(this ClaimsPrincipal p) => int.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public static bool Admin(this ClaimsPrincipal p) => p.IsInRole("admin");
    public static QuemPede Pedindo(this ClaimsPrincipal p) => new(p.Id(), p.Admin());

    public static ClaimsPrincipal Cracha(Usuario u) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Nome), new Claim(ClaimTypes.Role, u.Papel)], "Cookies"));
}
