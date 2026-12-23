using Dapper;
using JiuJitsuSystem.Banco;
using JiuJitsuSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace JiuJitsuSystem.Services;

/// <summary>A senha nunca é guardada: só o hash dela, que não dá para desfazer.</summary>
public class UsuarioService(BancoDeDados banco)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private static readonly string HashFalso = Hasher.HashPassword(new Usuario(), Guid.NewGuid().ToString());

    public async Task<Usuario?> ConferirAsync(string login, string senha)
    {
        await using var con = await banco.AbrirAsync();
        var u = await con.QuerySingleOrDefaultAsync<Usuario>(
            "SELECT id, usuario AS login, senha_hash FROM usuarios WHERE usuario = @login", new { login });

        // Confere uma senha mesmo quando o usuário não existe, para a demora não entregar quem tem conta.
        var certo = Hasher.VerifyHashedPassword(u ?? new Usuario(), u?.SenhaHash ?? HashFalso, senha) != PasswordVerificationResult.Failed;
        return certo ? u : null;
    }

    /// <summary>Cria o administrador, ou troca a senha dele se a configuração mudou.</summary>
    public async Task GarantirAdminAsync(string login, string senha)
    {
        if (await ConferirAsync(login, senha) is not null) return;
        await using var con = await banco.AbrirAsync();
        await con.ExecuteAsync("""
            INSERT INTO usuarios (usuario, senha_hash) VALUES (@login, @hash)
            ON DUPLICATE KEY UPDATE senha_hash = @hash
            """, new { login, hash = Hasher.HashPassword(new Usuario(), senha) });
    }
}
