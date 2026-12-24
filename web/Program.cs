using System.Threading.RateLimiting;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Controllers;
using JiuJitsuSystem.Repositories;
using JiuJitsuSystem.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);
BancoDeDados.ConfigurarDapper();

// ---------- Peças do sistema ----------
// O ASP.NET cria cada peça e entrega para quem pede no construtor (injeção de dependência).
builder.Services.AddSingleton(new BancoDeDados(builder.Configuration.GetConnectionString("Banco")
    ?? throw new InvalidOperationException("Falta a conexão com o banco: ConnectionStrings:Banco.")));
builder.Services.AddSingleton<Relogio>();
builder.Services.AddSingleton<AcademiaRepository>();
builder.Services.AddSingleton<AtletaRepository>();
builder.Services.AddSingleton<CampeonatoRepository>();
builder.Services.AddSingleton<CategoriaRepository>();
builder.Services.AddSingleton<InscricaoRepository>();
builder.Services.AddSingleton<LutaRepository>();
builder.Services.AddSingleton<UsuarioService>();
builder.Services.AddSingleton<LutaService>();
builder.Services.AddSingleton<InscricaoService>();
builder.Services.AddSingleton<CampeonatoService>();
builder.Services.AddSingleton<ExemploService>();
builder.Services.AddSingleton<BancoInicial>();
builder.Services.AddSingleton<PrimeiroUso>();

builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
    // Dado inválido: devolve só a primeira mensagem, no mesmo formato dos outros erros.
    o.InvalidModelStateResponseFactory = c => new BadRequestObjectResult(new
    {
        erro = c.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.Exception is null ? e.ErrorMessage : "").FirstOrDefault(m => m.EndsWith('.') && !m.Contains("JSON")) ?? "Confira os dados."
    }));

// ---------- Login ----------
builder.Services.AddAuthentication("Cookies").AddCookie("Cookies", o =>
{
    o.Cookie.Name = "jiujitsu";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict; // outro site não consegue usar o seu login
    o.ExpireTimeSpan = TimeSpan.FromDays(7);
    o.Events.OnRedirectToLogin = c => Results.Json(new { erro = "Entre para fazer isso." }, statusCode: 401).ExecuteAsync(c.HttpContext);
    o.Events.OnRedirectToAccessDenied = c => Results.Json(new { erro = "A sua conta não pode fazer isso." }, statusCode: 403).ExecuteAsync(c.HttpContext);
    // A cada pedido, confere se a conta ainda existe. Conta apagada pelo administrador sai na hora.
    o.Events.OnValidatePrincipal = async c =>
    {
        var u = await c.HttpContext.RequestServices.GetRequiredService<UsuarioService>().BuscarAsync(c.Principal!.Id());
        if (u is null || !c.Principal!.IsInRole(u.Papel)) c.RejectPrincipal();
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o =>
{
    // No máximo 10 tentativas de senha por minuto em cada endereço.
    o.AddPolicy("entrar", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.OnRejected = async (c, _) => await Results.Json(new { erro = "Muitas tentativas. Espere um minuto." }, statusCode: 429).ExecuteAsync(c.HttpContext);
});

var app = builder.Build();

// ---------- Erros ----------
// Todo erro sai como { "erro": "texto" }, e a tela mostra esse texto.
app.UseExceptionHandler(e => e.Run(async c =>
{
    var (status, texto) = c.Features.Get<IExceptionHandlerFeature>()?.Error switch
    {
        RegraException r => (r.Status, r.Message),
        MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } => (409, "Isso já está cadastrado."),
        MySqlException { ErrorCode: MySqlErrorCode.RowIsReferenced2 or MySqlErrorCode.RowIsReferenced } => (409, "Não dá para apagar: ainda está sendo usado em outro cadastro."),
        MySqlException { ErrorCode: MySqlErrorCode.NoReferencedRow2 or MySqlErrorCode.NoReferencedRow } => (400, "Escolha uma academia da lista."),
        _ => (500, "O servidor falhou. Tente de novo.")
    };
    await Results.Json(new { erro = texto }, statusCode: status).ExecuteAsync(c);
}));

app.Use(async (c, proximo) =>
{
    c.Response.Headers.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";
    c.Response.Headers.XContentTypeOptions = "nosniff";
    await proximo();
});

// No computador, sem a senha do MySQL, o site mostra uma tela que pede a senha.
var primeiroUso = app.Environment.IsDevelopment() ? app.Services.GetRequiredService<PrimeiroUso>() : null;
if (primeiroUso != null) app.Use(proximo => c => primeiroUso.Atender(c, proximo));

app.UseDefaultFiles();  // "/" abre o wwwroot/index.html
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/saude", () => "ok");

// Na hospedagem, sem banco o programa para e o erro aparece no log. No computador, ele pede a senha.
if (primeiroUso != null) await primeiroUso.TentarAsync();
else await app.Services.GetRequiredService<BancoInicial>().PrepararAsync();
app.Run();

public partial class Program; // deixa os testes ligarem o programa inteiro
