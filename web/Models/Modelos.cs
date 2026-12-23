namespace JiuJitsuSystem.Models;

// Cada classe representa uma linha que vem do banco.
// O Dapper preenche as propriedades pelo nome da coluna: academia_id vira AcademiaId.

public class Academia
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Professor { get; set; } = "";
    public int Atletas { get; set; } // quantos atletas ela tem (COUNT no SELECT)
}

public class Categoria
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal PesoMin { get; set; }
    public decimal PesoMax { get; set; }
}

public class Atleta
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public DateOnly Nascimento { get; set; }
    public decimal Peso { get; set; }
    public string Faixa { get; set; } = "";
    public int AcademiaId { get; set; }
    public string Academia { get; set; } = "";  // vem do JOIN com academias
    public string? Categoria { get; set; }      // vem do JOIN com categorias, pelo peso

    public int Idade
    {
        get
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            var idade = hoje.Year - Nascimento.Year;
            return Nascimento > hoje.AddYears(-idade) ? idade - 1 : idade;
        }
    }
}

public class Campeonato
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Cidade { get; set; } = "";
    public DateOnly Data { get; set; }
    public int Inscritos { get; set; }
    public int Lutas { get; set; }
    public int LutasFeitas { get; set; }
    public bool TemChaves { get; set; }

    public string Situacao => !TemChaves ? "Inscrições" : LutasFeitas < Lutas ? "Em andamento" : "Encerrado";
}

public class Inscricao
{
    public int Id { get; set; }
    public int CampeonatoId { get; set; }
    public int AtletaId { get; set; }
    public string Atleta { get; set; } = "";
    public int AcademiaId { get; set; }
    public string Academia { get; set; } = "";
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public string Faixa { get; set; } = "";
    public decimal Peso { get; set; }
}

public class Luta
{
    public int Id { get; set; }
    public int CampeonatoId { get; set; }
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public string Faixa { get; set; } = "";
    public int Fase { get; set; }     // 1 = final, 2 = semifinal, 4 = quartas...
    public int Posicao { get; set; }  // 0, 1, 2... de cima para baixo na chave
    public int? Atleta1Id { get; set; }
    public string? Atleta1 { get; set; }
    public string? Academia1 { get; set; }
    public int? Atleta2Id { get; set; }
    public string? Atleta2 { get; set; }
    public string? Academia2 { get; set; }
    public int? VencedorId { get; set; }
    public string? Metodo { get; set; }
    public int? Pontos1 { get; set; }
    public int? Pontos2 { get; set; }
}

public class Medalha
{
    public string Categoria { get; set; } = "";
    public string Faixa { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Atleta { get; set; } = "";
    public string Academia { get; set; } = "";
}

public class LinhaRanking
{
    public string Academia { get; set; } = "";
    public int Ouro { get; set; }
    public int Prata { get; set; }
    public int Bronze { get; set; }
    public int Pontos { get; set; }
}

public class Usuario
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string SenhaHash { get; set; } = "";
}
