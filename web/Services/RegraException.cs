namespace JiuJitsuSystem.Services;

/// <summary>Uma regra do campeonato foi quebrada. O texto vai direto para a tela.</summary>
public class RegraException(string mensagem, int status = StatusCodes.Status409Conflict) : Exception(mensagem)
{
    public int Status { get; } = status;

    public static RegraException NaoEncontrado(string oQue) => new($"{oQue} não existe mais.", StatusCodes.Status404NotFound);
}
