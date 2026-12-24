using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace JiuJitsuSystem.Services;

/// <summary>As contas do site. A senha nunca é guardada: só o hash dela, que não dá para desfazer.</summary>
public class UsuarioService(BancoDeDados banco, IConfiguration config)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private static readonly string HashFalso = Hasher.HashPassword(new Usuario(), Guid.NewGuid().ToString());

    /// <summary>Na demonstração as senhas são públicas, então ninguém pode mudar nem apagar contas.</summary>
    public bool Demonstracao => config.GetValue("Demonstracao", false);

    public async Task<Usuario?> ConferirAsync(string login, string senha)
    {
        await using var con = await banco.AbrirAsync();
        var u = await con.QuerySingleOrDefaultAsync<Usuario>("SELECT * FROM usuarios WHERE login = @login", new { login = login.Trim() });

        // Confere uma senha mesmo quando o usuário não existe, para a demora não entregar quem tem conta.
        var certo = Hasher.VerifyHashedPassword(u ?? new Usuario(), u?.SenhaHash ?? HashFalso, senha) != PasswordVerificationResult.Failed;
        return certo ? u : null;
    }

    public async Task<Usuario?> BuscarAsync(int id)
    {
        await using var con = await banco.AbrirAsync();
        return await con.QuerySingleOrDefaultAsync<Usuario>("SELECT * FROM usuarios WHERE id = @id", new { id });
    }

    public async Task<IEnumerable<Usuario>> ListarAsync()
    {
        await using var con = await banco.AbrirAsync();
        return await con.QueryAsync<Usuario>("SELECT id, login, nome, papel FROM usuarios ORDER BY papel, nome");
    }

    public async Task<Usuario> CriarAsync(string nome, string login, string senha, string papel)
    {
        login = login.Trim().ToLowerInvariant();
        await using var con = await banco.AbrirAsync();
        if (await con.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM usuarios WHERE login = @login", new { login }) > 0)
            throw new RegraException("Já existe uma conta com esse nome de entrada. Tente entrar com a sua senha.");
        var id = await con.ExecuteScalarAsync<int>("""
            INSERT INTO usuarios (login, nome, senha_hash, papel) VALUES (@login, @nome, @hash, @papel);
            SELECT LAST_INSERT_ID();
            """, new { login, nome = nome.Trim(), hash = Hasher.HashPassword(new Usuario(), senha), papel });
        return new Usuario { Id = id, Login = login, Nome = nome.Trim(), Papel = papel };
    }

    public async Task TrocarSenhaAsync(int id, string nova)
    {
        ExigirContaLivre(await BuscarAsync(id));
        await GravarSenhaAsync(id, nova);
    }

    public async Task ApagarAsync(int id, int quemPede)
    {
        ExigirContaLivre(await BuscarAsync(id));
        if (id == quemPede) throw new RegraException("Você não pode apagar a sua própria conta.");
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("DELETE FROM usuarios WHERE id = @id", new { id }); // os atletas dela continuam no sistema
    }

    /// <summary>Cria a conta que vem da configuração, ou acerta a senha dela se a configuração mudou.</summary>
    public async Task<int> GarantirAsync(string login, string nome, string senha, string papel)
    {
        if (await ConferirAsync(login, senha) is { } certo && certo.Papel == papel) return certo.Id;
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("""
            INSERT INTO usuarios (login, nome, senha_hash, papel) VALUES (@login, @nome, @hash, @papel)
            ON DUPLICATE KEY UPDATE senha_hash = @hash, papel = @papel
            """, new { login, nome, hash = Hasher.HashPassword(new Usuario(), senha), papel });
        return await con.ExecuteScalarAsync<int>("SELECT id FROM usuarios WHERE login = @login", new { login });
    }

    private async Task GravarSenhaAsync(int id, string senha)
    {
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("UPDATE usuarios SET senha_hash = @hash WHERE id = @id", new { id, hash = Hasher.HashPassword(new Usuario(), senha) });
    }

    private void ExigirContaLivre(Usuario? u)
    {
        if (u is null) throw RegraException.NaoEncontrado("Conta");
        if (Demonstracao) throw new RegraException("Na demonstração, as contas não podem ser mudadas.");
        if (u.Login == (config["Admin:Usuario"] ?? "admin")) throw new RegraException("Essa é a conta principal. A senha dela fica na configuração do servidor.");
    }
}
