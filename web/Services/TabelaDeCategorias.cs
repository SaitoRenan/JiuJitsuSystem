using JiuJitsuSystem.Models;

namespace JiuJitsuSystem.Services;

/// <summary>Uma idade do regulamento, com o tempo de luta e o peso máximo de cada categoria.</summary>
public record Classe(string Nome, int IdadeMin, int? IdadeMax, string[] Faixas, int Minutos, decimal[] PesosMasculino, decimal[] PesosFeminino, bool Absoluto);

/// <summary>
/// As idades, faixas e pesos (com kimono) usados nos campeonatos brasileiros.
/// O administrador marca o que o campeonato vai ter e o sistema cria as categorias.
/// </summary>
public static class TabelaDeCategorias
{
    private static readonly string[] Pesos = ["Galo", "Pluma", "Pena", "Leve", "Médio", "Meio-Pesado", "Pesado", "Super-Pesado", "Pesadíssimo"];
    private static readonly string[] FaixasDeAdulto = ["Branca", "Azul", "Roxa", "Marrom", "Preta"];

    private static readonly decimal[] AdultoMasculino = [57.5m, 64, 70, 76, 82.3m, 88.3m, 94.3m, 100.5m];
    private static readonly decimal[] AdultoFeminino = [48.5m, 53.5m, 58.5m, 64, 69, 74, 79.3m];

    public static readonly Classe[] Classes =
    [
        Infantil("Pré-Mirim 1", 4, 5, ["Branca", "Cinza"], 2, [14.2m, 16.2m, 19.2m, 22.2m, 25.3m, 28.3m, 31.3m, 34.3m]),
        Infantil("Pré-Mirim 2", 6, 7, ["Branca", "Cinza", "Amarela"], 2, [17.5m, 20.5m, 23.5m, 26.5m, 29.5m, 32.5m, 35.5m, 38.5m]),
        Infantil("Mirim", 8, 9, ["Branca", "Cinza", "Amarela"], 3, [23.3m, 26.3m, 29.4m, 32.4m, 35.4m, 38.5m, 41.5m, 44.5m]),
        Infantil("Infantil", 10, 11, ["Branca", "Cinza", "Amarela", "Laranja"], 4, [29.4m, 32.4m, 35.4m, 38.5m, 41.5m, 44.5m, 47.5m, 51.1m]),
        Infantil("Infanto-Juvenil 1", 12, 13, ["Branca", "Cinza", "Amarela", "Laranja", "Verde"], 4, [35.4m, 39.5m, 43.5m, 47.5m, 52.1m, 56.1m, 60.1m, 64.2m]),
        Infantil("Infanto-Juvenil 2", 14, 15, ["Branca", "Cinza", "Amarela", "Laranja", "Verde"], 4, [43.5m, 47.5m, 52.1m, 56.1m, 60.1m, 64.2m, 68.2m, 72.2m]),
        new("Juvenil", 16, 17, ["Branca", "Azul", "Roxa"], 5, [53.5m, 58.5m, 64, 69, 74, 79.3m, 84.3m, 89.3m], [44.3m, 48.3m, 52.5m, 56.5m, 60.5m, 65, 69], true),
        Adulto("Adulto", 18, 29, 0),
        Adulto("Master 1", 30, 35, 5),
        Adulto("Master 2", 36, 40, 5),
        Adulto("Master 3", 41, 45, 5),
        Adulto("Master 4", 46, 50, 5),
        Adulto("Master 5", 51, 55, 5),
        Adulto("Master 6", 56, null, 5)
    ];

    private static Classe Infantil(string nome, int de, int ate, string[] faixas, int minutos, decimal[] pesos) => new(nome, de, ate, faixas, minutos, pesos, pesos, false);
    private static Classe Adulto(string nome, int de, int? ate, int minutos) => new(nome, de, ate, FaixasDeAdulto, minutos, AdultoMasculino, AdultoFeminino, true);

    public static List<Categoria> Montar(int campeonatoId, GerarCategoriasPedido p)
    {
        var lista = new List<Categoria>();
        foreach (var classe in Classes.Where(c => p.Classes.Contains(c.Nome)))
        foreach (var sexo in new[] { "Masculino", "Feminino" }.Where(p.Sexos.Contains))
        foreach (var faixa in classe.Faixas.Where(p.Faixas.Contains))
        {
            var limites = sexo == "Masculino" ? classe.PesosMasculino : classe.PesosFeminino;
            for (var i = 0; i <= limites.Length; i++) Criar(Pesos[i], i < limites.Length ? limites[i] : null, false); // a última não tem limite
            if (p.Absoluto && classe.Absoluto) Criar("Absoluto", null, true);

            void Criar(string peso, decimal? maximo, bool absoluto) => lista.Add(new Categoria
            {
                CampeonatoId = campeonatoId, Nome = $"{classe.Nome} {sexo.ToLower()}, {peso}", Classe = classe.Nome, Sexo = sexo, Faixa = faixa,
                IdadeMin = classe.IdadeMin, IdadeMax = classe.IdadeMax, PesoMax = maximo, Absoluto = absoluto,
                Minutos = classe.Minutos > 0 ? classe.Minutos : MinutosDoAdulto(faixa)
            });
        }
        return lista;
    }

    private static int MinutosDoAdulto(string faixa) => faixa switch { "Branca" => 5, "Azul" => 6, "Roxa" => 7, "Marrom" => 8, _ => 10 };
}
