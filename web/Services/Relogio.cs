namespace JiuJitsuSystem.Services;

/// <summary>A hora do lugar do campeonato. O servidor na internet pode estar em outro país, com outra hora.</summary>
public class Relogio(IConfiguration config)
{
    private readonly TimeZoneInfo _fuso =
        TimeZoneInfo.TryFindSystemTimeZoneById(config["FusoHorario"] ?? "America/Porto_Velho", out var fuso) ? fuso : TimeZoneInfo.Local;

    public DateTime Agora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _fuso);
    public DateOnly Hoje => DateOnly.FromDateTime(Agora);
}
