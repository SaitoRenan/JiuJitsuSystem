using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration.UserSecrets;
using MySqlConnector;

namespace JiuJitsuSystem.Banco;

/// <summary>
/// Primeira vez que o programa roda no computador. Se o MySQL recusar a entrada, o site abre uma tela
/// que pede a senha, em vez de o programa fechar com erro. Só existe em Development e só responde para
/// este computador. A senha fica nos "user secrets", uma pasta do seu usuário, fora do projeto e do GitHub.
/// </summary>
public class PrimeiroUso(BancoDeDados banco, BancoInicial inicial, ILogger<PrimeiroUso> log)
{
    private bool _pronto;
    private string _aviso = "";

    /// <summary>Tenta preparar o banco. Se não der, guarda o motivo para a tela mostrar.</summary>
    public async Task TentarAsync()
    {
        try
        {
            await inicial.PrepararAsync();
            _pronto = true;
        }
        catch (MySqlException e)
        {
            _aviso = Explicar(e);
            log.LogWarning("Ainda sem o banco. {Aviso} Abra o site no navegador para informar a senha.", _aviso);
        }
    }

    /// <summary>Enquanto o banco não está pronto, todo endereço mostra a tela da senha.</summary>
    public async Task Atender(HttpContext c, RequestDelegate proximo)
    {
        if (_pronto) { await proximo(c); return; }
        if (c.Connection.RemoteIpAddress is { } ip && !IPAddress.IsLoopback(ip)) { c.Response.StatusCode = 503; return; }

        if (c.Request.Method == "POST" && c.Request.Path == "/configurar" && VeioDestaTela(c.Request))
        {
            var f = await c.Request.ReadFormAsync();
            banco.Conexao = new MySqlConnectionStringBuilder(banco.Conexao) { UserID = f["usuario"].ToString().Trim(), Password = f["senha"].ToString() }.ConnectionString;
            await TentarAsync();
            if (_pronto) { Guardar(banco.Conexao); c.Response.Redirect("/"); return; }
        }
        c.Response.Headers.CacheControl = "no-store";
        await Results.Content(Tela(), "text/html; charset=utf-8", statusCode: 503).ExecuteAsync(c);
    }

    // Outro site aberto no navegador não pode mandar uma senha para cá.
    private static bool VeioDestaTela(HttpRequest r) =>
        r.HasFormContentType && r.Host.Host is "localhost" or "127.0.0.1" && r.Headers.Origin == $"{r.Scheme}://{r.Host}";

    private static string Explicar(MySqlException e) => e.ErrorCode switch
    {
        MySqlErrorCode.AccessDenied => "O MySQL não aceitou o usuário ou a senha.",
        MySqlErrorCode.UnableToConnectToHost => "O MySQL não está ligado neste computador. No Windows, abra Serviços e inicie o MySQL80.",
        _ => "O MySQL respondeu: " + e.Message
    };

    // Mesmo lugar que o comando "dotnet user-secrets set" usa.
    private static void Guardar(string conexao)
    {
        var arquivo = PathHelper.GetSecretsPathFromSecretsId(typeof(PrimeiroUso).Assembly
            .GetCustomAttributes(typeof(UserSecretsIdAttribute), false).Cast<UserSecretsIdAttribute>().Single().UserSecretsId);
        Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
        var segredos = (File.Exists(arquivo) ? JsonNode.Parse(File.ReadAllText(arquivo)) as JsonObject : null) ?? new JsonObject();
        segredos["ConnectionStrings:Banco"] = conexao;
        File.WriteAllText(arquivo, segredos.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private string Tela() => $$"""
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>Ligar o banco de dados</title>
          <link rel="icon" href="data:,">
          <style>
            body { font: 17px/1.5 system-ui, sans-serif; margin: 0; background: #f4f5f7; color: #16181d; }
            main { max-width: 440px; margin: 10vh auto; padding: 28px; background: #fff; border-top: 6px solid #1c3f94; }
            h1 { font-size: 26px; line-height: 1.2; margin: 0 0 12px; }
            label { display: block; margin-top: 16px; font-weight: 600; }
            input, button { box-sizing: border-box; width: 100%; font: inherit; padding: 11px 12px; margin-top: 4px; }
            input { border: 1px solid #8b93a3; }
            button { margin-top: 22px; border: 0; background: #1c3f94; color: #fff; font-weight: 600; cursor: pointer; }
            .aviso { color: #b3161b; font-weight: 600; }
            small { color: #565d6b; }
          </style>
        </head>
        <body>
          <main>
            <h1>Falta ligar o banco de dados</h1>
            <p class="aviso">{{WebUtility.HtmlEncode(_aviso)}}</p>
            <p>Escreva a senha que você criou quando instalou o MySQL. O sistema cria o banco, as tabelas e os exemplos sozinho.</p>
            <form method="post" action="/configurar">
              <label>Usuário<input name="usuario" value="root" autocomplete="off" required></label>
              <label>Senha do MySQL<input name="senha" type="password" autocomplete="off" autofocus></label>
              <button>Ligar</button>
            </form>
            <p><small>Só é pedido uma vez. A senha fica guardada neste computador, fora do projeto, e não vai para o GitHub.</small></p>
          </main>
        </body>
        </html>
        """;
}
